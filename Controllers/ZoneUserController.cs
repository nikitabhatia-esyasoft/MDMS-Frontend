using Microsoft.AspNetCore.Mvc;
using MDMS.Web.Services.Interfaces;
using MDMS.Web.ViewModels.Customer;

namespace MDMS.Web.Controllers;

public class ZoneUserController : Controller
{
    private const int PageSize = 10;
    private readonly ICustomerApiClient _customerApiClient;

    public ZoneUserController(ICustomerApiClient customerApiClient)
    {
        _customerApiClient = customerApiClient;
    }

    public async Task<IActionResult> Index(string? search, int page = 1)
    {
        List<CustomerViewModel> customers;
        var isPreviewData = false;

        try
        {
            customers = await _customerApiClient.GetCustomersAsync(search);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            customers = CreatePreviewCustomers();
            isPreviewData = true;
            ViewData["ApiUnavailable"] = true;
        }

        var filtered = customers.AsEnumerable();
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
            TotalCount = filteredCustomers.Count,
            IsPreviewData = isPreviewData
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        try
        {
            var customer = await _customerApiClient.GetCustomerByIdAsync(id);
            return customer == null ? NotFound() : View(customer);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            ViewBag.IsPreviewData = true;
            ViewData["ApiUnavailable"] = true;
        }

        var previewCustomer = CreatePreviewCustomers().FirstOrDefault(customer => customer.Id == id);
        return previewCustomer == null ? NotFound() : View(previewCustomer);
    }

    private static List<CustomerViewModel> CreatePreviewCustomers()
    {
        var names = new[]
        {
            "Aarav Mehta", "Diya Sharma", "Kabir Rao", "Ananya Iyer", "Vivaan Patel", "Sara Khan",
            "Arjun Nair", "Ishita Das", "Rohan Joshi", "Myra Singh", "Aditya Verma", "Aisha Thomas",
            "Reyansh Gupta", "Kiara Menon", "Neel Shah", "Zoya Ali", "Dev Malhotra", "Tara Bose"
        };
        var meterCounts = new[] { 2, 1, 2, 1, 1, 2, 1, 1, 2, 1, 1, 1, 2, 0, 0, 0, 0, 0 };
        var nextMeterId = 1;
        var customers = new List<CustomerViewModel>();

        for (var index = 1; index <= names.Length; index++)
        {
            var name = names[index - 1];
            var meters = new List<CustomerMeterViewModel>();
            for (var meterIndex = 0; meterIndex < meterCounts[index - 1]; meterIndex++)
            {
                var meterId = nextMeterId++;
                var active = meterId % 6 != 0 && meterId % 7 != 0;
                meters.Add(new CustomerMeterViewModel
                {
                    MeterId = meterId,
                    MeterNumber = $"MTR-NZ-{24000 + meterId}",
                    Status = active ? "Active" : "Inactive",
                    LastReadingKwh = 1240.5m + (meterId * 183.72m)
                });
            }

            customers.Add(new CustomerViewModel
            {
                Id = index,
                CustomerId = $"CUS-NZ-{index:000}",
                Name = name,
                Email = $"{name.ToLowerInvariant().Replace(' ', '.')}@example.com",
                Phone = $"+91 98{(index * 3171 + 1024) % 100000000:00000000}",
                Status = index % 5 == 0 ? "Inactive" : "Active",
                Meters = meters
            });
        }

        return customers;
    }
}
