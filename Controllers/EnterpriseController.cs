using System.Security.Claims;
using MDMS.Web.Services.ApiClients;
using MDMS.Web.ViewModels.Enterprise;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Controllers;

public sealed class EnterpriseController(PhaseOneApiClient api) : Controller
{
    public async Task<IActionResult> Dashboard()
    {
        var zones = await LoadZonesAsync();
        var critical = (await LoadAlertsAsync()).Where(alert => alert.Severity == "Critical")
            .OrderByDescending(alert => alert.CreatedAt).ToArray();
        return View(new EnterpriseDashboardViewModel
        {
            TotalZones = zones.Count, TotalMeters = zones.Sum(zone => zone.MeterCount),
            CriticalAlerts = critical.Length, ConsumptionByZone = await LoadZoneConsumptionAsync(),
            RecentCriticalAlerts = critical.Take(5).Select(alert => new EnterpriseCriticalAlertViewModel
            {
                AlertId = alert.AlertId, ZoneName = alert.ZoneName, Title = alert.Title,
                Description = alert.Description, CreatedAt = alert.CreatedAt
            }).ToList()
        });
    }

    [HttpGet]
    public async Task<IActionResult> Profile()
        => View(await PreviewProfile.LoadAsync(api, Role, "Enterprise Admin", User.FindFirstValue(ClaimTypes.NameIdentifier)!, Ct));

    [HttpGet]
    public async Task<IActionResult> Zones(string? search, string? status)
    {
        var zones = (await LoadZonesAsync()).AsEnumerable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            zones = zones.Where(zone =>
                zone.ZoneId.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                zone.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                zone.AssignedAdmin.Contains(search, StringComparison.OrdinalIgnoreCase));
        }
        if (!string.IsNullOrWhiteSpace(status))
            zones = zones.Where(zone => string.Equals(zone.Status, status, StringComparison.OrdinalIgnoreCase));

