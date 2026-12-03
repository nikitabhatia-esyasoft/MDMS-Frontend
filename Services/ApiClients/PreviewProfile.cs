using MDMS.Web.ViewModels.Account;

namespace MDMS.Web.Services.ApiClients;

public static class PreviewProfile
{
    public static async Task<ProfileSettingsViewModel> LoadAsync(
        PhaseOneApiClient api, string role, string roleName, string userId, CancellationToken ct)
    {
        var user = await api.FindAsync<PreviewUser>(role, "users", userId, ct);
        var settings = (await api.ListAsync<PreviewSettings>(role, "settings?scope=user", ct)).FirstOrDefault();
        return new ProfileSettingsViewModel
        {
            RoleName = roleName,
            FullName = user?.Name ?? "",
            Email = user?.Email ?? "",
            Phone = user?.Phone ?? "",
            AccountId = user?.Id ?? "",
            Notifications = new()
            {
                new() { Name = "Email", Enabled = settings?.EmailNotifications ?? false },
                new() { Name = "SMS", Enabled = settings?.SmsNotifications ?? false }
            }
        };
    }
}
