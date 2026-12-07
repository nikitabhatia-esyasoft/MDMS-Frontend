using System.Net;
using Microsoft.AspNetCore.WebUtilities;

namespace MDMS.Web.Services.ApiClients;

public sealed class PortalReadClient(PhaseTwoApiClient api, IHttpContextAccessor accessor)
{
    public async Task<T[]> ListAsync<T>(string role, string route, CancellationToken ct)
    {
        EnsureRole(role);
        var rows = new List<T>();
        for (var page = 1; ; page++)
        {
            var pageRoute = QueryHelpers.AddQueryString(route, new Dictionary<string, string?>
            {
                ["_page"] = page.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["_per_page"] = "100"
            });
            var result = await GetAsync<ReadPage<T>>(role, pageRoute, ct);
            if (result?.Data is not { Length: > 0 } data)
                break;

            rows.AddRange(data);
            if (page >= result.Pages)
                break;
        }
        return rows.ToArray();
    }

    public Task<T?> GetAsync<T>(string role, string route, CancellationToken ct) =>
        RequestAsync<T>(role, HttpMethod.Get, route, null, ct);

    public Task<T?> PostAsync<T>(string role, string route, object payload, CancellationToken ct) =>
        RequestAsync<T>(role, HttpMethod.Post, route, payload, ct);

    private async Task<T?> RequestAsync<T>(string role, HttpMethod method, string route, object? payload, CancellationToken ct)
    {
        EnsureRole(role);
        using var response = await api.SendAsync(method, route, payload, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(ct);
    }

    public async Task<T?> FindAsync<T>(string role, string resource, string id, CancellationToken ct)
    {
        EnsureRole(role);
        using var response = await api.SendAsync(HttpMethod.Get, resource + "/" + Uri.EscapeDataString(id), null, ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return default;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(ct);
    }

    private void EnsureRole(string role)
    {
        if (accessor.HttpContext?.User.IsInRole(role) != true)
            throw new HttpRequestException("Access denied.", null, HttpStatusCode.Forbidden);
    }

    private sealed record ReadPage<T>(T[] Data, int Pages);
}

public sealed record ConsumptionPoint(string Label, decimal Units, int ReadingCount, decimal? PreviousUnits, int PreviousReadingCount);
public sealed record ZoneConsumption(string ZoneId, string ZoneName, decimal Current, decimal? Previous, int ReadingCount, int PreviousReadingCount);
public sealed record ConsumptionAnalytics(DateOnly ReferenceDate, DateOnly From, DateOnly To, ConsumptionPoint[] Points, ZoneConsumption[] Zones);
public sealed record ConsumptionReport(string ZoneId, decimal TotalConsumption, ReportDay[] Days);
public sealed record ReportDay(DateOnly Date, decimal Units, int ReadingCount);
public sealed record AdminDashboardStats(int TotalZones, int TotalMeters, int ActiveMeters, int OpenAlerts, int CriticalAlerts, int ActiveZones, int TotalUsers, int ActiveUsers, int TotalCustomers, int ActiveCustomers);
public sealed record DashboardBill(decimal Consumption, decimal Amount, DateOnly DueDate, DateOnly? PaidDate);
public sealed record CustomerDashboardStats(DashboardBill? LatestBill, decimal Outstanding, DashboardBill? LastPayment);
public sealed record UserStatusSnapshot(int Year, int Active, int Deactivated);