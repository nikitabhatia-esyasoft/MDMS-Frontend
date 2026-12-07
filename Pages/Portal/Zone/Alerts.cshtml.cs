using Microsoft.AspNetCore.Mvc;
using MDMS.Web.Services.ApiClients;
using MDMS.Web.ViewModels.Zone;
using Microsoft.AspNetCore.Authorization;

namespace MDMS.Web.Pages.Portal.Zone;

[Authorize(Roles = "zone")]
public sealed class AlertsModel(PortalReadClient api) : ZonePageModel(api)
{
    public MDMS.Web.ViewModels.Zone.ZoneAlertsViewModel Data { get; private set; } = default!;

    public async Task<IActionResult> OnGetAsync(string? severity, string? status, int pageNumber = 1, CancellationToken ct = default)
    {
        var meters = (await ReadApi.ListAsync<PreviewMeter>(Role, "meters", ct)).ToDictionary(meter => meter.Id);
        var alerts = await ReadApi.ListAsync<PreviewAlert>(Role, "alerts", ct);
        ViewData["ZoneName"] = meters.Values.FirstOrDefault()?.ZoneName;
        var matches = alerts.Where(alert => (string.IsNullOrEmpty(severity) || alert.Severity == severity)
            && (string.IsNullOrEmpty(status) || alert.Status == status)).OrderByDescending(alert => alert.CreatedAt).ToArray();
        const int pageSize = 8;
        pageNumber = Math.Clamp(pageNumber, 1, Math.Max(1, (matches.Length + pageSize - 1) / pageSize));
        return Render(new ZoneAlertsViewModel
        {
            Alerts = matches.Skip((pageNumber - 1) * pageSize).Take(pageSize).Select(alert => new ZoneAlertViewModel
            {
                AlertId = alert.Id, MeterId = alert.MeterId ?? "", MeterNumber = alert.MeterId ?? "",
                CustomerName = alert.MeterId is { } id ? meters.GetValueOrDefault(id)?.OwnerName ?? "" : "",
                Title = alert.Title, Description = alert.Message, Severity = alert.Severity,
                Status = alert.Status, CreatedAt = alert.CreatedAt
            }).ToList(),
            Severity = severity, Status = status, Page = pageNumber, PageSize = pageSize, TotalCount = matches.Length,
            OpenCount = alerts.Count(alert => alert.Status == "Open"),
            CriticalCount = alerts.Count(alert => alert.Severity == "Critical"),
            ResolvedCount = alerts.Count(alert => alert.Status == "Resolved")
        });
    }

    private IActionResult Render(MDMS.Web.ViewModels.Zone.ZoneAlertsViewModel model)
    {
        Data = model;
        return Page();
    }
}