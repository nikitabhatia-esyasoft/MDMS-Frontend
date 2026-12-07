using MDMS.Web.Services.ApiClients;
using MDMS.Web.ViewModels.Enterprise;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace MDMS.Web.Pages.Portal.Enterprise;

[Authorize(Roles = "enterprise")]
public sealed class UsersModel(PortalReadClient api) : EnterprisePageModel(api)
{
    public MDMS.Web.ViewModels.Enterprise.EnterpriseUserManagementViewModel Data { get; private set; } = default!;

    public string? Search { get; private set; }
    public string? StatusFilter { get; private set; }

    public async Task<IActionResult> OnGetAsync(int? year, string? search, string? status)
    {
        var history = await ReadApi.GetAsync<UserStatusSnapshot[]>(Role, "dashboard/user-status-history", Ct) ?? [];
        var currentYear = DateTime.Today.Year;
        var yearOptions = history.Select(item => item.Year).Append(currentYear).Distinct().OrderDescending().ToList();
        var selectedYear = year is { } selected && yearOptions.Contains(selected) ? selected : currentYear;
        Search = search?.Trim();
        StatusFilter = status is "Active" or "Deactivated" ? status : null;
        var users = (await LoadUsersAsync()).Where(user =>
            (StatusFilter is null || user.Status == StatusFilter) &&
            (string.IsNullOrEmpty(Search) || user.Name.Contains(Search, StringComparison.OrdinalIgnoreCase)
                || user.Email.Contains(Search, StringComparison.OrdinalIgnoreCase)
                || user.Id.Contains(Search, StringComparison.OrdinalIgnoreCase)));
        var statuses = history.FirstOrDefault(item => item.Year == selectedYear);
        return Render(new EnterpriseUserManagementViewModel
        {
            IsPreviewData = false,
            Admins = users.Where(user => user.Role != "Consumer").ToList(),
            Consumers = users.Where(user => user.Role == "Consumer").ToList(),
            YearOptions = yearOptions,
            SelectedYear = selectedYear,
            ActiveUsers = statuses?.Active ?? 0,
            DeactivatedUsers = statuses?.Deactivated ?? 0
        });
    }

    private IActionResult Render(MDMS.Web.ViewModels.Enterprise.EnterpriseUserManagementViewModel model)
    {
        Data = model;
        return Page();
    }
}