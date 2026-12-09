using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Services.ApiClients;

public sealed class PhaseTwoApiClient(HttpClient http, IHttpContextAccessor accessor)
{
    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string route, object? payload, CancellationToken ct, string? idempotencyKey = null)
    {
        var context = accessor.HttpContext ?? throw new InvalidOperationException("Missing HTTP context.");
        var token = await context.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
            return new HttpResponseMessage(System.Net.HttpStatusCode.Unauthorized);

        using var request = new HttpRequestMessage(method, "api/" + route);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (idempotencyKey is not null)
            request.Headers.Add("Idempotency-Key", idempotencyKey);
        if (payload is not null)
            request.Content = JsonContent.Create(payload);

        return await http.SendAsync(request, ct);
    }

    private static readonly object PermissionsKey = new();

    public async Task<IReadOnlySet<string>> GetPermissionsAsync(CancellationToken ct)
    {
        var context = accessor.HttpContext ?? throw new InvalidOperationException("Missing HTTP context.");
        if (context.Items.TryGetValue(PermissionsKey, out var cached) && cached is IReadOnlySet<string> permissions)
            return permissions;

        IReadOnlySet<string> result = new HashSet<string>(StringComparer.Ordinal);
        try
        {
            using var response = await SendAsync(HttpMethod.Get, "permissions/me", null, ct);
            if (response.IsSuccessStatusCode)
            {
                var grants = await response.Content.ReadFromJsonAsync<PermissionResponse>(ct);
                result = (grants?.Permissions ?? []).ToHashSet(StringComparer.Ordinal);
            }
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException ||
            exception is OperationCanceledException && !ct.IsCancellationRequested)
        {
            // Hide permission-dependent controls until the backend is available.
        }

        context.Items[PermissionsKey] = result;
        return result;
    }

    private sealed record PermissionResponse(string[] Permissions);

    public static async Task<string> ReadErrorAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(ct);
            return problem?.Errors.Values.SelectMany(errors => errors).FirstOrDefault()
                ?? problem?.Detail ?? problem?.Title ?? "The request could not be completed.";
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            return "The request could not be completed.";
        }
    }
}