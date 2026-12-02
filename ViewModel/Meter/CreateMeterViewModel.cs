using System.ComponentModel.DataAnnotations;

namespace MDMS.Web.ViewModels.Meter;

public class CreateMeterViewModel
{
    [Required]
    [StringLength(50)]
    public string SerialNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(120)]
    public string OwnerName { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string Location { get; set; } = string.Empty;

    [Required]
    [StringLength(60)]
    public string TariffCategory { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Date)]
    public DateTime? InstallationDate { get; set; }

    public bool IsActive { get; set; } = true;

    [Range(0, double.MaxValue)]
    public decimal CurrentReading { get; set; }
}
