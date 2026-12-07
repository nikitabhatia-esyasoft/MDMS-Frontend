using MDMS.Web.Services.ApiClients;
using MDMS.Web.ViewModels.Enterprise;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace MDMS.Web.Pages.Portal.Enterprise;

[Authorize(Roles = "enterprise")]
public sealed class ZonesModel(PortalReadClient api) : EnterprisePageModel(api)
{
    public MDMS.Web.ViewModels.Enterprise.ZoneManagementViewModel Data { get; private set; } = default!;

    public async Task<IActionResult> OnGetAsync(string? search, string? status)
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

        return Render(CreateZoneManagementViewModel(zones.ToList(), await LoadAdminOptionsAsync(), search, status, TempData["ZoneFeedback"] as string));
    }

    private IActionResult Render(MDMS.Web.ViewModels.Enterprise.ZoneManagementViewModel model)
    {
        Data = model;
        return Page();
    }
}