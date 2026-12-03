using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Authentication;
using System.Net.Http.Json;

namespace MDMS.Web.Services.ApiClients;

public sealed class PhaseOneApiClient(HttpClient httpClient, IHttpContextAccessor context)
{
    public async Task<T[]> ListAsync<T>(string role, string resource, CancellationToken ct)
        => await GetAsync<T[]>(role, resource, ct) ?? [];

    public async Task<T?> GetAsync<T>(string role, string resource, CancellationToken ct)
    {
        using var response = await SendAsync(role, resource, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(ct);
    }

    private async Task<HttpResponseMessage> SendAsync(string role, string resource, CancellationToken ct)
    {
        var requestContext = context.HttpContext ?? throw new InvalidOperationException("Missing request context.");
        if (!requestContext.User.IsInRole(role))
            throw new HttpRequestException("Access denied.", null, HttpStatusCode.Forbidden);

        var token = await requestContext.GetTokenAsync("access_token");
        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/portal/{resource}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await httpClient.SendAsync(request, ct);
    }

    public async Task<T?> FindAsync<T>(string role, string resource, string id, CancellationToken ct)
    {
        using var response = await SendAsync(role, $"{resource}/{Uri.EscapeDataString(id)}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return default;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(ct);
    }
}

public sealed record PreviewUser(string Id, string Name, string Email, string Phone, string Role, string? ZoneId, string Status, int MeterCount);
public sealed record PreviewZone(string Id, string Name, string AdminName, string Location, string Pincode, string Description, string Status, int TotalMeters, int ActiveMeters);
public sealed record PreviewMeter(string Id, string OwnerId, string OwnerName, string ZoneId, string ZoneName, string Address, string Status, DateOnly InstalledDate, string TariffCategory, decimal TariffRate, decimal LastReading, DateTime? LastSynced);
public sealed record PreviewBill(string Id, string MeterId, string Month, DateOnly GeneratedDate, DateOnly DueDate, decimal Consumption, decimal Amount, string Status, DateOnly? PaidDate);
public sealed record PreviewBillDay(DateOnly Date, decimal Reading, decimal Consumption, decimal Cost, string Notes);
public sealed record PreviewReading(DateTime Timestamp, decimal Consumption, decimal? Reading);
public sealed record PreviewNotification(string Title, string Message, string Type, DateTime CreatedAt, bool Read);
public sealed record PreviewSettings(string Scope, bool EmailNotifications, bool SmsNotifications, decimal? HighConsumptionThreshold, decimal? LowConsumptionThreshold, int? AbnormalReadingFrequency, int? InactiveMeterDays, int? DataRetentionMonths, int? AuditRetentionMonths, int? AutoLogoutMinutes, string? Timezone, string? Language, string? Currency);

public sealed record PreviewAlert(string Id, string ZoneName, string? MeterId, string Title, string Message, string Severity, string Status, DateTime CreatedAt);
public sealed record PreviewAuditLog(string Id, DateTime Timestamp, string UserName, string Action, string Resource, string Status);
public sealed record PreviewDailyUsage(DateTime Date, string ZoneId, decimal Usage, int Count);

public sealed record PreviewUserStatus(int Active, int Deactivated);
