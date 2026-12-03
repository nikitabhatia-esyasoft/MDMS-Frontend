using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using MDMS.Web.Services.ApiClients;
using MDMS.Web.ViewModels.Zone;

namespace MDMS.Web.Controllers;

public sealed class ZoneController(PhaseOneApiClient api) : Controller
{
    private const string Role = "zone";

    public async Task<IActionResult> Dashboard(CancellationToken ct)
    {
        var zone = (await api.ListAsync<PreviewZone>(Role, "zones", ct)).FirstOrDefault();
        if (zone is null)
            return NotFound();

        var alerts = await api.ListAsync<PreviewAlert>(Role, "alerts", ct);
        var meters = await api.ListAsync<PreviewMeter>(Role, "meters", ct);
        var end = LatestDate(meters);
        var monthStart = new DateTime(end.Year, end.Month, 1);
        var rows = await UsageAsync(monthStart.AddMonths(-3), end, null, ct);
        var daily = rows.ToDictionary(row => row.Date.Date, row => row.Usage);
        var currentMonth = rows.Where(row => row.Date.Date >= monthStart).Sum(row => row.Usage);
        var pastMonths = rows.Where(row => row.Date.Date < monthStart)
            .GroupBy(row => (row.Date.Year, row.Date.Month))
            .Select(group => group.Sum(row => row.Usage));

        return View(new ZoneDashboardViewModel
        {
            ZoneName = zone.Name,
            ActiveMeters = zone.ActiveMeters,
            AverageUsageKwh = pastMonths.DefaultIfEmpty().Average(),
            MonthlyUsageKwh = currentMonth,
            PendingAlerts = alerts.Count(alert => alert.Status != "Resolved"),
            WeeklyUsage = Enumerable.Range(0, 7).Select(i => end.AddDays(i - 6))
                .Select(date => new UsageSeriesViewModel { Label = date.ToString("ddd"), UsageKwh = daily.GetValueOrDefault(date) }).ToList(),
            MonthlyUsage = Enumerable.Range(0, 5).Select(week => new UsageSeriesViewModel
            {
                Label = $"Week {week + 1}",
                UsageKwh = rows.Where(row => row.Date.Date >= monthStart && (row.Date.Day - 1) / 7 == week).Sum(row => row.Usage)
            }).ToList(),
            RecentAlerts = alerts.OrderByDescending(alert => alert.CreatedAt).Take(5).Select(alert => new RecentAlertViewModel
            {
                MeterSerialNumber = alert.MeterId ?? "", Message = alert.Title,
                Severity = alert.Severity, CreatedAt = alert.CreatedAt
            }).ToList()
        });
    }

    public async Task<IActionResult> Profile(CancellationToken ct)
        => View(await PreviewProfile.LoadAsync(api, Role, "Zone Admin", User.FindFirstValue(ClaimTypes.NameIdentifier)!, ct));

    public async Task<IActionResult> Reports(DateTime? startDate, DateTime? endDate, string? meterId, CancellationToken ct)
    {
        var meters = await api.ListAsync<PreviewMeter>(Role, "meters", ct);
        var end = endDate?.Date ?? LatestDate(meters);
        var start = startDate?.Date ?? end.AddDays(-13);
        var valid = end >= start && (end - start).Days <= 365
            && (string.IsNullOrEmpty(meterId) || meters.Any(meter => meter.Id == meterId));
        var usage = valid ? await UsageAsync(start, end, meterId, ct) : [];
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

        return View(new ZoneReportViewModel
        {
            ZoneName = meters.FirstOrDefault()?.ZoneName ?? "",
            StartDate = start, EndDate = end, MeterId = meterId,
            FilterMessage = valid ? null : "Choose a valid meter and a date range of up to 366 days.",
            TotalUsageKwh = rows.Sum(row => row.UsageKwh),
            AverageDailyUsageKwh = rows.Select(row => row.UsageKwh).DefaultIfEmpty().Average(),
            ReadingCount = rows.Sum(row => row.ReadingCount),
            MeterOptions = meters.Select(meter => new ReportMeterOptionViewModel { Id = meter.Id, MeterNumber = meter.Id }).ToList(),
            Trend = rows.Select(row => new UsageTrendPointViewModel { Label = row.Date.ToString("dd MMM"), UsageKwh = row.UsageKwh }).ToList(),
            Summary = rows
        });
    }

