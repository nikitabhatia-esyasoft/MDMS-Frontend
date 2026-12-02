using System.Net.Http.Json;
using MDMS.Web.Services.Interfaces;
using MDMS.Web.ViewModels.Zone;

namespace MDMS.Web.Services.ApiClients;

public class ZoneSettingsApiClient : IZoneSettingsApiClient
{
    private readonly HttpClient _httpClient;

    public ZoneSettingsApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<ZoneSettingsViewModel?> GetZoneSettingsAsync()
    {
        return await _httpClient.GetFromJsonAsync<ZoneSettingsViewModel>("api/settings/zone");
    }
}
