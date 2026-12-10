using System.Text;
using MDMS.Web.Services.ApiClients;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Pages.Portal;

[Authorize(Roles = "zone")]
[RequestSizeLimit(2_097_152)]
public sealed class ImportModel(PhaseTwoApiClient api) : PortalPageModel(api)
{
    private const int MaxCsvCharacters = 262_144;

    public string Kind { get; private set; } = "";
    public ImportResult? Result { get; private set; }
    public bool Committed { get; private set; }
    public string BackUrl => Kind == "meters" ? "/zone/meters" : "/zone/users";

    [BindProperty]
    public string? Csv { get; set; }

    public async Task<IActionResult> OnGetAsync([FromRoute] string kind, CancellationToken ct)
    {
        if (!IsSupported(kind))
            return NotFound();
        var permissions = await WriteApi.GetPermissionsAsync(ct);
        var createPermission = kind == "customers" ? "customers.create" : "meters.create";
        if (!permissions.Contains("imports.manage") || !permissions.Contains(createPermission))
            return Forbid();
        Kind = kind;
        return Page();
    }

    public IActionResult OnGetTemplate([FromRoute] string kind)
    {
        var header = kind switch
        {
            "customers" => "name,email,phone",
            "meters" => "meterNumber,ownerId,address,tariffCategory,tariffRate,installedDate",
            _ => null
        };
        return header is null ? NotFound() : File(Encoding.UTF8.GetBytes(header + "\r\n"), "text/csv; charset=utf-8", kind + "-template.csv");
    }

    public async Task<IActionResult> OnPostPreviewAsync([FromRoute] string kind, IFormFile? upload, CancellationToken ct)
    {
        if (!IsSupported(kind))
            return NotFound();
        Kind = kind;

        if (upload is not null)
        {
            if (upload.Length > MaxCsvCharacters * 4L)
            {
                ModelState.AddModelError(string.Empty, "The CSV is too large.");
                return Page();
            }

            using var stream = upload.OpenReadStream();
            using var reader = new StreamReader(stream);
            Csv = await reader.ReadToEndAsync(ct);
        }

        return await ProcessAsync("preview", ct);
    }

    public Task<IActionResult> OnPostCommitAsync([FromRoute] string kind, CancellationToken ct)
    {
        Kind = kind;
        return IsSupported(kind) ? ProcessAsync("commit", ct) : Task.FromResult<IActionResult>(NotFound());
    }

    private async Task<IActionResult> ProcessAsync(string action, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(Csv) || Csv.Length > MaxCsvCharacters)
        {
            ModelState.AddModelError(string.Empty, "Choose a nonempty CSV of up to 262,144 characters.");
            return Page();
        }

        try
        {
            using var response = await WriteApi.SendAsync(HttpMethod.Post, $"imports/{Kind}/{action}", new { csv = Csv }, ct);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                return await ExpireSessionAsync();
            if (!response.IsSuccessStatusCode)
                ModelState.AddModelError(string.Empty, await PhaseTwoApiClient.ReadErrorAsync(response, ct));
            else
            {
                Result = await response.Content.ReadFromJsonAsync<ImportResult>(ct);
                Committed = action == "commit" && Result is not null && Result.Rows.All(row => row.Errors.Length == 0);
            }
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(string.Empty, "The import service is temporarily unavailable.");
        }

        return Page();
    }

    private static bool IsSupported(string kind) => kind is "customers" or "meters";

    public sealed record ImportRow(int RowNumber, string[] Cells, string[] Errors);
    public sealed record ImportResult(string[] Columns, ImportRow[] Rows, int Imported, int EmailsAccepted);
}