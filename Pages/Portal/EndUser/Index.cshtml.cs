using MDMS.Web.Models;
using MDMS.Web.Services.ApiClients;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace MDMS.Web.Pages.Portal.EndUser;

[Authorize(Roles = "user")]
public sealed class IndexModel(PortalReadClient api) : EndUserPageModel(api)
{
    public EndUserDashboardViewModel Data { get; private set; } = new();
    public PreviewMeter[] Meters { get; private set; } = [];
    public ConsumptionChart Chart { get; private set; } = ConsumptionChart.FromAnalytics(null, "week");
    public string SelectedPeriod { get; private set; } = "Month";

    public async Task<IActionResult> OnGetAsync(string period = "Month", string? meterId = null, DateOnly? chartDate = null, CancellationToken ct = default)
    {
        SelectedPeriod = period is "Day" or "Week" or "Year" ? period : "Month";
        var users = await ReadApi.ListAsync<PreviewUser>(Role, "users", ct);
        var zones = await ReadApi.ListAsync<PreviewZone>(Role, "zones", ct);
        Meters = await ReadApi.ListAsync<PreviewMeter>(Role, "meters", ct);

        var customer = users.FirstOrDefault();
        var meter = Meters.FirstOrDefault(item => item.Id == meterId) ?? Meters.FirstOrDefault();
        if (customer is null || meter is null)
            return NotFound();

        var stats = await ReadApi.GetAsync<CustomerDashboardStats>(Role, $"dashboard/customer/{Uri.EscapeDataString(meter.Id)}", ct);
        var selectedDate = ConsumptionChart.ValidateDate(chartDate);
        var chart = await ReadApi.PostAsync<ConsumptionAnalytics>(Role, "analytics/consumption",
            new { range = SelectedPeriod.ToLowerInvariant(), date = selectedDate, meterIds = new[] { meter.Id } }, ct);
        var bill = stats?.LatestBill;
        var paid = stats?.LastPayment;
        Chart = ConsumptionChart.FromAnalytics(chart, SelectedPeriod.ToLowerInvariant(), selectedDate);
        return Render(new EndUserDashboardViewModel
        {
            CustomerName = customer.Name,
            AccountNumber = customer.Id,
            Zone = zones.FirstOrDefault()?.Name ?? meter.ZoneName,
            MeterNumber = meter.Id,
            LastSync = meter.LastSynced ?? DateTime.MinValue,
            MonthlyConsumption = bill?.Consumption ?? 0,
            CurrentBill = bill?.Amount ?? 0,
            DueDate = bill is null ? DateTime.MinValue : AtMidnight(bill.DueDate),
            OutstandingBalance = stats?.Outstanding ?? 0,
            LastPayment = paid?.Amount ?? 0,
            LastPaymentDate = paid?.PaidDate is { } date ? AtMidnight(date) : DateTime.MinValue
        });
    }

    private IActionResult Render(EndUserDashboardViewModel model)
    {
        Data = model;
        return Page();
    }
}