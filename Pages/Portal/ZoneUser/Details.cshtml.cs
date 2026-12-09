using Microsoft.AspNetCore.Mvc;
using MDMS.Web.Services.ApiClients;
using MDMS.Web.ViewModels.Customer;
using Microsoft.AspNetCore.Authorization;

namespace MDMS.Web.Pages.Portal.ZoneUser;

[Authorize(Roles = "zone")]
public sealed class DetailsModel(PortalReadClient api) : ZoneUserPageModel(api)
{
    public MDMS.Web.ViewModels.Customer.CustomerViewModel Data { get; private set; } = default!;

    public string? ZoneName { get; private set; }

    public async Task<IActionResult> OnGetAsync(string id, CancellationToken ct)
    {
        var user = await ReadApi.FindAsync<PreviewUser>("zone", "users", id, ct);
        if (user is null || user.Role != "user")
            return NotFound();

        var customer = Map(user);
        var metersTask = ReadApi.ListAsync<PreviewMeter>("zone", $"meters?ownerId={Uri.EscapeDataString(id)}", ct);
        var zoneNameTask = GetZoneNameAsync(ct);
        await Task.WhenAll(metersTask, zoneNameTask);
        ZoneName = await zoneNameTask;
        var meters = await metersTask;
        customer.Meters = meters.Select(meter => new CustomerMeterViewModel
        {
            MeterId = meter.Id, MeterNumber = meter.Id, Status = meter.Status, LastReadingKwh = meter.LastReading
        }).ToList();
        return Render(customer);
    }

    private IActionResult Render(MDMS.Web.ViewModels.Customer.CustomerViewModel model)
    {
        Data = model;
        return Page();
    }
}