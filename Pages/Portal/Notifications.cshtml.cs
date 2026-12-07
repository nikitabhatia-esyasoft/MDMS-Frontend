using System.Security.Claims;
using MDMS.Web.Services.ApiClients;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Pages.Portal;

[Authorize(Roles = "user,zone,enterprise")]
public sealed class NotificationsModel(PhaseTwoApiClient api, PortalReadClient readApi) : PortalPageModel(api)
{
    public PreviewNotification[] Items { get; private set; } = [];
    public int PageNumber { get; private set; }
    public int TotalPages { get; private set; }
    public bool Unread { get; private set; }

    public async Task OnGetAsync(int pageNumber, bool unread, CancellationToken ct)
    {
        var role = User.FindFirstValue(ClaimTypes.Role)!;
        var all = await readApi.ListAsync<PreviewNotification>(role, "notifications", ct);
        var filtered = all.Where(item => !unread || !item.Read).OrderByDescending(item => item.CreatedAt).ToArray();
        Unread = unread;
        TotalPages = Math.Max(1, (filtered.Length + 9) / 10);
        PageNumber = Math.Clamp(pageNumber, 1, TotalPages);
        Items = filtered.Skip((PageNumber - 1) * 10).Take(10).ToArray();
    }

    public Task<IActionResult> OnPostReadAsync(string id, bool consumerAlerts, string? returnUrl, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(id))
            return Task.FromResult<IActionResult>(BadRequest());

        return SubmitAsync(HttpMethod.Patch, "notifications/" + Uri.EscapeDataString(id) + "/read", null,
            "Notification marked as read.", BackUrl(consumerAlerts, returnUrl), ct);
    }

    public Task<IActionResult> OnPostReadAllAsync(bool consumerAlerts, string? returnUrl, CancellationToken ct) =>
        SubmitAsync(HttpMethod.Post, "notifications/read-all", null, "All notifications marked as read.", BackUrl(consumerAlerts, returnUrl), ct);

    private string BackUrl(bool consumerAlerts, string? returnUrl)
    {
        if (consumerAlerts && User.IsInRole("user"))
            return "/user/alerts";

        return Url.IsLocalUrl(returnUrl) ? returnUrl! : "/notifications";
    }
}