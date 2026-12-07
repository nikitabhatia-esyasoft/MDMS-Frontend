using MDMS.Web.Models;
using MDMS.Web.Services.ApiClients;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace MDMS.Web.Pages.Portal.EndUser;

[Authorize(Roles = "user")]
public sealed class AlertsModel(PortalReadClient api) : EndUserPageModel(api)
{
    public AlertsPageViewModel Data { get; private set; } = default!;

    public async Task<IActionResult> OnGetAsync(string filter = "All", CancellationToken ct = default)
    {
        filter = filter == "Unread" ? "Unread" : "All";
        var records = await ReadApi.ListAsync<PreviewNotification>(Role, "notifications", ct);
        ViewData["ActivePage"] = "Alerts";
        return Render(new AlertsPageViewModel
        {
            Alerts = records.Where(item => filter == "All" || !item.Read).OrderByDescending(item => item.CreatedAt)
                .Select(item => new AlertViewModel
                {
                    Id = item.Id, Title = item.Title, Message = item.Message, Type = item.Type,
                    CreatedAt = item.CreatedAt, IsRead = item.Read
                }).ToArray(),
            Filter = filter,
            UnreadCount = records.Count(item => !item.Read)
        });
    }

    private IActionResult Render(AlertsPageViewModel model)
    {
        Data = model;
        return Page();
    }
}