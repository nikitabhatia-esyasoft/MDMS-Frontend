using MDMS.Web.Services.ApiClients;
using MDMS.Web.ViewModels.Meter;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace MDMS.Web.Pages.Portal.Meter;

[Authorize(Roles = "zone")]
public sealed class DetailsModel(PortalReadClient api) : MeterPageModel(api)
{
    public MeterViewModel Data { get; private set; } = new();
    public ConsumptionPoint[] Trend { get; private set; } = [];
    public string Range { get; private set; } = "week";
    public string? Search { get; private set; }
    public string Sort { get; private set; } = "-date";
    public int PageNumber { get; private set; }
    public int TotalPages { get; private set; }
    public int TotalReadings { get; private set; }

    public async Task<IActionResult> OnGetAsync(string id, string? range, string? search, string? sort, int pageNumber, CancellationToken ct)
    {
        var meter = await ReadApi.FindAsync<PreviewMeter>("zone", "meters", id, ct);
        if (meter is null)
            return NotFound();

        Data = Map(meter);
        Range = range is "day" or "month" or "year" ? range : "week";
        Sort = sort is "date" or "reading" or "-reading" or "consumption" or "-consumption" ? sort : "-date";
        Search = search?.Trim();

        var filters = new Dictionary<string, string?> { ["meterId"] = id, ["_sort"] = Sort };
        if (!string.IsNullOrEmpty(Search))
            filters["notes:contains"] = Search;

        var analyticsTask = ReadApi.PostAsync<ConsumptionAnalytics>("zone", "analytics/consumption",
            new { range = Range, meterIds = new[] { id }, zoneId = meter.ZoneId }, ct);
        var readingsTask = ReadApi.ListAsync<PreviewBillDay>("zone", QueryHelpers.AddQueryString("billDays", filters), ct);
        await Task.WhenAll(analyticsTask, readingsTask);
        Trend = (await analyticsTask)?.Points ?? [];

        var readings = await readingsTask;
        const int size = 10;
        TotalReadings = readings.Length;
        TotalPages = Math.Max(1, (TotalReadings + size - 1) / size);
        PageNumber = Math.Clamp(pageNumber, 1, TotalPages);
        Data.RecentReadings = readings.Skip((PageNumber - 1) * size).Take(size).Select(reading => new MeterReadingViewModel
        {
            ReadAt = reading.Date.ToDateTime(TimeOnly.MinValue),
            ConsumptionKwh = reading.Consumption, ReadingKwh = reading.Reading, Note = reading.Notes
        }).ToList();
        return Page();
    }
}