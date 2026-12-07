using MDMS.Web.Services.ApiClients;
using MDMS.Web.ViewModels.Enterprise;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace MDMS.Web.Pages.Portal.Enterprise;

[Authorize(Roles = "enterprise")]
public sealed class MetersModel(PortalReadClient api) : EnterprisePageModel(api)
{
    public MDMS.Web.ViewModels.Enterprise.EnterpriseMeterManagementViewModel Data { get; private set; } = default!;

    public async Task<IActionResult> OnGetAsync(string? search, string? status, string? zone, int pageNumber = 1)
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
        pageNumber = Math.Clamp(pageNumber, 1, totalPages);

        return Render(new EnterpriseMeterManagementViewModel
        {
            IsPreviewData = false,
            Meters = matches.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList(),
            ZoneOptions = (await LoadZonesAsync()).Select(item => item.Name).ToList(),
            ConsumptionByZone = await LoadZoneConsumptionAsync(),
            Search = search,
            Status = status,
            Zone = zone,
            Page = pageNumber,
            PageSize = pageSize,
            TotalCount = matches.Count,
            ActiveCount = allMeters.Count(meter => meter.Status == "Active")
        });
    }

    private IActionResult Render(MDMS.Web.ViewModels.Enterprise.EnterpriseMeterManagementViewModel model)
    {
        Data = model;
        return Page();
    }
}