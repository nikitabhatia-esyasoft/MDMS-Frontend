namespace MDMS.Web.ViewModels.Enterprise;

public sealed class EnterpriseReportsViewModel
{
    public string Period { get; set; } = "Month";
    public string CurrentPeriodLabel { get; set; } = "Current month";
    public string PreviousPeriodLabel { get; set; } = "Previous month";
    public List<string> PeriodOptions { get; set; } = new();
    public List<EnterpriseZoneConsumptionComparisonViewModel> ZoneComparisons { get; set; } = new();
    public bool IsPreviewData { get; set; } = true;
    public decimal CurrentTotalKwh => ZoneComparisons.Sum(zone => zone.CurrentKwh);
    public decimal PreviousTotalKwh => ZoneComparisons.Sum(zone => zone.PreviousKwh);
    public decimal ChangePercent => PreviousTotalKwh == 0 ? 0 : (CurrentTotalKwh - PreviousTotalKwh) / PreviousTotalKwh * 100m;
}

public sealed class EnterpriseZoneConsumptionComparisonViewModel
{
    public string ZoneName { get; set; } = string.Empty;
    public decimal CurrentKwh { get; set; }
    public decimal PreviousKwh { get; set; }
    public decimal ChangeKwh => CurrentKwh - PreviousKwh;
    public decimal ChangePercent => PreviousKwh == 0 ? 0 : (CurrentKwh - PreviousKwh) / PreviousKwh * 100m;
}
