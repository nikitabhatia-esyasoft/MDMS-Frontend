using MDMS.Web.ViewModels.Zone;

namespace MDMS.Web.Services.Interfaces;

public interface IZoneApiClient
{
    Task<ZoneDashboardViewModel?> GetDashboardAsync();
}