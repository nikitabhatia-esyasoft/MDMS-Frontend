using Microsoft.AspNetCore.Authentication;
using MDMS.Web.Services.ApiClients;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();
builder.Services.AddAuthentication("Cookies").AddCookie("Cookies", options =>
{
    options.LoginPath = "/login";
    options.AccessDeniedPath = "/access-denied";
    options.SlidingExpiration = false;
});
builder.Services.AddHttpClient<BackendLoginClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["BackendApi:BaseUrl"]!);
});
builder.Services.AddHttpClient<PhaseOneApiClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["BackendApi:BaseUrl"]!);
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

app.UseStatusCodePagesWithReExecute("/utility/not-found");

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.Use(async (context, next) =>
{
    var role = context.GetRouteValue("controller")?.ToString() switch
    {
        "EndUser" => "user",
        "Zone" or "Meter" or "ZoneUser" => "zone",
        "Enterprise" => "enterprise",
        _ => null
    };
    if (role is null)
    {
        await next(context);
        return;
    }

    context.Response.Headers.CacheControl = "no-store";
    if (context.User.Identity?.IsAuthenticated != true)
    {
        await context.ChallengeAsync();
        return;
    }

    if (!context.User.IsInRole(role))
    {
        await context.ForbidAsync();
        return;
    }

    if (HttpMethods.IsGet(context.Request.Method)
        && context.Request.Headers["Sec-Fetch-Dest"] == "document"
        && !context.Request.Query.ContainsKey("_fullPage"))
    {
        context.Response.ContentType = "text/html; charset=utf-8";
        await context.Response.WriteAsync("""
            <!doctype html><html lang="en"><head><meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>MDMS</title><script src="/js/load-page.js" defer></script></head>
            <body><p role="status">Loading MDMS…</p></body></html>
            """, context.RequestAborted);
        return;
    }

    await next(context);
});

app.MapStaticAssets();

app.MapControllerRoute(
    name: "login",
    pattern: "login",
    defaults: new { controller = "Auth", action = "Login" });

app.MapControllerRoute(
    name: "forgot-password",
    pattern: "forgot-password",
    defaults: new { controller = "Auth", action = "ForgotPassword" });

app.MapControllerRoute(
    name: "check-email",
    pattern: "check-email",
    defaults: new { controller = "Auth", action = "CheckEmail" });

app.MapControllerRoute(
    name: "reset-password",
    pattern: "reset-password/{token}",
    defaults: new { controller = "Auth", action = "ResetPassword" });

app.MapControllerRoute(
    name: "password-updated",
    pattern: "password-updated",
    defaults: new { controller = "Auth", action = "PasswordUpdated" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Auth}/{action=Login}/{id?}")
    .WithStaticAssets();


app.Run();
