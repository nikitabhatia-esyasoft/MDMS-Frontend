using Microsoft.AspNetCore.Mvc;
using MDMS.Web.Services.Interfaces;
using MDMS.Web.ViewModels.Zone;
using MDMS.Web.ViewModels.Account;

namespace MDMS.Web.Controllers;

public class ZoneController : Controller
{
    private readonly IZoneApiClient _zoneApiClient;
    private readonly IZoneReportApiClient _zoneReportApiClient;
    private readonly IZoneAlertApiClient _zoneAlertApiClient;
    private readonly IZoneSettingsApiClient _zoneSettingsApiClient;

    public ZoneController(IZoneApiClient zoneApiClient, IZoneReportApiClient zoneReportApiClient, IZoneAlertApiClient zoneAlertApiClient, IZoneSettingsApiClient zoneSettingsApiClient)
    {
        _zoneApiClient = zoneApiClient;
        _zoneReportApiClient = zoneReportApiClient;
        _zoneAlertApiClient = zoneAlertApiClient;
        _zoneSettingsApiClient = zoneSettingsApiClient;
    }

    public async Task<IActionResult> Dashboard()
    {
        try
        {
            var dashboard = await _zoneApiClient.GetDashboardAsync();

            if (dashboard is null)
            {
                ViewData["ApiUnavailable"] = true;
                dashboard = CreatePreviewDashboard();
            }
            return View(dashboard);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            ViewData["ApiUnavailable"] = true;
            return View(CreatePreviewDashboard());
        }
    }

