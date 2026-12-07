using System.Globalization;
using MDMS.Web.Models;
using MDMS.Web.Services.ApiClients;
using MDMS.Web.ViewModels.Enterprise;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Pages.Portal.Enterprise;

[Authorize(Roles = "enterprise")]
public sealed class DashboardModel(PortalReadClient api) : EnterprisePageModel(api)
{
    public EnterpriseDashboardViewModel Data { get; private set; } = new();
    public AdminDashboardStats? Stats { get; private set; }
    public ZoneMapResult? ZoneMap { get; private set; }
    public HeatmapResult? Heatmap { get; private set; }
    public ConsumptionChart Chart { get; private set; } = ConsumptionChart.FromAnalytics(null, "week");
    public string Range { get; private set; } = "month";
    public string MapMonth { get; private set; } = "";
    public string HeatmapRange { get; private set; } = "month";
    public int Year { get; private set; }
    public int Month { get; private set; }

    public async Task<IActionResult> OnGetAsync(string? range, string? mapMonth, string? heatmapRange, int? year, int? month, DateOnly? chartDate)
    {
        Range = range is "day" or "week" or "year" ? range : "month";
        HeatmapRange = heatmapRange == "year" ? "year" : "month";
        var selectedDate = ConsumptionChart.ValidateDate(chartDate);
        var usageTask = AnalyticsAsync(Range);
        var chartTask = selectedDate is null ? usageTask : AnalyticsAsync(Range, selectedDate);
        var statsTask = ReadApi.GetAsync<AdminDashboardStats>(Role, "dashboard/admin", Ct);
        var alertsTask = ReadApi.ListAsync<PreviewAlert>(Role, "alerts?severity=Critical&_sort=-createdAt", Ct);

        var usage = await usageTask;
        var date = usage?.ReferenceDate ?? DateOnly.FromDateTime(DateTime.UtcNow.AddMinutes(330));
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddMinutes(330));
        Year = year is >= 1900 && year <= today.Year ? year.Value : date.Year;
        Month = Math.Min(month is >= 1 and <= 12 ? month.Value : date.Month, Year == today.Year ? today.Month : 12);
        MapMonth = DateOnly.TryParseExact(mapMonth, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var selected) && selected <= today
            ? selected.ToString("yyyy-MM", CultureInfo.InvariantCulture) : date.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        var heatmapTask = ReadApi.GetAsync<HeatmapResult>(Role, $"analytics/heatmap?range={HeatmapRange}&year={Year}" + (HeatmapRange == "month" ? $"&month={Month}" : ""), Ct);
        var mapTask = ReadApi.GetAsync<ZoneMapResult>(Role, "analytics/zone-map?month=" + Uri.EscapeDataString(MapMonth), Ct);

        Stats = await statsTask;
        Heatmap = await heatmapTask;
        ZoneMap = await mapTask;
        Chart = ConsumptionChart.FromAnalytics(await chartTask, Range, selectedDate);
        var critical = (await alertsTask).Where(alert => alert.Status != "Resolved").Take(5);
        Data = new EnterpriseDashboardViewModel
        {
            TotalZones = Stats?.TotalZones ?? 0,
            TotalMeters = Stats?.TotalMeters ?? 0,
            CriticalAlerts = Stats?.CriticalAlerts ?? 0,
            ConsumptionByZone = usage?.Zones.Select(zone => new ZoneConsumptionViewModel
            {
                ZoneName = zone.ZoneName, AverageConsumptionKwh = zone.Current
            }).ToList() ?? [],
            RecentCriticalAlerts = critical.Select(alert => new EnterpriseCriticalAlertViewModel
            {
                AlertId = alert.Id, ZoneName = alert.ZoneName, Title = alert.Title,
                Description = alert.Message, CreatedAt = alert.CreatedAt
            }).ToList()
        };

        return Page();
    }

    public sealed record ZoneMapResult(ZoneMapPoint[] Zones);
    public sealed record ZoneMapPoint(string ZoneId, string ZoneName, string Location, double Latitude, double Longitude,
        bool IsActive, int UserCount, int ActiveUserCount, decimal? MonthlyConsumption, int CriticalAlerts);
    public sealed record HeatmapResult(decimal MaxCellUnits, decimal TotalUnits, string[] Buckets, HeatmapZone[] Zones);
    public sealed record HeatmapZone(string ZoneName, decimal? TotalUnits, int ReadingCount, HeatmapCell[] Cells);
    public sealed record HeatmapCell(string Date, decimal? Units, int ReadingCount);
}