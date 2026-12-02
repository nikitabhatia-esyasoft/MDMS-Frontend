using System.Net.Http.Json;
using MDMS.Web.Services.Interfaces;
using MDMS.Web.ViewModels.Enterprise;

namespace MDMS.Web.Services.ApiClients;

public sealed class EnterpriseApiClient(HttpClient httpClient) : IEnterpriseApiClient
{
    public async Task<EnterpriseDashboardViewModel?> GetDashboardAsync()
    {
        using var response = await httpClient.GetAsync("api/dashboard/enterprise");
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<EnterpriseDashboardViewModel>();
    }
}
