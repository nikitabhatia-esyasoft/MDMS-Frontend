using MDMS.Web.Services.ApiClients;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MDMS.Web.Pages.Portal;

[Authorize(Roles = "enterprise,zone")]
public sealed class BillingModel(PhaseTwoApiClient api) : PageModel
{
    [BindProperty] public int Year { get; set; } = DateTime.Today.AddMonths(-1).Year;
    [BindProperty] public int Month { get; set; } = DateTime.Today.AddMonths(-1).Month;
    public Summary? Data { get; private set; }
    public Trend[] History { get; private set; } = [];
    public string? Error { get; private set; }

    public async Task OnGetAsync(CancellationToken ct)
    {
        using var summary = await api.SendAsync(HttpMethod.Get, "billing/summary", null, ct);
        if (!summary.IsSuccessStatusCode)
        {
            Error = await PhaseTwoApiClient.ReadErrorAsync(summary, ct);
            return;
        }
        Data = await summary.Content.ReadFromJsonAsync<Summary>(ct);
        using var trend = await api.SendAsync(HttpMethod.Get, "billing/trend", null, ct);
        if (trend.IsSuccessStatusCode)
            History = await trend.Content.ReadFromJsonAsync<Trend[]>(ct) ?? [];
    }

    public Task<IActionResult> OnPostGenerateAsync(CancellationToken ct) =>
        ExecuteAsync("billing/generate", new { Year, Month }, ct);

    public Task<IActionResult> OnPostAutomationAsync(CancellationToken ct) =>
        ExecuteAsync("billing/automation/run", null, ct);

    public Task<IActionResult> OnPostOverdueAsync(CancellationToken ct) =>
        ExecuteAsync("billing/automation/overdue", null, ct);

    public Task<IActionResult> OnPostRemindersAsync(CancellationToken ct) =>
        ExecuteAsync("billing/automation/reminders", null, ct);

    private async Task<IActionResult> ExecuteAsync(string route, object? body, CancellationToken ct)
    {
        if (!User.IsInRole("enterprise")) return Forbid();
        using var response = await api.SendAsync(HttpMethod.Post, route, body, ct);
        TempData["BillingMessage"] = response.IsSuccessStatusCode
            ? "Billing operation completed."
            : await PhaseTwoApiClient.ReadErrorAsync(response, ct);
        return RedirectToPage();
    }

    public sealed record Summary(int TotalBills, int PaidBills, int PendingBills,
        int OverdueBills, decimal TotalBilled, decimal TotalPaid, decimal Outstanding, decimal TotalLateFees);
    public sealed record Trend(string Month, decimal Billed, decimal Paid, decimal Outstanding);
}
