using MDMS.Web.Services.ApiClients;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Pages.Portal;

[Authorize(Roles = "zone,enterprise")]
public sealed class AcknowledgeAlertModel(PhaseTwoApiClient api) : PortalPageModel(api)
{
    public IActionResult OnGet() => NotFound();

    public Task<IActionResult> OnPostAsync(string id, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(id))
            return Task.FromResult<IActionResult>(BadRequest());

        var back = User.IsInRole("enterprise") ? "/enterprise/alerts" : "/zone/alerts";
        return SubmitAsync(HttpMethod.Patch, "alerts/" + Uri.EscapeDataString(id) + "/acknowledge", null,
            "Alert acknowledged.", back, ct);
    }
}
