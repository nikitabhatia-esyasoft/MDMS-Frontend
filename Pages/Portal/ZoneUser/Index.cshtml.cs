using Microsoft.AspNetCore.Mvc;
using MDMS.Web.Services.ApiClients;
using MDMS.Web.ViewModels.Customer;
using Microsoft.AspNetCore.Authorization;

namespace MDMS.Web.Pages.Portal.ZoneUser;

[Authorize(Roles = "zone")]
public sealed class IndexModel(PortalReadClient api, PhaseTwoApiClient permissions) : ZoneUserPageModel(api)
{
    public MDMS.Web.ViewModels.Customer.CustomerManagementViewModel Data { get; private set; } = default!;

    public string? ZoneName { get; private set; }

    public bool CanCreate { get; private set; }
    public bool CanEdit { get; private set; }
    public bool CanSetStatus { get; private set; }
    public bool CanImport { get; private set; }

    public string? StatusFilter { get; private set; }

    public async Task<IActionResult> OnGetAsync(string? search, string? status, int pageNumber = 1, CancellationToken ct = default)
    {
        var usersTask = ReadApi.ListAsync<PreviewUser>("zone", "users?role=user", ct);
        var zoneNameTask = GetZoneNameAsync(ct);
        var grantsTask = permissions.GetPermissionsAsync(ct);
        await Task.WhenAll(usersTask, zoneNameTask, grantsTask);
        var grants = await grantsTask;
        CanCreate = grants.Contains("customers.create");
        CanEdit = grants.Contains("customers.update");
        CanSetStatus = grants.Contains("customers.status");
        CanImport = CanCreate && grants.Contains("imports.manage");
        ZoneName = await zoneNameTask;

        var filtered = (await usersTask).Select(Map);
        StatusFilter = status is "Active" or "Deactivated" ? status : null;
        if (StatusFilter is not null)
            filtered = filtered.Where(customer => customer.Status == StatusFilter);
        if (!string.IsNullOrWhiteSpace(search))
        {
            filtered = filtered.Where(customer =>
                customer.CustomerId.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                customer.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                customer.Email.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                customer.Phone.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        var filteredCustomers = filtered.OrderBy(customer => customer.Name).ToList();
        var totalPages = Math.Max(1, (int)Math.Ceiling(filteredCustomers.Count / (double)PageSize));
        pageNumber = Math.Clamp(pageNumber, 1, totalPages);

        return Render(new CustomerManagementViewModel
        {
            Customers = filteredCustomers.Skip((pageNumber - 1) * PageSize).Take(PageSize).ToList(),
            Search = search,
            Page = pageNumber,
            PageSize = PageSize,
            TotalCount = filteredCustomers.Count
        });
    }

    private IActionResult Render(MDMS.Web.ViewModels.Customer.CustomerManagementViewModel model)
    {
        Data = model;
        return Page();
    }
}