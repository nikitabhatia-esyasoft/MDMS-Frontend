namespace MDMS.Web.ViewModels.Zone;

public class ZoneAlertsViewModel
{
    public List<ZoneAlertViewModel> Alerts { get; set; } = new();

    public string? Severity { get; set; }

    public string? Status { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 8;

    public int TotalCount { get; set; }

    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));

    public int OpenCount { get; set; }

    public int CriticalCount { get; set; }

    public int ResolvedCount { get; set; }

    public bool IsPreviewData { get; set; }
}
