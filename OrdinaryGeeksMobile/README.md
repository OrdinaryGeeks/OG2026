# OrdinaryGeeksMobile

Melos workspace housing the OrdinaryGeeks Flutter apps that share an auth + API
layer. There are **12 app folders** under `apps/` (Atelier ships as two
installables — a client app and a vendor app — so **13 installables** total):

- `apps/atelier/client_app` — vendor browsing / booking client
- `apps/atelier/vendor_app` — vendor dashboard
- `apps/priceproof` — crowdsourced price history
- `apps/transformative-flutter` — the TLife app, organised around four pillars: **Body** (fitness/meals — the original surface), **Community** (accountability groups: list, create, detail with Feed/Chat/Members tabs; chat polls every 4s on mobile since the Flutter SDK doesn't bundle SignalR yet), **Spirit** (The Steeple — traditions/tracks/lessons + private reflection journal), **Mind** (word search, word scramble, brain teasers, crosswords with resume-in-progress + per-cell and per-word hint reveal). All four pillars are reachable from the home-screen overflow menu
- `apps/wardrobe` — clothing catalog + outfit builder; the nutrition surface that used to live here has been removed (auth lives in a slim `AuthProvider` + `SignInScreen` instead)
- `apps/canvasvoices` — canvas-location tracker: groups, location pins, member-proposed events with admin approval, point-in-time check-ins via `geolocator`. Uses shared `ordinarygeeks.auth` secure-storage via `og.AuthClient` from the get-go (no per-app session key).
- `apps/important_document_tracker` — encrypted document vault: scan/pick a doc, optionally protect it with a per-doc password, upload to the backend's `ImportantDocs` controller (server-side AES-GCM encryption). Local `AppLock` PIN gates the entire app on launch.
- `apps/budget` — income / bills / expenses tracker with an end-to-end **encrypted** snapshot sync (AES-256-GCM, password never leaves the device). See [apps/budget/README.md](apps/budget/README.md).
- `apps/grillcook` — grill/smoker cook timer; phone is the primary device. Local notifications when the cook target hits, screen wakelock, one-tap quick-temp chips. See [apps/grillcook/README.md](apps/grillcook/README.md).
- `apps/groupnotetake` — class study groups: shared notes, Q&A threads, quiz heads-ups, assignment updates. See [apps/groupnotetake/README.md](apps/groupnotetake/README.md).
- `apps/casino` — Casino Spending Tracker; log sessions + table events (offline queue), review win/loss stats. See [apps/casino/README.md](apps/casino/README.md).
- `apps/shuffleup` — real-time card games (Blackjack, Spades, Hearts, Gin Rummy, Poker) over SignalR, with a shared chip wallet. See [apps/shuffleup/README.md](apps/shuffleup/README.md).
- `apps/versusconnect` — find nearby events to play with/against people: map view, host/sign-up/attendance, friends, player ratings. See [apps/versusconnect/README.md](apps/versusconnect/README.md).

All apps point at the consolidated `OrdinaryGeeksBackend` and share a unified Identity user via the local Dart package `packages/ordinarygeeks_auth` — a login on one app is picked up by the next launch of any other.

## Phone ↔ Web sync (UploadButton + offline queues)

Every app ships a unified **"Cloud sync"** entry point that runs both directions: push the device's local data to the backend (so the React SPA can render it), or pull the cloud copy down (so a reinstalled app can restore itself). The pattern is the same across the apps, just wrapping different per-app payloads.

### Shared primitives — `packages/ordinarygeeks_auth`

The shared package owns four pieces of sync infrastructure that every app's driver builds on:

| File | What |
|---|---|
| `lib/src/sync_engine.dart` | `SyncDriver` abstract class — required: `label`, `sections()`, `upload(selected, onProgress)`. Opt-in download: `supportsDownload` (default `false`) and `download(selected, onProgress)` (default throws). Plus `SyncSection` (tickable sub-options), `SyncEngine.runAll` / `SyncEngine.downloadAll` (download-aware aggregator that skips drivers with `supportsDownload == false`), `DriverReport` / `SyncResult` records, and a `lastSyncedAt()` timestamp persisted in `flutter_secure_storage`. Per-app drivers should `extends SyncDriver` (not `implements`) so the download defaults apply automatically. |
| `lib/src/upload_button.dart` | Material widget (icon-style for AppBars, label-style for FABs) that renders a modal bottom sheet listing every driver's sections as checkboxes plus per-driver `extraActions` for one-off operations (e.g. TLife's "Re-categorize foods from server"). If any driver opts into download, the sheet shows two buttons side by side — "Upload" + "Download" — and confirms before downloading (downloads typically replace local data). Header text auto-switches between "Upload to Web" and "Cloud sync" based on whether download is available. Shows live progress + per-section result panel after run; success line reports "Uploaded N items" vs "Downloaded N items". |
| `lib/src/r2_uploader.dart` | Pre-existing 3-step R2 helper (request presigned URL → PUT bytes → confirm). The sync layer wraps this for sections that need photo bytes uploaded. |
| `lib/src/api_client.dart` | Pre-existing authed JSON client. |

