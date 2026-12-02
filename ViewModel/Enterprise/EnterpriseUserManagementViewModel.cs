namespace MDMS.Web.ViewModels.Enterprise;

public sealed class EnterpriseUserManagementViewModel
{
    public List<EnterpriseUserViewModel> Admins { get; set; } = new();
    public List<EnterpriseUserViewModel> Consumers { get; set; } = new();
    public List<int> YearOptions { get; set; } = new();
    public int SelectedYear { get; set; }
    public int ActiveUsers { get; set; }
    public int DeactivatedUsers { get; set; }
    public bool IsPreviewData { get; set; } = true;
}

public sealed class EnterpriseUserViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Zone { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
}
