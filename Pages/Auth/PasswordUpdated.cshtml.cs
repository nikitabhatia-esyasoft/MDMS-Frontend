using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MDMS.Web.Pages.Auth;

public sealed class PasswordUpdatedModel : PageModel
{
    public IActionResult OnGet() => TempData["PasswordUpdated"] is true
        ? Page()
        : RedirectToPage("./ForgotPassword");
}