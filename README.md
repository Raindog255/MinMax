# MinMax

Personal workout regimen designer + phone runner. ASP.NET Core 8 API + Blazor WASM PWA against Postgres.

Phase 1: exercise library and regimen designer.  
Phase 2: phone workout runner (set logging, rest timer, wake lock, rest cues, resume, history) + Android Add to Home Screen.  
UI rework: one design system across every page, a sheet-style designer that saves as you type, and a runner with a fixed log area and a clock-based rest timer.  
Also: invite-link auth foundation + GitHub Actions CI.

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

- `Api:BaseUrl` — `http://localhost:5080/` (trailing slash required). Desktop keeps localhost; when you open the UI from a phone via LAN/Tailscale hostname, the WASM host **rewrites** the API host to match the page so you usually do not need a rebuild.
- `Api:Key` — same value as `Service:ApiKey`

API CORS (`Service:Cors:AllowedOrigins`): empty = allow any origin (default for home use with Bearer tokens). Set an explicit origin list if you want to lock it down.

## Run locally (Phase 1 + Phase 2)

Terminal 1 — API (migrates on startup; binds **0.0.0.0:5080** for LAN + loopback):

```powershell
cd C:\Dev\SpotHub; docker compose up -d
cd C:\Dev\MinMax
dotnet run --project src/MinMax.Service
```

Terminal 2 — Blazor PWA (designer + runner; binds **0.0.0.0:5081**):

```powershell
cd C:\Dev\MinMax
dotnet run --project src/MinMax.Web
```

Or one helper (starts both):

```powershell
cd C:\Dev\MinMax
.\scripts\run-home.ps1
```

- API: http://localhost:5080 (Swagger in Development; `/health` is open)
- UI: http://localhost:5081 → **Train**, **Regimens** (and Exercises), **History**, **Progress** (and Heatmap), **Settings** (and Invites)
- Phone (same Wi‑Fi or Tailscale): see **Home phone access** below

Auth header for API calls (shared household key — still the default local Luke path):

```http
Authorization: Bearer minmax-dev-key-change-me
```

### Quick smoke (runner)

1. **Regimens** → name a new one → add a day → type an exercise name and press Enter → fill in sets, reps, weight and rest. It saves as you go. For a new exercise, the list also offers it as timed or cardio, and those rows take a time (and distance) instead of reps.
2. Open **Train** → start the day it suggests, or any other.
3. Adjust weight and reps, tap an RPE if you want one → **Log set** → the rest timer runs. During the rest, the RPE row rates the set you just did.
4. Refresh during the rest → the workout and the remaining rest are still there.
5. On a timed or cardio set: **Start** → the timer counts up, gives the cue at the target and keeps counting → **Done** → **Log set**. Refresh while it runs and it carries on.
6. In the designer, **Add warmup** above a day's exercises and start that day → the warmup comes first → **Check off set** moves on with no rest timer, and **Skip warmup** goes straight to the exercises.
7. Settings → When a timer ends (both / vibrate / sound / silent) → **Test it**.
8. **Finish workout** → History opens on the workout you just did.

### Home phone access (LAN / Tailscale — no paid hosting)

Run API + Web on the home PC as usual. Both listen on **all interfaces** (`0.0.0.0`) as well as loopback.

1. Print URLs for this PC:

```powershell
.\scripts\show-home-urls.ps1
```

2. For a phone on the same Wi‑Fi, allow inbound TCP the first time (elevated). The HTTPS route below doesn't need this.

```powershell
.\scripts\allow-lan-firewall.ps1
```

The rules cover networks Windows has set to **Private** or **Domain** only. On a network set to **Public** they have no effect, so the phone still can't connect. Check with `Get-NetConnectionProfile`. If it's your own home network, set that connection to Private in Windows Settings rather than opening the ports on Public networks.

3. On the phone browser, open the **Web** URL (not the API):

| Path | Example |
| --- | --- |
| Tailscale with HTTPS (recommended) | `https://<pc-name>.<tailnet>.ts.net:8443` |
| Same Wi‑Fi (LAN) | `http://<pc-lan-ip>:5081` |
| Tailscale without HTTPS | `http://<tailscale-ip>:5081`, only while HTTPS isn't set up |
| Desktop | `http://127.0.0.1:5081` |

API is on the same host at port **5080**. Opening the UI from a non-localhost host auto-points `Api:BaseUrl` at that host’s `:5080`.

