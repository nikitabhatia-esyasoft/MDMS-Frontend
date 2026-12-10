using System.Net;
using MDMS.Web.Services.ApiClients;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MDMS.Web.Pages.Portal;

[Authorize(Roles = "enterprise,zone")]
public sealed class CommandsModel(PhaseTwoApiClient api) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? RequestId { get; set; }
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public int PageNumber { get; set; } = 1;
    [BindProperty] public string CommandType { get; set; } = "PingMeter";
    [BindProperty] public string[] MeterIds { get; set; } = [];
    [BindProperty] public string IdempotencyKey { get; set; } = Guid.NewGuid().ToString("N");

    public MeterOption[] Meters { get; private set; } = [];
    public History HistoryPage { get; private set; } = new([], 0, 1, 20, 0);
    public Details? RequestDetails { get; private set; }
    public Analytics? ExecutionAnalytics { get; private set; }
    public bool CanCreate { get; private set; }
    public bool CanView { get; private set; }
    public bool CanRetry { get; private set; }
    public bool CanExport { get; private set; }
    public string? Error { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        using var response = await api.SendAsync(HttpMethod.Get, "permissions/me", null, ct);
        if (!response.IsSuccessStatusCode) return Failure(response.StatusCode);

        var grants = (await response.Content.ReadFromJsonAsync<Grants>(ct))?.Permissions ?? [];
        CanCreate = grants.Contains("bulk-commands.create");
        CanView = grants.Contains("bulk-commands.view");
        CanRetry = CanCreate && CanView && grants.Contains("commands.retry")
            && grants.Contains("commands.view") && grants.Contains("commands.create");
        CanExport = CanView && grants.Contains("commands.export") && grants.Contains("commands.view");
        if (!CanCreate && !CanView) return Forbid();

        if (RequestId is { Length: > 0 } id)
        {
            if (!CanView) return Forbid();
            using var detail = await api.SendAsync(HttpMethod.Get, Route(id), null, ct);
            if (!detail.IsSuccessStatusCode) return Failure(detail.StatusCode);
            RequestDetails = await detail.Content.ReadFromJsonAsync<Details>(ct);
            if (grants.Contains("commands.view"))
            {
                using var analytics = await api.SendAsync(HttpMethod.Get, Route(id) + "/analytics", null, ct);
                if (analytics.IsSuccessStatusCode)
                    ExecutionAnalytics = await analytics.Content.ReadFromJsonAsync<Analytics>(ct);
            }
            return Page();
        }

        var backgroundRefresh = Request.Headers.ContainsKey("X-MDMS-Background");
        if (CanCreate && !backgroundRefresh)
        {
            using var meters = await api.SendAsync(HttpMethod.Get,
                "live-monitoring/meters?search=" + Uri.EscapeDataString(Search ?? ""), null, ct);
            if (meters.IsSuccessStatusCode)
                Meters = (await meters.Content.ReadFromJsonAsync<MeterOption[]>(ct) ?? [])
                    .Where(meter => meter.IsActive).ToArray();
            else
                Error = await PhaseTwoApiClient.ReadErrorAsync(meters, ct);
        }

        if (CanView)
        {
            using var history = await api.SendAsync(HttpMethod.Get,
                $"bulk-commands?page={Math.Clamp(PageNumber, 1, 100000)}&pageSize=20", null, ct);
            if (history.IsSuccessStatusCode)
                HistoryPage = await history.Content.ReadFromJsonAsync<History>(ct) ?? HistoryPage;
            else if (backgroundRefresh)
                return Failure(history.StatusCode);
            else
                Error = await PhaseTwoApiClient.ReadErrorAsync(history, ct);
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct) =>
        await SubmitAsync("bulk-commands", new { meterIds = MeterIds, commandType = CommandType }, ct);

    public async Task<IActionResult> OnPostRetryAsync(CancellationToken ct) =>
        string.IsNullOrEmpty(RequestId)
            ? BadRequest()
            : await SubmitAsync(Route(RequestId) + "/retry", new { }, ct);

    public async Task<IActionResult> OnGetExportAsync(CancellationToken ct)
    {
        if (string.IsNullOrEmpty(RequestId)) return BadRequest();
        using var response = await api.SendAsync(HttpMethod.Get, Route(RequestId) + "/export", null, ct);
        if (!response.IsSuccessStatusCode) return Failure(response.StatusCode);
        return File(await response.Content.ReadAsByteArrayAsync(ct), "text/csv",
            response.Content.Headers.ContentDisposition?.FileNameStar ?? "meter-commands.csv");
    }

    private async Task<IActionResult> SubmitAsync(string route, object payload, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(IdempotencyKey) || IdempotencyKey.Length > 100)
            return BadRequest();

        using var response = await api.SendAsync(HttpMethod.Post, route, payload, ct, IdempotencyKey);
        if (!response.IsSuccessStatusCode)
        {
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.NotFound)
                return Failure(response.StatusCode);
            Error = await PhaseTwoApiClient.ReadErrorAsync(response, ct);
            return await OnGetAsync(ct);
        }

        var result = await response.Content.ReadFromJsonAsync<Accepted>(ct);
        if (result is null) return StatusCode(502);
        TempData["CommandMessage"] = $"Request accepted. Request ID {result.RequestId}.";
        return RedirectToPage();
    }

    private IActionResult Failure(HttpStatusCode status) => status switch
    {
        HttpStatusCode.Unauthorized => Challenge(),
        HttpStatusCode.Forbidden => Forbid(),
        HttpStatusCode.NotFound => NotFound(),
        _ => StatusCode(502)
    };

    private static string Route(string id) => "bulk-commands/" + Uri.EscapeDataString(id);

    public sealed record Grants(string[] Permissions);
    public sealed record Accepted(string RequestId);
    public sealed record MeterOption(string Id, string MeterNumber, string ZoneId, bool IsActive);
    public sealed record History(Summary[] Data, int Items, int Page, int PageSize, int Pages);
    public sealed record Summary(string RequestId, string CommandType, string Status, int TotalCommands,
        int SuccessfulCommands, int FailedCommands, DateTime CreatedAt);
    public sealed record Details(Summary Summary, MeterCommand[] Commands);
    public sealed record Analytics(int Pending, int Queued, int Processing, int TotalAttempts, int RetriedCommands, decimal SuccessRate, double AverageExecutionMilliseconds);
    public sealed record MeterCommand(string CommandId, string MeterNumber, string Status, int AttemptCount,
        string? Result, string? ErrorMessage, DateTime? StartedAt, DateTime? CompletedAt, long? ExecutionDurationMs);
}
