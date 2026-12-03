# MDMS Phase 1

The existing MVC application and API run independently. The MVC application reads seeded business data from PostgreSQL through HTTP. Sign in with an existing backend account. The backend account role determines which area opens.

## Run locally

Start PostgreSQL. Use the existing connection and seeded database if available. For a fresh database, open PowerShell in the sibling MDMS-Backend checkout and configure the API's local user secrets. Set ConnectionStrings:DefaultConnection, Jwt:Key and Seed:DemoPassword in API user secrets. Seed:DemoPassword requires at least 12 characters. The backend .env.example documents the database and JWT settings. Keep credentials out of Git.

```powershell
dotnet tool restore --tool-manifest dotnet-tools.json
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet ef database update --project src/MDMS.Api --startup-project src/MDMS.Api
dotnet run --project src/MDMS.Api --launch-profile http -- --seed
dotnet run --project src/MDMS.Api --launch-profile http
```

Start MVC from the MDMS-Frontend checkout in a second terminal.

```powershell
dotnet run --launch-profile http
```

Open http://localhost:5102/login. The API defaults to http://localhost:5000. Override the MVC setting with BackendApi__BaseUrl when running on a different loopback port. For the seeded accounts, use the password configured when the database was seeded. Example emails are customer1@mdms.example, zone1@mdms.example and enterprise@mdms.example.

## Demo walkthrough

1. End-user opens the consumption dashboard, filters bills, prints a statement and compares meter readings.
2. Zone Admin opens the dashboard, follows a customer to their meters, filters a usage report and reviews alert thresholds.
3. Enterprise Admin opens a zone summary, compares zone consumption, selects a year for user status and filters the audit log.

The signed-in GET contract lives under api/portal/{resource}. The browser Network tab shows a Fetch GET for the current page with _fullPage=1. The MVC server uses the account token to request data from the backend, which reads it from PostgreSQL. Resources include users, zones, meters, bills, billDays, readings, dailyUsage, alerts, notifications, auditLogs, settings and userStatus. The API scopes results to the signed-in user and their assigned role and zone. Forms preview validation and charts use the database's seeded readings. Existing authenticated API routes remain available for the Phase 2 client.
