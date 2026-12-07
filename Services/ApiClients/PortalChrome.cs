using System.Net;

namespace MDMS.Web.Services.ApiClients;

public sealed class PortalChrome(PhaseTwoApiClient api)
{
    public async Task<PortalPreferences> GetPreferencesAsync(CancellationToken ct) =>
        await ReadOptionalAsync<PortalPreferences>("profile/preferences", ct) ?? new("system", "en");

    public async Task<int> GetUnreadCountAsync(CancellationToken ct) =>
        (await ReadOptionalAsync<UnreadNotifications>("notifications/unread-count", ct))?.UnreadCount ?? 0;

    public async Task<PreviewNotification[]> GetRecentNotificationsAsync(CancellationToken ct) =>
        (await ReadOptionalAsync<NotificationPage>("notifications?_page=1&_per_page=5&_sort=-createdAt", ct))?.Data ?? [];

    private async Task<T?> ReadOptionalAsync<T>(string route, CancellationToken ct)
    {
        try
        {
            using var response = await api.SendAsync(HttpMethod.Get, route, null, ct);
            if (response.StatusCode == HttpStatusCode.Unauthorized)
                response.EnsureSuccessStatusCode();

            return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<T>(ct) : default;
        }
        catch (HttpRequestException exception) when (exception.StatusCode != HttpStatusCode.Unauthorized)
        {
            return default;
        }
    }

    public sealed record PortalPreferences(string Theme, string Language);
    private sealed record UnreadNotifications(int UnreadCount);
    private sealed record NotificationPage(PreviewNotification[] Data);
}