using Microsoft.AspNetCore.Mvc;
using MDMS.Web.Services.ApiClients;
using MDMS.Web.ViewModels.Meter;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MDMS.Web.Pages.Portal.Meter;

public abstract class MeterPageModel(PortalReadClient api) : PageModel
{
    protected PortalReadClient ReadApi { get; } = api;
    protected const int PageSize = 8;

    protected async Task<string?> GetZoneNameAsync(CancellationToken ct) =>
        (await ReadApi.ListAsync<PreviewZone>("zone", "zones", ct)).FirstOrDefault()?.Name;

    protected static MeterViewModel Map(PreviewMeter meter) => new()
    {
        Id = meter.Id, SerialNumber = meter.Id, OwnerName = meter.OwnerName,
        Location = meter.Address, TariffCategory = meter.TariffCategory,
        InstallationDate = meter.InstalledDate.ToDateTime(TimeOnly.MinValue),
        IsActive = meter.Status == "Active", CurrentReading = meter.LastReading
    };
}