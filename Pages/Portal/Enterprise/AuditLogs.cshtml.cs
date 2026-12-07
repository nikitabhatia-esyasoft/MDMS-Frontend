using MDMS.Web.Services.ApiClients;
using MDMS.Web.ViewModels.Enterprise;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace MDMS.Web.Pages.Portal.Enterprise;

[Authorize(Roles = "enterprise")]
public sealed class AuditLogsModel(PortalReadClient api) : EnterprisePageModel(api)
{
    public MDMS.Web.ViewModels.Enterprise.EnterpriseAuditLogsViewModel Data { get; private set; } = default!;

    public async Task<IActionResult> OnGetAsync(string? user, string? status, DateTime? startDate, DateTime? endDate, int pageNumber = 1)
    {
        var allLogs = await LoadLogsAsync();
        var today = DateTime.Today;
        var start = startDate?.Date ?? today.AddDays(-29);
        var end = endDate?.Date ?? today;
        var filterMessage = start > end ? "Start date must be on or before the end date." : null;
        var filtered = filterMessage is null
            ? allLogs.Where(log => log.Timestamp.Date >= start && log.Timestamp.Date <= end)
            : Enumerable.Empty<EnterpriseAuditLogViewModel>();
        if (!string.IsNullOrWhiteSpace(user))
            filtered = filtered.Where(log => string.Equals(log.UserName, user, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(status))
            filtered = filtered.Where(log => string.Equals(log.Status, status, StringComparison.OrdinalIgnoreCase));

        var matchingLogs = filtered.OrderByDescending(log => log.Timestamp).ToList();
        const int pageSize = 10;
        var totalPages = Math.Max(1, (int)Math.Ceiling(matchingLogs.Count / (double)pageSize));
        pageNumber = Math.Clamp(pageNumber, 1, totalPages);

        return Render(new EnterpriseAuditLogsViewModel
        {
            IsPreviewData = false,
            Logs = matchingLogs.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList(),
            UserOptions = allLogs.Select(log => log.UserName).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(name => name).ToList(),
            User = user,
            Status = status,
            StartDate = start,
            EndDate = end,
            Page = pageNumber,
            PageSize = pageSize,
            TotalCount = matchingLogs.Count,
            SuccessCount = matchingLogs.Count(log => log.Status == "Success"),
            FailedCount = matchingLogs.Count(log => log.Status == "Failed"),
            FilterMessage = filterMessage
        });
    }

    private IActionResult Render(MDMS.Web.ViewModels.Enterprise.EnterpriseAuditLogsViewModel model)
    {
        Data = model;
        return Page();
    }
}