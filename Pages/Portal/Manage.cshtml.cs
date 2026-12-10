using System.Security.Claims;
using System.Text.Json;
using MDMS.Web.Services.ApiClients;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Pages.Portal;

[Authorize(Roles = "zone,enterprise")]
public sealed class ManageModel(PhaseTwoApiClient api, PortalReadClient readApi) : PortalPageModel(api)
{
    private string Role => User.FindFirstValue(ClaimTypes.Role)!;
    public string Kind { get; private set; } = "";
    public string? Id { get; private set; }
    public string? Operation { get; private set; }
    public string BackUrl { get; private set; } = "/";
    public string? Status { get; private set; }
    public int ActiveMeters { get; private set; }
    public PreviewUser[] Owners { get; private set; } = [];

    [BindProperty]
    public ManagementInput Input { get; set; } = new();

    private string? Resource(string kind, string? id) => (kind, Role) switch
    {
        ("meter", "zone") => "meters",
        ("meter", "enterprise") when id is not null => "meters",
        ("customer", "zone") => "customers",
        ("zone", "enterprise") => "zones",
        ("user", "enterprise") when id is not null => "users",
        _ => null
    };

    private void SetPage(string kind, string? id, string? operation)
    {
        Kind = kind;
        Id = id;
        Operation = operation;
        BackUrl = kind switch
        {
            "meter" => "/" + Role + "/meters",
            "customer" => "/zone/customers",
            "zone" => "/enterprise/zones",
            _ => "/enterprise/users"
        };
    }

    public async Task<IActionResult> OnGetAsync([FromRoute] string kind, string? id, string? operation, CancellationToken ct)
    {
        var resource = Resource(kind, id);
        if (resource is null)
            return NotFound();

        var permission = (kind, operation, id is null) switch
        {
            ("customer", _, true) => "customers.create",
            ("customer", "status", false) => "customers.status",
            ("customer", _, false) => "customers.update",
            ("meter", _, true) => "meters.create",
            ("meter", "status", false) => "meters.deactivate",
            ("meter", _, false) => "meters.update",
            _ => null
        };
        if (permission is not null && !(await WriteApi.GetPermissionsAsync(ct)).Contains(permission))
            return Forbid();

        SetPage(kind, id, operation);
        if (id is not null)
        {
            var readResource = resource == "customers" ? "users" : resource;
            using var response = await WriteApi.SendAsync(HttpMethod.Get, readResource + "/" + Uri.EscapeDataString(id), null, ct);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                return await ExpireSessionAsync();
            if (!response.IsSuccessStatusCode)
                return StatusCode((int)response.StatusCode);

            var item = await response.Content.ReadFromJsonAsync<JsonElement>(ct);
            string? ReadString(string name) => item.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
            decimal? ReadNumber(string name) => item.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDecimal() : null;
            Status = ReadString("status");
            ActiveMeters = (int)(ReadNumber("activeMeters") ?? 0);
            Input = new ManagementInput
            {
                Name = ReadString("name"), Email = ReadString("email"), Phone = ReadString("phone"),
                Location = ReadString("location"), Pincode = ReadString("pincode"), Description = ReadString("description"),
                Latitude = ReadNumber("latitude"), Longitude = ReadNumber("longitude"),
                OwnerId = ReadString("ownerId"), Address = ReadString("address"), TariffCategory = ReadString("tariffCategory"),
                TariffRate = ReadNumber("tariffRate"),
                InstalledDate = DateOnly.TryParse(ReadString("installedDate"), out var installed) ? installed : null
            };
            if (kind == "meter" && operation != "status" && Role == "enterprise")
            {
                // Enterprise meter owners must come from the meter's own zone.
                var zoneId = ReadString("zoneId");
                if (zoneId is not null)
                    Owners = await LoadOwnersAsync("&zoneId=" + Uri.EscapeDataString(zoneId), ct);
            }
        }
        if (kind == "meter" && operation != "status" && Role == "zone")
            Owners = await LoadOwnersAsync("", ct);

        return Page();
    }

    private Task<PreviewUser[]> LoadOwnersAsync(string zoneFilter, CancellationToken ct) =>
        readApi.ListAsync<PreviewUser>(Role, "users?role=user" + zoneFilter, ct);

    public Task<IActionResult> OnPostAsync([FromRoute] string kind, string? id, CancellationToken ct)
    {
        var resource = Resource(kind, id);
        if (resource is null)
            return Task.FromResult<IActionResult>(NotFound());

        SetPage(kind, id, null);
        var target = id is null ? resource : resource + "/" + Uri.EscapeDataString(id);
        object payload = kind switch
        {
            "meter" => new { Input.MeterNumber, Input.OwnerId, Input.Address, Input.TariffCategory, Input.TariffRate, Input.InstalledDate },
            "zone" => new { Input.Name, Input.Location, Input.Pincode, Input.Description, Input.Latitude, Input.Longitude, Input.AdminName, Input.AdminEmail, Input.AdminPhone },
            _ => new { Input.Name, Input.Email, Input.Phone }
        };
        if (!ModelState.IsValid)
        {
            TempData["PortalError"] = "Check the submitted values and try again.";
            return Task.FromResult<IActionResult>(RedirectToPage(new { kind, id }));
        }

        return SubmitAsync(id is null ? HttpMethod.Post : HttpMethod.Put, target, payload,
            id is null ? "Record created." : "Changes saved.", BackUrl, ct, useApiMessage: true);
    }

    public Task<IActionResult> OnPostStatusAsync([FromRoute] string kind, string id, bool? isActive, int? expectedActiveMeters, CancellationToken ct)
    {
        var resource = Resource(kind, id);
        if (resource is null || string.IsNullOrWhiteSpace(id) || isActive is null)
            return Task.FromResult<IActionResult>(BadRequest());

        SetPage(kind, id, "status");
        return SubmitAsync(HttpMethod.Patch, resource + "/" + Uri.EscapeDataString(id) + "/status",
            new { isActive, expectedActiveMeters }, "Status updated.", BackUrl, ct, useApiMessage: true);
    }

    public sealed class ManagementInput
    {
        public string? Name { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Location { get; set; }
        public string? Pincode { get; set; }
        public string? Description { get; set; }
        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }
        public string? AdminName { get; set; }
        public string? AdminEmail { get; set; }
        public string? AdminPhone { get; set; }
        public string? MeterNumber { get; set; }
        public string? OwnerId { get; set; }
        public string? Address { get; set; }
        public string? TariffCategory { get; set; }
        public decimal? TariffRate { get; set; }
        public DateOnly? InstalledDate { get; set; }
    }
}