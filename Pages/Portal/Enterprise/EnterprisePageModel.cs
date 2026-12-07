using MDMS.Web.Services.ApiClients;
using MDMS.Web.ViewModels.Enterprise;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MDMS.Web.Pages.Portal.Enterprise;

public abstract class EnterprisePageModel(PortalReadClient api) : PageModel
{
    protected PortalReadClient ReadApi { get; } = api;
    protected const string Role = "enterprise";

    protected CancellationToken Ct => HttpContext.RequestAborted;

    protected async Task<List<EnterpriseZoneViewModel>> LoadZonesAsync()
        => (await ReadApi.ListAsync<PreviewZone>(Role, "zones", Ct)).Select(zone => new EnterpriseZoneViewModel
        {
            Id = zone.Id, ZoneId = zone.Id, Name = zone.Name, AssignedAdmin = zone.AdminName,
            Location = zone.Location, Pincode = zone.Pincode, Description = zone.Description,
            Status = zone.Status, MeterCount = zone.TotalMeters
        }).ToList();

    protected async Task<List<EnterpriseMeterViewModel>> LoadMetersAsync()
        => (await ReadApi.ListAsync<PreviewMeter>(Role, "meters", Ct)).Select(meter => new EnterpriseMeterViewModel
        {
            SerialNumber = meter.Id, OwnerName = meter.OwnerName, Location = meter.Address,
            ZoneName = meter.ZoneName, Status = meter.Status, TariffCategory = meter.TariffCategory,
            InstallationDate = meter.InstalledDate.ToDateTime(TimeOnly.MinValue),
            LastReadingAt = meter.LastSynced ?? DateTime.MinValue, CurrentReading = meter.LastReading
        }).ToList();

    protected async Task<List<EnterpriseAlertViewModel>> LoadAlertsAsync()
    {
        var meters = (await ReadApi.ListAsync<PreviewMeter>(Role, "meters", Ct)).ToDictionary(meter => meter.Id);
        return (await ReadApi.ListAsync<PreviewAlert>(Role, "alerts", Ct)).Select(alert => new EnterpriseAlertViewModel
        {
            AlertId = alert.Id, ZoneName = alert.ZoneName, MeterNumber = alert.MeterId ?? "",
            CustomerName = alert.MeterId is { } id ? meters.GetValueOrDefault(id)?.OwnerName ?? "" : "",
            Title = alert.Title, Description = alert.Message, Severity = alert.Severity,
            Status = alert.Status, CreatedAt = alert.CreatedAt
        }).ToList();
    }

    protected async Task<List<EnterpriseAuditLogViewModel>> LoadLogsAsync()
        => (await ReadApi.ListAsync<PreviewAuditLog>(Role, "auditLogs", Ct)).Select(log => new EnterpriseAuditLogViewModel
        {
            LogId = log.Id, Timestamp = log.Timestamp, UserName = log.UserName,
            Action = log.Action, Resource = log.Resource, Status = log.Status
        }).ToList();

    protected async Task<List<EnterpriseUserViewModel>> LoadUsersAsync()
    {
        var zones = (await LoadZonesAsync()).ToDictionary(zone => zone.ZoneId, zone => zone.Name);
        return (await ReadApi.ListAsync<PreviewUser>(Role, "users", Ct)).Select(user => new EnterpriseUserViewModel
        {
            Id = user.Id, Name = user.Name, Email = user.Email, Role = RoleLabel(user.Role),
            Status = user.Status, Zone = user.ZoneId is { } zone ? zones.GetValueOrDefault(zone, "") : ""
        }).ToList();
    }

    protected static string RoleLabel(string role) => role switch
    {
        "user" => "Consumer", "zone" => "Zone Admin", "enterprise" => "Enterprise Admin", _ => role
    };

    protected Task<ConsumptionAnalytics?> AnalyticsAsync(string range, DateOnly? date = null) =>
        ReadApi.PostAsync<ConsumptionAnalytics>(Role, "analytics/consumption", new { range, date, meterIds = Array.Empty<string>() }, Ct);

    protected async Task<List<ZoneConsumptionViewModel>> LoadZoneConsumptionAsync()
    {
        var analytics = await AnalyticsAsync("month");
        return analytics?.Zones.Select(zone => new ZoneConsumptionViewModel
        {
            ZoneName = zone.ZoneName, AverageConsumptionKwh = zone.Current
        }).ToList() ?? [];
    }
    protected async Task<DateTime> LatestReadingDateAsync()
        => ((await ReadApi.ListAsync<PreviewMeter>(Role, "meters", Ct))
            .MaxBy(meter => meter.LastSynced)?.LastSynced ?? DateTime.UtcNow).Date;

    protected static ZoneManagementViewModel CreateZoneManagementViewModel(
        List<EnterpriseZoneViewModel> zones, List<string> admins, string? search, string? status,
        string? feedback, AddZoneViewModel? newZone = null) => new()
    {
        Zones = zones, Search = search, Status = status, TotalCount = zones.Count,
        FeedbackMessage = feedback, NewZone = newZone ?? new(), AdminOptions = admins, IsPreviewData = false
    };

    protected async Task<List<string>> LoadAdminOptionsAsync()
        => (await ReadApi.ListAsync<PreviewUser>(Role, "users?role=zone", Ct)).Select(user => user.Name).Order().ToList();

    protected async Task<EnterpriseZoneDetailsViewModel> LoadZoneDetailsAsync(EnterpriseZoneViewModel zone)
    {
        var id = Uri.EscapeDataString(zone.ZoneId);
        var meters = await ReadApi.ListAsync<PreviewMeter>(Role, $"meters?zoneId={id}", Ct);
        var users = await ReadApi.ListAsync<PreviewUser>(Role, $"users?zoneId={id}", Ct);
        return new EnterpriseZoneDetailsViewModel
        {
            Zone = zone, IsPreviewData = false, ActiveMeters = meters.Count(meter => meter.Status == "Active"),
            TotalUsers = users.Length, ActiveUsers = users.Count(user => user.Status == "Active"),
            Meters = meters.Select(meter => new EnterpriseZoneMeterViewModel
            {
                MeterId = meter.Id, OwnerName = meter.OwnerName, Location = meter.Address,
                Status = meter.Status, LastReadingKwh = meter.LastReading,
                LastReadingAt = meter.LastSynced ?? DateTime.MinValue
            }).ToList(),
            Users = users.Select(user => new EnterpriseZoneUserViewModel
            {
                UserId = user.Id, Name = user.Name, Email = user.Email, Role = RoleLabel(user.Role),
                Status = user.Status, MeterCount = user.MeterCount
            }).ToList()
        };
    }
}