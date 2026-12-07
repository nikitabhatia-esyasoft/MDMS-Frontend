using System.Net;
using MDMS.Web.Services.ApiClients;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace MDMS.Web.Pages.Portal;

[Authorize(Roles = "user,zone,enterprise")]
public sealed class DownloadModel(PhaseTwoApiClient api) : PortalPageModel(api)
{
    public Task<IActionResult> OnGetAsync([FromRoute] string kind, string? id, string? search, string? status,
        string? zone, string? user, DateOnly? startDate, DateOnly? endDate, CancellationToken ct)
    {
        var enterprise = User.IsInRole("enterprise");
        var admin = enterprise || User.IsInRole("zone");
        var route = kind switch
        {
            "bill" when User.IsInRole("user") && !string.IsNullOrEmpty(id) => "reports/bills/" + Uri.EscapeDataString(id) + "/pdf",
            "meters" when admin => WithFilters("exports/meters", new()
            {
                ["id:contains"] = search, ["status"] = status, ["zoneName"] = zone
            }),
            "audit-csv" or "audit-pdf" when enterprise => WithFilters(kind == "audit-csv" ? "exports/audit-logs" : "exports/audit-logs/pdf", new()
            {
                ["userName:contains"] = user, ["status"] = status, ["timestamp:gte"] = startDate?.ToString("yyyy-MM-dd"), ["timestamp:lt"] = endDate is { Year: < 9999 } end ? end.AddDays(1).ToString("yyyy-MM-dd") : null
            }),
            _ => null
        };
        if (route is null)
            return Task.FromResult<IActionResult>(NotFound());

        var fallback = kind switch { "bill" => "bill.pdf", "meters" => "meters.csv", "audit-csv" => "audit-logs.csv", _ => "audit-logs.pdf" };
        return DownloadAsync(HttpMethod.Get, route, null, fallback, ct);
    }

    public Task<IActionResult> OnPostAsync([FromRoute] string kind, string format, DateOnly from, DateOnly to, string[] meterIds, CancellationToken ct)
    {
        if (!User.IsInRole("zone"))
            return Task.FromResult<IActionResult>(Forbid());

        if (kind != "consumption" || format is not ("csv" or "pdf") || !ModelState.IsValid)
            return Task.FromResult<IActionResult>(BadRequest());

        return DownloadAsync(HttpMethod.Post, "reports/consumption/" + format, new { from, to, meterIds },
            "consumption." + format, ct);
    }

    private async Task<IActionResult> DownloadAsync(HttpMethod method, string route, object? data, string fallback, CancellationToken ct)
    {
        try
        {
            using var response = await WriteApi.SendAsync(method, route, data, ct);
            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return await ExpireSessionAsync();

            if (!response.IsSuccessStatusCode)
                return new ContentResult { Content = await PhaseTwoApiClient.ReadErrorAsync(response, ct), ContentType = "text/plain", StatusCode = (int)response.StatusCode };

            var bytes = await response.Content.ReadAsByteArrayAsync(ct);
            var mime = fallback.EndsWith(".pdf", StringComparison.Ordinal) ? "application/pdf" : "text/csv; charset=utf-8";
            return File(bytes, mime, fallback);
        }
        catch (HttpRequestException)
        {
            return new ContentResult { Content = "The download service is temporarily unavailable.", ContentType = "text/plain", StatusCode = 503 };
        }
    }

    private static string WithFilters(string route, Dictionary<string, string?> filters) =>
        QueryHelpers.AddQueryString(route, filters.Where(filter => !string.IsNullOrWhiteSpace(filter.Value)));
}