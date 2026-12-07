using System.ComponentModel.DataAnnotations;
using MDMS.Web.Services.ApiClients;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MDMS.Web.Pages.Auth;

[Authorize]
public sealed class ChangePasswordModel(BackendLoginClient backend) : PageModel
{
    [BindProperty, Required, StringLength(128), DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = string.Empty;

    [BindProperty, Required, StringLength(128, MinimumLength = 8), DataType(DataType.Password)]
    public string NewPassword { get; set; } = string.Empty;

    [BindProperty, Required, Compare(nameof(NewPassword)), DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = string.Empty;

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return Page();

        if (NewPassword == CurrentPassword)
        {
            ModelState.AddModelError(nameof(NewPassword), "Choose a different password.");
            return Page();
        }

        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
            return Challenge();

        var error = await backend.ChangePasswordAsync(token, CurrentPassword, NewPassword, ConfirmPassword, ct);
        if (error is not null)
        {
            ModelState.AddModelError(string.Empty, error);
            return Page();
        }

        await HttpContext.SignOutAsync();
        TempData["PasswordUpdated"] = true;
        return RedirectToPage("./PasswordUpdated");
    }
}