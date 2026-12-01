# Truck Parking

**Real-time truck yard management: a plate-recognition camera on the gate feeds a live lot map, a history you can audit, and a desktop client that keeps working when the network doesn't.**

Built with .NET 9, ASP.NET Core, Blazor Server, SignalR, EF Core and WinForms.

<!-- Add a screenshot or GIF of the dashboard here, e.g.:
![Live lot map](docs/dashboard.png)
-->

---

## Why it exists

Industrial sites move dozens of trucks a day through a fenced yard, and keeping track of them often comes down to a notebook at the gate. Nobody knows at a glance which bays are free, how long a truck has been waiting, or how much time a carrier spent on site last month.

This project turns that into a live system:

- **Hands-free check-in.** An ANPR / license-plate camera makes one HTTP call when a truck arrives and another when it leaves. The server assigns the bay and starts the clock, and nobody has to type anything.
- **Everyone sees the same lot, instantly.** Every entry, exit or relocation goes out over SignalR, so the gate PC, the office dashboard and the phone in the yard all update within the same second.
- **Built for unreliable networks.** The desktop client buffers entries and exits locally when the server is unreachable and replays them automatically when the connection comes back, so no truck goes unrecorded.

## Features

### Live lot map
- A 2D schematic of the yard, with bays colored by occupancy and updated live.
- Hover a bay to see the plate, the country and a duration counter that keeps running.
- Click an occupied bay to jump straight to that truck's full history.
- Works on phones: responsive layout, wrapping navigation, scrollable tables.

### Smart bay assignment
- Bays are auto-assigned (lowest free bay first), or an operator can choose one on a visual picker.
- If the chosen bay was taken a moment earlier, the entry is **reassigned gracefully** rather than rejected, and every client is told where the truck actually went.
- Admins can **relocate** a parked truck to another bay without breaking its session or resetting its timer.

### History and reporting
- Paginated history with trucks still inside listed first, then completed stays from newest to oldest.
- Filter by plate. The filter is a deep link (`/history?plate=B123XYZ`), and an exact match shows the truck's **total time on site** across all its visits.
- **CSV export** with plate and date-range filters, grouped per truck with a `TOTAL` row for each, ready to open in Excel. The web app and the desktop client produce identical files.
- Each session records the truck's country of origin.

### Administration
- Add, remove and restore bays at runtime from the admin panel, with no restart or config edit.
- Removing a bay is a soft delete, so it can be restored later. A bay with a truck parked in it can't be removed.
- Changes to the lot are protected by an admin password checked on the server.

### Two clients, one source of truth
| Client | Built with | Best for |
|---|---|---|
| **Web dashboard** | Blazor Server + SignalR | Office screens, wall displays, phones |
| **Desktop client** | WinForms (.NET 9) | The gate PC: offline buffering, history view, SVG map export |

Both talk to the same API, so the data is always consistent, whichever screen you're looking at.

## Architecture

```mermaid
flowchart LR
    CAM[Plate-recognition camera] -- "POST /Trucks/entry · exit" --> API
    DESK[Desktop client<br/>WinForms · offline buffer] -- REST --> API
    API[ParkingApp.Api<br/>ASP.NET Core + SignalR hub] <--> DB[(SQLite<br/>EF Core)]
    API -- "LotChanged (SignalR)" --> WEB[ParkingApp.Web<br/>Blazor Server]
    WEB -- REST --> API
    WEB --> BROWSER[Browsers & phones]
```

The solution is split into clean layers:

| Project | Role |
|---|---|
| **ParkingApp.Api** | REST controllers, SignalR hub, admin-password filter, OpenAPI + Swagger UI. Runs as a Windows Service out of the box. |
| **ParkingApp.Services** | Business rules: bay allocation, reassignment, relocation, history and CSV export, behind `IParkingServices` / `IParkingRepository`. |
| **ParkingApp.Models** | EF Core `ParkingDbContext`, entities, DTOs, migrations, response envelope helpers. |
| **ParkingApp.Web** | Blazor Server UI: dashboard and lot map, manual entry, history, admin. |
| **ParkingApp.Client** | Native Windows desktop client with offline buffering and replay. |
| **ParkingApp.Tests** | xUnit test suite covering the service layer, CSV export and admin auth. |

## Quick start

