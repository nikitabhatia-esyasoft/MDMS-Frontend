using Microsoft.AspNetCore.Mvc;
using MDMS.Web.Services.Interfaces;
using MDMS.Web.ViewModels.Zone;

namespace MDMS.Web.Controllers;

public class ZoneController : Controller
{
    private readonly IZoneApiClient _zoneApiClient;
    private readonly IZoneReportApiClient _zoneReportApiClient;

    public ZoneController(IZoneApiClient zoneApiClient, IZoneReportApiClient zoneReportApiClient)
    {
        _zoneApiClient = zoneApiClient;
        _zoneReportApiClient = zoneReportApiClient;
    }

    public async Task<IActionResult> Dashboard()
    {
        try
        {
            var dashboard = await _zoneApiClient.GetDashboardAsync();

            dashboard ??= CreatePreviewDashboard();
            return View(dashboard);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return View(CreatePreviewDashboard());
        }
    }

    [HttpGet]
    public async Task<IActionResult> Reports(DateTime? startDate, DateTime? endDate, int? meterId)
    {
        var today = DateTime.Today;
        var start = startDate?.Date ?? today.AddDays(-13);
        var end = endDate?.Date ?? today;
        var filterMessage = start > end ? "Start date must be on or before the end date." : null;
        ZoneReportViewModel? report = null;

        if (filterMessage == null)
        {
            try
            {
                report = await _zoneReportApiClient.GetConsumptionReportAsync(start, end, meterId);
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
            {
                // Use controller preview data when the reports API is unavailable.
            }
        }

        if (report == null)
        {
            report = CreatePreviewReport(start, end, meterId);
            report.IsPreviewData = filterMessage == null;
        }
        else
        {
            report.IsPreviewData = false;
        }

        report.ZoneName = string.IsNullOrWhiteSpace(report.ZoneName) ? "North Zone" : report.ZoneName;
        report.StartDate = start;
        report.EndDate = end;
        report.MeterId = meterId;
        report.FilterMessage = filterMessage;
        if (report.MeterOptions.Count == 0)
            report.MeterOptions = CreateMeterOptions();

        return View(report);
    }

    private static ZoneDashboardViewModel CreatePreviewDashboard()
    {
        return new ZoneDashboardViewModel
        {
            ZoneName = "North Zone",
            ActiveMeters = 1284,
            AverageUsageKwh = 184.5m,
            MonthlyUsageKwh = 196.2m,
            PendingAlerts = 7,
            IsPreviewData = true,
            WeeklyUsage = new List<UsageSeriesViewModel>
            {
                new() { Label = "Mon", UsageKwh = 1820 },
                new() { Label = "Tue", UsageKwh = 1940 },
                new() { Label = "Wed", UsageKwh = 1760 },
                new() { Label = "Thu", UsageKwh = 2080 },
                new() { Label = "Fri", UsageKwh = 2210 },
                new() { Label = "Sat", UsageKwh = 1680 },
                new() { Label = "Sun", UsageKwh = 1870 }
            },
            MonthlyUsage = new List<UsageSeriesViewModel>
            {
                new() { Label = "Week 1", UsageKwh = 11840 },
                new() { Label = "Week 2", UsageKwh = 12410 },
                new() { Label = "Week 3", UsageKwh = 11620 },
                new() { Label = "Week 4", UsageKwh = 13280 }
            }
        };
    }

    private static ZoneReportViewModel CreatePreviewReport(DateTime startDate, DateTime endDate, int? meterId)
    {
        var rows = new List<DailyUsageSummaryViewModel>();
        if (startDate <= endDate)
        {
            var days = (endDate - startDate).Days;
            for (var day = 0; day <= days; day++)
            {
                var date = startDate.AddDays(day);
                var usage = meterId.HasValue
                    ? 18m + ((day * 19 + meterId.Value * 11) % 380) / 10m
                    : 1680m + ((day * 47) % 620) / 10m;
                var previousUsage = rows.Count == 0 ? usage : rows[^1].UsageKwh;
                rows.Add(new DailyUsageSummaryViewModel
                {
                    Date = date,
                    UsageKwh = usage,
                    AverageUsageKwh = meterId.HasValue ? usage / 24m : usage / 1284m,
                    ReadingCount = meterId.HasValue ? 24 : 1284,
                    ChangePercent = previousUsage == 0 ? 0 : (usage - previousUsage) / previousUsage * 100m
                });
            }
        }

        return new ZoneReportViewModel
        {
            ZoneName = "North Zone",
            StartDate = startDate,
            EndDate = endDate,
            MeterId = meterId,
            TotalUsageKwh = rows.Sum(row => row.UsageKwh),
            AverageDailyUsageKwh = rows.Count == 0 ? 0 : rows.Average(row => row.UsageKwh),
            ReadingCount = rows.Sum(row => row.ReadingCount),
            MeterOptions = CreateMeterOptions(),
            Trend = rows.Select(row => new UsageTrendPointViewModel
            {
                Label = row.Date.ToString("dd MMM"),
                UsageKwh = row.UsageKwh
            }).ToList(),
            Summary = rows
        };
    }

    private static List<ReportMeterOptionViewModel> CreateMeterOptions()
    {
        return Enumerable.Range(1, 18).Select(id => new ReportMeterOptionViewModel
        {
            Id = id,
            MeterNumber = $"MTR-NZ-{24000 + id}"
        }).ToList();
    }
}
