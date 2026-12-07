using MDMS.Web.Services.ApiClients;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Pages.Portal;

[Authorize(Roles = "zone,enterprise")]
public sealed class BulkMetersModel(PhaseTwoApiClient api) : PortalPageModel(api)
{
    public IActionResult OnGet() => NotFound();

    public Task<IActionResult> OnPostAsync(string[] meterIds, CancellationToken ct)
    {
        var back = User.IsInRole("enterprise") ? "/enterprise/meters" : "/zone/meters";
        var ids = meterIds.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (ids.Length == 0)
        {
            TempData["PortalError"] = "Select at least one meter.";
            return Task.FromResult<IActionResult>(LocalRedirect(back));
        }

        return SubmitAsync(HttpMethod.Post, "meters/bulk/deactivate", new { meterIds = ids },
            "Bulk deactivation completed.", back, ct);
    }
}