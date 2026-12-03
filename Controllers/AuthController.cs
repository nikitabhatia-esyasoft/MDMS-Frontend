using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using MDMS.Web.Services.ApiClients;
using MDMS.Web.ViewModels.Auth;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Controllers;

public sealed class AuthController(BackendLoginClient backend) : Controller
{
    [HttpGet]
    public IActionResult Login() => View(new LoginViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return View(model);

        LoginAttempt attempt;
        try
        {
            attempt = await backend.LoginAsync(model.UserId.Trim(), model.Password, ct);
        }
        catch (Exception exception) when (exception is HttpRequestException or System.Text.Json.JsonException
            || exception is OperationCanceledException && !ct.IsCancellationRequested)
        {
            ModelState.AddModelError(string.Empty, "The sign-in service is temporarily unavailable. Try again shortly.");
            return View(model);
        }

        if (attempt.Account is not { } result)
        {
            ModelState.AddModelError(string.Empty, attempt.Error ?? "Sign-in failed. Try again.");
            return View(model);
        }

        var (controller, action) = result.User.Role switch
        {
            "user" => ("EndUser", "Index"),
            "zone" => ("Zone", "Dashboard"),
            "enterprise" => ("Enterprise", "Dashboard"),
            _ => throw new InvalidOperationException("The backend returned an unsupported role.")
        };
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, result.User.Id),
            new Claim(ClaimTypes.Name, result.User.Name),
            new Claim(ClaimTypes.Role, result.User.Role)
        };
        var properties = new AuthenticationProperties
        {
            IsPersistent = model.RememberMe,
            ExpiresUtc = new DateTimeOffset(result.ExpiresAt.ToUniversalTime())
        };
        properties.StoreTokens([new AuthenticationToken { Name = "access_token", Value = result.AccessToken }]);
        await HttpContext.SignInAsync(new ClaimsPrincipal(new ClaimsIdentity(claims, "Cookies")), properties);
        return RedirectToAction(action, controller);
    }

    [HttpPost("/logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        TempData["PasswordResetPreviewEmail"] = model.Email;
        return RedirectToAction(nameof(CheckEmail));
    }

    [HttpGet]
    public IActionResult CheckEmail()
    {
        var email = TempData["PasswordResetPreviewEmail"] as string;
        return View(new CheckEmailViewModel
        {
            Email = string.IsNullOrWhiteSpace(email) ? "your email address" : email
        });
    }

    [HttpGet]
    public IActionResult ResetPassword(string token)
    {
        return View(new ResetPasswordViewModel { Token = token });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ResetPassword(string token, ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Token = token;
            return View(model);
        }

        return RedirectToAction(nameof(PasswordUpdated));
    }

    [HttpGet]
    public IActionResult PasswordUpdated()
    {
        return View();
    }
}
