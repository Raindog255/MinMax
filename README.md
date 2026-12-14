# MinMax

Personal workout regimen designer + phone runner. ASP.NET Core 8 API + Blazor WASM PWA against Postgres.

Phase 1: exercise library and regimen designer.  
Phase 2: phone workout runner (set logging, rest timer, wake lock, rest cues, resume, history).

## Prerequisites

- .NET 8 SDK (or newer SDK that can target `net8.0`)
- Docker Desktop with SpotHub’s Postgres compose running
- SpotHub repo at `C:\Dev\SpotHub` (shares the `catalog-db` container)

## Database

MinMax uses a **second database** named `workout` inside SpotHub’s existing Postgres 16 container (host port **5433**).

### One-time create (existing volume)

```powershell
cd C:\Dev\SpotHub
docker compose up -d
docker compose exec catalog-db psql -U mote -d mote -c "CREATE DATABASE workout;"
```

### Fresh volumes

SpotHub’s compose mounts `docker/init-workout-db.sql` into `/docker-entrypoint-initdb.d/`, so a brand-new `mote-catalog` volume creates `workout` automatically.

Connection string:

```text
Host=localhost;Port=5433;Database=workout;Username=mote;Password=mote
```

## Configure

API (`src/MinMax.Service/appsettings.json`):

- `ConnectionStrings:Workout` — as above
- `Service:ApiKey` — shared Bearer token (default `minmax-dev-key-change-me`)

Web (`src/MinMax.Web/wwwroot/appsettings.json`):

- `Api:BaseUrl` — `http://localhost:5080/`
- `Api:Key` — same value as `Service:ApiKey`

## Run locally

Terminal 1 — API (migrates on startup):

```powershell
cd C:\Dev\MinMax
dotnet run --project src/MinMax.Service
```

Terminal 2 — Blazor PWA:

```powershell
cd C:\Dev\MinMax
dotnet run --project src/MinMax.Web
```

- API: http://localhost:5080 (Swagger in Development; `/health` is open)
- UI: http://localhost:5081

Auth header for API calls:

```http
Authorization: Bearer minmax-dev-key-change-me
```

## Phase 2 runner

- **Start** from Workout picker, regimen overview “Start”, or `/workout?dayId=…`
- **Log** weight / reps / RPE / %1RM per set; complete or skip
- **Rest timer** uses prescription rest (else exercise default)
- **Screen Wake Lock** via JS interop while a session is active
- **Flat blank mode** (optional): near-black overlay when the phone lies flat (orientation). **Browsers cannot set backlight brightness** — blank mode is UI-only
- **Rest-end cues**: vibrate / sound / both / silent (Settings)
- **Resume** in-progress session after refresh (API + `localStorage`)
- **History**: recent sessions + expandable set detail; last weights shown on the current exercise

### Platform notes (Android first)

| Feature | Android Chrome | iOS Safari |
| --- | --- | --- |
| Screen Wake Lock | Supported when visible | Generally unavailable |
| Fullscreen | Works after gesture | Limited / may ignore |
| Vibration | Supported | Not available |
| Web Audio beep | Supported after gesture | Usually OK after gesture |
| Device orientation (flat) | Works on HTTPS / localhost | May require permission prompt |
| Brightness API | **None** (blank overlay only) | **None** |

For phone testing against a home PC, use Tailscale / Cloudflare Tunnel later; local `dotnet run` is enough on desktop.

## Solution layout

```text
src/
  MinMax.Service/          Minimal APIs + Bearer gate
  MinMax.Application/      DTOs / contracts
  MinMax.Infrastructure/   EF Core 8 + Npgsql 8.0.11 + migrations
  MinMax.Web/              Blazor WASM PWA (designer + runner)
tests/
  MinMax.Tests/
```

## SpotHub coupling

Code is **not** shared with SpotHub. The only shared resource is the Docker Postgres container. SpotHub change for MinMax:

- `docker/init-workout-db.sql`
- compose volume mount for that init script
