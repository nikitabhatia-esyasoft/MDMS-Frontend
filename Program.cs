using MDMS.Web.Services.Interfaces;
using MDMS.Web.Services.ApiClients;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services.AddHttpClient<IEnterpriseApiClient, EnterpriseApiClient>(client =>
{
    var baseUrl = builder.Configuration["BackendApi:BaseUrl"];
    client.BaseAddress = new Uri(baseUrl!);
});

builder.Services.AddHttpClient<IZoneApiClient, ZoneApiClient>(
    client =>
    {
        var baseUrl = builder.Configuration["BackendApi:BaseUrl"];

        client.BaseAddress = new Uri(baseUrl!);
    });

builder.Services.AddHttpClient<IMeterApiClient, MeterApiClient>(
    client =>
    {
        var baseUrl = builder.Configuration["BackendApi:BaseUrl"];
        client.BaseAddress = new Uri(baseUrl!);
    });

builder.Services.AddHttpClient<ICustomerApiClient, CustomerApiClient>(
    client =>
    {
        var baseUrl = builder.Configuration["BackendApi:BaseUrl"];
        client.BaseAddress = new Uri(baseUrl!);
    });

builder.Services.AddHttpClient<IZoneReportApiClient, ZoneReportApiClient>(
    client =>
    {
        var baseUrl = builder.Configuration["BackendApi:BaseUrl"];
        client.BaseAddress = new Uri(baseUrl!);
    });

builder.Services.AddHttpClient<IZoneAlertApiClient, ZoneAlertApiClient>(
    client =>
    {
        var baseUrl = builder.Configuration["BackendApi:BaseUrl"];
        client.BaseAddress = new Uri(baseUrl!);
    });

builder.Services.AddHttpClient<IZoneSettingsApiClient, ZoneSettingsApiClient>(
    client =>
    {
        var baseUrl = builder.Configuration["BackendApi:BaseUrl"];
        client.BaseAddress = new Uri(baseUrl!);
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

app.UseAuthorization();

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
