using System.ComponentModel.DataAnnotations;
using MDMS.Web.Services.ApiClients;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Pages.Portal.Enterprise;

[Authorize(Roles = "enterprise")]
public sealed class SettingsModel(PortalReadClient readApi, PhaseTwoApiClient api) : PortalPageModel(api)
{
    [BindProperty]
    public SettingsInput Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        var settings = (await readApi.ListAsync<PreviewSettings>("enterprise", "settings?scope=enterprise", ct)).FirstOrDefault();
        if (settings is null)
            return NotFound();

        Input = new SettingsInput
        {
            DataRetentionMonths = settings.DataRetentionMonths,
            AuditRetentionMonths = settings.AuditRetentionMonths,
            AutoLogoutMinutes = settings.AutoLogoutMinutes,
            PasswordResetExpiryMinutes = settings.PasswordResetExpiryMinutes,
            Timezone = settings.Timezone ?? "",
            Language = settings.Language ?? "en",
            Currency = settings.Currency ?? "INR",
            EmailNotifications = settings.EmailNotifications,
            SmsNotifications = settings.SmsNotifications
        };
        return Page();
    }

    public Task<IActionResult> OnPostAsync(CancellationToken ct) => ModelState.IsValid
        ? SubmitAsync(HttpMethod.Put, "settings/enterprise", Input, "Enterprise settings saved.", "/enterprise/settings", ct)
        : Task.FromResult<IActionResult>(Page());

    public sealed class SettingsInput
    {
        [Required, Range(1, 1200)]
        public int? DataRetentionMonths { get; set; }

        [Required, Range(1, 1200)]
        public int? AuditRetentionMonths { get; set; }

        [Required, Range(1, 1440)]
        public int? AutoLogoutMinutes { get; set; }

        [Required, Range(1, 120)]
        public int? PasswordResetExpiryMinutes { get; set; }

        [Required, StringLength(100)]
        public string Timezone { get; set; } = "";

        [Required, RegularExpression("en|hi")]
        public string Language { get; set; } = "en";

        [Required, RegularExpression("[A-Z]{3}")]
        public string Currency { get; set; } = "INR";

        public bool EmailNotifications { get; set; }
        public bool SmsNotifications { get; set; }
    }
}