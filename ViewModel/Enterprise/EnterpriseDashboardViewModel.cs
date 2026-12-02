namespace MDMS.Web.ViewModels.Enterprise;

public sealed class EnterpriseDashboardViewModel
{
    public int TotalZones { get; set; }
    public int TotalMeters { get; set; }
    public int CriticalAlerts { get; set; }
    public bool IsPreviewData { get; set; }
    public List<ZoneConsumptionViewModel> ConsumptionByZone { get; set; } = new();
    public List<EnterpriseCriticalAlertViewModel> RecentCriticalAlerts { get; set; } = new();
}

public sealed class ZoneConsumptionViewModel
{
    public string ZoneName { get; set; } = string.Empty;
    public decimal AverageConsumptionKwh { get; set; }
}

public sealed class EnterpriseCriticalAlertViewModel
{
    public string AlertId { get; set; } = string.Empty;
    public string ZoneName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
