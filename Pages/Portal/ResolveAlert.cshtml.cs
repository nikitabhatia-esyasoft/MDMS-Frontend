using MDMS.Web.Services.ApiClients;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Pages.Portal;

[Authorize(Roles = "zone,enterprise")]
public sealed class ResolveAlertModel(PhaseTwoApiClient api) : PortalPageModel(api)
{
    public IActionResult OnGet() => NotFound();

    public Task<IActionResult> OnPostAsync(string id, string? note, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(id))
            return Task.FromResult<IActionResult>(BadRequest());

        var back = User.IsInRole("enterprise") ? "/enterprise/alerts" : "/zone/alerts";
        if (string.IsNullOrWhiteSpace(note) || note.Trim().Length > 2000)
        {
            TempData["PortalError"] = "Enter a resolution note of 1 to 2000 characters.";
            return Task.FromResult<IActionResult>(LocalRedirect(back));
        }

        return SubmitAsync(HttpMethod.Patch, "alerts/" + Uri.EscapeDataString(id) + "/resolve", new { Note = note.Trim() },
            "Alert resolved.", back, ct);
    }
}