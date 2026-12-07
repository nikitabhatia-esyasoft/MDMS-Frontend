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

    public Task<string?> RequestPasswordResetAsync(string email, CancellationToken ct) =>
        SubmitRecoveryAsync("api/auth/forgot-password", new { email = email.Trim(), useRazorPages = true },
            "The reset email could not be requested. Try again shortly.", ct);

    public Task<string?> ResetPasswordAsync(string token, string password, string confirmPassword, CancellationToken ct) =>
        SubmitRecoveryAsync("api/auth/reset-password", new { token, password, confirmPassword },
            "The password could not be reset. Check your password or request a new link.", ct);

    public Task<string?> ChangePasswordAsync(string token, string currentPassword, string newPassword, string confirmPassword, CancellationToken ct) =>
        SubmitRecoveryAsync("api/profile/password", new { currentPassword, newPassword, confirmPassword },
            "The password could not be changed. Check your current password and try again.", ct, token);

    private async Task<string?> SubmitRecoveryAsync(string route, object payload, string validationError, CancellationToken ct, string? token = null)
    {
        const string unavailable = "The password recovery service is temporarily unavailable. Try again shortly.";
        try
        {
            using var request = new HttpRequestMessage(token is null ? HttpMethod.Post : HttpMethod.Put, route)
            {
                Content = JsonContent.Create(payload)
            };
            if (token is not null)
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            using var response = await http.SendAsync(request, ct);
            if (response.IsSuccessStatusCode)
                return null;

            return response.StatusCode switch
            {
                HttpStatusCode.TooManyRequests => "Too many requests. Wait a minute and try again.",
                HttpStatusCode.BadRequest or HttpStatusCode.NotFound or HttpStatusCode.UnprocessableEntity => validationError,
                _ => unavailable
            };
        }
        catch (HttpRequestException)
        {
            return unavailable;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return unavailable;
        }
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
public sealed record LoginUser(string Id, string Name, string Role, bool MustChangePassword);
