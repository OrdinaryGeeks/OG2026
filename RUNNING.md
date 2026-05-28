# Running OrdinaryGeeks

This doc explains, end to end, how to bring up everything in this repo: the consolidated `.NET` backend, the React/Vite frontend, and the Flutter mobile apps. It assumes you're starting from a clean checkout and have nothing else.

If you want the shortest path to "see something working," skip to **[Path 1 — Backend + Frontend, locally](#path-1--backend--frontend-locally)**.

## What you have

```
MayProjects/
├── README.md                            # top-level overview + pointers
├── RUNNING.md                           # this file
│
├── OrdinaryGeeksBackend/                # one .NET 9 ASP.NET Core host for every section
│   ├── OrdinaryGeeksBackend.slnx
│   ├── README.md
│   ├── src/                             # OrdinaryGeeks.Api (host) + OrdinaryGeeks.Shared (Identity/JWT)
│   │   │                                #   + one OrdinaryGeeks.<Section> class library per product:
│   │   │                                #   Arcade, Atelier, TLife, PriceProof, CanvasVoices, Wardrobe,
│   │   │                                #   ImportantDocs, VersusConnect, Budget, GrillCook,
│   │   │                                #   GroupNoteTake, Casino, ShuffleUp
│   │   └── OrdinaryGeeks.Api/Program.cs # wires every Add<Section>Module(...) + maps the SignalR hubs
│   ├── tests/OrdinaryGeeks.ShuffleUp.Tests/   # card-game engine tests (the only backend test project)
│   └── tools/OrdinaryGeeks.DbMigrator/  # CLI for applying every section's migrations
│
├── OrdinaryGeeksFrontend/               # Vite + React 18 SPA (port 5173), 14 lazy-loaded sections
│   ├── README.md
│   ├── package.json
│   ├── vite.config.ts                   # proxies /api and /hubs (ws:true) to the backend
│   └── src/sections/{arcade,atelier,tlife,priceproof,wardrobe,canvasvoices,importantdocs,
│                     versusconnect,grillcook,budget,groupnotetake,casino,shuffleup,admin}/
│
└── OrdinaryGeeksMobile/                 # Melos workspace, 12 app folders (13 installables)
    ├── README.md
    ├── melos.yaml
    ├── packages/ordinarygeeks_auth/     # shared auth client
    └── apps/
        ├── atelier/{client_app,vendor_app}
        ├── canvasvoices
        ├── priceproof
        ├── transformative-flutter       # the TLife app (Body/Community/Spirit/Mind pillars)
        ├── wardrobe
        ├── important_document_tracker
        ├── versusconnect                # nearby events / map / friends / ratings
        ├── budget                        # encrypted snapshot sync
        ├── grillcook                     # cook timer + local notifications
        ├── groupnotetake                 # class study groups
        ├── casino                        # spending tracker
        └── shuffleup                     # real-time card games (SignalR)
```

## Prerequisites by path

Don't install everything — pick the path you actually want.

| Want to run | You need |
|---|---|
| Backend alone | .NET 9 SDK, SQL Server 2019+ (or Docker) |
| Frontend alone (against a running backend) | Node 18+ |
| **Backend + Frontend** (the main path) | .NET 9 SDK, SQL Server, Node 18+ |
| A single mobile app | Flutter 3.16+ (Dart 3.11+) + the Android or iOS toolchain |
| Apply DB migrations | .NET 9 SDK; backend doesn't need to be running |
| Mint an admin user for the Crossword Builder | running backend + a SQL client (or `sqlcmd`) |

---

## Path 1 — Backend + Frontend, locally

### 1. Bring up SQL Server

Easiest: Docker. The image works on Linux, macOS, and Windows.

```bash
docker run -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=YourStrong!Pass1" \
  -p 1433:1433 --name og-db -d mcr.microsoft.com/mssql/server:2022-latest

# Wait ~10 seconds for it to come up, then create the DB:
docker exec og-db /opt/mssql-tools18/bin/sqlcmd -S localhost -U SA \
  -P 'YourStrong!Pass1' -C -Q "CREATE DATABASE OrdinaryGeeks"
```

Or use any local SQL Server / Azure SQL — anything that speaks TDS. One database holds Identity (`dbo`) + every section's tables (`arcade`, `atelier`, `tlife`, `priceproof`, `canvasvoices` schemas).

### 2. Configure the backend

Create `OrdinaryGeeksBackend/src/OrdinaryGeeks.Api/appsettings.Development.json` (or edit `appsettings.json`). The minimum keys you need:

```jsonc
{
  "ConnectionStrings": {
    "Default": "Server=localhost,1433;Database=oawjf;awfj;User Id=aewfaef;Password=YourStrong!Pass1;TrustServerCertificate=True;Encrypt=True;"
  },
  "Jwt": {
    "SigningKey": "REPLACE_ME_WITH_AT_LEAST_32_BYTES_OF_RANDOM_BASE64",
    "Issuer": "afawefaef",
    "Audience": "awfeawefaef.clients",
    "AccessTokenLifetimeMinutes": 60
  },
  "Arcade": {
    "Auth": { "SigningKey": "REPLACE_ME_WITH_ANOTHER_32_BYTE_KEY" },
    "GameServer": { "WsBaseUrl": "ws://localhost:5081" }
  },
  "Cors": {
    "AllowedOrigins": [ "http://localhost:5173" ]
  }
}
```

Generate the JWT signing keys with `openssl rand -base64 48`. Anything ≥ 32 chars works.

For production, **don't commit real secrets** — prefer User Secrets (`dotnet user-secrets set "Jwt:SigningKey" "..."` from inside `src/OrdinaryGeeks.Api/`) or env vars (`Jwt__SigningKey=...` — double underscore is the section separator).

### 3. Apply database migrations

The migrator runs every section's migrations in dependency order (Identity first, then the section schemas). It's idempotent — re-runs on an up-to-date DB are no-ops.

```bash
cd OrdinaryGeeksBackend
dotnet run --project tools/OrdinaryGeeks.DbMigrator -- migrate
```

You should see Identity first, then every section context, then a final line:
- `AppDbContext (Identity): applying N migrations` (creates `AspNetUsers`, `AspNetRoles`, etc.)
- `ArcadeDbContext`, `AtelierDbContext`, `TLifeDbContext`, `PriceProofDbContext`, `CanvasVoicesDbContext`, `WardrobeDbContext`, `ImportantDocsDbContext`, `VersusConnectDbContext`, `BudgetDbContext`, `GrillCookDbContext`, `GroupNoteTakeDbContext`, `CasinoDbContext`, `ShuffleUpDbContext`: `applying ...`
- `All migrations applied.`

> `DbMigrator` is the complete migrator (every context, dependency-ordered). The convenience script `migrate.ps1` only updates the seven newest contexts via `dotnet ef database update` — use it for quick iteration on those, but `DbMigrator` for a fresh DB.

### 4. Run the backend

```bash
dotnet run --project OrdinaryGeeksBackend/src/OrdinaryGeeks.Api/OrdinaryGeeks.Api.csproj --launch-profile http
```

It binds to `http://localhost:5080`. On first boot the registered `IStartupTask` seeders run automatically:

- **Identity roles** (`Admin`, `User`) are created if missing.
- **Steeple** seeds four traditions (Christianity / Islam / Hinduism / Buddhism), one introductory 5-day track each, drawn from public-domain translations.
- **Mind** seeds 6 themed word lists + 15 brain teasers.
- **Crosswords** seeds one starter puzzle, "Transformation Words — Starter."

Hit `http://localhost:5080/swagger` to confirm — Swagger UI lists every controller. You can also try `http://localhost:5080/api/health/ready`.

### 5. Run the frontend

```bash
cd OrdinaryGeeksFrontend
npm install      # one-time
npm run dev      # http://localhost:5173
```

Vite's dev server proxies `/api/*` and `/hubs/*` to `http://localhost:5080`, so the SPA can talk to both REST endpoints and the SignalR hubs without a CORS round-trip.

Open `http://localhost:5173`, click **Register**, then in the resulting account screen pick a section to enter — TLife will land you on the dashboard.

### 6. (Optional) Promote yourself to admin

The Crossword Builder and the admin-users page are gated behind the `Admin` role. To grant it to your account, easiest path is to update the DB directly:

```bash
docker exec og-db /opt/mssql-tools18/bin/sqlcmd -S localhost -U SA -P 'YourStrong!Pass1' -C -d OrdinaryGeeks -Q "
DECLARE @uid NVARCHAR(450) = (SELECT TOP 1 Id FROM AspNetUsers WHERE Email = 'you@example.com');
DECLARE @rid NVARCHAR(450) = (SELECT TOP 1 Id FROM AspNetRoles WHERE Name = 'Admin');
INSERT INTO AspNetUserRoles (UserId, RoleId) VALUES (@uid, @rid);"
```

Log out and back in — the JWT issued on the next login carries the `Admin` claim, and the **Admin: Crosswords** nav item appears in the TLife sidebar.

---

## Path 2 — Backend only (no frontend)

Same as Path 1, steps 1–4. Use `http://localhost:5080/swagger` to exercise endpoints. Useful when you want to script puzzle/group creation or test the API directly.

Example: register + create an accountability group:

```bash
# Register (auto-opts you into TLife)
curl -X POST http://localhost:5080/api/auth/register \
  -H 'Content-Type: application/json' \
  -d '{"email":"you@example.com","password":"Hunter12345!","displayName":"Test","sections":["tlife"]}'

# Login (note: copy the accessToken from the response)
TOKEN=$(curl -s -X POST http://localhost:5080/api/auth/login \
  -H 'Content-Type: application/json' \
  -d '{"email":"you@example.com","password":"Hunter12345!"}' | jq -r .accessToken)

# Create an open accountability group
curl -X POST http://localhost:5080/api/tlife/groups \
  -H "Authorization: Bearer $TOKEN" \
  -H 'Content-Type: application/json' \
  -d '{"name":"Morning Runners","description":"Daily check-ins","privacy":"open","focus":"cardio-and-running"}'
```

---

## Path 3 — Frontend only (against a running backend)

If a backend is already running somewhere (local, dev, prod), point Vite at it via env var:

```bash
cd OrdinaryGeeksFrontend
echo "VITE_API_BASE=https://api.your-host.example.com" > .env.local
npm install
npm run dev
```

Vite's proxy will route `/api/*` and `/hubs/*` to `$VITE_API_BASE`. SignalR negotiation goes through the same proxy, so live group-chat works in dev.

---

## Path 4 — Flutter mobile app (transformative-flutter / TLife)

The TLife app is in `apps/transformative-flutter`. It's the most fully-featured app in the workspace and exercises every TLife pillar.

### 1. Bootstrap the Melos workspace

```bash
cd OrdinaryGeeksMobile
dart pub global activate melos
dart pub global run melos bootstrap          # pub get for every package + every app
```

### 2. Generate platform directories (one-time per fresh checkout)

The repo intentionally doesn't commit `android/` and `ios/` folders. If they're missing:

```bash
bash tools/gen_platform_dirs.sh This doesnt work
```

& "C:\Program Files\Git\bin\bash.exe" .\tools\gen_platform_dirs.sh  This is the fix and that & is important

### 3. Configure the backend URL

The default `lib/config.dart` points at `http://10.0.2.2:5080` — the Android emulator's loopback to the host. For a physical device or production, override at build time:

```bash
cd apps/transformative-flutter
flutter run --dart-define=OG_API_BASE=https://api.your-host.example.com
```

### 4. Run the app

```bash
flutter run               # picks an attached device/emulator
flutter run -d chrome     # web build (good for quick UI checks; group chat polls, no SignalR)
```

In the app: tap the overflow menu in the home-screen AppBar — **Community**, **The Steeple**, and **Mental Challenges** are listed there alongside the body-pillar items (Meal Plans, Grocery Lists, etc.).

**Crossword authoring** is web-only. The Flutter app plays published crosswords (with autosave + hints) but doesn't expose the builder UI.

### Other Flutter apps

Every other app (`atelier/client_app`, `atelier/vendor_app`, `priceproof`, `wardrobe`, `canvasvoices`, `important_document_tracker`, `versusconnect`, `budget`, `grillcook`, `groupnotetake`, `casino`, `shuffleup`) follows the same recipe — `melos bootstrap` once at the workspace, then `flutter run` from the app folder. Each app's own `README.md` documents its features and what to test. All of them share the unified `ordinarygeeks.auth` session, so a login on one is picked up by the next launch of any other.

---

## Path 5 — Production deployment

These notes assume Azure App Service + Azure SQL, but apply to most managed hosts.

### Backend

1. **Database**: provision Azure SQL (or any TDS-speaking SQL Server). Run the migrator once against it:
   ```bash
   ConnectionStrings__Default="..." dotnet run \
     --project OrdinaryGeeksBackend/tools/OrdinaryGeeks.DbMigrator -- migrate
   ```
2. **App Service**: publish from `OrdinaryGeeksBackend/src/OrdinaryGeeks.Api/`. Configure environment variables:
   - `ConnectionStrings__Default` — production SQL connection string
   - `Jwt__SigningKey` — ≥ 32 random bytes; rotate periodically
   - `Jwt__Issuer`, `Jwt__Audience` — set per environment so tokens from dev can't be replayed in prod
   - `Arcade__Auth__SigningKey` — separate from the unified key; used for legacy Arcade room tokens
   - `Arcade__GameServer__WsBaseUrl` — points at the ArcadeForge game server, if you run it
   - `Cors__AllowedOrigins__0` — the production frontend origin (e.g. `https://app.your-host.example.com`)
   - `PriceProof__BlobStorage__ConnectionString` + `PriceProof__BlobStorage__ContainerName` — if you use PriceProof
   - `PriceProof__Push__Mode=Fcm` + `PriceProof__Push__Fcm__ProjectId` + `PriceProof__Push__Fcm__ServiceAccountKeyPath` — if you send push notifications
3. **SignalR**: the TLife group-chat hub (`/hubs/tlife/group-chat`) needs WebSockets enabled on App Service (`webSocketsEnabled=true`) and sticky-session affinity if you scale out beyond one instance. For multi-instance scale, swap in Azure SignalR Service.
4. **Startup tasks**: the first request after deploy triggers the seeders. On a populated DB they're no-ops (each guards on `if (await db.X.AnyAsync()) return;`), so re-deploys don't double-seed.
5. **Migrations on deploy**: easiest is to run the migrator as a separate step in your release pipeline before swapping slots. Don't enable EF auto-migrate on startup — keep schema changes explicit.

### Frontend

```bash
cd OrdinaryGeeksFrontend
VITE_API_BASE=https://api.your-host.example.com npm run build
# Deploy the contents of dist/ to any static host (Azure Static Web Apps, Netlify, S3+CloudFront, etc.)
```

Whichever host you use needs to:
- Serve `index.html` for any unknown path (SPA fallback) — react-router handles client-side routing.
- Forward `Authorization` headers untouched (some CDNs strip them by default).
- Allow WebSocket upgrades on `/hubs/*` if you proxy through it; or let the SPA hit the backend directly.

### Mobile apps

- Bump `version:` in each app's `pubspec.yaml`.
- Build with the production backend URL:
  ```bash
  flutter build apk --release --dart-define=OG_API_BASE=https://api.your-host.example.com
  flutter build ipa --release --dart-define=OG_API_BASE=https://api.your-host.example.com
  ```
- Submit to Play Store / TestFlight as usual. Each app has its own Firebase project today — see the "Firebase project consolidation" follow-up in `OrdinaryGeeksMobile/README.md` if you want to consolidate.

---

## Troubleshooting cheat sheet

| Symptom | Cause | Fix |
|---|---|---|
| `dotnet run` says "Cannot open database 'OrdinaryGeeks'" | DB doesn't exist or connection string wrong | Re-run the `CREATE DATABASE` in step 1.1, or fix `ConnectionStrings:Default`. |
| `dotnet run` says "IDX10703: Could not create the SignatureProvider" | `Jwt:SigningKey` is too short | Generate one with `openssl rand -base64 48`. |
| Migrator says "object already exists" on a fresh DB | DB has stale tables from an earlier run | Drop the DB and recreate; re-run the migrator. |
| Backend up, frontend can't reach `/api/*` | Vite proxy target wrong, or backend on a non-default port | Confirm `VITE_API_BASE` (or default `http://localhost:5080`) matches where the backend bound. |
| Login works but every subsequent request is 401 | JWT signing key rotated since the token was issued | Log out, log back in. |
| Crossword "Reveal word" / "Hint" returns 401 | Token expired mid-game | The autosaved draft survives — log back in, re-open the puzzle. |
| Group chat sends but other clients don't see it | SignalR WebSocket failed to negotiate | Check `/hubs/tlife/group-chat/negotiate` returns 200. WebSockets must be enabled at the host. The fallback (long-polling) works but is slower. |
| Mobile app shows "Connection refused" | `OG_API_BASE` not set, or the device can't reach the host | For Android emulator default to `http://10.0.2.2:5080`; for a physical device use your host's LAN IP, not `localhost`. |
| Admin Crossword Builder button doesn't appear | User isn't in the `Admin` role | Add the user to `AspNetUserRoles` (see Path 1 step 6), then log out + back in to get a fresh JWT. |
| TLife seeded content (Steeple traditions, Mind word lists, Crossword starter) is missing | Seeders ran before their tables existed (very rare race), or were skipped because the table had a partial row | Truncate the seed tables and restart the API — the `IStartupTask` seeders re-fire on every boot and skip only when their target table is non-empty. |

---

## What I deliberately didn't ship

- **Real `appsettings.json` with secrets** — base file ships with placeholders; you fill in.
- **`node_modules/`** in `OrdinaryGeeksFrontend/` — `npm install` creates it.
- **`bin/`, `obj/`** in any backend project — `dotnet build` creates them.
- **Migration files for unreleased changes** — every committed migration corresponds to a shipped schema; running `dotnet ef migrations add` locally without committing is fine.
- **Mobile `android/` and `ios/` folders** — regenerate per Path 4 step 2.
- **A Postman / Insomnia collection** — Swagger UI at `/swagger` is the source of truth.
- **A production `docker-compose.yml`** — the backend is one ASP.NET Core app + one SQL DB; trivial to compose, but environment-specific enough that committing one would mislead.
