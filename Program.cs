using Microsoft.AspNetCore.Authentication;
using MDMS.Web.Services.ApiClients;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages(options =>
{
    options.Conventions.AddPageRoute("/Portal/EndUser/Index", "/EndUser/Index");
    options.Conventions.AddPageRoute("/Portal/EndUser/Bills", "/EndUser/Bills");
    options.Conventions.AddPageRoute("/Portal/EndUser/BillDetails", "/EndUser/BillDetails/{id}");
    options.Conventions.AddPageRoute("/Portal/EndUser/MeterData", "/EndUser/MeterData");
    options.Conventions.AddPageRoute("/Portal/EndUser/Alerts", "/EndUser/Alerts");
    options.Conventions.AddPageRoute("/Portal/Meter/Index", "/Meter/Index");
    options.Conventions.AddPageRoute("/Portal/Meter/Details", "/Meter/Details/{id}");
    options.Conventions.AddPageRoute("/Portal/ZoneUser/Index", "/ZoneUser/Index");
    options.Conventions.AddPageRoute("/Portal/ZoneUser/Details", "/ZoneUser/Details/{id}");
    options.Conventions.AddPageRoute("/Portal/Enterprise/ZoneDetails", "/Enterprise/ZoneDetails/{id}");
    options.Conventions.AddPageRoute("/Portal/Enterprise/AuditLogs", "/Enterprise/AuditLogs");
    options.Conventions.AddPageRoute("/Portal/EndUser/Index", "/user");
    options.Conventions.AddPageRoute("/Portal/Zone/Dashboard", "/zone");
    options.Conventions.AddPageRoute("/Portal/Enterprise/Dashboard", "/enterprise");
    options.Conventions.AddPageRoute("/Portal/Meter/Index", "/meter");
    options.Conventions.AddPageRoute("/Portal/ZoneUser/Index", "/zoneuser");
    options.Conventions.AddPageRoute("/Portal/ZoneUser/Index", "/zone/customers");
    options.Conventions.AddPageRoute("/Portal/Profile", "/EndUser/Profile");
    options.Conventions.AddPageRoute("/Portal/Profile", "/Zone/Profile");
    options.Conventions.AddPageRoute("/Portal/Profile", "/Enterprise/Profile");
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddAuthentication("Cookies").AddCookie("Cookies", options =>
{
    options.LoginPath = "/login";
    options.AccessDeniedPath = "/access-denied";
    options.SlidingExpiration = false;
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/hubs") || context.Request.Path == "/portal-session")
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/hubs"))
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});
void ConfigureBackendClient(HttpClient client)
{
    client.BaseAddress = new Uri(builder.Configuration["BackendApi:BaseUrl"]!);
    if (builder.Configuration["BackendApi:HostHeader"] is { Length: > 0 } host)
        client.DefaultRequestHeaders.Host = host;
}

builder.Services.AddHttpClient<BackendLoginClient>(ConfigureBackendClient);
builder.Services.AddScoped<PortalReadClient>();
builder.Services.AddScoped<PortalChrome>();
builder.Services.AddHttpClient<PhaseTwoApiClient>(ConfigureBackendClient);
builder.Services.AddHttpClient("PublicBackend", ConfigureBackendClient);
builder.Services.AddHttpClient("BackendHub", client =>
{
    ConfigureBackendClient(client);
    client.Timeout = TimeSpan.FromMinutes(2);
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/utility/server-error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
else
{
    app.UseExceptionHandler("/utility/server-error");
}

app.UseWhen(context => context.GetEndpoint() is null
    && !context.Request.Path.StartsWithSegments("/hubs")
    && context.Request.Path != "/portal-session", branch =>
    branch.UseStatusCodePagesWithReExecute("/utility/not-found"));

if (app.Configuration.GetValue("Portal:RedirectToHttps", true))
    app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.Use(async (context, next) =>
{
    if (context.GetRouteValue("page")?.ToString()?.StartsWith("/Portal/", StringComparison.Ordinal) != true)
    {
        await next(context);
        return;
    }

    context.Response.Headers.CacheControl = "no-store";
    if (context.User.HasClaim("must_change_password", "true"))
    {
        context.Response.Redirect("/change-password");
        return;
    }

    try
    {
        if (HttpMethods.IsGet(context.Request.Method)
            && context.GetRouteValue("page")?.ToString() != "/Portal/Session"
            && !context.Request.Headers.ContainsKey("X-MDMS-Background"))
        {
            var api = context.RequestServices.GetRequiredService<PhaseTwoApiClient>();
            using var session = await api.SendAsync(HttpMethod.Post, "auth/session/activity", null, context.RequestAborted);
            if (session.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                session.EnsureSuccessStatusCode();
        }
        await next(context);
    }
    catch (HttpRequestException error) when (error.StatusCode == System.Net.HttpStatusCode.Unauthorized && !context.Response.HasStarted)
    {
        await context.SignOutAsync();
        context.Response.Redirect("/session-expired");
    }
});
app.MapStaticAssets();

app.MapRazorPages();
app.MapPost("/hubs/meters/negotiate", HubRelay.ForwardAsync).RequireAuthorization();
app.MapMethods("/hubs/meters", ["GET", "POST", "DELETE"], HubRelay.ForwardAsync)
    .RequireAuthorization();
app.MapPost("/hubs/commands/negotiate", HubRelay.ForwardAsync).RequireAuthorization();
app.MapMethods("/hubs/commands", ["GET", "POST", "DELETE"], HubRelay.ForwardAsync)
    .RequireAuthorization();
app.MapGet("/healthz", () => Results.Ok()).AllowAnonymous();
app.MapGet("/", () => Results.Redirect("/login"));
app.MapGet("/Auth/Login", () => Results.Redirect("/login"));

app.MapControllerRoute(
    name: "default",
    pattern: "{controller}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
