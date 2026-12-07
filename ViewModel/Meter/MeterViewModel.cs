namespace MDMS.Web.ViewModels.Meter;

public class MeterViewModel
{
    public string Id { get; set; } = "";

    public string SerialNumber { get; set; } = string.Empty;

    public string OwnerName { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public string TariffCategory { get; set; } = string.Empty;

    public DateTime InstallationDate { get; set; }

    public bool IsActive { get; set; }

    public decimal CurrentReading { get; set; }

    public List<MeterReadingViewModel> RecentReadings { get; set; } = new();
}

public class MeterReadingViewModel
{
    public DateTime ReadAt { get; set; }

    public decimal ReadingKwh { get; set; }

    public decimal ConsumptionKwh { get; set; }

    public string Note { get; set; } = string.Empty;
}