Requires the [.NET 9 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet run --project ParkingApp.Api    # API  -> http://localhost:5001  (Swagger UI at /swagger in Development)
dotnet run --project ParkingApp.Web    # Web  -> http://localhost:5000
```

Open http://localhost:5000. The SQLite database is created and migrated automatically on first run.

On Windows, `start_all.ps1` starts the API, the web app and the desktop client together.

In Development the admin password is `dev-admin` (`ParkingApp.Api/appsettings.Development.json`). **Set your own** under `Admin:Password` for any real deployment.

## Camera integration

A plate-recognition camera (or any other system) needs just two calls:

```http
POST /Trucks/entry   {"plate": "B123XYZ"}
  200 → {data: {plate, spotNumber, entryTimeUtc, ...}}   bay auto-assigned
  409 → lot full | plate already inside
  400 → empty plate

POST /Trucks/exit    {"plate": "B123XYZ"}
  200 → {data: {plate, spotNumber, entryTimeUtc, exitTimeUtc, duration}}
  404 → no open session for this plate
```

`entry` also accepts optional `spotNumber` (a preferred bay) and `country` fields. Plates are normalized (uppercase, with spaces and dashes removed), and all times are stored in UTC.

<details>
<summary><b>Full API reference</b></summary>

| Method | Endpoint | Description |
|---|---|---|
| `POST` | `/Trucks/entry` | Register a truck entering |
| `POST` | `/Trucks/exit` | Register a truck leaving |
| `PUT` | `/Trucks/relocate` 🔒 | Move a parked truck: `{sourceSpotNumber, destinationSpotNumber}` |
| `GET` | `/Lot` | Lot summary and per-bay status |
| `GET` | `/History?plate=&offset=&postsPerPage=` | Paginated sessions (default 25 per page, max 99) |
| `GET` | `/History/export?plate=&from=&to=` | CSV export |
| `GET` | `/Spots` | Bay registry, including removed bays |
| `POST` | `/Spots` 🔒 | Add a bay |
| `DELETE` | `/Spots/{number}` 🔒 | Remove a bay |
| `POST` | `/Spots/{number}/restore` 🔒 | Restore a removed bay |

🔒 requires the `X-Admin-Password` header.

Successful responses use the envelope `{ "data": { ... }, "error": null }`. Errors return `{ "code": "409", "message": "..." }` with the matching HTTP status.

SignalR hub: `/hubs/parking`, which broadcasts `LotChanged` after every change.

A ready-to-use [Bruno](https://www.usebruno.com/) collection lives in `Tools/Bruno/Parking Collection`.
</details>

## Configuration

| Setting | Where | Notes |
|---|---|---|
| Initial bay count | `Parking:TotalSpots` in `ParkingApp.Api/appsettings.json` | Seeds bays 1..N on first run. After that, manage bays from the admin panel. |
| Database | `ConnectionStrings:Parking` | SQLite file, auto-migrated on startup |
| Admin password | `Admin:Password` | Empty means admin actions are disabled |
| Ports | `Urls` in each app's `appsettings.json` | API 5001, Web 5000 |
| API address for the web app | `Api:BaseUrl` in `ParkingApp.Web/appsettings.json` | |
| API address for the desktop client | `ApiUrl` in `ParkingApp.Client/appsettings.json` | See `appsettings.example.json` |

## Spec-driven development

Every feature was designed before it was built, using [OpenSpec](https://github.com/Fission-AI/OpenSpec). Each capability (lot map, manual bay selection, relocation, CSV export, offline desktop client and more) has a living specification in [`openspec/specs`](openspec/specs) with requirements written as testable *WHEN / THEN* scenarios. The specs are the source of truth, and the code and tests follow from them.

## Tests

```bash
dotnet test
```

## Deployment

The API calls `UseWindowsService()`, so it installs directly as a Windows Service:

```powershell
dotnet publish ParkingApp.Api -c Release -o C:\apps\parking-api
sc.exe create ParkingApi binPath= "C:\apps\parking-api\ParkingApp.Api.exe" start= auto
```

Host the web app the same way (after adding `UseWindowsService()`), behind IIS, or in a container.

## Database migrations

```bash
dotnet ef migrations add <Name> --project ParkingApp.Models --startup-project ParkingApp.Api --output-dir Migrations
```
