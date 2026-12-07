using Microsoft.AspNetCore.Mvc;
using MDMS.Web.Services.ApiClients;
using MDMS.Web.ViewModels.Zone;
using Microsoft.AspNetCore.Authorization;

namespace MDMS.Web.Pages.Portal.Zone;

[Authorize(Roles = "zone")]
public sealed class SettingsModel(PortalReadClient api, PhaseTwoApiClient writeApi) : ZonePageModel(api)
{
    [BindProperty]
    public MDMS.Web.ViewModels.Zone.ZoneSettingsViewModel Data { get; set; } = default!;

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        ViewData["ZoneName"] = (await ReadApi.ListAsync<PreviewZone>(Role, "zones", ct)).FirstOrDefault()?.Name;
        var settings = (await ReadApi.ListAsync<PreviewSettings>(Role, "settings?scope=zone", ct)).FirstOrDefault();
        if (settings is null)
            return NotFound();

        return Render(new ZoneSettingsViewModel
        {
            HighConsumptionThresholdKwh = settings.HighConsumptionThreshold ?? 0,
            LowConsumptionThresholdKwh = settings.LowConsumptionThreshold ?? 0,
            MaxReadingsPerHour = settings.AbnormalReadingFrequency ?? 0,
            InactiveMeterDays = settings.InactiveMeterDays ?? 0,
            EmailNotifications = settings.EmailNotifications, SmsNotifications = settings.SmsNotifications
        });
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return Page();
        using var response = await writeApi.SendAsync(HttpMethod.Put, "settings/zone", new
        {
            highConsumptionThreshold = Data.HighConsumptionThresholdKwh,
            lowConsumptionThreshold = Data.LowConsumptionThresholdKwh,
            abnormalReadingFrequency = Data.MaxReadingsPerHour,
            inactiveMeterDays = Data.InactiveMeterDays,
            Data.EmailNotifications,
            Data.SmsNotifications
        }, ct);
        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            response.EnsureSuccessStatusCode();
        if (!response.IsSuccessStatusCode)
        {
            ModelState.AddModelError(string.Empty, await PhaseTwoApiClient.ReadErrorAsync(response, ct));
            return Page();
        }

        TempData["PortalStatus"] = "Zone settings saved.";
        return RedirectToPage();
    }

    private IActionResult Render(MDMS.Web.ViewModels.Zone.ZoneSettingsViewModel model)
    {
        Data = model;
        return Page();
    }
}