# OrdinaryGeeksMobile

Melos workspace housing six Flutter apps that share an auth + API layer:

- `apps/atelier/client_app` — vendor browsing / booking client (from `Atelier/atelier_flutter/client_app`)
- `apps/atelier/vendor_app` — vendor dashboard (from `Atelier/atelier_flutter/vendor_app`)
- `apps/priceproof` — crowdsourced price history (from `priceproof/.../flutter_app`)
- `apps/transformative-flutter` — the TLife app, now organised around four pillars: **Body** (fitness/meals — the original surface), **Community** (accountability groups: list, create, detail with Feed/Chat/Members tabs; chat polls every 4s on mobile since the Flutter SDK doesn't bundle SignalR yet), **Spirit** (The Steeple — traditions/tracks/lessons + private reflection journal), **Mind** (word search, word scramble, brain teasers, crosswords with resume-in-progress + per-cell and per-word hint reveal). All four pillars are reachable from the home-screen overflow menu
- `apps/wardrobe` — clothing catalog + outfit builder (from `wardrobe_flutter_app/wardrobe`)
- `apps/canvasvoices` — canvas-location tracker: groups, location pins, member-proposed events with admin approval, point-in-time check-ins via `geolocator`. Uses shared `ordinarygeeks.auth` secure-storage via `og.AuthClient` from the get-go (no per-app session key).

All six apps point at the consolidated `OrdinaryGeeksBackend` and share a unified Identity user via the local Dart package `packages/ordinarygeeks_auth`.

### transformative-flutter — new screens

The TLife app has been extended beyond fitness/meals. Source files added since the initial port:

```
apps/transformative-flutter/lib/
  models/
    group.dart           # accountability-group DTOs
    steeple.dart         # tradition / track / lesson / enrollment DTOs
    mind.dart            # word lists, scramble puzzles, brain teasers, stats
    crossword.dart       # puzzle, play, draft, hint DTOs
  services/
    groups_service.dart  # REST client for community
    steeple_service.dart # REST client for spirit
    mind_service.dart    # REST client for mind word-list + teaser endpoints
    crossword_service.dart # REST client for crossword play + draft + hints
  screens/
    groups_screen.dart       # community list + group detail (feed + chat + members)
    steeple_screen.dart      # all 4 steeple screens (landing → tradition → track → lesson)
    mind_screen.dart         # mind landing + word-search + word-scramble + brain-teaser screens
    crosswords_screen.dart   # crossword list + play screen (on-screen keyboard, autosave draft, hints)
```

Crosswords are play-only on mobile — the admin "Crossword Builder" UI is web-only. The crossword play screen autosaves the in-progress grid to the server every ~1.5 s and restores it on next visit; the AppBar's lightbulb (single-cell hint) and auto-fix-high (whole-word reveal) icons drive the hint flow, with revealed letters styled in italic blue for visual recall of which cells were paid for.

## Bootstrap

```
dart pub global activate melos
melos bootstrap          # pub get for every package + app
melos run analyze        # dart analyze across workspace
melos run test           # flutter test across workspace
```

Source apps were committed without `android/` and `ios/` folders. To regenerate them:

```
bash tools/gen_platform_dirs.sh
```

## Configuration

Each app reads its backend URL from `lib/config.dart` (defaults to `http://10.0.2.2:5080` for the Android emulator pointing at the local backend). Override at build time:

```
flutter run --dart-define=OG_API_BASE=https://api.ordinarygeeks.example.com
```

## Known follow-ups

1. ~~**Per-app auth rewiring**~~ — **all five Flutter projects done.** Three approaches across the apps, each picked for the smallest reviewable diff:
   - **PriceProof — facade.** `apps/priceproof/lib/services/auth_service.dart` is a thin facade over the shared `AuthClient` from `ordinarygeeks_auth`. Legacy positional `login(email, password)` / `register(email, password, displayName)` and `token`/`userId`/`displayName` getters preserved so `LoginScreen`, `HomeScreen`, `ApiClient`, and `NotificationService` compile unchanged. Closed an in-passing bug: the prior impl read `userId`/`displayName` off the response root, but the unified `/api/auth/login` nests them under `user`. Registration auto-opts users into the `priceproof` section so the server seeds their reputation row. Session lives under `ordinarygeeks.auth` in secure storage.
   - **TLife — shape-tolerant.** `AuthInfo.fromJson` accepts either the legacy `{token, userId, …}` shape or the unified `{accessToken, user: {id, email, displayName, roles}, profiles}` shape, deriving `isAdmin` from `roles.contains('Admin')` when explicit boolean isn't present. ChangeNotifier-based `ApiService` and its many direct consumers (`auth.userId`, `auth.isAdmin`) compile unchanged.
   - **Atelier (client + vendor + shared) — shape-tolerant.** `AuthUser.fromJson(j, profiles: …)` derives a canonical `role` (legacy string wins, else Admin-in-roles, else vendorId-present, else 'client'); `isVendor` checks all three signals. `AuthResult.fromJson` reads `expiresAt` or `accessExpiresAt`, defaults refresh-token fields when the unified response omits them.
   - **Wardrobe — shape-tolerant + type widening.** `AuthSession.fromMap` accepts both shapes; username falls back to `user.displayName` → `user.email`. Compatibility-breaking change: `userId` is now `String` (was `int`) because Identity user-ids are GUID strings — verified no app-side consumer reads it as int (`UserListSummary.userId` is an unrelated int from a different endpoint).
   - **Cross-app SSO progress** (was a sub-follow-up; now mostly delivered):
     - **PriceProof + TLife** persist under the shared `ordinarygeeks.auth` key via `AuthClient`. A login on either app is picked up by the other on next launch. TLife's `ApiService.init` reads the shared store first, falls back to its legacy `tlife_auth_v1` SharedPreferences blob; login/register delegate to `AuthClient.{login,register}` so writes land in the shared store; logout clears both. Registration auto-opts users into the `tlife` section so the server-side profile gets seeded.
     - **Wardrobe** now also persists under the shared `ordinarygeeks.auth` key. `ApiService` is rebuilt around an embedded `og.AuthClient`: `login`/`register` delegate to `og.AuthClient.{login,register}` (registration opts the user into the `wardrobe` section), `logout` calls `og.AuthClient.signOut()`. `NutritionProvider.init` reads the shared store first via `restoreSharedSession()`, falls back to the legacy sqlite `auth_session` row only when the shared store is empty (covers the upgrade case for existing wardrobe users — they get their session moved automatically on first launch). Base URL is now `AppConfig.apiBaseUrl` (was a placeholder `your-hosting-domain.com` constant). A new `canvasvoices` Flutter app uses the shared store from day one, no per-app key.
     - **Atelier (client + vendor)** now dual-writes. `SecureTokenStore.writeSession` keeps writing the five atelier-scoped keys (so the refresh-token plumbing in `AtelierApi` is preserved) and also writes a snapshot to the shared `ordinarygeeks.auth` key in `og.AuthSession` JSON shape. `clear()` clears both. On read: `readAccessToken`/`readAccessExpires`/`readUser` fall back to the shared snapshot when atelier's own keys are absent, so a sign-in from a sibling app is picked up by atelier on next launch (no refresh token in that case — once the access token expires the user is sent to login, which re-fills both stores). `AtelierApi.hasSession` widened to accept either a live refresh token OR a live access token. FlutterSecureStorage option-mismatch caveat: atelier uses `encryptedSharedPreferences: true` on Android, but `og.AuthClient` uses default options — handled by keeping two FSS instances inside `SecureTokenStore` (the second has default options exclusively for the shared key).
2. **Firebase project consolidation**: each app still has its own Firebase project. ~~The shared `push.dart` calls `POST /api/{section}/devices` (Atelier + PriceProof have these endpoints; TLife does not yet — see backend follow-ups).~~ **TLife backend now has the endpoint.** New `DeviceRegistration` entity in `OrdinaryGeeks.TLife`, with `POST /api/tlife/devices` + `DELETE /api/tlife/devices?fcmToken=…` matching the Atelier/PriceProof shape exactly (idempotent register-or-touch on the FcmToken unique index, idempotent unregister). Migration `20260519140000_AddDeviceRegistrations` ships with the repo and is picked up by `dotnet run --project tools/OrdinaryGeeks.DbMigrator -- migrate`. Firebase-project consolidation itself (one project across all 4 apps + service-account config) is still an infra task that requires Firebase console + service-account migration; not a code change.
3. ~~**Atelier auth gate**: the Atelier client/vendor apps gate roles on the legacy `role` field; with Identity, role check derives from `roles: string[]` + presence of `profiles.atelier.vendorId`.~~ **`AuthUser`/`AuthResult` now tolerate both shapes.** `AuthUser.fromJson(j, profiles: …)` derives a canonical `role` (legacy string wins, else Admin-in-roles, else vendorId-present, else 'client'); `isVendor` checks all three signals. `AuthResult.fromJson` reads `expiresAt` or `accessExpiresAt`, defaults `refreshToken`/`refreshExpiresAt` when the unified response omits them, and threads top-level `profiles` into `AuthUser`. Updated in all three copies (`shared/`, `client_app/`, `vendor_app/`). No login-screen change required — the existing `widget.role == 'vendor' && !result.user.isVendor` guard continues to work against either backend shape.
4. ~~**TLife `pubspec.yaml` move**: the source had `pubspec.yaml` inside `lib/` (non-standard).~~ **Already at the project root** (`apps/transformative-flutter/pubspec.yaml`); confirmed no stray `lib/pubspec.yaml`. The README description was stale.
5. ~~**Flutter SDK floor**: all four apps standardize on Dart `^3.11.5` (TLife's floor — the tightest of the four).~~ **All apps + the shared package now declare `sdk: '^3.11.5'`.** Two atelier apps were lagging at `'>=3.0.0 <4.0.0'`; both bumped this round.
