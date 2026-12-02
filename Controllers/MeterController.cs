using Microsoft.AspNetCore.Mvc;
using MDMS.Web.Services.Interfaces;
using MDMS.Web.ViewModels.Meter;

namespace MDMS.Web.Controllers;

public class MeterController : Controller
{
    private const int PageSize = 8;
    private readonly IMeterApiClient _meterApiClient;

    public MeterController(IMeterApiClient meterApiClient)
    {
        _meterApiClient = meterApiClient;
    }

    public async Task<IActionResult> Index(string? search, string? status, int page = 1)
    {
        List<MeterViewModel> meters;
        var isPreviewData = false;

        try
        {
            meters = await _meterApiClient.GetMetersAsync(search, status);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            meters = CreatePreviewMeters();
            isPreviewData = true;
            ViewData["ApiUnavailable"] = true;
        }

        var filtered = meters.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            filtered = filtered.Where(meter =>
                meter.SerialNumber.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                meter.OwnerName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                meter.Location.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        if (string.Equals(status, "Active", StringComparison.OrdinalIgnoreCase))
            filtered = filtered.Where(meter => meter.IsActive);
        else if (string.Equals(status, "Inactive", StringComparison.OrdinalIgnoreCase))
            filtered = filtered.Where(meter => !meter.IsActive);

        var filteredMeters = filtered.OrderBy(meter => meter.SerialNumber).ToList();
        var pageCount = Math.Max(1, (int)Math.Ceiling(filteredMeters.Count / (double)PageSize));
        page = Math.Clamp(page, 1, pageCount);

        return View(new MeterManagementViewModel
        {
            Meters = filteredMeters.Skip((page - 1) * PageSize).Take(PageSize).ToList(),
            Search = search,
            Status = status,
            Page = page,
            PageSize = PageSize,
            TotalCount = filteredMeters.Count,
            IsPreviewData = isPreviewData
        });
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new CreateMeterViewModel { InstallationDate = DateTime.Today, IsActive = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(CreateMeterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        ViewBag.PreviewMessage = "Details validated. This Phase 1 preview does not save meter changes.";
        ModelState.Clear();
        return View(new CreateMeterViewModel { InstallationDate = DateTime.Today, IsActive = true });
    }

    public async Task<IActionResult> Details(int id)
    {
        try
        {
            var meter = await _meterApiClient.GetMeterByIdAsync(id);
            if (meter == null)
                return NotFound();

            return View(meter);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            // Show the controller's preview record when the API is unavailable.
            ViewBag.IsPreviewData = true;
            ViewData["ApiUnavailable"] = true;
        }

        var previewMeter = CreatePreviewMeters().FirstOrDefault(meter => meter.Id == id);
        return previewMeter == null ? NotFound() : View(previewMeter);
    }

    private static List<MeterViewModel> CreatePreviewMeters()
    {
        var owners = new[]
        {
            "Aarav Mehta", "Diya Sharma", "Kabir Rao", "Ananya Iyer", "Vivaan Patel", "Sara Khan",
            "Arjun Nair", "Ishita Das", "Rohan Joshi", "Myra Singh", "Aditya Verma", "Aisha Thomas",
            "Reyansh Gupta", "Kiara Menon", "Neel Shah", "Zoya Ali", "Dev Malhotra", "Tara Bose"
        };

        return Enumerable.Range(1, owners.Length).Select(index => new MeterViewModel
        {
            Id = index,
            SerialNumber = $"MTR-NZ-{24000 + index}",
            OwnerName = owners[index - 1],
            Location = $"{12 + index}, {new[] { "Lake View Road", "Green Park", "Station Road", "Cedar Avenue" }[index % 4]}, North Zone",
            TariffCategory = index % 4 == 0 ? "Commercial" : "Residential",
            InstallationDate = DateTime.Today.AddMonths(-index * 3),
            IsActive = index % 6 != 0 && index % 7 != 0,
            CurrentReading = 1240.5m + (index * 183.72m),
            RecentReadings = CreatePreviewReadings(1240.5m + (index * 183.72m), index)
        }).ToList();
    }

    private static List<MeterReadingViewModel> CreatePreviewReadings(decimal latestReading, int meterId)
    {
        var notes = new[] { "Scheduled reading", "Daily reading received", "Normal usage", "" };
        var readings = new List<MeterReadingViewModel>();
        var cumulativeUsage = 0m;

        for (var daysAgo = 0; daysAgo < 10; daysAgo++)
        {
            var dailyUsage = 8.4m + ((meterId * 3 + daysAgo * 7) % 65) / 10m;
            var reading = new MeterReadingViewModel
            {
                ReadAt = DateTime.Today.AddDays(-daysAgo).AddHours(7 + (meterId % 5)),
                ReadingKwh = latestReading - cumulativeUsage,
                ConsumptionKwh = dailyUsage,
                Note = notes[(meterId + daysAgo) % notes.Length]
            };
            readings.Add(reading);
            cumulativeUsage += dailyUsage;
        }

        return readings;
    }
}
