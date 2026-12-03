using System.ComponentModel.DataAnnotations;

namespace MDMS.Web.ViewModels.Enterprise;

public sealed class ZoneManagementViewModel
{
    public List<EnterpriseZoneViewModel> Zones { get; set; } = new();
    public string? Search { get; set; }
    public string? Status { get; set; }
    public int TotalCount { get; set; }
    public bool IsPreviewData { get; set; } = true;
    public string? FeedbackMessage { get; set; }
    public AddZoneViewModel NewZone { get; set; } = new();
    public List<string> AdminOptions { get; set; } = new();
}

public sealed class EnterpriseZoneViewModel
{
    public string Id { get; set; } = "";
    public string ZoneId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string AssignedAdmin { get; set; } = string.Empty;
    public int MeterCount { get; set; }
    public string Status { get; set; } = "Active";
    public string Location { get; set; } = string.Empty;
    public string Pincode { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public sealed class EnterpriseZoneDetailsViewModel
{
    public EnterpriseZoneViewModel Zone { get; set; } = new();
    public int ActiveMeters { get; set; }
    public int TotalUsers { get; set; }
    public int ActiveUsers { get; set; }
    public bool IsPreviewData { get; set; } = true;
    public List<EnterpriseZoneMeterViewModel> Meters { get; set; } = new();
    public List<EnterpriseZoneUserViewModel> Users { get; set; } = new();
}

public sealed class EnterpriseZoneMeterViewModel
{
    public string MeterId { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public decimal LastReadingKwh { get; set; }
    public DateTime LastReadingAt { get; set; }
}

public sealed class EnterpriseZoneUserViewModel
{
    public string UserId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public int MeterCount { get; set; }
    public string Status { get; set; } = string.Empty;
}

public sealed class AddZoneViewModel
{
    [Required(ErrorMessage = "Enter a zone name.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Zone name must be between 2 and 80 characters.")]
    [Display(Name = "Zone name")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Select an assigned admin.")]
    [Display(Name = "Assigned admin")]
    public string AssignedAdmin { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a location.")]
    [StringLength(120)]
    public string Location { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a six-digit pincode.")]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "Pincode must contain exactly 6 digits.")]
    public string Pincode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a description.")]
    [StringLength(300, MinimumLength = 8, ErrorMessage = "Description must be between 8 and 300 characters.")]
    public string Description { get; set; } = string.Empty;
}
