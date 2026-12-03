namespace MDMS.Web.Models;

public sealed class EndUserDashboardViewModel
{
    public string CustomerName { get; init; } = "";
    public string AccountNumber { get; init; } = "";
    public string Zone { get; init; } = "";
    public string MeterNumber { get; init; } = "";
    public DateTime LastSync { get; init; }
    public decimal MonthlyConsumption { get; init; }
    public decimal CurrentBill { get; init; }
    public DateTime DueDate { get; init; }
    public decimal OutstandingBalance { get; init; }
    public decimal LastPayment { get; init; }
    public DateTime LastPaymentDate { get; init; }
    public decimal[] ChartValues { get; init; } = [];
    public string[] ChartLabels { get; init; } = [];
}

public sealed class BillViewModel
{
    public string Id { get; init; } = "";
    public string BillingPeriod { get; init; } = "";
    public DateTime IssueDate { get; init; }
    public DateTime DueDate { get; init; }
    public decimal Amount { get; init; }
    public string Status { get; init; } = "";
}

public sealed class BillsPageViewModel
{
    public IReadOnlyList<BillViewModel> Bills { get; init; } = [];
    public string StatusFilter { get; init; } = "All";
    public int Page { get; init; } = 1;
    public int TotalPages { get; init; } = 1;
}

public sealed class BillDetailsViewModel
{
    public BillViewModel Bill { get; init; } = new();
    public decimal PreviousReading { get; init; }
    public decimal CurrentReading { get; init; }
    public decimal Consumption { get; init; }
    public decimal RatePerUnit { get; init; }
    public IReadOnlyList<BillReadingViewModel> DailyReadings { get; init; } = [];
}

public sealed class BillReadingViewModel
{
    public DateTime Date { get; init; }
    public decimal Reading { get; init; }
    public decimal Consumption { get; init; }
    public decimal Cost { get; init; }
}

public sealed class MeterDataViewModel
{
    public string Period { get; init; } = "Week";
    public DateOnly StartDate { get; init; }
    public DateOnly EndDate { get; init; }
    public IReadOnlyList<MeterReadingViewModel> Readings { get; init; } = [];
}

public sealed class MeterReadingViewModel
{
    public DateTime Date { get; init; }
    public decimal Reading { get; init; }
    public decimal Consumption { get; init; }
    public decimal PreviousConsumption { get; init; }
}

public sealed class AlertViewModel
{
    public string Title { get; init; } = "";
    public string Message { get; init; } = "";
    public string Type { get; init; } = "";
    public DateTime CreatedAt { get; init; }
    public bool IsRead { get; init; }
}

public sealed class AlertsPageViewModel
{
    public IReadOnlyList<AlertViewModel> Alerts { get; init; } = [];
    public string Filter { get; init; } = "All";
    public int UnreadCount { get; init; }
}
