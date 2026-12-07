# MDMS Razor Pages

MDMS-Frontend is the ASP.NET Core Razor Pages portal for the Phase 2 MDMS API. It runs independently from MDMS-Backend and uses its PostgreSQL data, account roles, and scoped API permissions.

## Run locally

Start PostgreSQL. Use the existing connection and seeded database if available. For a fresh database, open PowerShell in the sibling MDMS-Backend checkout and configure the API's local user secrets. Set ConnectionStrings:DefaultConnection, Jwt:Key and Seed:DemoPassword in API user secrets. Seed:DemoPassword requires at least 12 characters. The backend .env.example documents the database and JWT settings. Keep credentials out of Git.

```powershell
dotnet tool restore --tool-manifest dotnet-tools.json
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet ef database update --project src/MDMS.Api --startup-project src/MDMS.Api
dotnet run --project src/MDMS.Api --launch-profile http -- --seed
dotnet run --project src/MDMS.Api --launch-profile http
```

Start the Razor Pages application from the MDMS-Frontend checkout in a second terminal.

```powershell
dotnet run --launch-profile http
```

Open http://localhost:5102/login. The API defaults to http://localhost:5000. Override the frontend setting with BackendApi__BaseUrl when running on a different loopback port. For the seeded accounts, use the password configured when the database was seeded. Example emails are customer1@mdms.example, zone1@mdms.example and enterprise@mdms.example.

## Phase 2 workflows

- Consumer users can select a meter, compare usage periods, browse meter readings and bills, download bill PDFs, and mark notifications as read.
- Zone administrators can manage customers and meters, preview and commit CSV imports, deactivate meters in bulk, generate filtered consumption reports, download CSV or PDF documents, resolve alerts, and save zone settings.
- Enterprise administrators can view consumption trends, the zone map, and the heatmap. They can manage zones, meters, and user accounts, export audit logs, and save enterprise settings.
- All roles use backend sign-in, profile and password changes, notification settings, test SMS, and display preferences. Accounts with temporary passwords must update them before entering a portal.

The server stores the API token in its protected authentication cookie and sends authenticated requests to the Phase 2 API. For password recovery emails to point to Razor Pages, configure the API's Frontend:BaseUrl to the Razor Pages origin. Email and SMS delivery use the backend's configured providers. The map fetches tiles from OpenStreetMap, and charts load Chart.js in the browser.