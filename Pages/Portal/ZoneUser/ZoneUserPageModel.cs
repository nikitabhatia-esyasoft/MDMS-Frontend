using Microsoft.AspNetCore.Mvc;
using MDMS.Web.Services.ApiClients;
using MDMS.Web.ViewModels.Customer;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MDMS.Web.Pages.Portal.ZoneUser;

public abstract class ZoneUserPageModel(PortalReadClient api) : PageModel
{
    protected PortalReadClient ReadApi { get; } = api;
    protected const int PageSize = 10;

    protected async Task<string?> GetZoneNameAsync(CancellationToken ct) =>
        (await ReadApi.ListAsync<PreviewZone>("zone", "zones", ct)).FirstOrDefault()?.Name;

    protected static CustomerViewModel Map(PreviewUser user) => new()
    {
        Id = user.Id, CustomerId = user.Id, Name = user.Name, Email = user.Email,
        Phone = user.Phone, Status = user.Status, MeterCount = user.MeterCount
    };
}