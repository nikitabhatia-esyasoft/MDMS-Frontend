using MDMS.Web.Models;
using MDMS.Web.ViewModels.Account;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Controllers;

public class EndUserController : Controller
{
    private static readonly IReadOnlyList<BillViewModel> BillRecords = new[]
    {
        new BillViewModel { Id = 202506, BillingPeriod = "June 2025", IssueDate = new(2025, 6, 1), DueDate = new(2025, 6, 20), Amount = 1842.50m, Status = "Due" },
        new BillViewModel { Id = 202505, BillingPeriod = "May 2025", IssueDate = new(2025, 5, 1), DueDate = new(2025, 5, 20), Amount = 1620.00m, Status = "Paid" },
        new BillViewModel { Id = 202504, BillingPeriod = "April 2025", IssueDate = new(2025, 4, 1), DueDate = new(2025, 4, 20), Amount = 1584.25m, Status = "Paid" },
        new BillViewModel { Id = 202503, BillingPeriod = "March 2025", IssueDate = new(2025, 3, 1), DueDate = new(2025, 3, 20), Amount = 1730.75m, Status = "Paid" },
        new BillViewModel { Id = 202502, BillingPeriod = "February 2025", IssueDate = new(2025, 2, 1), DueDate = new(2025, 2, 20), Amount = 1495.00m, Status = "Paid" },
        new BillViewModel { Id = 202501, BillingPeriod = "January 2025", IssueDate = new(2025, 1, 1), DueDate = new(2025, 1, 20), Amount = 1674.50m, Status = "Paid" },
        new BillViewModel { Id = 202412, BillingPeriod = "December 2024", IssueDate = new(2024, 12, 1), DueDate = new(2024, 12, 20), Amount = 1428.00m, Status = "Paid" },
        new BillViewModel { Id = 202411, BillingPeriod = "November 2024", IssueDate = new(2024, 11, 1), DueDate = new(2024, 11, 20), Amount = 1552.25m, Status = "Paid" }
    };

    private static readonly IReadOnlyList<AlertViewModel> AlertRecords = new[]
    {
        new AlertViewModel { Title = "Your June bill is ready", Message = "Your bill of Rs. 1,842.50 is due on 20 June 2025.", Type = "Bill", CreatedAt = new(2025, 6, 1, 9, 15, 0), IsRead = false },
        new AlertViewModel { Title = "Meter reading received", Message = "A new meter reading was received for account MD-10482.", Type = "Meter", CreatedAt = new(2025, 5, 31, 14, 30, 0), IsRead = false },
        new AlertViewModel { Title = "Payment received", Message = "Your payment of Rs. 1,620.00 was recorded.", Type = "Payment", CreatedAt = new(2025, 5, 18, 11, 0, 0), IsRead = true },
        new AlertViewModel { Title = "Usage update", Message = "Your May consumption was 8% lower than the previous month.", Type = "Usage", CreatedAt = new(2025, 5, 2, 8, 0, 0), IsRead = true }
    };

