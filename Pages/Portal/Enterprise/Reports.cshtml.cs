using MDMS.Web.Services.ApiClients;
using MDMS.Web.ViewModels.Enterprise;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace MDMS.Web.Pages.Portal.Enterprise;

[Authorize(Roles = "enterprise")]
public sealed class ReportsModel(PortalReadClient api) : EnterprisePageModel(api)
{
    public MDMS.Web.ViewModels.Enterprise.EnterpriseReportsViewModel Data { get; private set; } = default!;

    public async Task<IActionResult> OnGetAsync(string? period)
    {
        var periodOptions = new List<string> { "Day", "Week", "Month", "Year" };
        var selectedPeriod = periodOptions.FirstOrDefault(option => string.Equals(option, period, StringComparison.OrdinalIgnoreCase)) ?? "Month";
        var labels = selectedPeriod switch
        {
            "Week" => (Current: "Current week", Previous: "Previous week"),
            "Day" => (Current: "Current day", Previous: "Previous day"),
            "Year" => (Current: "Current year", Previous: "Previous year"),
            _ => (Current: "Current month", Previous: "Previous month")
        };
        var analytics = await AnalyticsAsync(selectedPeriod.ToLowerInvariant());
        var comparisons = analytics?.Zones.Select(zone => new EnterpriseZoneConsumptionComparisonViewModel
        {
            ZoneName = zone.ZoneName,
            CurrentKwh = zone.Current,
            PreviousKwh = zone.Previous ?? 0
        }).ToList() ?? [];
        return Render(new EnterpriseReportsViewModel
        {
            IsPreviewData = false,
            Period = selectedPeriod,
            CurrentPeriodLabel = labels.Current,
            PreviousPeriodLabel = labels.Previous,
            PeriodOptions = periodOptions,
            ZoneComparisons = comparisons
        });
    }

    private IActionResult Render(MDMS.Web.ViewModels.Enterprise.EnterpriseReportsViewModel model)
    {
        Data = model;
        return Page();
    }
}