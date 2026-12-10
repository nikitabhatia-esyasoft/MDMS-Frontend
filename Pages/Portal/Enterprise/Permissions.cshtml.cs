using MDMS.Web.Services.ApiClients;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MDMS.Web.Pages.Portal.Enterprise;

[Authorize(Roles = "enterprise")]
public sealed class PermissionsModel(PhaseTwoApiClient api) : PageModel
{
    private const string Matrix = "permissions/matrix";

    public PermissionRow[] Rows { get; private set; } = [];
    public string? Error { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        using var response = await api.SendAsync(HttpMethod.Get, Matrix, null, ct);
        if (response.StatusCode == System.Net.HttpStatusCode.Forbidden)
            return Forbid();
        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            return Challenge();
        if (!response.IsSuccessStatusCode)
            Error = await PhaseTwoApiClient.ReadErrorAsync(response, ct);
        else
            Rows = await response.Content.ReadFromJsonAsync<PermissionRow[]>(ct) ?? [];
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string role, string key, bool isAllowed, CancellationToken ct)
    {
        if (role is not ("user" or "zone") || string.IsNullOrWhiteSpace(key))
            return BadRequest();

        using var response = await api.SendAsync(
            HttpMethod.Put, Matrix, new { role, changes = new[] { new { key, isAllowed } } }, ct);
        if (response.StatusCode == System.Net.HttpStatusCode.Forbidden)
            return Forbid();
        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            return Challenge();
        TempData["PermissionMessage"] = response.IsSuccessStatusCode
            ? "Permission updated."
            : await PhaseTwoApiClient.ReadErrorAsync(response, ct);
        return RedirectToPage();
    }

    public sealed record PermissionRow(
        string Key, string Label, string Category, bool? CustomerAllowed,
        bool? ZoneAllowed, bool EnterpriseAllowed);
}
