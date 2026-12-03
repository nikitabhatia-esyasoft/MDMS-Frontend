using System.Security.Claims;
using MDMS.Web.Models;
using MDMS.Web.Services.ApiClients;
using MDMS.Web.ViewModels.Account;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Controllers;

public sealed class EndUserController(PhaseOneApiClient api) : Controller
{
    private const string Role = "user";

    [HttpGet("/user/dashboard")]
    [HttpGet("/EndUser/Index")]
    public async Task<IActionResult> Index(string period = "Month", CancellationToken ct = default)
    {
        period = period is "Day" or "Week" or "Year" ? period : "Month";
        var users = await api.ListAsync<PreviewUser>(Role, "users", ct);
        var zones = await api.ListAsync<PreviewZone>(Role, "zones", ct);
        var meters = await api.ListAsync<PreviewMeter>(Role, "meters", ct);
        var bills = await GetBillsAsync(ct);
        var customer = users.FirstOrDefault();
        var meter = meters.FirstOrDefault();
        var bill = bills.FirstOrDefault();
        var paid = bills.Where(item => item.PaidDate.HasValue).MaxBy(item => item.PaidDate);
        if (customer is null || meter is null || bill is null)
            return NotFound();

        var (labels, values) = await GetChartAsync(period, meter, bills, ct);
        ViewData["ActivePage"] = "Dashboard";
        ViewData["Period"] = period;
        return View(new EndUserDashboardViewModel
        {
            CustomerName = customer.Name,
            AccountNumber = customer.Id,
            Zone = zones.FirstOrDefault()?.Name ?? meter.ZoneName,
            MeterNumber = meter.Id,
            LastSync = meter.LastSynced ?? DateTime.MinValue,
            MonthlyConsumption = bill.Consumption,
            CurrentBill = bill.Amount,
            DueDate = AtMidnight(bill.DueDate),
            OutstandingBalance = bills.Where(item => item.Status != "Paid").Sum(item => item.Amount),
            LastPayment = paid?.Amount ?? 0,
            LastPaymentDate = paid?.PaidDate is { } date ? AtMidnight(date) : DateTime.MinValue,
            ChartLabels = labels,
            ChartValues = values
        });
    }

    [HttpGet("/user/bills")]
    [HttpGet("/EndUser/Bills")]
    public async Task<IActionResult> Bills(string status = "All", int page = 1, CancellationToken ct = default)
    {
        status = status is "Paid" or "Pending" or "Overdue" ? status : "All";
        var bills = (await GetBillsAsync(ct)).Where(bill => status == "All" || bill.Status == status).ToArray();
        const int pageSize = 5;
        var totalPages = Math.Max(1, (bills.Length + pageSize - 1) / pageSize);
        page = Math.Clamp(page, 1, totalPages);
        ViewData["ActivePage"] = "Bills";
        return View(new BillsPageViewModel
        {
            Bills = bills.Skip((page - 1) * pageSize).Take(pageSize).Select(ToBill).ToArray(),
            StatusFilter = status,
            Page = page,
            TotalPages = totalPages
        });
    }

    [HttpGet("/user/bills/{id}")]
    [HttpGet("/EndUser/BillDetails/{id}")]
    public async Task<IActionResult> BillDetails(string id, CancellationToken ct)
    {
        var bill = await api.FindAsync<PreviewBill>(Role, "bills", id, ct);
        if (bill is null)
            return NotFound();

        var days = await GetBillDaysAsync(bill.Id, ct);
        ViewData["ActivePage"] = "Bills";
        return View(new BillDetailsViewModel
        {
            Bill = ToBill(bill),
            PreviousReading = days.Length == 0 ? 0 : days[0].Reading - days[0].Consumption,
            CurrentReading = days.LastOrDefault()?.Reading ?? 0,
            Consumption = bill.Consumption,
            RatePerUnit = bill.Consumption == 0 ? 0 : bill.Amount / bill.Consumption,
            DailyReadings = days.Select(day => new BillReadingViewModel
            {
                Date = AtMidnight(day.Date),
                Reading = day.Reading,
                Consumption = day.Consumption,
                Cost = day.Cost
            }).ToArray()
        });
    }

    public async Task<IActionResult> MeterData(
        string period = "Week", DateOnly? startDate = null, DateOnly? endDate = null, CancellationToken ct = default)
    {
        period = period is "Day" or "Month" ? period : "Week";
        var meter = (await api.ListAsync<PreviewMeter>(Role, "meters", ct)).FirstOrDefault();
        if (meter is null)
            return NotFound();

        var date = DateOnly.FromDateTime((meter.LastSynced ?? DateTime.UtcNow).AddMinutes(330));
        var end = endDate ?? date;
        var windowDays = period switch { "Day" => 0, "Month" => 29, _ => 6 };
        var start = startDate ?? DateOnly.FromDayNumber(Math.Max(1, end.DayNumber - windowDays));
        if (end < start || end.DayNumber - start.DayNumber > 365)
        {
            ModelState.AddModelError(string.Empty, "Choose a date range of up to 366 days in chronological order.");
            start = end;
        }

        var shift = end.DayNumber - start.DayNumber + 1;
        var previousStart = DateOnly.FromDayNumber(Math.Max(1, start.DayNumber - shift));
        var hourly = await GetReadingsAsync(meter.Id, previousStart, end, ct);
        var daily = period == "Day"
            ? hourly.OrderBy(row => row.Timestamp).ToArray()
            : hourly.GroupBy(row => row.Timestamp.Date)
                .Select(group => new PreviewReading(group.Key, group.Sum(row => row.Consumption),
                    group.Max(row => row.Reading))).OrderBy(row => row.Timestamp).ToArray();
        var lookup = daily.ToLookup(row => row.Timestamp);
        ViewData["ActivePage"] = "Meter Data";
        return View(new MeterDataViewModel
        {
            Period = period,
            StartDate = start,
            EndDate = end,
            Readings = daily.Where(row => DateOnly.FromDateTime(row.Timestamp) >= start).Select(row => new MeterReadingViewModel
            {
                Date = row.Timestamp,
                Reading = row.Reading ?? 0,
                Consumption = row.Consumption,
                PreviousConsumption = row.Timestamp.Ticks >= TimeSpan.FromDays(shift).Ticks
                    ? lookup[row.Timestamp.AddDays(-shift)].Sum(previous => previous.Consumption) : 0
            }).ToArray()
        });
    }

