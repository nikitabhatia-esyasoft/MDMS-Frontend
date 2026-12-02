using MDMS.Web.Services.Interfaces;
using MDMS.Web.ViewModels.Enterprise;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Controllers;

public sealed class EnterpriseController(IEnterpriseApiClient enterpriseApiClient) : Controller
{
    public async Task<IActionResult> Dashboard()
    {
        try
        {
            var dashboard = await enterpriseApiClient.GetDashboardAsync();
            if (dashboard is not null)
                return View(dashboard);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            // Keep the enterprise dashboard available while the API is offline in development.
        }

        return View(CreatePreviewDashboard());
    }

    private static EnterpriseDashboardViewModel CreatePreviewDashboard() => new()
    {
        TotalZones = 4,
        TotalMeters = 1248,
        CriticalAlerts = 7,
        IsPreviewData = true,
        ConsumptionByZone = new()
        {
            new() { ZoneName = "North Zone", AverageConsumptionKwh = 18420 },
            new() { ZoneName = "South Zone", AverageConsumptionKwh = 16280 },
            new() { ZoneName = "East Zone", AverageConsumptionKwh = 21350 },
            new() { ZoneName = "West Zone", AverageConsumptionKwh = 14760 }
        },
        RecentCriticalAlerts = new()
        {
            new() { AlertId = "ALT-1048", ZoneName = "East Zone", Title = "Unusually high consumption", Description = "Daily usage exceeded the configured threshold.", CreatedAt = DateTime.Now.AddMinutes(-18) },
            new() { AlertId = "ALT-1042", ZoneName = "North Zone", Title = "Meter stopped reporting", Description = "No readings have been received for more than six hours.", CreatedAt = DateTime.Now.AddHours(-1) },
            new() { AlertId = "ALT-1036", ZoneName = "West Zone", Title = "Possible meter tampering", Description = "A meter reported an unexpected cover-open event.", CreatedAt = DateTime.Now.AddHours(-3) }
        }
    };
}
