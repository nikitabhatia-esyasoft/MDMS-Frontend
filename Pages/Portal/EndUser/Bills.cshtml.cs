using MDMS.Web.Models;
using MDMS.Web.Services.ApiClients;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace MDMS.Web.Pages.Portal.EndUser;

[Authorize(Roles = "user")]
public sealed class BillsModel(PortalReadClient api) : EndUserPageModel(api)
{
    public BillsPageViewModel Data { get; private set; } = default!;

    public async Task<IActionResult> OnGetAsync(string status = "All", int pageNumber = 1, CancellationToken ct = default)
    {
        status = status is "Paid" or "Pending" or "Overdue" ? status : "All";
        var bills = (await GetBillsAsync(ct)).Where(bill => status == "All" || bill.Status == status).ToArray();
        const int pageSize = 5;
        var totalPages = Math.Max(1, (bills.Length + pageSize - 1) / pageSize);
        pageNumber = Math.Clamp(pageNumber, 1, totalPages);
        ViewData["ActivePage"] = "Bills";
        return Render(new BillsPageViewModel
        {
            Bills = bills.Skip((pageNumber - 1) * pageSize).Take(pageSize).Select(ToBill).ToArray(),
            StatusFilter = status,
            Page = pageNumber,
            TotalPages = totalPages
        });
    }

    private IActionResult Render(BillsPageViewModel model)
    {
        Data = model;
        return Page();
    }
}