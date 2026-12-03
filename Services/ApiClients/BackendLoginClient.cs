using System.Net.Http.Json;

namespace MDMS.Web.Services.ApiClients;

public sealed class BackendLoginClient(HttpClient http)
{
    public async Task<LoginResult?> LoginAsync(string email, string password, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync("api/auth/login", new { email, password }, ct);
        if (response.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<LoginResult>(ct);
    }
}

public sealed record LoginResult(string AccessToken, DateTime ExpiresAt, LoginUser User);
public sealed record LoginUser(string Id, string Name, string Role);
