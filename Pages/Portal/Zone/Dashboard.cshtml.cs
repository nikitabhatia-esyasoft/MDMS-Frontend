using MDMS.Web.Models;
using MDMS.Web.Services.ApiClients;
using MDMS.Web.ViewModels.Zone;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Pages.Portal.Zone;

[Authorize(Roles = "zone")]
public sealed class DashboardModel(PortalReadClient api) : ZonePageModel(api)
{
    public ZoneDashboardViewModel Data { get; private set; } = new();
    public AdminDashboardStats? Stats { get; private set; }
    public ConsumptionChart Chart { get; private set; } = ConsumptionChart.FromAnalytics(null, "week");
    public string Range { get; private set; } = "week";
    public decimal? Average { get; private set; }
    public decimal? PreviousAverage { get; private set; }

    public async Task<IActionResult> OnGetAsync(string? range, DateOnly? chartDate, CancellationToken ct)
    {
        Range = range is "day" or "month" or "year" ? range : "week";
        var zone = (await ReadApi.ListAsync<PreviewZone>(Role, "zones", ct)).FirstOrDefault();
        if (zone is null)
            return NotFound();

        var statsTask = ReadApi.GetAsync<AdminDashboardStats>(Role, "dashboard/admin", ct);
        var monthTask = LoadConsumptionAsync(zone.Id, "month", ct);
        var selectedDate = ConsumptionChart.ValidateDate(chartDate);
        var trendTask = Range == "month" && selectedDate is null ? monthTask : LoadConsumptionAsync(zone.Id, Range, ct, selectedDate);
        await Task.WhenAll(statsTask, monthTask, trendTask);
        Stats = await statsTask;
        Chart = ConsumptionChart.FromAnalytics(await trendTask, Range, selectedDate);
        var monthly = (await monthTask)?.Points ?? [];
        Average = AverageUsage(monthly.Where(point => point.ReadingCount > 0).Select(point => point.Units));
        PreviousAverage = AverageUsage(monthly.Where(point => point.PreviousUnits.HasValue).Select(point => point.PreviousUnits!.Value));
        Data = new ZoneDashboardViewModel { ZoneName = zone.Name };
        return Page();
    }

    private Task<ConsumptionAnalytics?> LoadConsumptionAsync(string zoneId, string range, CancellationToken ct, DateOnly? date = null) =>
        ReadApi.PostAsync<ConsumptionAnalytics>(Role, "analytics/consumption", new { range, date, zoneId, meterIds = Array.Empty<string>() }, ct);

    private static decimal? AverageUsage(IEnumerable<decimal> readings) => readings.Select(value => (decimal?)value).Average();
}