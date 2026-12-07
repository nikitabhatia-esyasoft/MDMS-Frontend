namespace MDMS.Web.ViewModels.Zone;

public class ZoneReportViewModel
{
    public string ZoneName { get; set; } = string.Empty;

    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }

    public string[] MeterIds { get; set; } = [];

    public string? FilterMessage { get; set; }

    public decimal TotalUsageKwh { get; set; }

    public decimal AverageDailyUsageKwh { get; set; }

    public int ReadingCount { get; set; }

    public bool IsPreviewData { get; set; }

    public List<ReportMeterOptionViewModel> MeterOptions { get; set; } = new();

    public List<UsageTrendPointViewModel> Trend { get; set; } = new();

    public List<DailyUsageSummaryViewModel> Summary { get; set; } = new();
}

public class ReportMeterOptionViewModel
{
    public string Id { get; set; } = "";

    public string MeterNumber { get; set; } = string.Empty;
}

public class UsageTrendPointViewModel
{
    public string Label { get; set; } = string.Empty;

    public decimal UsageKwh { get; set; }
}

public class DailyUsageSummaryViewModel
{
    public DateTime Date { get; set; }

    public decimal UsageKwh { get; set; }

    public decimal AverageUsageKwh { get; set; }

    public int ReadingCount { get; set; }

    public decimal ChangePercent { get; set; }
}
