using System.Net.Http.Json;
using MDMS.Web.Services.Interfaces;
using MDMS.Web.ViewModels.Zone;

namespace MDMS.Web.Services.ApiClients;

public class ZoneAlertApiClient : IZoneAlertApiClient
{
    private readonly HttpClient _httpClient;

    public ZoneAlertApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<List<ZoneAlertViewModel>> GetAlertsAsync(string? severity, string? status)
    {
        var query = new List<string>();
        if (!string.IsNullOrWhiteSpace(severity))
            query.Add($"severity={Uri.EscapeDataString(severity)}");
        if (!string.IsNullOrWhiteSpace(status))
            query.Add($"status={Uri.EscapeDataString(status)}");

        var url = "api/zone/alerts";
        if (query.Count > 0)
            url += "?" + string.Join("&", query);

        return await _httpClient.GetFromJsonAsync<List<ZoneAlertViewModel>>(url)
               ?? new List<ZoneAlertViewModel>();
    }
}
