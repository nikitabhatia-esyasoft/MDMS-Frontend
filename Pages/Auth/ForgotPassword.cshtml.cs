using MDMS.Web.Services.ApiClients;
using MDMS.Web.ViewModels.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MDMS.Web.Pages.Auth;

public sealed class ForgotPasswordModel(BackendLoginClient backend) : PageModel
{
    [BindProperty]
    public ForgotPasswordViewModel Input { get; set; } = new();

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return Page();

        var error = await backend.RequestPasswordResetAsync(Input.Email, ct);
        if (error is not null)
        {
            ModelState.AddModelError(string.Empty, error);
            return Page();
        }

        return RedirectToPage("./CheckEmail");
    }
}