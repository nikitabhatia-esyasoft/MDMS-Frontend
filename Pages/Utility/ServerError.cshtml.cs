using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MDMS.Web.Pages.Utility;

[IgnoreAntiforgeryToken]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class ServerErrorModel : PageModel
{
    public bool ApiUnavailable { get; private set; }
    public string? RequestId { get; private set; }

    public void OnGet() => LoadError();
    public void OnPost() => LoadError();

    private void LoadError()
    {
        var error = HttpContext.Features.Get<IExceptionHandlerPathFeature>()?.Error;
        ApiUnavailable = error is HttpRequestException or TaskCanceledException;
        RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
        Response.StatusCode = ApiUnavailable ? StatusCodes.Status503ServiceUnavailable : StatusCodes.Status500InternalServerError;
    }
}