namespace MDMS.Web.ViewModels.Meter;

public class MeterViewModel
{
    public int Id { get; set; }

    public string SerialNumber { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public DateTime InstallationDate { get; set; }

    public bool IsActive { get; set; }

    public decimal CurrentReading { get; set; }
}