    public async Task<IActionResult> Alerts(string filter = "All", CancellationToken ct = default)
    {
        filter = filter == "Unread" ? "Unread" : "All";
        var records = await api.ListAsync<PreviewNotification>(Role, "notifications", ct);
        ViewData["ActivePage"] = "Alerts";
        return View(new AlertsPageViewModel
        {
            Alerts = records.Where(item => filter == "All" || !item.Read).OrderByDescending(item => item.CreatedAt)
                .Select(item => new AlertViewModel
                {
                    Title = item.Title, Message = item.Message, Type = item.Type,
                    CreatedAt = item.CreatedAt, IsRead = item.Read
                }).ToArray(),
            Filter = filter,
            UnreadCount = records.Count(item => !item.Read)
        });
    }

    public async Task<IActionResult> Profile(CancellationToken ct) => View(
        await PreviewProfile.LoadAsync(api, Role, "End-user", User.FindFirstValue(ClaimTypes.NameIdentifier)!, ct));

    private async Task<PreviewBill[]> GetBillsAsync(CancellationToken ct)
        => (await api.ListAsync<PreviewBill>(Role, "bills", ct))
            .OrderByDescending(bill => bill.GeneratedDate).ThenBy(bill => bill.Id).ToArray();

    private async Task<PreviewBillDay[]> GetBillDaysAsync(string billId, CancellationToken ct)
        => (await api.ListAsync<PreviewBillDay>(Role, $"billDays?billId={Uri.EscapeDataString(billId)}", ct))
            .OrderBy(day => day.Date).ToArray();

    private Task<PreviewReading[]> GetReadingsAsync(string meterId, DateOnly from, DateOnly through, CancellationToken ct)
        => api.ListAsync<PreviewReading>(Role, $"readings?meterId={Uri.EscapeDataString(meterId)}&from={from:yyyy-MM-dd}&through={through:yyyy-MM-dd}", ct);

    private async Task<(string[], decimal[])> GetChartAsync(
        string period, PreviewMeter meter, PreviewBill[] bills, CancellationToken ct)
    {
        var date = DateOnly.FromDateTime((meter.LastSynced ?? DateTime.UtcNow).AddMinutes(330));
        if (period == "Year")
        {
            var months = Enumerable.Range(0, 12).Select(i => date.AddMonths(i - 11)).ToArray();
            return (months.Select(month => month.ToString("MMM")).ToArray(),
                months.Select(month => bills.Where(bill => bill.Month == month.ToString("yyyy-MM"))
                    .Sum(bill => bill.Consumption)).ToArray());
        }

        var start = period switch
        {
            "Day" => date = date.AddDays(-1),
            "Week" => date.AddDays(-6),
            _ => new DateOnly(date.Year, date.Month, 1)
        };
        var readings = await GetReadingsAsync(meter.Id, start, date, ct);
        return period switch
        {
            "Day" => (Enumerable.Range(0, 24).Select(hour => $"{hour:00}:00").ToArray(),
                Enumerable.Range(0, 24).Select(hour => readings.Where(row => row.Timestamp.Hour == hour).Sum(row => row.Consumption)).ToArray()),
            "Week" => (Enumerable.Range(0, 7).Select(i => start.AddDays(i).ToString("ddd")).ToArray(),
                Enumerable.Range(0, 7).Select(i => readings.Where(row => DateOnly.FromDateTime(row.Timestamp) == start.AddDays(i)).Sum(row => row.Consumption)).ToArray()),
            _ => (Enumerable.Range(1, 5).Select(week => $"Week {week}").ToArray(),
                Enumerable.Range(0, 5).Select(week => readings.Where(row => (row.Timestamp.Day - 1) / 7 == week).Sum(row => row.Consumption)).ToArray())
        };
    }

    private static DateTime AtMidnight(DateOnly date) => date.ToDateTime(TimeOnly.MinValue);

    private static BillViewModel ToBill(PreviewBill bill) => new()
    {
        Id = bill.Id,
        BillingPeriod = DateOnly.TryParse(bill.Month + "-01", out var month) ? month.ToString("MMMM yyyy") : bill.Month,
        IssueDate = AtMidnight(bill.GeneratedDate),
        DueDate = AtMidnight(bill.DueDate),
        Amount = bill.Amount,
        Status = bill.Status
    };
}
