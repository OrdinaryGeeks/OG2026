# versusconnect (Flutter)

Versus Connect — find nearby events to play *with* or *against* other people.
Browse and host pickup events, see them on a map, sign up / track attendance,
add friends, and rate players after an event.

> **Stack reminder** (per repo CLAUDE.md): mobile is **Flutter**, frontend is
> React/Vite, backend is ASP.NET Core + SQL Server. Do not propose
> alternatives.

## Where this lives

| Tier | Folder |
|---|---|
| Mobile (this) | [OrdinaryGeeksMobile/apps/versusconnect/](.) |
| Frontend | [OrdinaryGeeksFrontend/src/sections/versusconnect/](../../../OrdinaryGeeksFrontend/src/sections/versusconnect) |
| Backend | [OrdinaryGeeks.VersusConnect](../../../OrdinaryGeeksBackend/src/OrdinaryGeeks.VersusConnect) |

## First-time setup

The repo checks in only the Dart code — materialize the platform folders
(`android/`, `ios/`) once:

```powershell
cd OrdinaryGeeksMobile/apps/versusconnect
flutter create --org com.ordinarygeeks --project-name versusconnect .
melos bootstrap   # or just `flutter pub get` from this folder
```

`flutter create .` leaves your existing `lib/` and `pubspec.yaml` alone; it
only scaffolds the missing platform glue. Bundle id:
`com.ordinarygeeks.versusconnect`.

### Location permission

The app uses `geolocator` for "nearby" search and the map. The platform
folders generated above need the location permission declared — Android:
`ACCESS_FINE_LOCATION` / `ACCESS_COARSE_LOCATION` in `AndroidManifest.xml`;
iOS: `NSLocationWhenInUseUsageDescription` in `Info.plist`. The user is
prompted at first use.

## Run

```powershell
flutter run --dart-define=OG_API_BASE=http://10.0.2.2:5080       # Android emulator
flutter run --dart-define=OG_API_BASE=http://<your LAN IP>:5080  # physical device
```

`OG_API_BASE` defaults to the Android emulator's loopback (per
[config.dart](lib/config.dart)) when the flag is omitted. The Android emulator
can fake a GPS fix from **Extended controls → Location**.

## Conventions this app follows

- Depends on the shared `ordinarygeeks_auth` package via a path reference
  (`path: ../../packages/ordinarygeeks_auth`). `AuthController`
  (`lib/state/auth_controller.dart`) is a thin notifier over `AuthClient` (JWT
  under the shared `ordinarygeeks.auth` key). A login here is picked up by
  sibling OG apps on next launch.
- Backend URL is read from `--dart-define=OG_API_BASE`; never hard-coded.
- Map tiles come from OpenStreetMap via `flutter_map` (lighter than
  `google_maps_flutter`, no API key needed).
- All API mutations are `POST` (with sub-segments like `/cancel`, `/accept`,
  `/decline`) — bare `PUT`/`DELETE` on a resource path is intercepted by IIS
  WebDAV on WinHost (see [ARCHITECTURE.md §6](../../../ARCHITECTURE.md)).

## What the app does

Five bottom-nav tabs (`lib/screens/home_screen.dart`):

| Tab | Screen | UI |
|---|---|---|
| Nearby | `NearbyScreen` | Events near your location; tap → detail + sign up |
| Map | `MapScreen` | Same events plotted on an OpenStreetMap view |
| Mine | `MineScreen` | Events you host or signed up for; host a new one (`HostEventScreen`) |
| Friends | `FriendsScreen` | Friend requests (send/accept/decline) + friend list |
| Me | `ProfileScreen` | Your profile + avatar upload |

After an event, `RatingDialog` lets you rate the players you met.

## REST contract (`lib/api/vc_api.dart`)

```
# Profile
GET  /api/versusconnect/profile/me
POST /api/versusconnect/profile/me            # update
POST /api/versusconnect/profile/me/avatar     # set avatar (after R2 upload)
POST /api/versusconnect/avatars/upload        # presigned avatar upload
GET  /api/versusconnect/geocode               # address ↔ lat/lng

# Events
GET  /api/versusconnect/events/nearby         # ?lat=&lng=&radius=
GET  /api/versusconnect/events/mine
GET  /api/versusconnect/events/{id}
POST /api/versusconnect/events                # host a new event
POST /api/versusconnect/events/{id}/cancel
POST /api/versusconnect/events/{id}/signups
POST /api/versusconnect/events/{id}/signups/{signupId}/attendance

# Friends
GET  /api/versusconnect/friends
POST /api/versusconnect/friends/request
POST /api/versusconnect/friends/{id}/accept
POST /api/versusconnect/friends/{id}/decline
POST /api/versusconnect/friends/{id}          # remove

# Ratings
GET  /api/versusconnect/ratings/events/{id}/players
POST /api/versusconnect/ratings/events/{id}

# Push
POST /api/versusconnect/devices/register
```

All authed via `Authorization: Bearer <jwt>` from `AuthController`.

## Test it

1. `flutter pub get` then `flutter run --dart-define=OG_API_BASE=http://10.0.2.2:5080`.
2. Sign in (shared auth) → land on the tab navigator.
3. Grant location (or fake a fix in the emulator) → **Nearby** / **Map**
   populate from `/events/nearby`.
4. **Mine → Host an event**: fill the form (uses `/geocode` to resolve the
   address), save → it shows up in Nearby for users in range.
5. From a second account, sign up for that event; back on the host account,
   mark attendance in the event detail.
6. **Friends**: send a request from one account, accept it from the other.
7. After an event, open `RatingDialog` and rate a player.

## Not in MVP / follow-ups

- FCM push *receive* (only `/devices/register` is wired).
- No offline capture queue / "Upload to Web" — this app is online-first.
