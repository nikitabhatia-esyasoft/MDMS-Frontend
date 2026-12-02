using MDMS.Web.Services.Interfaces;
using MDMS.Web.ViewModels.Enterprise;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Controllers;

public sealed class EnterpriseController(IEnterpriseApiClient enterpriseApiClient) : Controller
{
    private static readonly List<string> AdminOptions = new()
    {
        "Priya Sharma", "Rohan Mehta", "Ananya Rao", "Kabir Singh", "Neha Patel"
    };

    public async Task<IActionResult> Dashboard()
    {
        try
        {
            var dashboard = await enterpriseApiClient.GetDashboardAsync();
            if (dashboard is not null)
                return View(dashboard);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            // Keep the enterprise dashboard available while the API is offline in development.
        }

        return View(CreatePreviewDashboard());
    }

    [HttpGet]
    public IActionResult Zones(string? search, string? status)
    {
        var zones = CreatePreviewZones().AsEnumerable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            zones = zones.Where(zone =>
                zone.ZoneId.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                zone.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                zone.AssignedAdmin.Contains(search, StringComparison.OrdinalIgnoreCase));
        }
        if (!string.IsNullOrWhiteSpace(status))
            zones = zones.Where(zone => string.Equals(zone.Status, status, StringComparison.OrdinalIgnoreCase));

