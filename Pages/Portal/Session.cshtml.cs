using System.Net;
using MDMS.Web.Services.ApiClients;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MDMS.Web.Pages.Portal;

[Authorize(Roles = "user,zone,enterprise")]
public sealed class SessionModel(PhaseTwoApiClient api) : PageModel
{
    public Task<IActionResult> OnGetAsync(CancellationToken ct) => RelayStatusAsync(HttpMethod.Get, "auth/session", ct);
    public Task<IActionResult> OnPostAsync(CancellationToken ct) => RelayStatusAsync(HttpMethod.Post, "auth/session/activity", ct);

    private async Task<IActionResult> RelayStatusAsync(HttpMethod method, string route, CancellationToken ct)
    {
        using var response = await api.SendAsync(method, route, null, ct);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            await HttpContext.SignOutAsync();
            return Unauthorized();
        }

        if (!response.IsSuccessStatusCode)
            return StatusCode((int)response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<SessionStatus>(ct);
        return new JsonResult(result);
    }

    private sealed record SessionStatus(DateTime ExpiresAt, DateTime ServerTime);
}