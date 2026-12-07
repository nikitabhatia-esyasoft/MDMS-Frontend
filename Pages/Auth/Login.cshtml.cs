using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using MDMS.Web.Services.ApiClients;
using MDMS.Web.ViewModels.Auth;
using Microsoft.AspNetCore.Mvc;

using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MDMS.Web.Pages.Auth;

public sealed class LoginModel(BackendLoginClient backend) : PageModel
{
    [BindProperty]
    public LoginViewModel Input { get; set; } = new();

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return Page();

        LoginAttempt attempt;
        try
        {
            attempt = await backend.LoginAsync(Input.UserId.Trim(), Input.Password, ct);
        }
        catch (Exception exception) when (exception is HttpRequestException or System.Text.Json.JsonException
            || exception is OperationCanceledException && !ct.IsCancellationRequested)
        {
            ModelState.AddModelError(string.Empty, "The sign-in service is temporarily unavailable. Try again shortly.");
            return Page();
        }

        if (attempt.Account is not { } result)
        {
            ModelState.AddModelError(string.Empty, attempt.Error ?? "Sign-in failed. Try again.");
            return Page();
        }

        var dashboard = result.User.Role switch
        {
            "user" => "/Portal/EndUser/Index",
            "zone" => "/Portal/Zone/Dashboard",
            "enterprise" => "/Portal/Enterprise/Dashboard",
            _ => throw new InvalidOperationException("The backend returned an unsupported role.")
        };
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, result.User.Id),
            new Claim(ClaimTypes.Name, result.User.Name),
            new Claim(ClaimTypes.Role, result.User.Role)
        };
        if (result.User.MustChangePassword)
            claims.Add(new Claim("must_change_password", "true"));

        var properties = new AuthenticationProperties
        {
            IsPersistent = Input.RememberMe,
            ExpiresUtc = new DateTimeOffset(result.ExpiresAt.ToUniversalTime())
        };
        properties.StoreTokens([new AuthenticationToken { Name = "access_token", Value = result.AccessToken }]);
        await HttpContext.SignInAsync(new ClaimsPrincipal(new ClaimsIdentity(claims, "Cookies")), properties);
        return result.User.MustChangePassword
            ? RedirectToPage("/Auth/ChangePassword")
            : RedirectToPage(dashboard);
    }
}
