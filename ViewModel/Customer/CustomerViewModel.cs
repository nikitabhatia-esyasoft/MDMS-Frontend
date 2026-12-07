namespace MDMS.Web.ViewModels.Customer;

public class CustomerViewModel
{
    public string Id { get; set; } = "";

    public string CustomerId { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string Status { get; set; } = "Active";

    public int MeterCount { get; set; }

    public List<CustomerMeterViewModel> Meters { get; set; } = new();
}

public class CustomerMeterViewModel
{
    public string MeterId { get; set; } = "";

    public string MeterNumber { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public decimal LastReadingKwh { get; set; }
}
