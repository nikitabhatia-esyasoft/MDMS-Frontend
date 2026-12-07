using System.Security.Claims;
using MDMS.Web.Services.ApiClients;
using MDMS.Web.ViewModels.Account;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Pages.Portal;

[Authorize(Roles = "user,zone,enterprise")]
public sealed class ProfileModel(PortalReadClient readApi, PhaseTwoApiClient api) : PortalPageModel(api)
{
    public ProfileSettingsViewModel Profile { get; private set; } = new();
    public string Section { get; private set; } = "profile";

    public async Task OnGetAsync(string? section, CancellationToken ct)
    {
        Section = section is "security" or "notifications" ? section : "profile";
        var role = User.FindFirstValue(ClaimTypes.Role)!;
        var roleName = role switch { "enterprise" => "Enterprise Admin", "zone" => "Zone Admin", _ => "Consumer" };
        Profile = await PreviewProfile.LoadAsync(readApi, role, roleName, User.FindFirstValue(ClaimTypes.NameIdentifier)!, ct);
    }

    public async Task<IActionResult> OnPostInformationAsync(string name, string email, string phone, string? currentPassword, CancellationToken ct)
    {
        try
        {
            using var response = await WriteApi.SendAsync(HttpMethod.Put, "profile", new { name, email, phone, currentPassword }, ct);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                return await ExpireSessionAsync();

            if (!response.IsSuccessStatusCode)
                TempData["PortalError"] = await PhaseTwoApiClient.ReadErrorAsync(response, ct);
            else
            {
                var result = await response.Content.ReadFromJsonAsync<ProfileWriteResult>(ct);
                TempData["PortalStatus"] = result?.Message ?? "Profile updated.";
                if (result?.RequiresLogin == true)
                    return await ExpireSessionAsync();
            }
        }
        catch (HttpRequestException)
        {
            TempData["PortalError"] = "The service is temporarily unavailable. Try again shortly.";
        }

        return RedirectToPage();
    }

    public Task<IActionResult> OnPostPasswordAsync(string currentPassword, string newPassword, string confirmPassword, CancellationToken ct) =>
        SubmitAsync(HttpMethod.Put, "profile/password", new { currentPassword, newPassword, confirmPassword },
            "Password changed. Sign in with your new password.", "/profile?section=security", ct, signOut: true);

    public Task<IActionResult> OnPostNotificationsAsync(bool emailNotifications, bool smsNotifications, CancellationToken ct) =>
        SubmitAsync(HttpMethod.Put, "profile/notifications", new { emailNotifications, smsNotifications },
            "Notification preferences saved.", "/profile?section=notifications", ct);

    public async Task<IActionResult> OnPostTestSmsAsync(CancellationToken ct)
    {
        try
        {
            using var response = await WriteApi.SendAsync(HttpMethod.Post, "profile/sms/test", null, ct);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                return await ExpireSessionAsync();

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<SmsResult>(ct);
                TempData["PortalStatus"] = result?.Message ?? "SMS request processed.";
            }
            else
                TempData["PortalError"] = await PhaseTwoApiClient.ReadErrorAsync(response, ct);
        }
        catch (HttpRequestException)
        {
            TempData["PortalError"] = "The SMS service is temporarily unavailable.";
        }

        return RedirectToPage(new { section = "notifications" });
    }

    public Task<IActionResult> OnPostPreferencesAsync(string theme, string language, string? returnUrl, CancellationToken ct)
    {
        if (theme is not ("system" or "light" or "dark") || language is not ("en" or "hi"))
            return Task.FromResult<IActionResult>(BadRequest());

        return SubmitAsync(HttpMethod.Patch, "profile/preferences", new { theme, language },
            "Display preferences saved.", Url.IsLocalUrl(returnUrl) ? returnUrl! : "/profile", ct);
    }

    private sealed record ProfileWriteResult(string Message, bool RequiresLogin);
    private sealed record SmsResult(string Message);
}