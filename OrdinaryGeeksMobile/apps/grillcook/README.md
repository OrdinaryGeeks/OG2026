# Stage 3 — GrillCook mobile app (Flutter)

Lives at `OrdinaryGeeksMobile/apps/grillcook/`. The phone is the **primary** device for this section — you're standing at the grill, not staring at the web app — so the mobile build is richer than Budget's was. In particular:

- **Local notifications** when target cook time hits, firing reliably even with the app backgrounded and the screen locked (`flutter_local_notifications` with `AndroidNotificationCategory.alarm` and iOS `time-sensitive` interruption level).
- **Screen wakelock** while a cook is live (toggle in the app bar — defaults on, because nobody wants the screen blanking with greasy hands).
- **Quick-temp chips** below the live timer — one tap to log `165°F` internal without summoning the keyboard.

## What ships

```
apps/grillcook/
  pubspec.yaml
  analysis_options.yaml
  android/app/src/main/AndroidManifest.xml     # POST_NOTIFICATIONS, exact alarm perms, wakelock
  android/app/build.gradle.kts                 # applicationId = "com.ordinarygeeks.grillcook"
  ios/Runner/Info.plist                        # bundle id + display name + UIBackgroundModes
  lib/
    main.dart                                  # boots store, auth, CookAlarmService
    api/
      grillcook_api.dart                       # REST client → /api/grillcook/*
    models/
      models.dart                              # CookingMethod, KnowledgeEntry, CookSession, request DTOs
      format.dart                              # fmtTemp, fmtMinutes, fmtClock
    pages/
      shell.dart                               # bottom-nav (Home / Cook / Knowledge / History)
      home_page.dart                           # active-session tiles, library stats
      cook_page.dart                           # start panel OR picker OR live-jump
      cook_active.dart                         # the centerpiece — live clock, quick-temp chips, etc.
      knowledge_page.dart                      # browse + search + add/edit/delete
      history_page.dart                        # completed sessions list + swipe-to-delete
    services/
      cook_alarm_service.dart                  # schedules/cancels local notifications
    store/
      grillcook_store.dart                     # ChangeNotifier cache over the API
    widgets/
      inputs.dart                              # LabeledTextField, IntField
      method_dropdown.dart                     # method picker used in editors
  test/
    contract_test.dart                         # JSON shape, format helpers, request payloads
```

## One-time setup

The folder is just the source tree — it does NOT contain Flutter's auto-generated platform shells (`android/`, `ios/`, etc.). Generate once:

```bash
cd OrdinaryGeeksMobile/apps/grillcook
flutter create --org com.ordinarygeeks --project-name grillcook --platforms=android,ios .
flutter pub get
flutter test
```

`flutter create` preserves the shipped `lib/`, `pubspec.yaml`, `AndroidManifest.xml`, `build.gradle.kts`, and `Info.plist` — it only fills in the platform glue.

### iOS notification entitlement

For time-sensitive cook alarms to pierce Focus modes, add to `ios/Runner/Runner.entitlements`:

```xml
<key>com.apple.developer.usernotifications.time-sensitive</key>
<true/>
```

Without that, alarms still fire — they just respect Focus.

## Build & run

```bash
# Dev — Android emulator pointing at host backend on port 5080
flutter run --dart-define=OG_API_BASE=http://10.0.2.2:5080

# Dev — iOS simulator pointing at host backend
flutter run --dart-define=OG_API_BASE=http://localhost:5080

# Prod
flutter build apk --release --dart-define=OG_API_BASE=https://api.ordinarygeeks.com
flutter build ipa --release --dart-define=OG_API_BASE=https://api.ordinarygeeks.com
```

## Cross-platform contracts

Two surfaces drift can break without visible errors. Lock-step changes required:

### 1. JSON shape (`lib/models/models.dart`)

Must match:
- Backend DTOs: `OrdinaryGeeks.GrillCook.Models.Dtos`
- React types: `OrdinaryGeeksFrontend/src/sections/grillcook/types/models.ts`

Field names use lowerCamelCase on the wire. Tested in `test/contract_test.dart`.

The `CookingMethod` enum uses **hyphenated** wire values (`"slow-cooker"`, not `"slowCooker"`) — this is important because Dart's `enum.name` would otherwise give the wrong string. Tested explicitly.

