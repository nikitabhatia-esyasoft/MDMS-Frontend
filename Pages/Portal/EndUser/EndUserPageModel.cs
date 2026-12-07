using MDMS.Web.Models;
using MDMS.Web.Services.ApiClients;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MDMS.Web.Pages.Portal.EndUser;

public abstract class EndUserPageModel(PortalReadClient api) : PageModel
{
    protected PortalReadClient ReadApi { get; } = api;
    protected const string Role = "user";

    protected Task<PreviewBill[]> GetBillsAsync(CancellationToken ct) =>
        ReadApi.ListAsync<PreviewBill>(Role, "bills?_sort=-generatedDate,id", ct);

    protected Task<PreviewBillDay[]> GetBillDaysAsync(string billId, CancellationToken ct) =>
        ReadApi.ListAsync<PreviewBillDay>(Role, "billDays?billId=" + Uri.EscapeDataString(billId) + "&_sort=date", ct);

    protected async Task<PreviewReading[]> GetReadingsAsync(string meterId, DateOnly from, DateOnly through, CancellationToken ct)
    {
        var billDays = await ReadApi.ListAsync<PreviewBillDay>(Role,
            $"billDays?meterId={Uri.EscapeDataString(meterId)}&date:gte={from:yyyy-MM-dd}&date:lte={through:yyyy-MM-dd}&_sort=date", ct);
        return billDays.Select(day => new PreviewReading(AtMidnight(day.Date), day.Consumption, day.Reading)).ToArray();
    }

    protected static DateTime AtMidnight(DateOnly date) => date.ToDateTime(TimeOnly.MinValue);

    protected static BillViewModel ToBill(PreviewBill bill) => new()
    {
        Id = bill.Id, BillingPeriod = bill.Month, IssueDate = AtMidnight(bill.GeneratedDate),
        DueDate = AtMidnight(bill.DueDate), Amount = bill.Amount, Status = bill.Status
    };
}