**Secure context / PWA:** Android Chrome treats `http://localhost` as secure; plain `http://192.168…` or `http://100.…` is **not** a secure context, so keeping the screen on, blanking when the phone lies flat, and installing are blocked there. Logging sets still works. **Settings → This device** shows what the browser allows.

### HTTPS through Tailscale

This is what lets the phone keep its screen on, blank when it lies flat, and install the app. It works at home and away, and the free personal plan is enough. **Not tried on a real tailnet yet.**

Before you start:

- Install Tailscale on the PC and the phone, and sign both in to the same tailnet (`tailscale up` on the PC).
- In the Tailscale admin console, under **DNS**, turn on **MagicDNS** and **HTTPS Certificates**.
- Certificates are listed in a public log, so the PC's full name (`<pc-name>.<tailnet>.ts.net`) becomes public. Rename the PC in Tailscale first if you'd rather not show its name. The log doesn't let anyone connect.

With the API and web app running on the PC:

```powershell
tailscale serve --bg --https=8443 http://127.0.0.1:5081
tailscale serve --bg --https=5080 http://127.0.0.1:5080
tailscale serve status
```

Then open `https://<pc-name>.<tailnet>.ts.net:8443` on the phone. `tailscale serve status` shows the exact name.

- **Why 8443:** IIS holds port 443 on the current home PC. On a PC without IIS, `--https=443` is fine and the address needs no port.
- **Why 5080 as well:** an HTTPS page can't call an HTTP API, so the UI calls `https://<same host>:5080`. Keep that port. On Windows it can be served while the API itself listens on `0.0.0.0:5080` (checked with stand-in listeners, not with Tailscale).
- **Use only the HTTPS address after this.** With 5080 served over HTTPS, `http://<tailscale-ip>:5081` should still load the page but not its data. That comes from reading Tailscale's source and hasn't been tested.
- **No firewall rule is needed** for this route.
- **Never use `tailscale funnel`.** It puts the app on the public internet, and the household key is part of the web app, so anyone could read and change everything. `tailscale serve` stays inside your tailnet.

To turn it off:

```powershell
tailscale serve --https=8443 off
tailscale serve --https=5080 off
```

### Android Add to Home Screen

