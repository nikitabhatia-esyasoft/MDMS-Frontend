namespace MDMS.Web.ViewModels.Enterprise;

public sealed class EnterpriseAuditLogsViewModel
{
    public List<EnterpriseAuditLogViewModel> Logs { get; set; } = new();
    public List<string> UserOptions { get; set; } = new();
    public string? User { get; set; }
    public string? Status { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int TotalCount { get; set; }
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
    public int SuccessCount { get; set; }
    public int FailedCount { get; set; }
    public string? FilterMessage { get; set; }
    public bool IsPreviewData { get; set; } = true;
}

public sealed class EnterpriseAuditLogViewModel
{
    public string LogId { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string UserRole { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Resource { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}