A driver is the small per-app glue that extends `SyncDriver` and decides what counts as "the user's data" for that app. Drivers are constructed by each app's home screen lazily on tap so they pick up live auth state.

If a download needs to refresh in-memory state (e.g. a `ChangeNotifier` provider backing the UI), the driver takes an `onAfterDownload` callback in its constructor and the host wires it to the right reload method. See `WardrobeBackupDriver`/`TLifeBackupDriver`/`ImportantDocsUploadDriver` for the pattern.

### Per-app drivers

| App | Driver | Upload | Download |
|---|---|---|---|
| TLife | `TLifeBackupDriver` | POSTs the entire local SQLite (foods + sessions + exercises + meals) to `/api/tlife/backup/import?overwriteExisting=true`. Six tickable sections: `foods.local`, `foods.cloud`, `foods.global`, `workouts`, `exercises`, `meals`. Default selection excludes `cloud` and `global` foods so a sync doesn't re-upload the 20k-row downloaded global library. | **Snapshot restore.** GETs `/api/tlife/backup/export`, feeds the JSON through the existing `BackupService.importFromMap`, calls `AppProvider.reload()` so the UI repaints. |
| Wardrobe | `WardrobeBackupDriver` | POSTs a single JSON blob (clothing + outfits + tags + custom-types) to `/api/wardrobe/backup`. Four tickable sections. | **Snapshot restore.** GETs `/api/wardrobe/backup`, replaces the selected categories in local SQLite inside a transaction (independent toggle per category), refreshes `WardrobeProvider`. |
| PriceProof | `PriceProofUploadDriver` | Drains a persistent `PendingSubmissionQueue` of price submissions captured offline. Each entry replays the three-step submit (search/create item → optional photo R2 upload → POST price entry). **Capture-time enqueue + retry drain** — `SubmitPriceScreen` writes to disk before attempting the live POST; on failure the entry stays in the queue. | **Data takeout.** GETs `/api/priceproof/backup`, saves to `<app docs>/priceproof_backup.json`. The app has no in-app history view, so the download is for personal records / device migration. |
| ImportantDocs | `ImportantDocsUploadDriver` | Drains `UploadQueue` of captured documents the server hasn't accepted yet. Atomic write-then-rename on disk; per-doc passwords stored in `flutter_secure_storage` keyed by queue id (never in plaintext on the filesystem). | **Metadata restore.** GETs `/api/important-docs/backup`, saves to `<app docs>/important_docs_backup.json`, refreshes the list screen. Encrypted bytes stay in R2 and are fetched on-demand by the existing `/{id}/content` endpoint. Crypto material (KDF salts, wrapped keys) is intentionally not in the export. |
| CanvasVoices | `CanvasVoicesUploadDriver` | Drains `PendingCheckInQueue` of check-ins (lat/lng + group + notes). Capture-time enqueue + retry drain. | **Data takeout.** GETs `/api/canvasvoices/backup`, saves to `<app docs>/canvasvoices_backup.json`. |
| Atelier (client) | `AtelierUploadDriver` | Drains `PendingActionQueue` — a single queue with three action kinds: `booking`, `reviewCreate`, `reviewUpdate`. The driver exposes them as two tickable sections (bookings / reviews) so the user can retry one without the other. | **Data takeout.** GETs `/api/atelier/backup` (bookings + reviews), saves to `<app docs>/atelier_backup.json`. The bookings screen already fetches live, so there's no in-app cache to repopulate. |
| Atelier (vendor) | _(none)_ | Vendor writes are responses to incoming requests (approve/reject); if a tap fails, the request stays in its server-side state and the vendor just retries. No data loss to recover. | — |
| Budget | `BudgetSyncDriver` | PUTs one **encrypted** `AppStateSnapshot` (incomes + bills + expenses + goal + accountability) to `/api/budget/data` with optimistic-concurrency `expectedRevision`. Password-gated. One tickable section. One-shot push (no offline queue — an offline upload simply errors). | **Snapshot restore.** GETs `/api/budget/data`, decrypts with the same prompted password, replaces local state via `BudgetStore.applySnapshot`. Lives in the shared sheet — Budget used to render its own download button on the AppBar; that's been removed in favour of the unified sheet. |
| Casino | `CasinoSyncDriver` | Drains an on-disk `EventQueue` of table events to `/api/casino/sessions/{id}/events`, oldest-first. One tickable section (`Table events`). Capture-time enqueue + retry drain. | **Data takeout.** GETs `/api/casino/backup` (sessions + nested events), saves to `<app docs>/casino_backup.json`. |
| Goals, GrillCook, GroupNoteTake, ShuffleUp, VersusConnect | _(none)_ | Server-canonical or real-time apps — no local state to push. | — — no local state to restore. |

