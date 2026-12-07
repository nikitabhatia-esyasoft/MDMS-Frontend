using MDMS.Web.Models;
using MDMS.Web.Services.ApiClients;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace MDMS.Web.Pages.Portal.EndUser;

[Authorize(Roles = "user")]
public sealed class BillDetailsModel(PortalReadClient api) : EndUserPageModel(api)
{
    public BillDetailsViewModel Data { get; private set; } = default!;

    public async Task<IActionResult> OnGetAsync(string id, CancellationToken ct)
    {
        var bill = await ReadApi.FindAsync<PreviewBill>(Role, "bills", id, ct);
        if (bill is null)
            return NotFound();

        var days = await GetBillDaysAsync(bill.Id, ct);
        ViewData["ActivePage"] = "Bills";
        return Render(new BillDetailsViewModel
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

    private IActionResult Render(BillDetailsViewModel model)
    {
        Data = model;
        return Page();
    }
}