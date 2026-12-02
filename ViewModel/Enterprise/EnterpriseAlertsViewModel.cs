namespace MDMS.Web.ViewModels.Enterprise;

public sealed class EnterpriseAlertsViewModel
{
    public List<EnterpriseAlertViewModel> Alerts { get; set; } = new();
    public List<string> ZoneOptions { get; set; } = new();
    public string? Severity { get; set; }
    public string? Status { get; set; }
    public string? Zone { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 8;
    public int TotalCount { get; set; }
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
    public int OpenCount { get; set; }
    public int CriticalCount { get; set; }
    public int ResolvedCount { get; set; }
    public bool IsPreviewData { get; set; } = true;
}

public sealed class EnterpriseAlertViewModel
{
    public string AlertId { get; set; } = string.Empty;
    public string ZoneName { get; set; } = string.Empty;
    public string MeterNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
