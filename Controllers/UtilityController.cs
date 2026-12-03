using Microsoft.AspNetCore.Authentication;
using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using MDMS.Web.Models;

namespace MDMS.Web.Controllers;

public sealed class UtilityController : Controller
{
    [Route("/utility/not-found")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult NotFoundPage()
    {
        Response.StatusCode = StatusCodes.Status404NotFound;
        return View("NotFound");
    }

    [Route("/utility/server-error")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> ServerError()
    {
        var exception = HttpContext.Features.Get<IExceptionHandlerPathFeature>()?.Error;
        if (exception is HttpRequestException { StatusCode: System.Net.HttpStatusCode.Unauthorized })
        {
            await HttpContext.SignOutAsync();
            return RedirectToAction("Login", "Auth");
        }

        var apiUnavailable = exception is HttpRequestException or TaskCanceledException;
        ViewData["ApiUnavailable"] = apiUnavailable;
        Response.StatusCode = apiUnavailable
            ? StatusCodes.Status503ServiceUnavailable
            : StatusCodes.Status500InternalServerError;
        return View("ServerError", new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
    }

    [HttpGet("/maintenance")]
    public IActionResult Maintenance() => View();

    [HttpGet("/access-denied")]
    public IActionResult AccessDenied() => View();
}
