# MDMS Razor Pages and shared backend

MDMS-Frontend runs ASP.NET Core Razor Pages on .NET 10. Razor Page handlers send authenticated requests to MDMS-Backend using the API token held in the encrypted authentication cookie. PostgreSQL is the system of record. RabbitMQ carries meter commands to the existing Worker. React and Razor Pages use the same API, accounts, and records.

## Shared Docker deployment

With Docker Desktop running and the backend environment configured, run `./MDMS-Frontend/Start-Mdms.ps1` from the parent workspace in PowerShell. It starts PostgreSQL, RabbitMQ, the API, the worker, React, and Razor Pages. The two frontends share the Compose PostgreSQL database through the same API. After importing data from a native PostgreSQL instance, use the containerized React app and Razor Pages to keep future changes in the same database.

1. Start the existing MDMS-Backend Compose project using its current environment configuration. To reuse the database already in service, use the existing project and volumes. A fresh Compose database does not contain records from a separately installed PostgreSQL server.
2. In MDMS-Frontend, copy `.env.example` to `.env` if you do not already have one. The defaults target the backend Compose network `mdms-phase3_mdms-network` and the service `http://mdms-api:8080/`. Set `MDMS_SHARED_NETWORK` and `RAZOR_BACKEND_URL` if the running stack uses different names. Use a trailing slash in the API URL. The Compose setup sends `localhost` in the API Host header to match the backend host allowlist. If your backend requires a different allowed hostname, set `RAZOR_BACKEND_HOST_HEADER`.
3. Run `docker compose up -d --build` from MDMS-Frontend. Open `http://localhost:5102/login`. Use `RAZOR_WEB_PORT` if that port is in use.
4. Check `http://localhost:5102/healthz` for Razor process liveness. Test sign-in as well to verify the API connection and user database.
5. Run `docker compose logs -f mdms-razor` for application logs. Run `docker compose down` from MDMS-Frontend to stop Razor Pages. Keep the existing backend deployment running for React and other clients.

The Razor project uses a separate Compose project and one volume for its authentication cookie keys. The external network has to exist before starting Razor Pages. The local Docker HTTP port is bound to loopback. For remote deployment, terminate TLS at the hosting proxy and configure forwarding and cookie security for that environment.

## Local development without the Razor container

Start the API against the intended development database and start RabbitMQ and the Worker for command execution. Set `BackendApi__BaseUrl` if the API differs from the default `http://localhost:5000/`. Run `dotnet run --no-launch-profile -- --urls http://localhost:5102` in MDMS-Frontend. The same login and authorization rules apply in both modes.

## Workflows by role

| Area | Consumer | Zone administrator | Enterprise administrator |
| --- | --- | --- | --- |
| Account | Sign in, recover password, change a temporary password, manage profile and session | Same account workflows | Same account workflows |
| Diagnostics and readings | Read assigned meter data and recent readings | View and manage meters in the assigned zone | View and manage meters across zones |
| Alerts and notifications | View alerts and notifications | Review scoped alerts and resolve them where permitted | Review alerts across zones |
| Billing and payments | View bills, download PDF statements, start Razorpay checkout, verify or reconcile payment, view payment history and download a receipt | View scoped billing totals and trends | View enterprise billing totals and trends, generate bills for a completed month, run billing automation |
| Bulk commands | Access is denied | Submit, monitor, retry and export eligible commands where permitted | Submit and monitor enterprise or scoped commands, retry and export |
| Administration | Profile and display settings | Manage zone customers and meters, CSV imports, reports and zone settings | Manage zones, meters, users, permissions, audit logs, reports, and enterprise settings |

Public receipt verification uses `/verify-receipt/{receiptNumber}`. It displays only fields exposed by the public verification endpoint. The API's configured frontend origin remains the canonical destination for links it sends in emails or embeds in receipts. A shared API can serve both portals while generating links for one canonical origin.

## Backend operations

- Authentication and role enforcement live in MDMS-Backend. Browser forms use antiforgery tokens and the frontend keeps gateway secrets and API credentials out of page markup.
- Meter commands are persisted with outbox records before API acceptance. Keep the existing command dispatcher and Worker enabled. Razor Pages subscribes to the backend command hub through its authenticated same-origin relay and refreshes scoped API results when changes arrive. HTTP polling covers temporary hub outages and stops at completion. The dashboard also shows analytics, retry and CSV export where permissions allow them.
- Live readings use the meter hub with a five-second HTTP refresh through the authenticated Razor Pages endpoint. Available data depends on stored readings and whether the existing meter simulator is running.
- Razorpay must be enabled and configured in the shared backend for checkout. The browser receives the gateway's public checkout key and order number. The backend verifies payment signatures, reconciles status and decides whether a bill is paid. Test with a Razorpay test account.
- PostgreSQL migrations, billing jobs, alert evaluation, notification delivery, RabbitMQ topology, SMTP, SMS, and Razorpay webhooks remain managed by MDMS-Backend.
- Configure access in the Enterprise permissions matrix. For commands, submission and history use the `bulk-commands.*` entries. Retry, analytics and export also use the corresponding advanced command permissions enforced by the API.

## Verification and troubleshooting

Run `dotnet build` and `docker compose --env-file .env.example config --quiet` from MDMS-Frontend. Test one login per role, scoped billing and history, one command submission and result, a test-mode payment and its receipt, and the permission matrix. If login fails in Docker, first check that the backend API container is healthy and reachable by its service name on the configured external network. If commands stay queued, check the API outbox and Worker logs in the backend stack. Do not delete backend volumes to resolve frontend configuration issues.

For step-by-step role workflows, see the [Razor Pages workflow guide](docs/WORKFLOWS.md).
