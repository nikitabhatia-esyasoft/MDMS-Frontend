namespace MDMS.Web.ViewModels.Enterprise;

public sealed class EnterpriseMeterManagementViewModel
{
    public List<EnterpriseMeterViewModel> Meters { get; set; } = new();
    public List<string> ZoneOptions { get; set; } = new();
    public List<ZoneConsumptionViewModel> ConsumptionByZone { get; set; } = new();
    public string? Search { get; set; }
    public string? Status { get; set; }
    public string? Zone { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 8;
    public int TotalCount { get; set; }
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
    public int ActiveCount { get; set; }
    public bool IsPreviewData { get; set; } = true;
}

public sealed class EnterpriseMeterViewModel
{
    public int Id { get; set; }
    public string SerialNumber { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public string ZoneName { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string TariffCategory { get; set; } = string.Empty;
    public DateTime InstallationDate { get; set; }
    public DateTime LastReadingAt { get; set; }
    public decimal CurrentReading { get; set; }
}
