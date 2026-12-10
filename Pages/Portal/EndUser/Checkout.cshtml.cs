using MDMS.Web.Services.ApiClients;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MDMS.Web.Pages.Portal.EndUser;

[Authorize(Roles = "user")]
public sealed class CheckoutModel(PhaseTwoApiClient api, PortalReadClient readApi) : PageModel
{
    [BindProperty(SupportsGet = true)] public string BillId { get; set; } = "";
    [BindProperty] public string? PaymentOrderId { get; set; }
    [BindProperty] public string? RazorpayOrderId { get; set; }
    [BindProperty] public string? RazorpayPaymentId { get; set; }
    [BindProperty] public string? RazorpaySignature { get; set; }
    public PreviewBill? Bill { get; private set; }
    public Order? PaymentOrder { get; private set; }
    public string? Error { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!(await api.GetPermissionsAsync(ct)).Contains("payments.create"))
            return Forbid();

        if (!await LoadBillAsync(ct))
            return NotFound();

        return Page();
    }

    public async Task<IActionResult> OnPostStartAsync(CancellationToken ct)
    {
        if (!(await api.GetPermissionsAsync(ct)).Contains("payments.create"))
            return Forbid();

        if (!await LoadBillAsync(ct))
            return NotFound();
        if (string.Equals(Bill!.Status, "Paid", StringComparison.OrdinalIgnoreCase))
        {
            Error = "This bill has already been paid.";
            return Page();
        }

        using var response = await api.SendAsync(HttpMethod.Post, "payments/orders", new { BillId }, ct);
        if (!response.IsSuccessStatusCode)
            Error = await PhaseTwoApiClient.ReadErrorAsync(response, ct);
        else
        {
            PaymentOrder = await response.Content.ReadFromJsonAsync<Order>(ct);
            if (PaymentOrder is null) return StatusCode(502);
            PaymentOrderId = PaymentOrder.Id;
            ModelState.Remove(nameof(PaymentOrderId));
        }
        return Page();
    }

    public async Task<IActionResult> OnPostVerifyAsync(CancellationToken ct)
    {
        if (!await LoadBillAsync(ct))
            return NotFound();

        return await ConfirmAsync("payments/verify",
            new { PaymentOrderId, RazorpayOrderId, RazorpayPaymentId, RazorpaySignature }, ct);
    }

    public async Task<IActionResult> OnPostReconcileAsync(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(PaymentOrderId))
            return BadRequest();
        if (!await LoadBillAsync(ct))
            return NotFound();

        return await ConfirmAsync("payments/orders/" + Uri.EscapeDataString(PaymentOrderId) + "/reconcile", new { }, ct);
    }

    private async Task<IActionResult> ConfirmAsync(string route, object payload, CancellationToken ct)
    {
        using var response = await api.SendAsync(HttpMethod.Post, route, payload, ct);
        if (!response.IsSuccessStatusCode)
        {
            Error = await PhaseTwoApiClient.ReadErrorAsync(response, ct);
            return Page();
        }

        var result = await response.Content.ReadFromJsonAsync<Verification>(ct);
        if (result?.BillPaid == true)
            return RedirectToPage("/Portal/EndUser/Payments", new { paymentId = result.PaymentId });
        Error = "The backend has not confirmed payment. Check the payment status below.";
        return Page();
    }

    private async Task<bool> LoadBillAsync(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(BillId))
            return false;

        Bill = await readApi.FindAsync<PreviewBill>("user", "bills", BillId, ct);
        ViewData["ActivePage"] = "Bills";
        return Bill is not null;
    }

    public sealed record Order(string Id, string RazorpayOrderId, string KeyId, long AmountInPaise,
        string Currency, string Status);
    public sealed record Verification(string PaymentId, bool BillPaid);
}
