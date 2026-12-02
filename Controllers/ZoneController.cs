using Microsoft.AspNetCore.Mvc;
using MDMS.Web.Services.Interfaces;
using MDMS.Web.ViewModels.Zone;

namespace MDMS.Web.Controllers;

public class ZoneController : Controller
{
    private readonly IZoneApiClient _zoneApiClient;

    public ZoneController(IZoneApiClient zoneApiClient)
    {
        _zoneApiClient = zoneApiClient;
    }

    public async Task<IActionResult> Dashboard()
    {
        try
        {
            var dashboard = await _zoneApiClient.GetDashboardAsync();

            dashboard ??= CreatePreviewDashboard();
            return View(dashboard);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return View(CreatePreviewDashboard());
        }
    }

    private static ZoneDashboardViewModel CreatePreviewDashboard()
    {
        return new ZoneDashboardViewModel
        {
            ZoneName = "North Zone",
            ActiveMeters = 1284,
            AverageUsageKwh = 184.5m,
            MonthlyUsageKwh = 196.2m,
            PendingAlerts = 7,
            IsPreviewData = true,
            WeeklyUsage = new List<UsageSeriesViewModel>
            {
                new() { Label = "Mon", UsageKwh = 1820 },
                new() { Label = "Tue", UsageKwh = 1940 },
                new() { Label = "Wed", UsageKwh = 1760 },
                new() { Label = "Thu", UsageKwh = 2080 },
                new() { Label = "Fri", UsageKwh = 2210 },
                new() { Label = "Sat", UsageKwh = 1680 },
                new() { Label = "Sun", UsageKwh = 1870 }
            },
            MonthlyUsage = new List<UsageSeriesViewModel>
            {
                new() { Label = "Week 1", UsageKwh = 11840 },
                new() { Label = "Week 2", UsageKwh = 12410 },
                new() { Label = "Week 3", UsageKwh = 11620 },
                new() { Label = "Week 4", UsageKwh = 13280 }
            }
        };
    }
}
