namespace MDMS.Web.ViewModels.Meter;

public class MeterManagementViewModel
{
    public List<MeterViewModel> Meters { get; set; } = new();

    public string? Search { get; set; }

    public string? Status { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 8;

    public int TotalCount { get; set; }

    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));

    public bool IsPreviewData { get; set; }
}
