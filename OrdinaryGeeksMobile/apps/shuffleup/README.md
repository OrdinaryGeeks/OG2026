# shuffleup (Flutter)

Real-time card games for OrdinaryGeeks. Five games share one lobby and one
chip wallet: **Blackjack**, **Spades**, **Hearts**, **Gin Rummy**, and
**Poker** (Texas Hold'em / Five-Card Draw). Each game is live over SignalR —
solo against bots or a shared table with other players.

> **Stack reminder** (per repo CLAUDE.md): mobile is **Flutter**, frontend is
> React/Vite, backend is ASP.NET Core + SQL Server. Do not propose
> alternatives.

## Where this lives

| Tier | Folder |
|---|---|
| Mobile (this) | [OrdinaryGeeksMobile/apps/shuffleup/](.) |
| Frontend | [OrdinaryGeeksFrontend/src/sections/shuffleup/](../../../OrdinaryGeeksFrontend/src/sections/shuffleup) |
| Backend | [OrdinaryGeeks.ShuffleUp](../../../OrdinaryGeeksBackend/src/OrdinaryGeeks.ShuffleUp) (engines) + hubs in [Program.cs](../../../OrdinaryGeeksBackend/src/OrdinaryGeeks.Api/Program.cs) |

The card-game engines (deal/scoring/bot logic) are tested on the backend in
[OrdinaryGeeks.ShuffleUp.Tests](../../../OrdinaryGeeksBackend/tests/OrdinaryGeeks.ShuffleUp.Tests) —
Blackjack bot, Poker, Hearts, Spades, Gin Rummy, plus `Hand`/`Round` units.

## First-time setup

The repo checks in only the Dart code — materialize the platform folders
(`android/`, `ios/`) once:

```powershell
cd OrdinaryGeeksMobile/apps/shuffleup
flutter create --org com.ordinarygeeks --project-name shuffleup .
melos bootstrap   # or just `flutter pub get` from this folder
```

`flutter create .` leaves your existing `lib/` and `pubspec.yaml` alone; it
only scaffolds the missing platform glue. Bundle id:
`com.ordinarygeeks.shuffleup`.

## Run

```powershell
flutter run --dart-define=OG_API_BASE=http://10.0.2.2:5080       # Android emulator
flutter run --dart-define=OG_API_BASE=http://<your LAN IP>:5080  # physical device
flutter run -d chrome --dart-define=OG_API_BASE=http://localhost:5080  # quick web check
```

`OG_API_BASE` defaults to the Android emulator's loopback (per
[config.dart](lib/config.dart)) when the flag is omitted. Live gameplay needs
SignalR WebSockets reachable at that host — Vite's dev proxy already forwards
`/hubs/*` with `ws: true`, and the production host needs `webSocketsEnabled`.

## Conventions this app follows

- Depends on the shared `ordinarygeeks_auth` package via a path reference
  (`path: ../../packages/ordinarygeeks_auth`). Sign-in/register go through
  `AuthClient` (JWT under the shared `ordinarygeeks.auth` key in
  `flutter_secure_storage`), wrapped by `lib/providers/auth_provider.dart`. A
  login here is picked up by sibling OG apps on next launch.
- Backend URL is read from `--dart-define=OG_API_BASE`; never hard-coded.
- REST lobby/wallet over `http`; live gameplay over `signalr_netcore`.

## How it's wired

`GamePickerScreen` is the home screen. Each game has a **lobby** (list/create
tables over REST) and a **table** (live play over a SignalR hub). The hub
classes mirror the web's per-game hooks: join on connect, re-join on
reconnect, expose the latest `TableState` + chip balance, forward actions.

### SignalR hubs (live play)

