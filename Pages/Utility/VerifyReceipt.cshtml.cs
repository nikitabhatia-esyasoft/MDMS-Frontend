using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MDMS.Web.Pages.Utility;

public sealed class VerifyReceiptModel(IHttpClientFactory clients) : PageModel
{
    public Receipt? Data { get; private set; }
    public string? Error { get; private set; }

    public async Task OnGetAsync(string receiptNumber, CancellationToken ct)
    {
        using var client = clients.CreateClient("PublicBackend");
        using var response = await client.GetAsync("api/receipts/verify/" + Uri.EscapeDataString(receiptNumber), ct);
        if (response.IsSuccessStatusCode)
            Data = await response.Content.ReadFromJsonAsync<Receipt>(ct);
        else
            Error = response.StatusCode == System.Net.HttpStatusCode.NotFound
                ? "Receipt could not be verified."
                : "Receipt verification is temporarily unavailable.";
    }

    public sealed record Receipt(bool Valid, string ReceiptNumber, decimal Amount,
        string Currency, string Status, bool IsTestMode, DateTime? VerifiedAt);
}
