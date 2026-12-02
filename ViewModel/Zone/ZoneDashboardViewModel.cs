namespace MDMS.Web.ViewModels.Zone;

public class ZoneDashboardViewModel
{
    public string ZoneName { get; set; } = string.Empty;

    public int ActiveMeters { get; set; }

    public decimal AverageUsageKwh { get; set; }

    public decimal MonthlyUsageKwh { get; set; }

    public int PendingAlerts { get; set; }

    public bool IsPreviewData { get; set; }

    public List<UsageSeriesViewModel> WeeklyUsage { get; set; } = new();

    public List<UsageSeriesViewModel> MonthlyUsage { get; set; } = new();

    public List<RecentAlertViewModel> RecentAlerts { get; set; } = new();
}

public class UsageSeriesViewModel
{
    public string Label { get; set; } = string.Empty;

    public decimal UsageKwh { get; set; }
}

public class RecentAlertViewModel
{
    public string MeterSerialNumber { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public string Severity { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
