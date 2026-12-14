# MinMax

Personal workout regimen designer (Phase 1). ASP.NET Core 8 API + Blazor WASM PWA against Postgres.

Phase 1 covers the **exercise library** and **regimen designer** only. Session logging / phone runner is Phase 2.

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

Terminal 2 — Blazor designer:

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

## Solution layout

```text
src/
  MinMax.Service/          Minimal APIs + Bearer gate
  MinMax.Application/      DTOs / contracts
  MinMax.Infrastructure/   EF Core 8 + Npgsql 8.0.11 + migrations
  MinMax.Web/              Blazor WASM PWA (designer)
tests/
  MinMax.Tests/
```

## SpotHub coupling

Code is **not** shared with SpotHub. The only shared resource is the Docker Postgres container. SpotHub change for MinMax:

- `docker/init-workout-db.sql`
- compose volume mount for that init script

## Phase 1 vs leftover

**Done:** exercises CRUD, regimens + ordered days + prescriptions (sets/reps/weight/RPE/%1RM/rest), overview, migrations including `sessions` / `session_sets` schema stubs, Bearer auth, README.

**Not in Phase 1:** session logging UI, wake lock / fullscreen runner, invite auth, charts, hosting.
