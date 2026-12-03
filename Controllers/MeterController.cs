using Microsoft.AspNetCore.Mvc;
using MDMS.Web.Services.ApiClients;
using MDMS.Web.ViewModels.Meter;

namespace MDMS.Web.Controllers;

public class MeterController(PhaseOneApiClient api) : Controller
{
    private const int PageSize = 8;
    [HttpGet("/zone/meters")]
    [HttpGet("/Meter")]
    [HttpGet("/Meter/Index")]
    public async Task<IActionResult> Index(string? search, string? status, int page = 1, CancellationToken ct = default)
    {
        var filtered = (await api.ListAsync<PreviewMeter>("zone", "meters", ct)).Select(Map);
        if (!string.IsNullOrWhiteSpace(search))
        {
            filtered = filtered.Where(meter =>
                meter.SerialNumber.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                meter.OwnerName.Contains(search, StringComparison.OrdinalIgnoreCase));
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
            TotalCount = filteredMeters.Count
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

    public async Task<IActionResult> Details(string id, CancellationToken ct)
    {
        var record = await api.FindAsync<PreviewMeter>("zone", "meters", id, ct);
        if (record is null)
            return NotFound();

        var meter = Map(record);
        var end = (record.LastSynced ?? DateTime.UtcNow).Date;
        var readings = await api.ListAsync<PreviewReading>("zone",
            $"readings?meterId={Uri.EscapeDataString(id)}&from={end.AddDays(-9):yyyy-MM-dd}&through={end:yyyy-MM-dd}", ct);
        meter.RecentReadings = readings.GroupBy(row => row.Timestamp.Date)
            .OrderByDescending(group => group.Key).Select(group => new MeterReadingViewModel
            {
                ReadAt = group.Key, ConsumptionKwh = group.Sum(row => row.Consumption),
                ReadingKwh = group.Max(row => row.Reading) ?? 0
            }).ToList();
        return View(meter);
    }

    private static MeterViewModel Map(PreviewMeter meter) => new()
    {
        Id = meter.Id, SerialNumber = meter.Id, OwnerName = meter.OwnerName,
        Location = meter.Address, TariffCategory = meter.TariffCategory,
        InstallationDate = meter.InstalledDate.ToDateTime(TimeOnly.MinValue),
        IsActive = meter.Status == "Active", CurrentReading = meter.LastReading
    };
}
