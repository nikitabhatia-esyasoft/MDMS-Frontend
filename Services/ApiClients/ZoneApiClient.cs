using System.Net.Http.Json;
using MDMS.Web.Services.Interfaces;
using MDMS.Web.ViewModels.Zone;

namespace MDMS.Web.Services.ApiClients;

public class ZoneApiClient : IZoneApiClient
{
    private readonly HttpClient _httpClient;

    public ZoneApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<ZoneDashboardViewModel?> GetDashboardAsync()
    {
        var response = await _httpClient.GetAsync("api/zone/dashboard");

        response.EnsureSuccessStatusCode();

        return await response.Content
            .ReadFromJsonAsync<ZoneDashboardViewModel>();
    }
}