namespace MDMS.Web.ViewModels.Customer;

public class CustomerManagementViewModel
{
    public List<CustomerViewModel> Customers { get; set; } = new();

    public string? Search { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 10;

    public int TotalCount { get; set; }

    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));

    public bool IsPreviewData { get; set; }
}
