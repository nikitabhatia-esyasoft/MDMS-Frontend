using System.Globalization;
using System.Net.Http.Json;
using MDMS.Web.Services.Interfaces;
using MDMS.Web.ViewModels.Zone;

namespace MDMS.Web.Services.ApiClients;

public class ZoneReportApiClient : IZoneReportApiClient
{
    private readonly HttpClient _httpClient;

    public ZoneReportApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<ZoneReportViewModel?> GetConsumptionReportAsync(DateTime startDate, DateTime endDate, int? meterId)
    {
        var query = $"startDate={Uri.EscapeDataString(startDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))}" +
                    $"&endDate={Uri.EscapeDataString(endDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))}";
        if (meterId.HasValue)
            query += $"&meterId={meterId.Value}";

        return await _httpClient.GetFromJsonAsync<ZoneReportViewModel>($"api/zone/reports/consumption?{query}");
    }
}