        return View(CreateZoneManagementViewModel(zones.ToList(), await LoadAdminOptionsAsync(), search, status, TempData["ZoneFeedback"] as string));
    }

    [HttpGet]
    public async Task<IActionResult> ZoneDetails(string id)
    {
        var zone = (await LoadZonesAsync()).FirstOrDefault(item => item.Id == id);
        if (zone is null)
            return NotFound();

        return View(await LoadZoneDetailsAsync(zone));
    }

    [HttpGet]
    public async Task<IActionResult> Meters(string? search, string? status, string? zone, int page = 1)
    {
        var allMeters = await LoadMetersAsync();
        var filteredMeters = allMeters.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            filteredMeters = filteredMeters.Where(meter =>
                meter.SerialNumber.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                meter.OwnerName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                meter.Location.Contains(search, StringComparison.OrdinalIgnoreCase));
        }
        if (!string.IsNullOrWhiteSpace(status))
            filteredMeters = filteredMeters.Where(meter => string.Equals(meter.Status, status, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(zone))
            filteredMeters = filteredMeters.Where(meter => string.Equals(meter.ZoneName, zone, StringComparison.OrdinalIgnoreCase));

        var matches = filteredMeters.OrderBy(meter => meter.ZoneName).ThenBy(meter => meter.SerialNumber).ToList();
        const int pageSize = 8;
        var totalPages = Math.Max(1, (int)Math.Ceiling(matches.Count / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        return View(new EnterpriseMeterManagementViewModel
        {
            IsPreviewData = false,
            Meters = matches.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            ZoneOptions = (await LoadZonesAsync()).Select(item => item.Name).ToList(),
            ConsumptionByZone = await LoadZoneConsumptionAsync(),
            Search = search,
            Status = status,
            Zone = zone,
            Page = page,
            PageSize = pageSize,
            TotalCount = matches.Count,
            ActiveCount = allMeters.Count(meter => meter.Status == "Active")
        });
    }

    [HttpGet]
    public async Task<IActionResult> Users(int? year)
    {
        var currentYear = DateTime.Today.Year;
        var yearOptions = Enumerable.Range(currentYear - 2, 3).ToList();
        var selectedYear = year is { } selected && yearOptions.Contains(selected) ? selected : currentYear;
        var users = await LoadUsersAsync();
        var statuses = await api.GetAsync<PreviewUserStatus>(Role, $"userStatus?year={selectedYear}", Ct);
        return View(new EnterpriseUserManagementViewModel
        {
            IsPreviewData = false,
            Admins = users.Where(user => user.Role != "Consumer").ToList(),
            Consumers = users.Where(user => user.Role == "Consumer").ToList(),
            YearOptions = yearOptions,
            SelectedYear = selectedYear,
            ActiveUsers = statuses?.Active ?? 0,
            DeactivatedUsers = statuses?.Deactivated ?? 0
        });
    }

    [HttpGet]
    public async Task<IActionResult> Reports(string? period)
    {
        var periodOptions = new List<string> { "Week", "Month", "Quarter", "Year" };
        var selectedPeriod = periodOptions.FirstOrDefault(option => string.Equals(option, period, StringComparison.OrdinalIgnoreCase)) ?? "Month";
        var labels = selectedPeriod switch
        {
            "Week" => (Current: "Current week", Previous: "Previous week"),
            "Quarter" => (Current: "Current quarter", Previous: "Previous quarter"),
            "Year" => (Current: "Current year", Previous: "Previous year"),
            _ => (Current: "Current month", Previous: "Previous month")
        };
        var end = await LatestReadingDateAsync();
        var boundary = selectedPeriod switch
        {
            "Week" => end.AddDays(-6),
            "Quarter" => new DateTime(end.Year, (end.Month - 1) / 3 * 3 + 1, 1),
            "Year" => new DateTime(end.Year, 1, 1),
            _ => new DateTime(end.Year, end.Month, 1)
        };
        var previousStart = selectedPeriod switch
        {
            "Week" => boundary.AddDays(-7),
            "Quarter" => boundary.AddMonths(-3),
            "Year" => boundary.AddYears(-1),
            _ => boundary.AddMonths(-1)
        };
        var usage = (await UsageAsync(previousStart, end)).ToLookup(row => row.ZoneId);
        var comparisons = (await LoadZonesAsync()).Select(zone => new EnterpriseZoneConsumptionComparisonViewModel
        {
            ZoneName = zone.Name,
            CurrentKwh = usage[zone.ZoneId].Where(row => row.Date.Date >= boundary).Sum(row => row.Usage),
            PreviousKwh = usage[zone.ZoneId].Where(row => row.Date.Date < boundary).Sum(row => row.Usage)
        }).ToList();

        return View(new EnterpriseReportsViewModel
        {
            IsPreviewData = false,
            Period = selectedPeriod,
            CurrentPeriodLabel = labels.Current,
            PreviousPeriodLabel = labels.Previous,
            PeriodOptions = periodOptions,
            ZoneComparisons = comparisons
        });
    }

    [HttpGet]
    public async Task<IActionResult> Alerts(string? severity, string? status, string? zone, int page = 1)
    {
        var allAlerts = await LoadAlertsAsync();
        var filteredAlerts = allAlerts.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(severity))
            filteredAlerts = filteredAlerts.Where(alert => string.Equals(alert.Severity, severity, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(status))
            filteredAlerts = filteredAlerts.Where(alert => string.Equals(alert.Status, status, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(zone))
            filteredAlerts = filteredAlerts.Where(alert => string.Equals(alert.ZoneName, zone, StringComparison.OrdinalIgnoreCase));

        var matchingAlerts = filteredAlerts.OrderByDescending(alert => alert.CreatedAt).ToList();
        const int pageSize = 8;
        var totalPages = Math.Max(1, (int)Math.Ceiling(matchingAlerts.Count / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        return View(new EnterpriseAlertsViewModel
        {
            IsPreviewData = false,
            Alerts = matchingAlerts.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            ZoneOptions = (await LoadZonesAsync()).Select(item => item.Name).ToList(),
            Severity = severity,
            Status = status,
            Zone = zone,
            Page = page,
            PageSize = pageSize,
            TotalCount = matchingAlerts.Count,
            OpenCount = allAlerts.Count(alert => alert.Status == "Open"),
            CriticalCount = allAlerts.Count(alert => alert.Severity == "Critical"),
            ResolvedCount = allAlerts.Count(alert => alert.Status == "Resolved")
        });
    }

    [HttpGet]
    public async Task<IActionResult> AuditLogs(string? user, string? status, DateTime? startDate, DateTime? endDate, int page = 1)
    {
        var allLogs = await LoadLogsAsync();
        var today = DateTime.Today;
        var start = startDate?.Date ?? today.AddDays(-29);
        var end = endDate?.Date ?? today;
        var filterMessage = start > end ? "Start date must be on or before the end date." : null;
        var filtered = filterMessage is null
            ? allLogs.Where(log => log.Timestamp.Date >= start && log.Timestamp.Date <= end)
            : Enumerable.Empty<EnterpriseAuditLogViewModel>();
        if (!string.IsNullOrWhiteSpace(user))
            filtered = filtered.Where(log => string.Equals(log.UserName, user, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(status))
            filtered = filtered.Where(log => string.Equals(log.Status, status, StringComparison.OrdinalIgnoreCase));

        var matchingLogs = filtered.OrderByDescending(log => log.Timestamp).ToList();
        const int pageSize = 10;
        var totalPages = Math.Max(1, (int)Math.Ceiling(matchingLogs.Count / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        return View(new EnterpriseAuditLogsViewModel
        {
            IsPreviewData = false,
            Logs = matchingLogs.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            UserOptions = allLogs.Select(log => log.UserName).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(name => name).ToList(),
            User = user,
            Status = status,
            StartDate = start,
            EndDate = end,
            Page = page,
            PageSize = pageSize,
            TotalCount = matchingLogs.Count,
            SuccessCount = matchingLogs.Count(log => log.Status == "Success"),
            FailedCount = matchingLogs.Count(log => log.Status == "Failed"),
            FilterMessage = filterMessage
        });
    }

    [HttpGet]
    public async Task<IActionResult> Settings()
    {
        var settings = (await api.ListAsync<PreviewSettings>(Role, "settings?scope=enterprise", Ct)).FirstOrDefault();
        if (settings is null)
            return NotFound();

        return View(new EnterpriseSettingsViewModel
        {
            DataRetentionMonths = settings.DataRetentionMonths ?? 0,
            AutoLogoutMinutes = settings.AutoLogoutMinutes ?? 0,
            AuditLogRetentionDays = (settings.AuditRetentionMonths ?? 0) * 30,
            TimeZoneId = settings.Timezone ?? "", TimeZoneName = settings.Timezone ?? "",
            DefaultLanguage = settings.Language ?? "", CurrencyCode = settings.Currency ?? "",
            CurrencyName = settings.Currency ?? "", EmailNotifications = settings.EmailNotifications,
            SmsNotifications = settings.SmsNotifications, IsPreviewData = false
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Zones([Bind(Prefix = "NewZone")] AddZoneViewModel newZone, string? search, string? status)
    {
        var admins = await LoadAdminOptionsAsync();
        if (!admins.Contains(newZone.AssignedAdmin, StringComparer.Ordinal))
            ModelState.AddModelError("NewZone.AssignedAdmin", "Select an admin from the list.");

        var zones = (await LoadZonesAsync()).AsEnumerable();
        if (!string.IsNullOrWhiteSpace(search))
            zones = zones.Where(zone => zone.ZoneId.Contains(search, StringComparison.OrdinalIgnoreCase) || zone.Name.Contains(search, StringComparison.OrdinalIgnoreCase) || zone.AssignedAdmin.Contains(search, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(status))
            zones = zones.Where(zone => string.Equals(zone.Status, status, StringComparison.OrdinalIgnoreCase));
        var filteredZones = zones.ToList();

        if (!ModelState.IsValid)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return View(CreateZoneManagementViewModel(filteredZones, admins, search, status, null, newZone));
        }

        TempData["ZoneFeedback"] = $"{newZone.Name} passed validation. Preview mode does not save zone data.";
        return RedirectToAction(nameof(Zones), new { search, status });
    }

    private const string Role = "enterprise";
    private CancellationToken Ct => HttpContext.RequestAborted;

    private async Task<List<EnterpriseZoneViewModel>> LoadZonesAsync()
        => (await api.ListAsync<PreviewZone>(Role, "zones", Ct)).Select(zone => new EnterpriseZoneViewModel
        {
            Id = zone.Id, ZoneId = zone.Id, Name = zone.Name, AssignedAdmin = zone.AdminName,
            Location = zone.Location, Pincode = zone.Pincode, Description = zone.Description,
            Status = zone.Status, MeterCount = zone.TotalMeters
        }).ToList();

    private async Task<List<EnterpriseMeterViewModel>> LoadMetersAsync()
        => (await api.ListAsync<PreviewMeter>(Role, "meters", Ct)).Select(meter => new EnterpriseMeterViewModel
        {
            SerialNumber = meter.Id, OwnerName = meter.OwnerName, Location = meter.Address,
            ZoneName = meter.ZoneName, Status = meter.Status, TariffCategory = meter.TariffCategory,
            InstallationDate = meter.InstalledDate.ToDateTime(TimeOnly.MinValue),
            LastReadingAt = meter.LastSynced ?? DateTime.MinValue, CurrentReading = meter.LastReading
        }).ToList();

    private async Task<List<EnterpriseAlertViewModel>> LoadAlertsAsync()
    {
        var meters = (await api.ListAsync<PreviewMeter>(Role, "meters", Ct)).ToDictionary(meter => meter.Id);
        return (await api.ListAsync<PreviewAlert>(Role, "alerts", Ct)).Select(alert => new EnterpriseAlertViewModel
        {
            AlertId = alert.Id, ZoneName = alert.ZoneName, MeterNumber = alert.MeterId ?? "",
            CustomerName = alert.MeterId is { } id ? meters.GetValueOrDefault(id)?.OwnerName ?? "" : "",
            Title = alert.Title, Description = alert.Message, Severity = alert.Severity,
            Status = alert.Status, CreatedAt = alert.CreatedAt
        }).ToList();
    }

    private async Task<List<EnterpriseAuditLogViewModel>> LoadLogsAsync()
        => (await api.ListAsync<PreviewAuditLog>(Role, "auditLogs", Ct)).Select(log => new EnterpriseAuditLogViewModel
        {
            LogId = log.Id, Timestamp = log.Timestamp, UserName = log.UserName,
            Action = log.Action, Resource = log.Resource, Status = log.Status
        }).ToList();

    private async Task<List<EnterpriseUserViewModel>> LoadUsersAsync()
    {
        var zones = (await LoadZonesAsync()).ToDictionary(zone => zone.ZoneId, zone => zone.Name);
        return (await api.ListAsync<PreviewUser>(Role, "users", Ct)).Select(user => new EnterpriseUserViewModel
        {
            Id = user.Id, Name = user.Name, Email = user.Email, Role = RoleLabel(user.Role),
            Status = user.Status, Zone = user.ZoneId is { } zone ? zones.GetValueOrDefault(zone, "") : ""
        }).ToList();
    }

    private static string RoleLabel(string role) => role switch
    {
        "user" => "Consumer", "zone" => "Zone Admin", "enterprise" => "Enterprise Admin", _ => role
    };

    private Task<PreviewDailyUsage[]> UsageAsync(DateTime from, DateTime through)
        => api.ListAsync<PreviewDailyUsage>(Role, $"dailyUsage?from={from:yyyy-MM-dd}&through={through:yyyy-MM-dd}", Ct);

    private async Task<List<ZoneConsumptionViewModel>> LoadZoneConsumptionAsync()
    {
        var end = await LatestReadingDateAsync();
        var usage = (await UsageAsync(end.AddDays(-29), end)).ToLookup(row => row.ZoneId);
        return (await LoadZonesAsync()).Select(zone => new ZoneConsumptionViewModel
        {
            ZoneName = zone.Name, AverageConsumptionKwh = usage[zone.ZoneId].Select(row => row.Usage).DefaultIfEmpty().Average()
        }).ToList();
    }

    private async Task<DateTime> LatestReadingDateAsync()
        => ((await api.ListAsync<PreviewMeter>(Role, "meters", Ct))
            .MaxBy(meter => meter.LastSynced)?.LastSynced ?? DateTime.UtcNow).Date;

    private static ZoneManagementViewModel CreateZoneManagementViewModel(
        List<EnterpriseZoneViewModel> zones, List<string> admins, string? search, string? status,
        string? feedback, AddZoneViewModel? newZone = null) => new()
    {
        Zones = zones, Search = search, Status = status, TotalCount = zones.Count,
        FeedbackMessage = feedback, NewZone = newZone ?? new(), AdminOptions = admins, IsPreviewData = false
    };

    private async Task<List<string>> LoadAdminOptionsAsync()
        => (await api.ListAsync<PreviewUser>(Role, "users?role=zone", Ct)).Select(user => user.Name).Order().ToList();

    private async Task<EnterpriseZoneDetailsViewModel> LoadZoneDetailsAsync(EnterpriseZoneViewModel zone)
    {
        var id = Uri.EscapeDataString(zone.ZoneId);
        var meters = await api.ListAsync<PreviewMeter>(Role, $"meters?zoneId={id}", Ct);
        var users = await api.ListAsync<PreviewUser>(Role, $"users?zoneId={id}", Ct);
        return new EnterpriseZoneDetailsViewModel
        {
            Zone = zone, IsPreviewData = false, ActiveMeters = meters.Count(meter => meter.Status == "Active"),
            TotalUsers = users.Length, ActiveUsers = users.Count(user => user.Status == "Active"),
            Meters = meters.Select(meter => new EnterpriseZoneMeterViewModel
            {
                MeterId = meter.Id, OwnerName = meter.OwnerName, Location = meter.Address,
                Status = meter.Status, LastReadingKwh = meter.LastReading,
                LastReadingAt = meter.LastSynced ?? DateTime.MinValue
            }).ToList(),
            Users = users.Select(user => new EnterpriseZoneUserViewModel
            {
                UserId = user.Id, Name = user.Name, Email = user.Email, Role = RoleLabel(user.Role),
                Status = user.Status, MeterCount = user.MeterCount
            }).ToList()
        };
    }
}
