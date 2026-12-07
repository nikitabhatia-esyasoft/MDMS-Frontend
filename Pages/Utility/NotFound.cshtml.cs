using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MDMS.Web.Pages.Utility;

[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class NotFoundModel : PageModel
{
    public void OnGet() => SetNotFound();
    public void OnPost() => SetNotFound();

    private void SetNotFound() => Response.StatusCode = StatusCodes.Status404NotFound;
}