### 2. REST contract (`lib/api/grillcook_api.dart`)

Targets the endpoints from Stage 1's `GrillCookKnowledgeController` and `GrillCookSessionsController`:

```
GET    /api/grillcook/knowledge          ?food=&method=&source=
GET    /api/grillcook/knowledge/{id}
POST   /api/grillcook/knowledge
PUT    /api/grillcook/knowledge/{id}
DELETE /api/grillcook/knowledge/{id}

GET    /api/grillcook/sessions           ?active=&limit=
GET    /api/grillcook/sessions/{id}
POST   /api/grillcook/sessions
PATCH  /api/grillcook/sessions/{id}
POST   /api/grillcook/sessions/{id}/end          ← path-segmented per IIS WebDAV note
DELETE /api/grillcook/sessions/{id}
```

All routes auth via `Authorization: Bearer <token>` from the shared `AuthStore.getAccessToken()`.

## Integration assumptions about `ordinarygeeks_auth`

Same three names as Budget mobile — all in `main.dart` and `api/grillcook_api.dart`:

| Name | Where used |
|---|---|
| `AuthStore.init(apiBase:, sections:)` | `lib/main.dart` |
| `authStore.getAccessToken()` | `lib/api/grillcook_api.dart` |
| `AuthGate(child:)` | `lib/main.dart` |

If the package's signatures differ, only those two files need adjusting.

## What's different vs Budget mobile

**Simpler:**

- **No encryption stack.** No `crypto.dart`, no offline encrypted queue, no `SyncDriver`/`UploadButton` registration. Cooking data is server-readable per the user's decision, so writes go straight to the REST endpoints.
- **No upload password prompt.** Everything is real-time REST.

**Richer:**

- **CookAlarmService** schedules a local notification for the cook target time on session start. The notification fires from the OS even with the app killed.
- **Wakelock toggle** in the app bar while a live cook is on-screen. Defaults on; user can disable.
- **Quick-temp chips** (`120, 130, 140, 145, 155, 160, 165, 175, 195, 203 °F`) below the live timer — covers the common doneness targets (medium-rare beef, USDA chicken, brisket pull, etc.) with one tap each.
- **Debounced auto-save** mid-cook (same 1.5s debounce as the web's Cook page) so target/actual edits commit without a "Save" button.

## Sync flow

There is no separate "sync" step — every CRUD operation hits the REST endpoint directly. The cache is purely a UI convenience.

1. User opens the app → store fetches knowledge entries + sessions in parallel.
2. User starts a cook → POST `/sessions`, store appends to local cache, alarm scheduled.
3. Mid-cook edits → debounced PATCH after 1.5s of stable input.
4. Quick-temp chip tap → immediate PATCH (skips debounce — chip tap is an explicit "log this now" action).
5. Mark done → POST `/sessions/{id}/end`, alarm cancelled, wakelock released, post-cook prompt.
6. Post-cook prompt → POST `/knowledge` (new) or PUT `/knowledge/{id}` (update linked user card).

## Notification permissions, briefly

- **Android 13+**: POST_NOTIFICATIONS is a runtime permission. The plugin requests it during `CookAlarmService.init()` in `main.dart`.
- **Android 12/13**: SCHEDULE_EXACT_ALARM requires a one-time user opt-in in Settings. If denied, the service falls back to an inexact schedule (fires within a few minutes of target — still useful, not loud-by-the-second).
- **Android 14+**: USE_EXACT_ALARM is granted at install for apps with "alarm/timer" as a core feature, which this is.
- **iOS**: prompted on first scheduling; user can revoke from Settings.

## Sanity checks after `flutter pub get`

1. `flutter test` — all four contract test groups pass (model JSON, format helpers, request payloads, wire format).
2. `flutter run --dart-define=OG_API_BASE=http://10.0.2.2:5080` — app starts, lands on login (via shared `AuthGate`).
3. Sign in. Knowledge tab loads the curated cards from the backend seed.
4. Start a cook with target time = 1 min. Lock the phone. Notification should fire within a minute.
5. Tap a quick-temp chip during a cook — the value should appear in the Actuals panel and a "saved" indicator should appear in the app bar within ~2s.
6. Mark done. Post-cook sheet should offer "Save as new card" (and "Update my card" if you started from a user-owned card).
