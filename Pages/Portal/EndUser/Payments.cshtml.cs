using MDMS.Web.Services.ApiClients;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MDMS.Web.Pages.Portal.EndUser;

[Authorize(Roles = "user")]
public sealed class PaymentsModel(PhaseTwoApiClient api) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? PaymentId { get; set; }
    [BindProperty(SupportsGet = true)] public int PageNumber { get; set; } = 1;
    [BindProperty(SupportsGet = true)] public string? Status { get; set; }

    [BindProperty(SupportsGet = true)] public string? Method { get; set; }
    [BindProperty(SupportsGet = true)] public DateOnly? From { get; set; }
    [BindProperty(SupportsGet = true)] public DateOnly? To { get; set; }

    public Payment? Selected { get; private set; }
    public PaymentPage History { get; private set; } = new([], 0, 1, 0);
    public string? Error { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        var route = PaymentId is { Length: > 0 } id
            ? PaymentRoute(id)
            : Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString("payments/history",
                new Dictionary<string, string?>
                {
                    ["page"] = Math.Max(1, PageNumber).ToString(System.Globalization.CultureInfo.InvariantCulture),
                    ["status"] = Status,
                    ["method"] = Method,
                    ["from"] = From?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                    ["to"] = To?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)
                });
        using var response = await api.SendAsync(HttpMethod.Get, route, null, ct);
        if (!response.IsSuccessStatusCode)
            Error = await PhaseTwoApiClient.ReadErrorAsync(response, ct);
        else if (PaymentId is { Length: > 0 })
            Selected = await response.Content.ReadFromJsonAsync<Payment>(ct);
        else
            History = await response.Content.ReadFromJsonAsync<PaymentPage>(ct) ?? History;
        return Page();
    }

    public async Task<IActionResult> OnGetReceiptAsync(string paymentId, CancellationToken ct)
    {
        using var response = await api.SendAsync(HttpMethod.Get, PaymentRoute(paymentId) + "/receipt", null, ct);
        if (!response.IsSuccessStatusCode) return StatusCode((int)response.StatusCode);
        return File(await response.Content.ReadAsByteArrayAsync(ct), "application/pdf",
            response.Content.Headers.ContentDisposition?.FileNameStar ?? "payment-receipt.pdf");
    }

    private static string PaymentRoute(string id) => "payments/history/" + Uri.EscapeDataString(id);

    public sealed record PaymentPage(Payment[] Data, int Items, int Page, int Pages);
    public sealed record Payment(string Id, string BillId, string BillNumber, string Status,
        decimal Amount, string Currency, string Method, string? ReceiptNumber, bool ReceiptAvailable,
        bool IsTestMode, DateTime CreatedAt);
}
