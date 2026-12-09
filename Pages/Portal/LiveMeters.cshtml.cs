using MDMS.Web.Services.ApiClients;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MDMS.Web.Pages.Portal;

[Authorize]
public sealed class LiveMetersModel(PhaseTwoApiClient api) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? MeterId { get; set; }
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    public Meter[] Meters { get; private set; } = [];
    public string? Error { get; private set; }

    public async Task OnGetAsync(CancellationToken ct)
    {
        using var response = await api.SendAsync(HttpMethod.Get,
            "live-monitoring/meters?search=" + Uri.EscapeDataString(Search ?? ""), null, ct);
        if (response.IsSuccessStatusCode)
            Meters = await response.Content.ReadFromJsonAsync<Meter[]>(ct) ?? [];
        else
            Error = await PhaseTwoApiClient.ReadErrorAsync(response, ct);
    }

    public async Task<IActionResult> OnGetReadingsAsync(string meterId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(meterId)) return BadRequest();
        using var response = await api.SendAsync(HttpMethod.Get,
            "live-monitoring/meters/" + Uri.EscapeDataString(meterId) + "/readings", null, ct);
        if (!response.IsSuccessStatusCode) return StatusCode((int)response.StatusCode);
        var readings = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>(ct);
        return new JsonResult(readings);
    }

    public sealed record Meter(string Id, string MeterNumber, bool IsActive);
}
