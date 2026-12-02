using System.Net.Http.Json;
using MDMS.Web.Services.Interfaces;
using MDMS.Web.ViewModels.Meter;

namespace MDMS.Web.Services.ApiClients;

public class MeterApiClient : IMeterApiClient
{
    private readonly HttpClient _httpClient;

    public MeterApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<List<MeterViewModel>> GetMetersAsync(
        string? search,
        string? status)
    {
        var query = new List<string>();

        if (!string.IsNullOrWhiteSpace(search))
            query.Add($"search={Uri.EscapeDataString(search)}");

        if (!string.IsNullOrWhiteSpace(status))
            query.Add($"status={Uri.EscapeDataString(status)}");

        var url = "api/zone/meters";

        if (query.Count > 0)
            url += "?" + string.Join("&", query);

        return await _httpClient.GetFromJsonAsync<List<MeterViewModel>>(url)
               ?? new List<MeterViewModel>();
    }

    public async Task<MeterViewModel?> GetMeterByIdAsync(int id)
    {
        return await _httpClient.GetFromJsonAsync<MeterViewModel>(
            $"api/zone/meters/{id}");
    }

    public async Task<bool> CreateMeterAsync(CreateMeterViewModel model)
    {
        var response = await _httpClient.PostAsJsonAsync(
            "api/zone/meters", model);

        return response.IsSuccessStatusCode;
    }

    public async Task<bool> UpdateMeterAsync(
        int id,
        EditMeterViewModel model)
    {
        var response = await _httpClient.PutAsJsonAsync(
            $"api/zone/meters/{id}", model);

        return response.IsSuccessStatusCode;
    }

    public async Task<bool> DeleteMeterAsync(int id)
    {
        var response = await _httpClient.DeleteAsync(
            $"api/zone/meters/{id}");

        return response.IsSuccessStatusCode;
    }
}