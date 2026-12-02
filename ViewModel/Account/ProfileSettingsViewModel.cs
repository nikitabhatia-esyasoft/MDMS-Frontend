namespace MDMS.Web.ViewModels.Account;

public sealed class ProfileSettingsViewModel
{
    public string RoleName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string AccountId { get; set; } = string.Empty;
    public string ServiceAddress { get; set; } = string.Empty;
    public string LastPasswordUpdated { get; set; } = "12 February 2025";
    public List<ProfileNotificationViewModel> Notifications { get; set; } = new();
}

public sealed class ProfileNotificationViewModel
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool Enabled { get; set; }
}