1. Open the UI in **Android Chrome** through the Tailscale HTTPS address, or `adb reverse` to localhost ([secure context](https://developer.mozilla.org/en-US/docs/Web/Security/Secure_Contexts) rules apply for install / Wake Lock).
2. Plain HTTP over LAN or Tailscale is fine for basic runner testing, but Chrome won't install the app from it.
3. Chrome menu → **Install app** / **Add to Home screen**. Train and Settings also show an **Install** button when `beforeinstallprompt` fires.
4. Manifest: `wwwroot/manifest.webmanifest` (any + maskable 192/512 icons). Service worker: registered from `index.html`; published builds cache the Blazor shell via `service-worker.published.js`.

### Offline (static shell only)

- **Cached:** Blazor WASM framework, CSS/JS/icons/manifest, app shell (`index.html`). Dev SW uses network-first with cache fallback; published SW precaches the asset manifest.
- **Not offline:** API calls (start/log/finish session, regimens, history, settings). Without the home PC API reachable, the shell may open but data actions fail. There is **no** offline write queue yet — keep the phone on LAN/Tailscale while working out.
- Optional later: small queue/retry for set logs; not implemented here.

Published static host (optional, still needs the API somewhere reachable):

```powershell
dotnet publish src/MinMax.Web -c Release -o artifacts/web
# serve artifacts/web/wwwroot (or the publish output) behind HTTPS; keep API reachable
```

### Invite-link auth (siblings later)

- `POST /invites` (authenticated) creates a redeem code
- `POST /invites/redeem` is **public** — body `{ "code", "displayName" }` returns a one-time user `accessToken`
- Subsequent API calls accept either the shared `Service:ApiKey` **or** a redeemed user bearer token
- UI: **Invites** (create/list) and **Join** (`/join/{code}`)
- Regimens/exercises stay household-shared; **each person sees only their own workouts**. The API enforces this for lists, progress, heatmap and single workouts by id (someone else's returns 404). The shared key gets only the workouts with no owner, which includes everything logged before people joined.
- The shared key ships inside the web app, and a browser nobody has joined from uses it. So this keeps people's workouts apart, but it doesn't hide the household account's from someone who can open the app
- A joined person can go back to the shared key with **Settings → Switch to the household account**. Their sign-in exists only in that browser, so after switching (or clearing its data) the app can't open the workouts saved under their name
- WASM stores a redeemed token in `localStorage` (`minmax.userAccessToken`) and prefers it over `Api:Key`

### Muscle heatmap

- `GET /muscle-groups` — seeded taxonomy (~18 front/back regions)
- Exercise designer maps `exercise_muscles` (one primary + up to 4 secondaries, activation 0–1)
- `PUT /exercises/{id}/muscles` replaces mappings; create/update exercise also accept `muscles`
- `GET /progress/muscle-heat?asOf=` — intensities from recent completed sets (volume × RPE × %1RM × activation, **48h** exponential fade, 14-day lookback, BW proxy 100 lbs)
- A set logged without RPE counts as RPE 7.5, and one without %1RM isn't scaled. Targets from the plan are never used as if they were logged
- Timed sets count 4 seconds as one rep, so a 40-second hold scores like 10 reps at the same weight
- Cardio counts lightly: 10 minutes at RPE 6 scores like one set of 10 bodyweight reps, scaled by time and RPE (6 if not rated). Distance and heart rate don't change the score
- Intensity is measured against the hardest single session any muscle had in the lookback, so the map cools down on rest days
- **Progress → Heatmap**: front and back figures plus a ranked list; pick a muscle to see which exercises worked it
- Legacy `exercises.muscle_group` string stays for charts/filters

### Sample seed

With the API running:

```powershell
.\scripts\seed-sample.ps1
```

Creates sample exercises (with muscle maps) + a Push / Pull / Legs regimen (skips regimen create if it already exists; always refreshes exercise muscle maps).

### CI

GitHub Actions (`.github/workflows/ci.yml`) runs `dotnet restore` / `build` / `test` on pushes and PRs to `main`.

## Phase 2 runner features

- **Start** from Train, regimen overview “Start”, or `/workout?dayId=…`
- **Log** weight and reps per set, or skip it. RPE and %1RM are optional and start empty, with the plan's target shown beside them; one tap fills them in; fix or undo a logged set; change exercise order mid-workout
- **Exercise types**: weight and reps, time (planks, hangs, carries, with optional weight) or cardio. Cardio records time plus optional distance, RPE and average heart rate, and works out speed and pace. Distances are stored in meters, so switching between mi and km converts them
- **Warmup**: each day can start with bodyweight moves and stretches, taken from the same exercise library. They have sets plus reps or a time, and no weight, RPE or rest. On the phone each set is checked off in one tap, with no rest timer. For timed ones, **Done** saves the time held and moves on. Warmups show in History under their own heading and are left out of set counts, Progress, the heatmap and "last time"
- **Work timer** for timed and cardio sets: counts up, gives the cue at the target and runs until **Done**. It survives a refresh, and rest counts from when it stopped. You can also type the time in
- **Rest timer** uses prescription rest (else exercise default); ±15 s, skip, and it keeps time through a refresh
- **Screen Wake Lock** via JS interop while a session is active
- **Flat blank mode** (optional): near-black overlay when the phone lies flat (orientation). **Browsers cannot set backlight brightness** — blank mode is UI-only
- **Timer cues**, at the end of rest and when a set reaches its target time: vibrate / sound / both / silent (Settings)
- **Resume** in-progress session after refresh (API + `localStorage`)
- **History**: every session by month with volume and duration, expandable to each set; last time's sets shown next to today's
- **Progress**: Chart.js charts for weekly volume and cardio minutes, and per exercise weight/reps, hold times, or cardio time, distance, speed and heart rate (`GET /progress`, exercise + date filters)
- **Heatmap**: front/back body regions from `GET /progress/muscle-heat`
- **PWA**: installable standalone shell on Android Chrome

### Platform notes (Android first)

| Feature | Android Chrome | iOS Safari |
| --- | --- | --- |
| Screen Wake Lock | Supported when visible | Generally unavailable |
| Fullscreen | Works after gesture | Limited / may ignore |
| Vibration | Supported | Not available |
| Web Audio beep | Supported after gesture | Usually OK after gesture |
| Device orientation (flat) | HTTPS / localhost; newer versions ask first | May require permission prompt |
| Brightness API | **None** (blank overlay only) | **None** |
| Add to Home Screen | Install app / A2HS | Share → Add to Home Screen (no Wake Lock) |

For phone testing against a home PC, prefer **Tailscale** (or same-Wi‑Fi LAN) so the phone can hit both UI and API — see **Home phone access**. Screen-on, flat blanking and installing need the HTTPS route. Local `dotnet run` is enough on desktop. Paid hosting is not required.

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
