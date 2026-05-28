# groupnotetake (Flutter)

Mobile app for **GroupNoteTake** — share notes, ask questions, post
quiz heads-ups, and update each other on assignment changes inside a
class group.

> **Stack reminder** (per repo CLAUDE.md): mobile is **Flutter**,
> frontend is React/Vite, backend is ASP.NET Core + SQL Server. Do
> not propose alternatives.

## Where this lives

| Tier | Folder |
|---|---|
| Mobile (this) | [OrdinaryGeeksMobile/apps/groupnotetake/](.) |
| Frontend | [OrdinaryGeeksFrontend/src/sections/groupnotetake/](../../../OrdinaryGeeksFrontend/src/sections/groupnotetake) |
| Backend | [OrdinaryGeeksBackend/src/OrdinaryGeeks.GroupNoteTake/](../../../OrdinaryGeeksBackend/src/OrdinaryGeeks.GroupNoteTake) |

This is one of the "section apps" defined in
[ARCHITECTURE.md](../../../ARCHITECTURE.md). Each OG product is its
own installable on mobile rather than one app with N tabs.

## First-time setup

Before this app can run, you need to materialize the platform folders
(`android/`, `ios/`) that Flutter generates with `flutter create`. The
repo only checks in the Dart code:

```powershell
cd OrdinaryGeeksMobile/apps/groupnotetake
flutter create --org com.ordinarygeeks --project-name groupnotetake .
melos bootstrap   # or just `flutter pub get` from this folder
```

`flutter create .` leaves your existing `lib/` and `pubspec.yaml`
alone; it just scaffolds the missing `android/` / `ios/` / etc.

Bundle id: `com.ordinarygeeks.groupnotetake` (set by `--org`).

## Run

```powershell
flutter run --dart-define=OG_API_BASE=http://10.0.2.2:5080      # Android emulator
flutter run --dart-define=OG_API_BASE=http://<your LAN IP>:5080  # physical device
```

`OG_API_BASE` defaults to the Android emulator's loopback (per
[config.dart](lib/config.dart)) when the flag is omitted.

## Conventions this app follows

- Depends on the shared `ordinarygeeks_auth` package via a path
  reference (`path: ../../packages/ordinarygeeks_auth`). That package
  exposes `AuthClient` (email/password login + register, JWT stored
  under the shared `ordinarygeeks.auth` key in `flutter_secure_storage`)
  and `ApiClient` (bearer-attached HTTP wrapper).
- A login here is picked up by sibling OG apps on next launch — the
  storage key is shared across the whole suite.
- All API mutations are `POST` with sub-segments (`/leave`, `/delete`,
  `/unregister`, etc.). Bare `PUT`/`DELETE` on a resource path is
  intercepted by IIS WebDAV on WinHost (ARCHITECTURE §6).
- Backend URL is read from `--dart-define=OG_API_BASE`; never
  hard-coded.

## What the app does

| Tab | Backend route | UI |
|---|---|---|
| Notes | `/api/groupnotetake/groups/{id}/notes` | List + create. |
| Q&A | `/api/groupnotetake/groups/{id}/questions` | List threads + reply. |
| Quiz | `/api/groupnotetake/groups/{id}/quiz-alerts` | Post + see heads-ups. |
| Assignments | `/api/groupnotetake/groups/{id}/assignment-updates` | Post due-date / scope / other updates. |

Group management (create, join by code, leave, delete) is on the
secondary "Groups" screen reached from the app bar.

## Not in MVP

- FCM push receive (only the registration endpoint is wired).
- Offline capture queue.
- File attachments on notes.
- "Upload to Web" flow (no `SyncDriver` here yet).

These can be added without breaking the surface above; see
ARCHITECTURE §3 / §2.3 for the patterns.
