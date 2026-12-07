using MDMS.Web.Services.ApiClients;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MDMS.Web.Pages.Auth;

public sealed class LogoutModel(PhaseTwoApiClient api) : PageModel
{
    public IActionResult OnGet() => RedirectToPage("./Login");

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        try
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                using var response = await api.SendAsync(HttpMethod.Post, "auth/logout", null, ct);
            }
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException)
        {
            // The frontend session can still be cleared when the backend is unavailable.
        }
        finally
        {
            await HttpContext.SignOutAsync();
        }

        return RedirectToPage("./Login");
    }
}