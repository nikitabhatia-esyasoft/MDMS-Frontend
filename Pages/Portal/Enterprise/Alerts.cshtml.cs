using MDMS.Web.Services.ApiClients;
using MDMS.Web.ViewModels.Enterprise;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace MDMS.Web.Pages.Portal.Enterprise;

[Authorize(Roles = "enterprise")]
public sealed class AlertsModel(PortalReadClient api) : EnterprisePageModel(api)
{
    public MDMS.Web.ViewModels.Enterprise.EnterpriseAlertsViewModel Data { get; private set; } = default!;

    public async Task<IActionResult> OnGetAsync(string? severity, string? status, string? zone, int pageNumber = 1)
    {
        var allAlerts = await LoadAlertsAsync();
        var filteredAlerts = allAlerts.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(severity))
            filteredAlerts = filteredAlerts.Where(alert => string.Equals(alert.Severity, severity, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(status))
            filteredAlerts = filteredAlerts.Where(alert => string.Equals(alert.Status, status, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(zone))
            filteredAlerts = filteredAlerts.Where(alert => string.Equals(alert.ZoneName, zone, StringComparison.OrdinalIgnoreCase));

        var matchingAlerts = filteredAlerts.OrderByDescending(alert => alert.CreatedAt).ToList();
        const int pageSize = 8;
        var totalPages = Math.Max(1, (int)Math.Ceiling(matchingAlerts.Count / (double)pageSize));
        pageNumber = Math.Clamp(pageNumber, 1, totalPages);

        return Render(new EnterpriseAlertsViewModel
        {
            IsPreviewData = false,
            Alerts = matchingAlerts.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList(),
            ZoneOptions = (await LoadZonesAsync()).Select(item => item.Name).ToList(),
            Severity = severity,
            Status = status,
            Zone = zone,
            Page = pageNumber,
            PageSize = pageSize,
            TotalCount = matchingAlerts.Count,
            OpenCount = allAlerts.Count(alert => alert.Status == "Open"),
            CriticalCount = allAlerts.Count(alert => alert.Severity == "Critical"),
            ResolvedCount = allAlerts.Count(alert => alert.Status == "Resolved")
        });
    }

    private IActionResult Render(MDMS.Web.ViewModels.Enterprise.EnterpriseAlertsViewModel model)
    {
        Data = model;
        return Page();
    }
}