        return View(CreateZoneManagementViewModel(zones.ToList(), search, status, TempData["ZoneFeedback"] as string));
    }

    [HttpGet]
    public IActionResult ZoneDetails(int id)
    {
        var zone = CreatePreviewZones().FirstOrDefault(item => item.Id == id);
        if (zone is null)
            return NotFound();

        return View(CreatePreviewZoneDetails(zone));
    }

    [HttpGet]
    public IActionResult Meters(string? search, string? status, string? zone, int page = 1)
    {
        var allMeters = CreatePreviewEnterpriseMeters();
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
            Meters = matches.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            ZoneOptions = CreatePreviewZones().Select(item => item.Name).ToList(),
            ConsumptionByZone = CreatePreviewZoneConsumption(),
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
    public IActionResult Users(int? year)
    {
        var yearOptions = new List<int> { 2024, 2025, 2026 };
        var selectedYear = yearOptions.Contains(year ?? DateTime.Today.Year) ? year ?? DateTime.Today.Year : DateTime.Today.Year;
        var (activeUsers, deactivatedUsers) = selectedYear switch
        {
            2024 => (1120, 82),
            2025 => (1284, 103),
            _ => (1436, 121)
        };

        var users = CreatePreviewEnterpriseUsers();
        return View(new EnterpriseUserManagementViewModel
        {
            Admins = users.Where(user => user.Role != "Consumer").ToList(),
            Consumers = users.Where(user => user.Role == "Consumer").ToList(),
            YearOptions = yearOptions,
            SelectedYear = selectedYear,
            ActiveUsers = activeUsers,
            DeactivatedUsers = deactivatedUsers
        });
    }

    [HttpGet]
    public IActionResult Reports(string? period)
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
        var scale = selectedPeriod switch
        {
            "Week" => 1m,
            "Month" => 4.2m,
            "Quarter" => 12.5m,
            "Year" => 50m,
            _ => 1m
        };
        var comparisons = CreatePreviewZones().Select((zone, index) =>
        {
            var baseline = 2180m + (index * 315m) + ((index * 137) % 420);
            var previous = baseline * scale;
            var current = previous * (0.91m + ((index * 7) % 23) / 100m);
            return new EnterpriseZoneConsumptionComparisonViewModel
            {
                ZoneName = zone.Name,
                CurrentKwh = Math.Round(current, 1),
                PreviousKwh = Math.Round(previous, 1)
            };
        }).ToList();

        return View(new EnterpriseReportsViewModel
        {
            Period = selectedPeriod,
            CurrentPeriodLabel = labels.Current,
            PreviousPeriodLabel = labels.Previous,
            PeriodOptions = periodOptions,
            ZoneComparisons = comparisons
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Zones([Bind(Prefix = "NewZone")] AddZoneViewModel newZone, string? search, string? status)
    {
        if (!AdminOptions.Contains(newZone.AssignedAdmin, StringComparer.Ordinal))
            ModelState.AddModelError("NewZone.AssignedAdmin", "Select an admin from the list.");

        var zones = CreatePreviewZones().AsEnumerable();
        if (!string.IsNullOrWhiteSpace(search))
            zones = zones.Where(zone => zone.ZoneId.Contains(search, StringComparison.OrdinalIgnoreCase) || zone.Name.Contains(search, StringComparison.OrdinalIgnoreCase) || zone.AssignedAdmin.Contains(search, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(status))
            zones = zones.Where(zone => string.Equals(zone.Status, status, StringComparison.OrdinalIgnoreCase));
        var filteredZones = zones.ToList();

        if (!ModelState.IsValid)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return View(CreateZoneManagementViewModel(filteredZones, search, status, null, newZone));
        }

        TempData["ZoneFeedback"] = $"{newZone.Name} passed validation. Preview mode does not save zone data.";
        return RedirectToAction(nameof(Zones), new { search, status });
    }

    private static EnterpriseDashboardViewModel CreatePreviewDashboard() => new()
    {
        TotalZones = 4,
        TotalMeters = 1248,
        CriticalAlerts = 7,
        IsPreviewData = true,
        ConsumptionByZone = new()
        {
            new() { ZoneName = "North Zone", AverageConsumptionKwh = 18420 },
            new() { ZoneName = "South Zone", AverageConsumptionKwh = 16280 },
            new() { ZoneName = "East Zone", AverageConsumptionKwh = 21350 },
            new() { ZoneName = "West Zone", AverageConsumptionKwh = 14760 }
        },
        RecentCriticalAlerts = new()
        {
            new() { AlertId = "ALT-1048", ZoneName = "East Zone", Title = "Unusually high consumption", Description = "Daily usage exceeded the configured threshold.", CreatedAt = DateTime.Now.AddMinutes(-18) },
            new() { AlertId = "ALT-1042", ZoneName = "North Zone", Title = "Meter stopped reporting", Description = "No readings have been received for more than six hours.", CreatedAt = DateTime.Now.AddHours(-1) },
            new() { AlertId = "ALT-1036", ZoneName = "West Zone", Title = "Possible meter tampering", Description = "A meter reported an unexpected cover-open event.", CreatedAt = DateTime.Now.AddHours(-3) }
        }
    };

    private static ZoneManagementViewModel CreateZoneManagementViewModel(
        List<EnterpriseZoneViewModel> zones,
        string? search,
        string? status,
        string? feedbackMessage,
        AddZoneViewModel? newZone = null) => new()
    {
        Zones = zones,
        Search = search,
        Status = status,
        TotalCount = zones.Count,
        FeedbackMessage = feedbackMessage,
        NewZone = newZone ?? new AddZoneViewModel(),
        AdminOptions = AdminOptions
    };

    private static List<EnterpriseZoneViewModel> CreatePreviewZones() => new()
    {
        new() { Id = 1, ZoneId = "ZN-001", Name = "North Zone", AssignedAdmin = "Priya Sharma", MeterCount = 328, Status = "Active", Location = "Chandigarh", Pincode = "160001", Description = "Northern residential and commercial service area." },
        new() { Id = 2, ZoneId = "ZN-002", Name = "South Zone", AssignedAdmin = "Rohan Mehta", MeterCount = 294, Status = "Active", Location = "Bengaluru", Pincode = "560001", Description = "Southern urban service area." },
        new() { Id = 3, ZoneId = "ZN-003", Name = "East Zone", AssignedAdmin = "Ananya Rao", MeterCount = 356, Status = "Active", Location = "Kolkata", Pincode = "700001", Description = "Eastern service area covering urban and suburban customers." },
        new() { Id = 4, ZoneId = "ZN-004", Name = "West Zone", AssignedAdmin = "Kabir Singh", MeterCount = 270, Status = "Inactive", Location = "Mumbai", Pincode = "400001", Description = "Western service area; currently deactivated for preview." },
        new() { Id = 5, ZoneId = "ZN-005", Name = "Central Zone", AssignedAdmin = "Neha Patel", MeterCount = 188, Status = "Active", Location = "Nagpur", Pincode = "440001", Description = "Central regional service area." },
        new() { Id = 6, ZoneId = "ZN-006", Name = "Coastal Zone", AssignedAdmin = "Priya Sharma", MeterCount = 142, Status = "Active", Location = "Kochi", Pincode = "682001", Description = "Coastal communities and adjoining service locations." },
        new() { Id = 7, ZoneId = "ZN-007", Name = "Highlands Zone", AssignedAdmin = "Rohan Mehta", MeterCount = 96, Status = "Pending", Location = "Shimla", Pincode = "171001", Description = "Highland service area pending operational review." },
        new() { Id = 8, ZoneId = "ZN-008", Name = "River Zone", AssignedAdmin = "Ananya Rao", MeterCount = 211, Status = "Active", Location = "Patna", Pincode = "800001", Description = "River basin regional service area." }
    };

    private static EnterpriseZoneDetailsViewModel CreatePreviewZoneDetails(EnterpriseZoneViewModel zone)
    {
        var customers = new[]
        {
            (Name: "Aarav Mehta", Email: "aarav.mehta@example.com", Meters: 2, Status: "Active"),
            (Name: "Diya Sharma", Email: "diya.sharma@example.com", Meters: 1, Status: "Active"),
            (Name: "Kabir Rao", Email: "kabir.rao@example.com", Meters: 2, Status: "Active"),
            (Name: "Ananya Iyer", Email: "ananya.iyer@example.com", Meters: 1, Status: "Inactive"),
            (Name: "Vivaan Patel", Email: "vivaan.patel@example.com", Meters: 1, Status: "Active")
        };
        var zoneCode = zone.ZoneId.Replace("ZN-", "");

        return new EnterpriseZoneDetailsViewModel
        {
            Zone = zone,
            ActiveMeters = zone.Status == "Active" ? Math.Max(0, zone.MeterCount - 13) : 0,
            TotalUsers = 247 + zone.Id * 13,
            ActiveUsers = 241 + zone.Id * 12,
            Meters = customers.Select((customer, index) => new EnterpriseZoneMeterViewModel
            {
                MeterId = $"MTR-{zoneCode}-{24100 + zone.Id * 10 + index}",
                OwnerName = customer.Name,
                Location = zone.Location,
                Status = zone.Status == "Active" && index != 3 ? "Active" : "Inactive",
                LastReadingKwh = 12540.6m + (zone.Id * 128.4m) + (index * 87.2m),
                LastReadingAt = DateTime.Today.AddHours(-index - 1)
            }).ToList(),
            Users = new List<EnterpriseZoneUserViewModel>
            {
                new() { UserId = $"ADM-{zoneCode}", Name = zone.AssignedAdmin, Email = $"{zone.AssignedAdmin.Replace(" ", ".").ToLowerInvariant()}@mdms.example.com", Role = "Zone Admin", MeterCount = 0, Status = zone.Status },
                new() { UserId = $"CUS-{zoneCode}-101", Name = customers[0].Name, Email = customers[0].Email, Role = "Consumer", MeterCount = customers[0].Meters, Status = customers[0].Status },
                new() { UserId = $"CUS-{zoneCode}-102", Name = customers[1].Name, Email = customers[1].Email, Role = "Consumer", MeterCount = customers[1].Meters, Status = customers[1].Status },
                new() { UserId = $"CUS-{zoneCode}-103", Name = customers[2].Name, Email = customers[2].Email, Role = "Consumer", MeterCount = customers[2].Meters, Status = customers[2].Status },
                new() { UserId = $"CUS-{zoneCode}-104", Name = customers[3].Name, Email = customers[3].Email, Role = "Consumer", MeterCount = customers[3].Meters, Status = customers[3].Status },
                new() { UserId = $"CUS-{zoneCode}-105", Name = customers[4].Name, Email = customers[4].Email, Role = "Consumer", MeterCount = customers[4].Meters, Status = customers[4].Status }
            }
        };
    }

    private static List<EnterpriseMeterViewModel> CreatePreviewEnterpriseMeters()
    {
        var zones = CreatePreviewZones();
        var owners = new[]
        {
            "Aarav Mehta", "Diya Sharma", "Kabir Rao", "Ananya Iyer", "Vivaan Patel", "Sara Khan",
            "Arjun Nair", "Ishita Das", "Rohan Joshi", "Myra Singh", "Aditya Verma", "Aisha Thomas",
            "Reyansh Gupta", "Kiara Menon", "Neel Shah", "Zoya Ali", "Dev Malhotra", "Tara Bose",
            "Mira Kapoor", "Ishaan Roy", "Naina Das", "Yash Khanna", "Aditi Menon", "Rahul Bose"
        };

        return Enumerable.Range(1, 32).Select(index =>
        {
            var zone = zones[(index - 1) % zones.Count];
            return new EnterpriseMeterViewModel
            {
                Id = index,
                SerialNumber = $"MTR-{zone.ZoneId[^3..]}-{24100 + index}",
                OwnerName = owners[(index - 1) % owners.Length],
                ZoneName = zone.Name,
                Location = $"{12 + index}, {new[] { "Lake View Road", "Green Park", "Station Road", "Cedar Avenue" }[index % 4]}, {zone.Location}",
                Status = index % 9 == 0 || index % 13 == 0 ? "Inactive" : "Active",
                TariffCategory = index % 5 == 0 ? "Commercial" : "Residential",
                InstallationDate = DateTime.Today.AddMonths(-(index * 2)),
                LastReadingAt = DateTime.Today.AddHours(-(index % 18 + 1)),
                CurrentReading = 8240.5m + (index * 183.72m)
            };
        }).ToList();
    }

    private static List<ZoneConsumptionViewModel> CreatePreviewZoneConsumption() => CreatePreviewZones()
        .Select((zone, index) => new ZoneConsumptionViewModel
        {
            ZoneName = zone.Name,
            AverageConsumptionKwh = 13800m + ((index * 1379 + 2400) % 10200)
        })
        .ToList();

    private static List<EnterpriseUserViewModel> CreatePreviewEnterpriseUsers() => new()
    {
        new() { Id = "ADM-0001", Name = "Nikhil Bhatia", Email = "nikhil.bhatia@mdms.example.com", Role = "Enterprise Admin", Zone = "All zones", Status = "Active" },
        new() { Id = "ADM-0002", Name = "Priya Sharma", Email = "priya.sharma@mdms.example.com", Role = "Zone Admin", Zone = "North Zone", Status = "Active" },
        new() { Id = "ADM-0003", Name = "Rohan Mehta", Email = "rohan.mehta@mdms.example.com", Role = "Zone Admin", Zone = "South Zone", Status = "Active" },
        new() { Id = "ADM-0004", Name = "Ananya Rao", Email = "ananya.rao@mdms.example.com", Role = "Zone Admin", Zone = "East Zone", Status = "Active" },
        new() { Id = "ADM-0005", Name = "Kabir Singh", Email = "kabir.singh@mdms.example.com", Role = "Zone Admin", Zone = "West Zone", Status = "Deactivated" },
        new() { Id = "USR-1001", Name = "Aarav Mehta", Email = "aarav.mehta@example.com", Role = "Consumer", Zone = "North Zone", Status = "Active" },
        new() { Id = "USR-1002", Name = "Diya Sharma", Email = "diya.sharma@example.com", Role = "Consumer", Zone = "South Zone", Status = "Active" },
        new() { Id = "USR-1003", Name = "Kabir Rao", Email = "kabir.rao@example.com", Role = "Consumer", Zone = "East Zone", Status = "Active" },
        new() { Id = "USR-1004", Name = "Ananya Iyer", Email = "ananya.iyer@example.com", Role = "Consumer", Zone = "West Zone", Status = "Deactivated" },
        new() { Id = "USR-1005", Name = "Vivaan Patel", Email = "vivaan.patel@example.com", Role = "Consumer", Zone = "Central Zone", Status = "Active" },
        new() { Id = "USR-1006", Name = "Sara Khan", Email = "sara.khan@example.com", Role = "Consumer", Zone = "Coastal Zone", Status = "Active" },
        new() { Id = "USR-1007", Name = "Arjun Nair", Email = "arjun.nair@example.com", Role = "Consumer", Zone = "Highlands Zone", Status = "Pending" },
        new() { Id = "USR-1008", Name = "Ishita Das", Email = "ishita.das@example.com", Role = "Consumer", Zone = "River Zone", Status = "Active" }
    };
}