### Queue convention

The apps that have a per-action queue all follow the same on-disk shape:

```
<app docs>/<queue-name>/<id>.json          # metadata
<app docs>/<queue-name>/<id>.bin           # bytes when needed (ImportantDocs)
<app docs>/<queue-name>/<id>.json.tmp      # atomic write-then-rename
```

Plus the same drain semantics: oldest first, **stop on the first network-looking failure** (`SocketException`, host lookup, handshake) so a flat connection doesn't burn through the queue spamming retries. Each drain returns a `DrainResult { submitted/uploaded, failed, failures[] }` the driver translates into a `DriverReport` for the upload sheet.

### Backend backup-endpoint convention

Every app whose driver opts into `supportsDownload` has a matching backend controller at `GET /api/<section>/backup`:

- `[Authorize]`, scoped to `User.GetUserId()` — never accept a `userId` query param.
- Returns a versioned envelope: `{ version: 1, exportedAt, userId, <payload> }`. Reuse existing per-row DTOs for the payload; don't invent new shapes for backup.
- **Bare GET** on the resource path is safe under WinHost IIS WebDAV (only `PUT`/`DELETE` get intercepted), so the `/backup` URL doesn't need a trailing segment.
- **No POST counterpart** for queue-style sections (CanvasVoices, Casino, PriceProof, Atelier client) — capture-time events with soft links to server-managed state (vendor availability, location resolution, etc.) can't be meaningfully bulk-reimported, so bulk reimport endpoints would just create stale duplicates. Snapshot sections that already had an `import` endpoint (TLife, Wardrobe, Budget) keep it.
- **Don't expose crypto material** (KDF salts, wrapped DEKs, password verifiers). See `Controllers/ImportantDocs/BackupController.cs` for the right shape — it returns metadata only; the decrypted content stays behind the existing `/{id}/content` endpoint.

### TLife food provenance (DB v8)

TLife's local SQLite carries a `FoodOrigin` enum (`local` / `cloud` / `global`) on `food_items`. Migration v8 adds the column with default `'cloud'` for pre-existing rows so post-upgrade users don't re-upload the 20k downloaded global library on first sync. Future downloads stamp the correct origin (`CloudSyncService.downloadAll` stamps `global` from `fetchGlobalFoods` and `cloud` from `fetchMyFoods`); locally-created foods get `local` from the default `FoodItem` constructor. A "Re-categorize foods from server" action (exposed as an `extraActions` entry on the upload sheet) reclassifies existing rows by intersecting them with the server's global + personal id lists.

### Wardrobe — nutrition surface removed

The wardrobe Flutter app previously embedded a nutrition CRUD surface (`screens/nutrition/`, `nutrition_models.dart`, `nutrition_db_helper.dart`, `nutrition_provider.dart`, the original `api_service.dart`). All five were removed; auth now lives in a slim `AuthProvider` (`providers/auth_provider.dart`) wrapping `og.AuthClient`, with a `SignInScreen` for sign-in/register/sign-out exposed as the bottom-nav "Account" tab. The wardrobe upload driver reads the session via `() => context.read<AuthProvider>().session?.accessToken` — there's no longer a global `ApiService` singleton in this app.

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

## App icons

