using System.ComponentModel.DataAnnotations;

namespace MDMS.Web.ViewModels.Meter;

public class EditMeterViewModel
{
    public int Id { get; set; }

    [Required]
    [StringLength(50)]
    public string SerialNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string Location { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Date)]
    public DateTime InstallationDate { get; set; }

    public bool IsActive { get; set; }

    [Range(0, double.MaxValue)]
    public decimal CurrentReading { get; set; }
}