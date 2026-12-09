using Microsoft.AspNetCore.Mvc;
using MDMS.Web.Services.ApiClients;
using MDMS.Web.ViewModels.Meter;
using Microsoft.AspNetCore.Authorization;

namespace MDMS.Web.Pages.Portal.Meter;

[Authorize(Roles = "zone")]
public sealed class IndexModel(PortalReadClient api) : MeterPageModel(api)
{
    public MDMS.Web.ViewModels.Meter.MeterManagementViewModel Data { get; private set; } = default!;

    public string? ZoneName { get; private set; }

    public async Task<IActionResult> OnGetAsync(string? search, string? status, int pageNumber = 1, CancellationToken ct = default)
    {
        var metersTask = ReadApi.ListAsync<PreviewMeter>("zone", "meters", ct);
        var zoneNameTask = GetZoneNameAsync(ct);
        await Task.WhenAll(metersTask, zoneNameTask);
        ZoneName = await zoneNameTask;

        var filtered = (await metersTask).Select(Map);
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
        pageNumber = Math.Clamp(pageNumber, 1, pageCount);

        return Render(new MeterManagementViewModel
        {
            Meters = filteredMeters.Skip((pageNumber - 1) * PageSize).Take(PageSize).ToList(),
            Search = search,
            Status = status,
            Page = pageNumber,
            PageSize = PageSize,
            TotalCount = filteredMeters.Count
        });
    }

    private IActionResult Render(MDMS.Web.ViewModels.Meter.MeterManagementViewModel model)
    {
        Data = model;
        return Page();
    }
}