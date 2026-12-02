using System.Diagnostics;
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
    public IActionResult ServerError()
    {
        Response.StatusCode = StatusCodes.Status500InternalServerError;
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
