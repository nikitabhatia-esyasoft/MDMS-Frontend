using Microsoft.AspNetCore.Mvc;
using MDMS.Web.Services.ApiClients;
using MDMS.Web.ViewModels.Zone;
using Microsoft.AspNetCore.Authorization;

namespace MDMS.Web.Pages.Portal.Zone;

[Authorize(Roles = "zone")]
public sealed class ReportsModel(PortalReadClient api, PhaseTwoApiClient writeApi) : ZonePageModel(api)
{
    public MDMS.Web.ViewModels.Zone.ZoneReportViewModel Data { get; private set; } = default!;

    public async Task<IActionResult> OnGetAsync(DateTime? startDate, DateTime? endDate, string[] meterIds, CancellationToken ct)
    {
        var meters = await ReadApi.ListAsync<PreviewMeter>(Role, "meters", ct);
        var end = endDate?.Date ?? LatestDate(meters);
        var start = startDate?.Date ?? end.AddDays(-13);
        meterIds = meterIds.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct().ToArray();
        var valid = end >= start && (end - start).Days <= 365
            && meterIds.Length <= 100 && meterIds.All(id => meters.Any(meter => meter.Id == id));
        var usage = valid ? await UsageAsync(start, end, meterIds, ct) : [];
        var rows = usage.Select((row, index) =>
        {
            var previous = index == 0 ? row.Usage : usage[index - 1].Usage;
            return new DailyUsageSummaryViewModel
            {
                Date = row.Date, UsageKwh = row.Usage, ReadingCount = row.Count,
                AverageUsageKwh = row.Count == 0 ? 0 : row.Usage / row.Count,
                ChangePercent = previous == 0 ? 0 : (row.Usage - previous) / previous * 100
            };
        }).ToList();

        return Render(new ZoneReportViewModel
        {
            ZoneName = meters.FirstOrDefault()?.ZoneName ?? "",
            StartDate = start, EndDate = end, MeterIds = meterIds,
            FilterMessage = valid ? null : "Choose up to 100 valid meters and a date range of up to 366 days.",
            TotalUsageKwh = rows.Sum(row => row.UsageKwh),
            AverageDailyUsageKwh = rows.Select(row => row.UsageKwh).DefaultIfEmpty().Average(),
            ReadingCount = rows.Sum(row => row.ReadingCount),
            MeterOptions = meters.Select(meter => new ReportMeterOptionViewModel { Id = meter.Id, MeterNumber = meter.Id }).ToList(),
            Trend = rows.Select(row => new UsageTrendPointViewModel { Label = row.Date.ToString("dd MMM yyyy"), UsageKwh = row.UsageKwh }).ToList(),
            Summary = rows
        });
    }

    public async Task<IActionResult> OnPostGenerateAsync(DateOnly from, DateOnly to, string[] meterIds, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest();

        using var response = await writeApi.SendAsync(HttpMethod.Post, "reports/consumption", new { from, to, meterIds }, ct);
        if (response.StatusCode == System.Net.HttpStatusCode.Forbidden)
            return Forbid();
        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            return Challenge();

        if (response.IsSuccessStatusCode)
        {
            var report = await response.Content.ReadFromJsonAsync<GeneratedReport>(ct);
            TempData["PortalStatus"] = report is null
                ? "Report generated."
                : $"Report generated for {report.MeterCount} meters. Total consumption: {report.TotalConsumption:N2} kWh.";
        }
        else
            TempData["PortalError"] = await PhaseTwoApiClient.ReadErrorAsync(response, ct);

        var query = new Dictionary<string, Microsoft.Extensions.Primitives.StringValues>
        {
            ["startDate"] = from.ToString("yyyy-MM-dd"),
            ["endDate"] = to.ToString("yyyy-MM-dd"),
            ["meterIds"] = meterIds
        };
        return LocalRedirect(Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString("/zone/reports", query));
    }

    private sealed record GeneratedReport(int MeterCount, decimal TotalConsumption);

    private IActionResult Render(MDMS.Web.ViewModels.Zone.ZoneReportViewModel model)
    {
        Data = model;
        return Page();
    }
}