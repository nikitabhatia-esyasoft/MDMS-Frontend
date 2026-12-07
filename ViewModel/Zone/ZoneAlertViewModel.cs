namespace MDMS.Web.ViewModels.Zone;

public class ZoneAlertViewModel
{
    public string AlertId { get; set; } = string.Empty;

    public string MeterId { get; set; } = "";

    public string MeterNumber { get; set; } = string.Empty;

    public string CustomerName { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Severity { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
