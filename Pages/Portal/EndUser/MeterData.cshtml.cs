using MDMS.Web.Models;
using MDMS.Web.Services.ApiClients;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Pages.Portal.EndUser;

[Authorize(Roles = "user")]
public sealed class MeterDataModel(PortalReadClient api) : EndUserPageModel(api)
{
    public MeterDataViewModel Data { get; private set; } = new();
    public PreviewMeter[] Meters { get; private set; } = [];
    public string? SelectedMeterId { get; private set; }
    public ConsumptionPoint[] Trend { get; private set; } = [];
    public int PageNumber { get; private set; }
    public int TotalPages { get; private set; }

    public async Task<IActionResult> OnGetAsync(string period = "Week", string? meterId = null,
        DateOnly? startDate = null, DateOnly? endDate = null, int pageNumber = 1, CancellationToken ct = default)
    {
        period = period is "Day" or "Month" or "Year" ? period : "Week";
        ViewData["ActivePage"] = "Meter Data";
        Meters = await ReadApi.ListAsync<PreviewMeter>(Role, "meters", ct);
        var meter = Meters.FirstOrDefault(item => item.Id == meterId) ?? Meters.FirstOrDefault();
        if (meter is null)
            return Page();
        SelectedMeterId = meter.Id;

        var chart = await ReadApi.PostAsync<ConsumptionAnalytics>(Role, "analytics/consumption",
            new { range = period.ToLowerInvariant(), date = endDate, meterIds = new[] { meter.Id } }, ct);
        Trend = chart?.Points ?? [];
        var date = chart?.ReferenceDate ?? DateOnly.FromDateTime(DateTime.UtcNow.AddMinutes(330));
        var end = endDate ?? date;
        var start = startDate ?? (period switch
        {
            "Day" => end,
            "Month" => new DateOnly(end.Year, end.Month, 1),
            "Year" => new DateOnly(end.Year, 1, 1),
            _ => DateOnly.FromDayNumber(Math.Max(0, end.DayNumber - 6))
        });

        if (end < start || end.DayNumber - start.DayNumber > 365)
        {
            ModelState.AddModelError(string.Empty, "Choose a date range of up to 366 days in chronological order.");
            start = end;
        }

        var shift = end.DayNumber - start.DayNumber + 1;
        var previousStart = DateOnly.FromDayNumber(Math.Max(0, start.DayNumber - shift));
        var readings = await GetReadingsAsync(meter.Id, previousStart, end, ct);
        var previousByDate = readings.ToLookup(item => item.Timestamp.Date);
        var current = readings.Where(row => DateOnly.FromDateTime(row.Timestamp) >= start).OrderByDescending(row => row.Timestamp).ToArray();

        const int pageSize = 10;
        TotalPages = Math.Max(1, (current.Length + pageSize - 1) / pageSize);
        PageNumber = Math.Clamp(pageNumber, 1, TotalPages);
        Data = new MeterDataViewModel
        {
            Period = period,
            StartDate = start,
            EndDate = end,
            Readings = current.Skip((PageNumber - 1) * pageSize).Take(pageSize).Select(row => new MeterReadingViewModel
            {
                Date = row.Timestamp,
                Reading = row.Reading ?? 0,
                Consumption = row.Consumption,
                PreviousConsumption = row.Timestamp.Ticks >= TimeSpan.FromDays(shift).Ticks
                    ? previousByDate[row.Timestamp.AddDays(-shift).Date].Sum(previous => previous.Consumption) : 0
            }).ToArray()
        };
        return Page();
    }
}