Each app's launcher icon is generated from a single source PNG by
[`flutter_launcher_icons`](https://pub.dev/packages/flutter_launcher_icons),
so we never hand-edit `ios/Runner/Assets.xcassets/AppIcon.appiconset/` or the
many `android/app/src/main/res/mipmap-*/` PNGs.

### Source image

- One **1024×1024 PNG**, square, no rounded corners (iOS adds the mask).
- **No alpha channel** for the iOS icon — App Store Connect rejects transparent
  pixels. Either flatten onto a solid background or pass a separate
  `image_path_ios` with the alpha pre-flattened.
- Keep the logo inside the inner ~80% (≈820×820 safe area) so Android's
  adaptive-icon mask doesn't crop it.
- Conventional location: `assets/icon/app_icon.png` per app.

### Per-app setup

1. Add the dev dependency (already added on existing apps — copy the pattern
   for new ones):
   ```yaml
   # apps/<app>/pubspec.yaml
   dev_dependencies:
     flutter_launcher_icons: ^0.14.1
   ```
2. Add the icon config. Either inline in `pubspec.yaml` under a top-level
   `flutter_launcher_icons:` key, or in a sibling `flutter_launcher_icons.yaml`
   (the package looks at both). Inline example:
   ```yaml
   flutter_launcher_icons:
     android: true              # generates legacy + adaptive mipmaps
     ios: true                  # writes AppIcon.appiconset
     remove_alpha_ios: true     # strip transparency for App Store compliance
     image_path: "assets/icon/app_icon.png"
     min_sdk_android: 21
     adaptive_icon_background: "#FFFFFF"             # solid colour or asset path
     adaptive_icon_foreground: "assets/icon/app_icon_foreground.png"
   ```
   For per-platform sources (e.g. iOS needs a pre-flattened version) override
   with `image_path_android` / `image_path_ios`.
3. Generate:
   ```
   cd apps/<app>
   flutter pub get
   dart run flutter_launcher_icons
   ```
   This rewrites the iOS `AppIcon.appiconset/` and the Android `mipmap-*`
   directories plus `mipmap-anydpi-v26/ic_launcher.xml` for adaptive icons.
   Commit the generated files — CI doesn't regenerate them.
4. Rebuild. Android picks up icon changes on the next `flutter run`; iOS may
   cache the old icon on-device — uninstall the app from the iPhone or run
   `flutter clean` before reinstalling if the old icon lingers.

### Conventions across the workspace

- Source PNGs live in `apps/<app>/assets/icon/` and are checked in.
- App display name (under the icon on the home screen) is **not** managed by
  `flutter_launcher_icons` — set it in `android/app/src/main/AndroidManifest.xml`
  (`android:label`) and `ios/Runner/Info.plist` (`CFBundleDisplayName`).
- The `notification_icon` / `image_path_ios_dark` / `web` options exist but
  we're not using them yet; add them per-app only when there's a real need.

## Deploying to an iPhone

These apps already run on Android. To get them onto a physical iPhone the first time, work through the sections below in order. Steps 1 and 2 are one-time per machine / Apple ID; step 3 is per app; steps 4–5 are per build.

### 1. Machine setup (one-time)

1. Install **Xcode** from the App Store (full IDE, not just Command Line Tools). Open it once to accept the license, then point the toolchain at it:
   ```
   sudo xcode-select -s /Applications/Xcode.app/Contents/Developer
   sudo xcodebuild -runFirstLaunch
   ```
2. Install **CocoaPods**:
   ```
   sudo gem install cocoapods
   ```
   (or `brew install cocoapods`).
3. Verify with `flutter doctor` — the "Xcode" line should be green.

### 2. Apple signing setup (one-time)

1. Sign into Xcode with your Apple ID under **Xcode → Settings → Accounts**. A free Apple ID supports 7-day sideloaded installs on your own device; the **$99/yr Apple Developer Program** is required for TestFlight, permanent installs, and push notifications.
2. Plug the iPhone in, trust the Mac when prompted, and on the phone enable **Settings → Privacy & Security → Developer Mode** (iOS 16+).

### 3. Per-app setup (one-time per app)

For each app under `apps/`:

1. **Change the bundle ID** off the `com.example.*` placeholder. Open `ios/Runner.xcworkspace` in Xcode, select the `Runner` target → **Signing & Capabilities**, then set:
   - **Team**: your Apple ID team
   - **Bundle Identifier**: e.g. `com.ordinarygeeks.tlife`, `com.ordinarygeeks.wardrobe`, `com.ordinarygeeks.priceproof`, `com.ordinarygeeks.canvasvoices`, `com.ordinarygeeks.atelier.client`, `com.ordinarygeeks.atelier.vendor` (each must be globally unique).
   - Check **Automatically manage signing**.
2. Prime pods (Flutter does this on first iOS build, but you can do it explicitly):
   ```
   cd apps/<app>
   flutter pub get
   cd ios && pod install && cd ..
   ```
3. If the app uses Firebase (push notifications), drop the per-app `GoogleService-Info.plist` from the Firebase console into `ios/Runner/` and add it to the `Runner` target in Xcode — same idea as `google-services.json` on Android.

   **`flutterfire configure` gotcha — always pass every platform.** The CLI rewrites `firebase.json`'s `flutter.platforms.dart.configurations` map with only the platforms in `--platforms`, so `--platforms=ios` will silently drop the `android` entry (and vice versa). For a multi-platform app, always pass the full set:
   ```
   cd apps/<app>
   flutterfire configure \
     --project=<firebase-project-id> \
     --platforms=android,ios \
     --android-package-name=<com.your.app> \
     --ios-bundle-id=<com.your.app> \
     --out=lib/firebase_options.dart \
     --yes
   ```
   This regenerates `firebase_options.dart` with both `android` and `ios` `FirebaseOptions` blocks, keeps the `platforms.android.default` → `google-services.json` mapping, adds `platforms.ios.default` → `ios/Runner/GoogleService-Info.plist`, and downloads the iOS plist for you. If you'd rather not pass flags, run `flutterfire configure` with no `--platforms` flag and step through the interactive prompts — it defaults to every platform already in the project. Note that `firebase_options.dart` itself is conservative (only the iOS or Android block touched by `--platforms` is rewritten), so a stray single-platform run is recoverable by rerunning with both.

### 4. Reach a backend the phone can hit

`http://10.0.2.2:5080` is the Android emulator's host-loopback alias and **will not resolve on a real iPhone**. Either:

- Run the backend locally and use your Mac's LAN IP (phone on same WiFi):
  ```
  flutter run --dart-define=OG_API_BASE=http://192.168.x.x:5080
  ```
  iOS blocks plain `http://` by default — add an `NSAppTransportSecurity` exception in `ios/Runner/Info.plist`, or use HTTPS.
- Or point at a deployed backend:
  ```
  flutter run --dart-define=OG_API_BASE=https://api.yourdomain.com
  ```

### 5. Build and install

```
flutter devices                   # confirm your iPhone shows up
flutter run -d <device-id> --dart-define=OG_API_BASE=...
```

First run takes a while (pod install + native build). After install, on the iPhone go to **Settings → General → VPN & Device Management** and trust your developer certificate.

### 6. TestFlight / permanent installs

Requires the paid Developer Program. Then in Xcode: **Product → Archive → Distribute App → App Store Connect**, and submit each app to TestFlight from there. Each app needs a separate App Store Connect record (one per bundle ID).

### Troubleshooting

**`Module 'X' not found` in `GeneratedPluginRegistrant.m`** — `ios/Pods/` is missing the actual pod source directories (only `Headers`, `Target Support Files`, `Manifest.lock` are present). An interrupted `pod install`. Fix:
```
cd apps/<app>
flutter clean
flutter pub get
cd ios && pod install --repo-update
```
If it still fails after that, clear Xcode's DerivedData (stale `GeneratedPluginRegistrant.m` cache):
```
rm -rf ~/Library/Developer/Xcode/DerivedData/Runner-*
flutter run -d <iphone>
```

**`CocoaPods did not set the base configuration` warning during `pod install`** — no longer expected. Each app's Profile build config has been pointed at a dedicated `ios/Flutter/Profile.xcconfig` (which chains in `Pods-Runner.profile.xcconfig` + `Generated.xcconfig`), so CocoaPods can wire its config cleanly. If you see this warning on a new app, mirror the pattern: create `ios/Flutter/Profile.xcconfig` with `#include? "Pods/Target Support Files/Pods-Runner/Pods-Runner.profile.xcconfig"` and `#include "Generated.xcconfig"`, then set the Profile build configuration's base config to that file in Xcode.

**`IPHONEOS_DEPLOYMENT_TARGET set to 9.0` warning during `pod install` or build** — no longer expected. Each iOS `Podfile` pins `platform :ios, '13.0'` and a `post_install` hook forces `IPHONEOS_DEPLOYMENT_TARGET = '13.0'` on every pod target. If a new app is added, copy that Podfile pattern rather than relying on CocoaPods' 9.0 default.

**"Only N pods installed" when Generated.xcconfig references many more plugins** — fine on Flutter 3.x+. Plugins that support Swift Package Manager are resolved via SPM (driven by `FLUTTER_FRAMEWORK_SWIFT_PACKAGE_PATH` in `Generated.xcconfig`); only the ones that don't support SPM (currently `flutter_secure_storage`, `health`, `device_info_plus`, `flutter_tts`) fall back to CocoaPods.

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
