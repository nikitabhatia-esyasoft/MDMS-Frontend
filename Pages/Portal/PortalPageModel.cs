using System.Net;
using MDMS.Web.Services.ApiClients;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MDMS.Web.Pages.Portal;

public abstract class PortalPageModel(PhaseTwoApiClient api) : PageModel
{
    protected PhaseTwoApiClient WriteApi { get; } = api;

    protected async Task<IActionResult> SubmitAsync(HttpMethod method, string route, object? payload,
        string success, string redirect, CancellationToken ct, bool signOut = false, bool useApiMessage = false)
    {
        try
        {
            using var response = await WriteApi.SendAsync(method, route, payload, ct);
            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return await ExpireSessionAsync();

            if (!response.IsSuccessStatusCode)
            {
                TempData["PortalError"] = await PhaseTwoApiClient.ReadErrorAsync(response, ct);
                return LocalRedirect(redirect);
            }

            if (useApiMessage)
            {
                var result = await response.Content.ReadFromJsonAsync<WriteResult>(ct);
                success = result?.Message ?? success;
            }
            TempData["PortalStatus"] = success;
            if (signOut)
                return await ExpireSessionAsync();

            return LocalRedirect(redirect);
        }
        catch (HttpRequestException)
        {
            TempData["PortalError"] = "The service is temporarily unavailable. Try again shortly.";
            return LocalRedirect(redirect);
        }
    }

    private sealed record WriteResult(string? Message);

    protected async Task<IActionResult> ExpireSessionAsync()
    {
        await HttpContext.SignOutAsync();
        return RedirectToPage("/Auth/Login");
    }
}