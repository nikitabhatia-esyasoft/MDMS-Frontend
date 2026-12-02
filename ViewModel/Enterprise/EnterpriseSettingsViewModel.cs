namespace MDMS.Web.ViewModels.Enterprise;

public sealed class EnterpriseSettingsViewModel
{
    public int DataRetentionMonths { get; set; }
    public int AutoLogoutMinutes { get; set; }
    public int AuditLogRetentionDays { get; set; }
    public string TimeZoneId { get; set; } = string.Empty;
    public string TimeZoneName { get; set; } = string.Empty;
    public string DefaultLanguage { get; set; } = string.Empty;
    public string CurrencyCode { get; set; } = string.Empty;
    public string CurrencyName { get; set; } = string.Empty;
    public bool EmailNotifications { get; set; }
    public bool SmsNotifications { get; set; }
    public bool DashboardNotifications { get; set; }
    public bool IsPreviewData { get; set; } = true;
}