    [HttpGet]
    public IActionResult Profile()
    {
        ViewData["ActivePage"] = "Profile";
        return View(new ProfileSettingsViewModel
        {
            RoleName = "Zone Admin",
            FullName = "Priya Sharma",
            Email = "priya.sharma@mdms.example.com",
            Phone = "+91 98765 41020",
            AccountId = "ZA-2001",
            ServiceAddress = "North Zone, Chandigarh",
            Notifications = new()
            {
                new() { Name = "Critical alerts", Description = "High-priority meter and zone alerts", Enabled = true },
                new() { Name = "Daily operations summary", Description = "A summary of activity in your zone", Enabled = true },
                new() { Name = "System announcements", Description = "Maintenance and service notices", Enabled = false }
            }
        });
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
                ViewData["ApiUnavailable"] = true;
                // Use controller preview data when the reports API is unavailable.
            }
        }

        if (report == null)
        {
            report = CreatePreviewReport(start, end, meterId);
            report.IsPreviewData = filterMessage == null;
            if (filterMessage == null)
                ViewData["ApiUnavailable"] = true;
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

    [HttpGet]
    public async Task<IActionResult> Alerts(string? severity, string? status, int page = 1)
    {
        List<ZoneAlertViewModel> alerts;
        var isPreviewData = false;

        try
        {
            alerts = await _zoneAlertApiClient.GetAlertsAsync(null, null);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            alerts = CreatePreviewAlerts();
            isPreviewData = true;
            ViewData["ApiUnavailable"] = true;
        }

        var filtered = alerts.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(severity))
            filtered = filtered.Where(alert => string.Equals(alert.Severity, severity, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(status))
            filtered = filtered.Where(alert => string.Equals(alert.Status, status, StringComparison.OrdinalIgnoreCase));

        var matchingAlerts = filtered.OrderByDescending(alert => alert.CreatedAt).ToList();
        const int pageSize = 8;
        var totalPages = Math.Max(1, (int)Math.Ceiling(matchingAlerts.Count / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        return View(new ZoneAlertsViewModel
        {
            Alerts = matchingAlerts.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            Severity = severity,
            Status = status,
            Page = page,
            PageSize = pageSize,
            TotalCount = matchingAlerts.Count,
            OpenCount = alerts.Count(alert => string.Equals(alert.Status, "Open", StringComparison.OrdinalIgnoreCase)),
            CriticalCount = alerts.Count(alert => string.Equals(alert.Severity, "Critical", StringComparison.OrdinalIgnoreCase)),
            ResolvedCount = alerts.Count(alert => string.Equals(alert.Status, "Resolved", StringComparison.OrdinalIgnoreCase)),
            IsPreviewData = isPreviewData
        });
    }

    [HttpGet]
    public async Task<IActionResult> Settings()
    {
        try
        {
            var settings = await _zoneSettingsApiClient.GetZoneSettingsAsync();
            if (settings != null)
            {
                settings.IsPreviewData = false;
                return View(settings);
            }
            ViewData["ApiUnavailable"] = true;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            ViewData["ApiUnavailable"] = true;
            // Display editable preview values when the settings API is unavailable.
        }

        return View(CreatePreviewSettings());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Settings(ZoneSettingsViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        ViewBag.PreviewMessage = "Settings passed validation. This Phase 1 preview does not save changes.";
        return View(model);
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

    private static List<ZoneAlertViewModel> CreatePreviewAlerts()
    {
        var samples = new (string Title, string Description, string Severity, string Status, int MeterId, string Customer)[]
        {
            ("Unusually high consumption", "Consumption exceeded the expected daily threshold by 38%.", "Critical", "Open", 3, "Kabir Rao"),
            ("Meter stopped reporting", "No readings have been received for more than 6 hours.", "High", "Open", 6, "Sara Khan"),
            ("Low consumption detected", "Usage has remained below the configured threshold.", "Medium", "In Review", 8, "Ishita Das"),
            ("Abnormal reading frequency", "Readings arrived more frequently than the normal interval.", "High", "Open", 12, "Myra Singh"),
            ("Voltage fluctuation", "Repeated voltage variation was observed in recent readings.", "Medium", "Resolved", 4, "Ananya Iyer"),
            ("Consumption spike", "A short-term usage spike requires a customer follow-up.", "High", "In Review", 9, "Rohan Joshi"),
            ("Inactive meter duration", "The meter has remained inactive beyond the zone threshold.", "Low", "Open", 14, "Aditya Verma"),
            ("Communication restored", "The meter resumed sending readings after a connection gap.", "Low", "Resolved", 2, "Diya Sharma"),
            ("Possible meter tampering", "A cover-open event was reported by the device.", "Critical", "In Review", 16, "Neel Shah"),
            ("High evening usage", "Evening consumption is above the recent daily average.", "Medium", "Open", 5, "Vivaan Patel"),
            ("Repeated read failures", "Several scheduled reads failed before the latest success.", "High", "Resolved", 11, "Aditya Verma"),
            ("Meter battery warning", "The device reported a low internal battery level.", "Low", "Open", 18, "Tara Bose"),
            ("Unexpected zero reading", "A zero usage reading was received during normal operation.", "Medium", "In Review", 7, "Arjun Nair"),
            ("High consumption threshold", "Daily consumption passed the configured high limit.", "Critical", "Open", 1, "Aarav Mehta"),
            ("Delayed meter reading", "The latest reading arrived later than the expected schedule.", "Low", "Resolved", 13, "Reyansh Gupta"),
            ("Usage pattern changed", "The recent weekly pattern differs from the previous period.", "Medium", "Open", 10, "Myra Singh")
        };

        return samples.Select((sample, index) => new ZoneAlertViewModel
        {
            AlertId = $"ALT-NZ-{2600 + index + 1}",
            MeterId = sample.MeterId,
            MeterNumber = $"MTR-NZ-{24000 + sample.MeterId}",
            CustomerName = sample.Customer,
            Title = sample.Title,
            Description = sample.Description,
            Severity = sample.Severity,
            Status = sample.Status,
            CreatedAt = DateTime.Now.AddHours(-(index * 4 + 1))
        }).ToList();
    }

    private static ZoneSettingsViewModel CreatePreviewSettings()
    {
        return new ZoneSettingsViewModel
        {
            HighConsumptionThresholdKwh = 35m,
            LowConsumptionThresholdKwh = 2.5m,
            MaxReadingsPerHour = 6,
            InactiveMeterDurationHours = 48,
            EmailNotifications = true,
            SmsNotifications = false,
            DashboardNotifications = true,
            IsPreviewData = true
        };
    }
}
