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
    public ConsumptionChart Chart { get; private set; } = ConsumptionChart.FromAnalytics(null, "week");
    public DateOnly? RequestedStartDate { get; private set; }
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

        if (endDate.HasValue && ConsumptionChart.ValidateDate(endDate) is null)
        {
            ModelState.AddModelError(string.Empty, "Choose an end date from 1900 through today.");
            endDate = null;
        }

        RequestedStartDate = startDate;
        var chart = startDate is null || endDate is null ? await ReadApi.PostAsync<ConsumptionAnalytics>(Role, "analytics/consumption",
            new { range = period.ToLowerInvariant(), date = endDate, meterIds = new[] { meter.Id } }, ct) : null;
        Chart = ConsumptionChart.FromAnalytics(chart, period.ToLowerInvariant(), endDate);
        var date = chart?.ReferenceDate ?? ConsumptionChart.Today;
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
        if (startDate.HasValue)
        {
            var points = Enumerable.Range(0, shift).Select(offset =>
            {
                var currentDate = start.AddDays(offset);
                var currentRows = previousByDate[AtMidnight(currentDate)];
                var previousRows = currentDate.DayNumber >= shift
                    ? previousByDate[AtMidnight(currentDate.AddDays(-shift))].ToArray()
                    : [];
                return new ConsumptionPoint($"{currentDate:dd MMM yyyy}", currentRows.Sum(row => row.Consumption),
                    currentRows.Count(), previousRows.Length > 0 ? previousRows.Sum(row => row.Consumption) : null, previousRows.Length);
            }).ToArray();
            Chart = new(end, ConsumptionChart.FormatDates(start, end),
                start > DateOnly.MinValue ? ConsumptionChart.FormatDates(previousStart, start.AddDays(-1)) : null, points);
        }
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