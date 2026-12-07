using MDMS.Web.Services.ApiClients;

namespace MDMS.Web.Models;

public sealed record ConsumptionChart(DateOnly ReferenceDate, string? Dates, string? PreviousDates, ConsumptionPoint[] Points)
{
    public static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow.AddMinutes(330));

    public static DateOnly? ValidateDate(DateOnly? date) =>
        date is { Year: >= 1900 } && date <= Today ? date : null;

    public static ConsumptionChart FromAnalytics(ConsumptionAnalytics? analytics, string range, DateOnly? selectedDate = null)
    {
        if (analytics is null)
            return new(selectedDate ?? Today, null, null, []);

        var from = analytics.From;
        var to = analytics.To;
        var previousFrom = range switch
        {
            "day" => from.AddDays(-1),
            "week" => from.AddDays(-7),
            "month" => from.AddMonths(-1),
            "year" => from.AddYears(-1),
            _ => from
        };
        var previousTo = from.AddDays(-1);
        var points = analytics.Points.Select((point, index) => point with
        {
            Label = range switch
            {
                "day" => $"{from:dd MMM yyyy}, {point.Label}",
                "week" => $"{from.AddDays(index):dd MMM yyyy}",
                "month" when index * 7 < to.Day => FormatDates(from.AddDays(index * 7), from.AddDays(Math.Min(index * 7 + 6, to.Day - 1))),
                "month" when index * 7 < previousTo.Day => FormatDates(previousFrom.AddDays(index * 7), previousTo),
                "year" => $"{from.AddMonths(index):MMM yyyy}",
                _ => point.Label
            }
        }).Where((_, index) => range != "month" || index * 7 < Math.Max(to.Day, previousTo.Day)).ToArray();

        return new(analytics.ReferenceDate, FormatDates(from, to), FormatDates(previousFrom, previousTo), points);
    }

    public static string FormatDates(DateOnly from, DateOnly to) =>
        from == to ? $"{from:dd MMM yyyy}" : $"{from:dd MMM yyyy} – {to:dd MMM yyyy}";
}
