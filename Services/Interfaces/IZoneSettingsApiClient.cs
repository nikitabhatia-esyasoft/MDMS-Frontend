using MDMS.Web.ViewModels.Zone;

namespace MDMS.Web.Services.Interfaces;

public interface IZoneSettingsApiClient
{
    Task<ZoneSettingsViewModel?> GetZoneSettingsAsync();
}
