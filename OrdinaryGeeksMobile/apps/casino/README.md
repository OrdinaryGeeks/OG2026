# casino (Flutter)

Casino Spending Tracker — the mobile companion to the **Casino** section of
OrdinaryGeeks. Log gambling sessions and the events inside them (buy-ins,
cash-outs, individual table bets/results), then review your win/loss stats. The
phone is the natural capture device — you're at the table — so events are
captured offline and pushed to the web with the shared "Upload to Web" button.

> **Stack reminder** (per repo CLAUDE.md): mobile is **Flutter**, frontend is
> React/Vite, backend is ASP.NET Core + SQL Server. Do not propose
> alternatives.

## Where this lives

| Tier | Folder |
|---|---|
| Mobile (this) | [OrdinaryGeeksMobile/apps/casino/](.) |
| Frontend | [OrdinaryGeeksFrontend/src/sections/casino/](../../../OrdinaryGeeksFrontend/src/sections/casino) |
| Backend | [OrdinaryGeeks.Casino](../../../OrdinaryGeeksBackend/src/OrdinaryGeeks.Casino) |

## First-time setup

The repo checks in only the Dart code — materialize the platform folders
(`android/`, `ios/`) once:

```powershell
cd OrdinaryGeeksMobile/apps/casino
flutter create --org com.ordinarygeeks --project-name casino .
melos bootstrap   # or just `flutter pub get` from this folder
```

`flutter create .` leaves your existing `lib/` and `pubspec.yaml` alone; it
only scaffolds the missing platform glue. Bundle id:
`com.ordinarygeeks.casino`.

## Run

```powershell
flutter run --dart-define=OG_API_BASE=http://10.0.2.2:5080       # Android emulator
flutter run --dart-define=OG_API_BASE=http://<your LAN IP>:5080  # physical device
```

`OG_API_BASE` defaults to the Android emulator's loopback (per
[config.dart](lib/config.dart)) when the flag is omitted.

## Conventions this app follows

- Depends on the shared `ordinarygeeks_auth` package via a path reference
  (`path: ../../packages/ordinarygeeks_auth`). Sign-in/register go through
  `AuthClient` (JWT under the shared `ordinarygeeks.auth` key), wrapped by
  `lib/providers/auth_provider.dart`. A login here is picked up by sibling OG
  apps on next launch.
- Backend URL is read from `--dart-define=OG_API_BASE`; never hard-coded.
- Implements the shared `SyncDriver` + surfaces the shared `UploadButton`
  (the unified "Upload to Web" UX).
- Offline capture follows the workspace queue convention: write to disk first,
  drain oldest-first, **stop on the first network-class failure**
  (`SocketException` etc.) so a flat connection doesn't burn the queue.

## What the app does

Three tabs (`lib/pages/shell.dart`):

| Tab | UI |
|---|---|
| Sessions | List of past/active sessions; tap → `SessionDetailPage` (events + running total) |
| Table | `TableModePage` — live capture while you're at the table; logs events as you go |
| Stats | `StatsPage` — aggregate win/loss, per-game breakdown |

**No encryption.** Unlike Budget, casino data is server-readable, so writes go
straight to the REST endpoints (the queue is only for offline resilience, not
privacy).

## Sync flow (offline capture + drain)

Capture-time events are written to an on-disk `EventQueue`
(`lib/sync/event_queue.dart`) where filename order == chronological order. On
"Upload to Web", `CasinoSyncDriver` (`lib/sync/casino_sync_driver.dart`)
exposes one tickable section — **Table events** — and drains the queue
oldest-first, POSTing each to `/api/casino/sessions/{id}/events`. Draining
stops on the first network-class failure and reports a `DriverReport` back to
the upload sheet.

## REST contract (`lib/api/casino_api.dart`)

```
GET  /api/casino/sessions               # list sessions
POST /api/casino/sessions               # start a session
GET  /api/casino/sessions/{id}          # session detail
POST /api/casino/sessions/{id}/events   # append an event (drained from the queue)
GET  /api/casino/stats                  # aggregate win/loss + per-game breakdown
```

All authed via `Authorization: Bearer <jwt>` from the shared auth provider.
Mutations are `POST` with sub-segments (no bare `PUT`/`DELETE`) per the IIS
WebDAV note in [ARCHITECTURE.md §6](../../../ARCHITECTURE.md).

## Test it

1. `flutter pub get` then `flutter run --dart-define=OG_API_BASE=http://10.0.2.2:5080`.
2. Sign in (shared auth) → bottom-nav loads on Sessions.
3. Start a session, switch to **Table**, log a couple of events.
4. Tap **Upload to Web**, keep "Table events" ticked, Upload → the sheet
   reports how many drained.
5. On the web, sign in as the same user → `/casino` → your session + events
   appear, Stats reflects the totals.
6. To verify the offline path: turn off the backend, capture events (they
   queue), bring the backend back, Upload — the queue drains.

## Not in MVP

- No FCM push.
- No encryption (data is server-readable by design).
- No live multiplayer (this is a personal tracker, not ShuffleUp's game tables).
