using MDMS.Web.ViewModels.Zone;

namespace MDMS.Web.Services.Interfaces;

public interface IZoneAlertApiClient
{
    Task<List<ZoneAlertViewModel>> GetAlertsAsync(string? severity, string? status);
}
