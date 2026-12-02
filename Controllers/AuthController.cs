using MDMS.Web.ViewModels.Auth;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Controllers;

public sealed class AuthController : Controller
{
    [HttpGet]
    public IActionResult Login() => View(new LoginViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        ModelState.Clear();
        ViewBag.PreviewNotice = "Sign-in is not enabled in Phase 1. Choose a development role below to preview the application.";
        return View(new LoginViewModel { RememberMe = model.RememberMe });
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
