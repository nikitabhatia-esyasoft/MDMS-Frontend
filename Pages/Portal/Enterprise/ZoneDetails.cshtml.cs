using MDMS.Web.Services.ApiClients;
using MDMS.Web.ViewModels.Enterprise;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace MDMS.Web.Pages.Portal.Enterprise;

[Authorize(Roles = "enterprise")]
public sealed class ZoneDetailsModel(PortalReadClient api) : EnterprisePageModel(api)
{
    public MDMS.Web.ViewModels.Enterprise.EnterpriseZoneDetailsViewModel Data { get; private set; } = default!;

    public async Task<IActionResult> OnGetAsync(string id)
    {
        var zone = (await LoadZonesAsync()).FirstOrDefault(item => item.Id == id);
        if (zone is null)
            return NotFound();

        return Render(await LoadZoneDetailsAsync(zone));
    }

    private IActionResult Render(MDMS.Web.ViewModels.Enterprise.EnterpriseZoneDetailsViewModel model)
    {
        Data = model;
        return Page();
    }
}