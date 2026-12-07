using MDMS.Web.Services.ApiClients;
using MDMS.Web.ViewModels.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MDMS.Web.Pages.Auth;

public sealed class ResetPasswordModel(BackendLoginClient backend) : PageModel
{
    [BindProperty]
    public ResetPasswordViewModel Input { get; set; } = new();

    public string Token { get; private set; } = string.Empty;
    public bool HasValidToken => Token.Length == 64 && Token.All(Uri.IsHexDigit);

    public void OnGet([FromRoute] string token)
    {
        Token = token;
    }

    public async Task<IActionResult> OnPostAsync([FromRoute] string token, CancellationToken ct)
    {
        Token = token;
        if (!HasValidToken || !ModelState.IsValid)
            return Page();

        var error = await backend.ResetPasswordAsync(Token, Input.NewPassword, Input.ConfirmPassword, ct);
        if (error is not null)
        {
            ModelState.AddModelError(string.Empty, error);
            return Page();
        }

        TempData["PasswordUpdated"] = true;
        return RedirectToPage("./PasswordUpdated");
    }
}