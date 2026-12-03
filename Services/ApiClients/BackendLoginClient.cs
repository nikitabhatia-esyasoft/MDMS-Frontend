using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Services.ApiClients;

public sealed class BackendLoginClient(HttpClient http)
{
    public async Task<LoginAttempt> LoginAsync(string email, string password, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync("api/auth/login", new { email, password }, ct);
        switch (response.StatusCode)
        {
            case HttpStatusCode.Unauthorized:
                return new(null, "The email or password is incorrect. Check your details and try again.");
            case HttpStatusCode.Forbidden:
                return new(null, await ReadAccessErrorAsync(response, ct));
            case HttpStatusCode.TooManyRequests:
                return new(null, "Too many sign-in attempts. Wait a minute and try again.");
            case HttpStatusCode.BadRequest:
                return new(null, "Enter a valid email address and password.");
        }

        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<LoginResult>(ct);
        return login is null
            ? new(null, "The sign-in service returned an incomplete response. Try again shortly.")
            : new(login, null);
    }

    private static async Task<string> ReadAccessErrorAsync(HttpResponseMessage response, CancellationToken ct)
    {
        ProblemDetails? problem = null;
        try
        {
            problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(ct);
        }
        catch (JsonException)
        {
            // A proxy can return a non-JSON access-denied page.
        }

        return problem?.Detail switch
        {
            "Your account has been deactivated. Please contact your administrator." => problem.Detail,
            "No zone is assigned to this account." => "Your account has no assigned zone. Contact your administrator.",
            _ => "This account cannot sign in. Contact your administrator."
        };
    }
}

public sealed record LoginAttempt(LoginResult? Account, string? Error);
public sealed record LoginResult(string AccessToken, DateTime ExpiresAt, LoginUser User);
public sealed record LoginUser(string Id, string Name, string Role);
