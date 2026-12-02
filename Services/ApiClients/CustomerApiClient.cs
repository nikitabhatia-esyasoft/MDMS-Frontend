using System.Net.Http.Json;
using MDMS.Web.Services.Interfaces;
using MDMS.Web.ViewModels.Customer;

namespace MDMS.Web.Services.ApiClients;

public class CustomerApiClient : ICustomerApiClient
{
    private readonly HttpClient _httpClient;

    public CustomerApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<List<CustomerViewModel>> GetCustomersAsync(string? search)
    {
        var url = "api/zone/customers";
        if (!string.IsNullOrWhiteSpace(search))
            url += $"?search={Uri.EscapeDataString(search)}";

        return await _httpClient.GetFromJsonAsync<List<CustomerViewModel>>(url)
               ?? new List<CustomerViewModel>();
    }

    public async Task<CustomerViewModel?> GetCustomerByIdAsync(int id)
    {
        return await _httpClient.GetFromJsonAsync<CustomerViewModel>($"api/zone/customers/{id}");
    }
}
