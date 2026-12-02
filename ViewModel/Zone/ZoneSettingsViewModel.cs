using System.ComponentModel.DataAnnotations;

namespace MDMS.Web.ViewModels.Zone;

public class ZoneSettingsViewModel : IValidatableObject
{
    [Range(typeof(decimal), "0.1", "1000000", ErrorMessage = "Enter a high consumption threshold greater than zero.")]
    public decimal HighConsumptionThresholdKwh { get; set; }

    [Range(typeof(decimal), "0", "999999", ErrorMessage = "Enter a valid low consumption threshold.")]
    public decimal LowConsumptionThresholdKwh { get; set; }

    [Range(1, 60, ErrorMessage = "Choose a frequency between 1 and 60 readings per hour.")]
    public int MaxReadingsPerHour { get; set; }

    [Range(1, 720, ErrorMessage = "Choose an inactive duration between 1 and 720 hours.")]
    public int InactiveMeterDurationHours { get; set; }

    public bool EmailNotifications { get; set; }

    public bool SmsNotifications { get; set; }

    public bool DashboardNotifications { get; set; }

    public bool IsPreviewData { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (HighConsumptionThresholdKwh <= LowConsumptionThresholdKwh)
        {
            yield return new ValidationResult(
                "The high consumption threshold must be greater than the low consumption threshold.");
        }
    }
}
