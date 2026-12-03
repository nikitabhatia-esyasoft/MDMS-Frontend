using Microsoft.AspNetCore.Mvc;
using MDMS.Web.Services.ApiClients;
using MDMS.Web.ViewModels.Customer;

namespace MDMS.Web.Controllers;

public class ZoneUserController(PhaseOneApiClient api) : Controller
{
    private const int PageSize = 10;
    [HttpGet("/zone/customers")]
    [HttpGet("/ZoneUser")]
    [HttpGet("/ZoneUser/Index")]
    public async Task<IActionResult> Index(string? search, int page = 1, CancellationToken ct = default)
    {
        var filtered = (await api.ListAsync<PreviewUser>("zone", "users?role=user", ct)).Select(Map);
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
        page = Math.Clamp(page, 1, totalPages);

        return View(new CustomerManagementViewModel
        {
            Customers = filteredCustomers.Skip((page - 1) * PageSize).Take(PageSize).ToList(),
            Search = search,
            Page = page,
            PageSize = PageSize,
            TotalCount = filteredCustomers.Count
        });
    }

    public async Task<IActionResult> Details(string id, CancellationToken ct)
    {
        var user = await api.FindAsync<PreviewUser>("zone", "users", id, ct);
        if (user is null || user.Role != "user")
            return NotFound();

        var customer = Map(user);
        var meters = await api.ListAsync<PreviewMeter>("zone", $"meters?ownerId={Uri.EscapeDataString(id)}", ct);
        customer.Meters = meters.Select(meter => new CustomerMeterViewModel
        {
            MeterId = meter.Id, MeterNumber = meter.Id, Status = meter.Status, LastReadingKwh = meter.LastReading
        }).ToList();
        return View(customer);
    }

    private static CustomerViewModel Map(PreviewUser user) => new()
    {
        Id = user.Id, CustomerId = user.Id, Name = user.Name, Email = user.Email,
        Phone = user.Phone, Status = user.Status, MeterCount = user.MeterCount
    };
}