    public IActionResult Index(string period = "Month")
    {
        period = period.ToLowerInvariant() switch
        {
            "day" => "Day",
            "week" => "Week",
            "year" => "Year",
            _ => "Month"
        };
        var (values, labels) = period switch
        {
            "Day" => (new[] { 12, 18, 14, 22, 16, 25, 19 }, new[] { "6am", "8am", "10am", "12pm", "2pm", "4pm", "6pm" }),
            "Week" => (new[] { 35, 42, 38, 51, 45, 59, 48 }, new[] { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" }),
            "Year" => (new[] { 48, 56, 44, 64, 52, 72, 60, 78, 66, 88, 70, 82 }, new[] { "Jul", "Aug", "Sep", "Oct", "Nov", "Dec", "Jan", "Feb", "Mar", "Apr", "May", "Jun" }),
            _ => (new[] { 52, 61, 49, 72, 58, 84, 66 }, new[] { "1", "5", "10", "15", "20", "25", "30" })
        };

        ViewData["ActivePage"] = "Dashboard";
        ViewData["Period"] = period;
        return View(new EndUserDashboardViewModel
        {
            CustomerName = "Alex Morgan",
            AccountNumber = "MD-10482",
            Zone = "North District",
            MeterNumber = "MTR-908317",
            LastSync = new(2025, 6, 1, 8, 45, 0),
            MonthlyConsumption = 286.4m,
            CurrentBill = 1842.50m,
            DueDate = new(2025, 6, 20),
            OutstandingBalance = 1842.50m,
            LastPayment = 1620.00m,
            LastPaymentDate = new(2025, 5, 18),
            ChartValues = values,
            ChartLabels = labels
        });
    }

    public IActionResult Bills(string status = "All", int page = 1)
    {
        var filtered = status switch
        {
            "Paid" or "Due" => BillRecords.Where(bill => bill.Status == status).ToArray(),
            _ => BillRecords.ToArray()
        };
        var pageSize = 5;
        var totalPages = Math.Max(1, (int)Math.Ceiling(filtered.Length / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        ViewData["ActivePage"] = "Bills";
        return View(new BillsPageViewModel
        {
            Bills = filtered.Skip((page - 1) * pageSize).Take(pageSize).ToArray(),
            StatusFilter = status is "Paid" or "Due" ? status : "All",
            Page = page,
            TotalPages = totalPages
        });
    }

    public IActionResult BillDetails(int id)
    {
        var bill = BillRecords.FirstOrDefault(item => item.Id == id);
        if (bill is null)
        {
            return NotFound();
        }

        ViewData["ActivePage"] = "Bills";
        var billingMonth = new DateTime(bill.Id / 100, bill.Id % 100, 1);
        var dailyReadings = Enumerable.Range(0, 7)
            .Select(day => new BillReadingViewModel
            {
                Date = billingMonth.AddDays(day),
                Reading = 15420.0m + day * 9.2m,
                Consumption = 8.4m + (day % 3) * 1.1m,
                Cost = (8.4m + (day % 3) * 1.1m) * 6.43m
            }).ToArray();

        return View(new BillDetailsViewModel
        {
            Bill = bill,
            PreviousReading = 15133.6m,
            CurrentReading = 15420m,
            Consumption = 286.4m,
            RatePerUnit = 6.43m,
            DailyReadings = dailyReadings
        });
    }

    public IActionResult MeterData(string period = "Week")
    {
        period = period is "Day" or "Month" ? period : "Week";
        var startDate = period switch
        {
            "Day" => new DateTime(2025, 6, 1, 0, 0, 0),
            "Month" => new DateTime(2025, 5, 1),
            _ => new DateTime(2025, 5, 26)
        };
        var count = period == "Month" ? 14 : period == "Day" ? 8 : 7;
        var meterReading = 15360m;
        var readings = Enumerable.Range(0, count).Select(index =>
        {
            var date = period switch
            {
                "Day" => startDate.AddHours(index * 3),
                "Month" => startDate.AddDays(index * 2),
                _ => startDate.AddDays(index)
            };
            var consumption = 7.8m + (index % 4) * 1.4m;
            meterReading += consumption;
            return new MeterReadingViewModel
            {
                Date = date,
                Reading = meterReading,
                Consumption = consumption,
                PreviousConsumption = consumption * (index % 2 == 0 ? 1.08m : 0.92m)
            };
        }).ToArray();

        ViewData["ActivePage"] = "Meter Data";
        return View(new MeterDataViewModel { Period = period, Readings = readings });
    }

    public IActionResult Alerts(string filter = "All")
    {
        filter = filter == "Unread" ? "Unread" : "All";
        ViewData["ActivePage"] = "Alerts";
        return View(new AlertsPageViewModel
        {
            Alerts = filter == "Unread" ? AlertRecords.Where(alert => !alert.IsRead).ToArray() : AlertRecords,
            Filter = filter,
            UnreadCount = AlertRecords.Count(alert => !alert.IsRead)
        });
    }

    public IActionResult Profile()
    {
        ViewData["ActivePage"] = "Profile";
        return View(CreateProfilePreview());
    }

    private static ProfileSettingsViewModel CreateProfilePreview() => new()
    {
        RoleName = "End-user",
        FullName = "Alex Morgan",
        Email = "alex.morgan@example.com",
        Phone = "+1 (555) 010-2048",
        AccountId = "MD-10482",
        ServiceAddress = "128 North Avenue, North District",
        Notifications = new()
        {
            new() { Name = "Bill reminders", Description = "Upcoming due dates and new statements", Enabled = true },
            new() { Name = "Meter updates", Description = "New readings and service information", Enabled = true },
            new() { Name = "Usage insights", Description = "Consumption comparisons and trends", Enabled = false }
        }
    };
}