    public async Task<IActionResult> Alerts(string? severity, string? status, int page = 1, CancellationToken ct = default)
    {
        var meters = (await api.ListAsync<PreviewMeter>(Role, "meters", ct)).ToDictionary(meter => meter.Id);
        var alerts = await api.ListAsync<PreviewAlert>(Role, "alerts", ct);
        ViewData["ZoneName"] = meters.Values.FirstOrDefault()?.ZoneName;
        var matches = alerts.Where(alert => (string.IsNullOrEmpty(severity) || alert.Severity == severity)
            && (string.IsNullOrEmpty(status) || alert.Status == status)).OrderByDescending(alert => alert.CreatedAt).ToArray();
        const int pageSize = 8;
        page = Math.Clamp(page, 1, Math.Max(1, (matches.Length + pageSize - 1) / pageSize));
        return View(new ZoneAlertsViewModel
        {
            Alerts = matches.Skip((page - 1) * pageSize).Take(pageSize).Select(alert => new ZoneAlertViewModel
            {
                AlertId = alert.Id, MeterId = alert.MeterId ?? "", MeterNumber = alert.MeterId ?? "",
                CustomerName = alert.MeterId is { } id ? meters.GetValueOrDefault(id)?.OwnerName ?? "" : "",
                Title = alert.Title, Description = alert.Message, Severity = alert.Severity,
                Status = alert.Status, CreatedAt = alert.CreatedAt
            }).ToList(),
            Severity = severity, Status = status, Page = page, PageSize = pageSize, TotalCount = matches.Length,
            OpenCount = alerts.Count(alert => alert.Status == "Open"),
            CriticalCount = alerts.Count(alert => alert.Severity == "Critical"),
            ResolvedCount = alerts.Count(alert => alert.Status == "Resolved")
        });
    }

    [HttpGet]
    public async Task<IActionResult> Settings(CancellationToken ct)
    {
        ViewData["ZoneName"] = (await api.ListAsync<PreviewZone>(Role, "zones", ct)).FirstOrDefault()?.Name;
        var settings = (await api.ListAsync<PreviewSettings>(Role, "settings?scope=zone", ct)).FirstOrDefault();
        if (settings is null)
            return NotFound();

        return View(new ZoneSettingsViewModel
        {
            HighConsumptionThresholdKwh = settings.HighConsumptionThreshold ?? 0,
            LowConsumptionThresholdKwh = settings.LowConsumptionThreshold ?? 0,
            MaxReadingsPerHour = settings.AbnormalReadingFrequency ?? 0,
            InactiveMeterDurationHours = (settings.InactiveMeterDays ?? 0) * 24,
            EmailNotifications = settings.EmailNotifications, SmsNotifications = settings.SmsNotifications
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Settings(ZoneSettingsViewModel model)
    {
        if (ModelState.IsValid)
            ViewBag.PreviewMessage = "Settings passed validation. This Phase 1 preview does not save changes.";

        return View(model);
    }

    private Task<PreviewDailyUsage[]> UsageAsync(DateTime start, DateTime end, string? meter, CancellationToken ct)
        => api.ListAsync<PreviewDailyUsage>(Role,
            $"dailyUsage?from={start:yyyy-MM-dd}&through={end:yyyy-MM-dd}&meterId={Uri.EscapeDataString(meter ?? "")}", ct);

    private static DateTime LatestDate(PreviewMeter[] meters)
        => (meters.MaxBy(meter => meter.LastSynced)?.LastSynced ?? DateTime.UtcNow).Date;
}
