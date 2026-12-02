namespace MDMS.Web.ViewModels.Utility;

public sealed class EmptyStateViewModel
{
    public string Icon { get; set; } = "bi-inbox";
    public string Title { get; set; } = "Nothing to show yet";
    public string Description { get; set; } = "There are no records to display.";
    public string? ActionText { get; set; }
    public string? ActionUrl { get; set; }
}