| Game | Hub path | Representative actions (besides `JoinTable`/`LeaveTable`) |
|---|---|---|
| Blackjack | `/hubs/shuffleup/blackjack` | `PlaceBet`, `Hit`, `Stand`, `DoubleDown`, `Split` |
| Spades | `/hubs/shuffleup/spades` | `PlaceBid`, `PlayCard`, `StartWithBots` |
| Hearts | `/hubs/shuffleup/hearts` | `PassCards`, `PlayCard`, `StartWithBots` |
| Gin Rummy | `/hubs/shuffleup/ginrummy` | `DrawStock`, `DrawDiscard`, `Discard`, `TakeUpcard`, `PassUpcard` |
| Poker | `/hubs/shuffleup/poker` | `Act` (bet/call/raise/fold), `StartWithBots` |

The hub URL carries the JWT via `accessTokenFactory`. Server pushes
`TableState`, `ChipsUpdated`, and `Error`; the client rebuilds its view from
each `TableState`. Mapped server-side in
[Program.cs](../../../OrdinaryGeeksBackend/src/OrdinaryGeeks.Api/Program.cs).

### REST lobby + wallet

```
GET  /api/shuffleup/wallet                  # chip balance (shared across games)
GET  /api/shuffleup/tables                  # blackjack tables
POST /api/shuffleup/tables                  # create a blackjack table
GET  /api/shuffleup/spades/tables           # list / POST to create
GET  /api/shuffleup/hearts/tables           # list / POST to create
GET  /api/shuffleup/ginrummy/tables         # list / POST to create
GET  /api/shuffleup/poker/tables            # list / POST to create
```

All authed via `Authorization: Bearer <jwt>` from the shared auth provider.

## Test it

1. `flutter pub get` then `flutter run --dart-define=OG_API_BASE=http://10.0.2.2:5080`.
2. Sign in (shared auth) → land on the game picker.
3. Pick **Blackjack** → lobby shows your wallet → create or join a table.
4. At the table, `PlaceBet`, then `Hit`/`Stand` — the grid updates live as the
   server pushes `TableState`; the wallet reflects wins/losses via
   `ChipsUpdated`.
5. Try a bots game (Spades/Hearts/Poker "Start with bots") to exercise a full
   round without a second human.
6. Engine correctness (deal, scoring, bot decisions) is covered by
   `dotnet test` on `OrdinaryGeeks.ShuffleUp.Tests`.

## Troubleshooting

### "Could not load the lobby" / "Could not create a table"

Almost always a **stale auth token**, not a bug in the game code. The lobby's
REST calls (`/api/shuffleup/*`) are getting **401**, so the wallet load *and*
table-create fail together. Server-side `CreateTable` is pure in-memory — with a
valid token it can't fail, so if create fails the token is being rejected.

Two ways a token goes stale:

- **Expired.** Prod access tokens live 60 min (`Jwt:AccessTokenLifetimeMinutes`
  in `appsettings.Production.json`) and there is **no refresh flow**, so any
  session older than an hour is dead.
- **Wrong environment.** All OG apps share one secure-storage key
  (`ordinarygeeks.auth`), and each backend signs JWTs with its own
  `Jwt:SigningKey`. A token minted against **local dev** gets silently reused
  when you point the app at **prod**; prod rejects the signature → 401. (This
  bites right after testing locally, then switching `OG_API_BASE` to prod.)

**Fix:** log out and sign in again against the backend you're actually pointing
at (`OG_API_BASE`). That mints a fresh, correctly-signed token.

The app now self-heals: `AuthClient.restore()` drops expired tokens (the gate
shows login instead of a dead lobby), and a 401 from `ShuffleUpApi` clears the
session and bounces back to login. The operational causes above still apply.

### Is it the token, or is the section just not deployed?

Probe the endpoint unauthenticated:

```powershell
curl -i https://ordinarygeeks.com/api/shuffleup/tables
```

- **401** → the section *is* deployed and routed; your problem is the token.
- **200 + `<!doctype html>`** (on GET) or **405** (on POST) → the route isn't
  matched, so it fell through to the React SPA fallback — the ShuffleUp build
  isn't deployed to that backend yet (and the prod DB may still need its
  `__EFMigrationsHistory_ShuffleUp` migrations applied).

## Not in MVP

- No offline queue / "Upload to Web" — gameplay is inherently online.
- No FCM push.
- No spectator mode.
