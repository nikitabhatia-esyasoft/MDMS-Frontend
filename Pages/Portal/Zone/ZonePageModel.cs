using MDMS.Web.Services.ApiClients;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MDMS.Web.Pages.Portal.Zone;

public abstract class ZonePageModel(PortalReadClient api) : PageModel
{
    protected PortalReadClient ReadApi { get; } = api;
    protected const string Role = "zone";

    protected async Task<PreviewDailyUsage[]> UsageAsync(DateTime start, DateTime end, string[] meterIds, CancellationToken ct)
    {
        var report = await ReadApi.PostAsync<ConsumptionReport>(Role, "reports/consumption",
            new { from = DateOnly.FromDateTime(start), to = DateOnly.FromDateTime(end), meterIds }, ct);
        return report?.Days.Select(day => new PreviewDailyUsage(day.Date.ToDateTime(TimeOnly.MinValue), report.ZoneId, day.Units, day.ReadingCount)).ToArray() ?? [];
    }

    protected static DateTime LatestDate(PreviewMeter[] meters) =>
        (meters.MaxBy(meter => meter.LastSynced)?.LastSynced ?? DateTime.UtcNow).Date;
}