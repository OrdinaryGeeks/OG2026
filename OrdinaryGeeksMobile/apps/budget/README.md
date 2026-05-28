# Stage 3 — Budget mobile app (Flutter)

Lives at `OrdinaryGeeksMobile/apps/budget/`. Conforms to the architecture doc's mobile conventions: depends on the shared `ordinarygeeks_auth` package, bundle id `com.ordinarygeeks.budget`, backend reachable via `OG_API_BASE` (`--dart-define`), offline queue at `<docs>/budget_queue/<id>.json` with `<id>.json.tmp` atomic-write pattern.

## What ships

```
apps/budget/
  pubspec.yaml                                 # ordinarygeeks_auth path dep, http, cryptography, provider
  analysis_options.yaml
  android/app/src/main/AndroidManifest.xml     # internet permission, application label
  android/app/build.gradle.kts                 # applicationId = "com.ordinarygeeks.budget"
  ios/Runner/Info.plist                        # bundle id + display name
  lib/
    main.dart                                  # entry — boots store + queue, mounts providers
    config.dart                                # AppConfig.apiBaseUrl from OG_API_BASE
    pages/
      auth_gate.dart                           # splash → login or shell based on AuthProvider
      login_screen.dart                        # sign-in / register via shared AuthClient
      shell.dart                               # bottom-nav + shared UploadButton + sign out
      dashboard_page.dart                      # monthly stat cards + breakdown bar + goal
      income_page.dart                         # list + add/edit via bottom sheet
      bills_page.dart                          # list + editor (frequency, APR, balance, due day, start date)
      expenses_page.dart                       # planned / unplanned sections + editor
      accountability_page.dart                 # quick-log + history
    providers/
      auth_provider.dart                       # ChangeNotifier wrapping shared AuthClient
    widgets/
      inputs.dart                              # LabeledTextField / MoneyField / IntField
    models/
      models.dart                              # Income / Bill / Expense / AccountabilityEntry
      format.dart                              # fmt, fmtFull, uid, ISO date helpers, monthly conversion
    store/
      budget_store.dart                        # ChangeNotifier; per-slice persistence to shared_preferences
    api/
      budget_api.dart                          # GET/PUT /api/budget/data
    sync/
      crypto.dart                              # AES-256-GCM with PBKDF2-SHA-256 600k iter
      state_transfer.dart                      # AppStateSnapshot {version, exported, data}
      budget_sync_driver.dart                  # implements shared SyncDriver + download()
  test/
    contract_test.dart                         # crypto round-trip, blob layout, JSON shape
```

## One-time setup

The folder above is the source tree but does NOT contain the auto-generated platform shells (`android/`, `ios/`, `linux/`, `macos/`, `windows/`, `web/` runner files, `pubspec.lock`, etc.). Generate those once with:

```bash
cd OrdinaryGeeksMobile/apps/budget
flutter create --org com.ordinarygeeks --project-name budget --platforms=android,ios .
```

`flutter create` keeps the existing `lib/`, `pubspec.yaml`, and the manifest files we shipped — it only fills in the platform glue. After that:

```bash
flutter pub get
flutter test    # runs the contract tests in test/
```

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

## What this app uses from `ordinarygeeks_auth`

These are the actual names the shared package exposes (see
`packages/ordinarygeeks_auth/lib/`) and how this app consumes them. Auth is
not a shared store — each app wraps `AuthClient` in its own provider, exactly
like Wardrobe's `AuthProvider` and PriceProof's `AuthService`.

| Name from the package | What it is | Where this app uses it |
|---|---|---|
| `AuthClient(baseUrl:)` | login / register / `restore()` / `signOut`; persists under the shared `ordinarygeeks.auth` secure-storage key | wrapped by `lib/providers/auth_provider.dart` |
| `AuthSession` | `{accessToken, expiresAt, user, profiles}` | `lib/providers/auth_provider.dart` |
| `SyncDriver` (abstract) | `String label`, `Future<List<SyncSection>> sections()`, `Future<DriverReport> upload(Set<String> ids, SyncProgress onProgress)` | `lib/sync/budget_sync_driver.dart` (download() is Budget-local — the shared interface is upload-only) |
| `SyncSection` / `DriverReport` | sub-categories the user ticks; per-driver upload result | `lib/sync/budget_sync_driver.dart` |
| `UploadButton(driversBuilder:)` | app-bar button; builds drivers lazily on tap and runs them through a `SyncEngine` | `lib/pages/shell.dart` |

Auth gating (login screen ↔ shell) is app-local: `AuthProvider` exposes
`ready` / `isLoggedIn`, and `lib/pages/auth_gate.dart` switches between
`LoginScreen` and `BudgetShell`. The JWT reaches the API layer via a token
closure (`tokenProvider`) passed into `BudgetApi`, so each request reads the
freshest token. The cross-platform pieces — crypto, state transfer, queue —
touch nothing in the shared package.

## Cross-platform contracts (don't break these silently)

These three pieces are the contract surface with the web client. Drift here breaks sync without any error message (the server only sees encrypted bytes, so it can't detect format mismatches).

### 1. Encryption blob (`lib/sync/crypto.dart`)

Must match `OrdinaryGeeksFrontend/src/sections/budget/sync/crypto.ts` exactly:
- PBKDF2-SHA-256, 600 000 iterations, 16-byte salt → 32-byte AES key
- AES-256-GCM with 12-byte random nonce
- Blob layout: `[16-byte salt][12-byte nonce][ciphertext || 16-byte tag]`

If you change any number above, change `crypto.ts` to match.

### 2. Snapshot JSON shape (`lib/sync/state_transfer.dart`)

```jsonc
{
  "version":  1,
  "exported": "<ISO-8601 UTC>",
  "data": {
    "btm_incomes":        [...],
    "btm_bills":          [...],
    "btm_expenses":       [...],
    "btm_goal":           number,
    "btm_accountability": [...],
    // ...and any other btm_* keys pulled through from a prior cloud load
  }
}
```

The web client decrypts and feeds the resulting JSON straight to its own `applyState()`. Field names in each domain model must match the web's `types/models.ts`. Add a JSON-shape test in `test/contract_test.dart` whenever a new field is introduced.

### 3. API contract (`lib/api/budget_api.dart`)

The mobile app reads and writes the same canonical snapshot the web client uses:

```
GET /api/budget/data
Authorization: Bearer <jwt>
→ 200 { "payload": "<base64>", "schemaVersion": 1, "revision": N, "updatedAt": "<ISO-8601 UTC>" }
→ 204 (nothing stored yet)

PUT /api/budget/data
Authorization: Bearer <jwt>
Content-Type:  application/json

{
  "payload":          "<base64 of the encrypted snapshot>",
  "schemaVersion":    1,
  "expectedRevision": N | null      // last revision this device saw; null forces the write
}
→ 200 { "revision": N+1, "updatedAt": "<ISO-8601 UTC>" }
→ 409 (cloud copy moved on — download first, then upload)
```

This matches `BudgetDataController` on the backend — the same endpoints the web client's `api/client.ts` hits. The legacy `POST /api/budget/captures` flow is no longer used by mobile.

## Sync flow (end-to-end)

Mobile syncs against the canonical cloud snapshot directly (no web "apply" step):

**Upload** ("Upload to Web" on the app bar)
1. The shared `UploadButton` builds the drivers (`driversBuilder`), shows a sheet of tickable sections, and runs `BudgetSyncDriver.upload(selectedIds, onProgress)` through a `SyncEngine`.
2. The driver calls the injected `promptPassword` (the shell wires this to `showPasswordDialog`). Cancel → the driver throws, surfaced as an error in the sheet.
3. The store builds an `AppStateSnapshot`. JSON encoded → bytes → AES-GCM encrypted → base64.
4. `PUT /api/budget/data` with `expectedRevision = store.cloudRevision`. On 200 the new revision is saved locally. On 409 ("cloud is newer") the driver surfaces "download first, then upload".

**Download** (cloud-download icon on the app bar)
1. Confirm dialog (download replaces local data), then `promptPassword`.
2. `GET /api/budget/data` → 204 means "nothing in the cloud yet" (local data untouched); 200 returns the encrypted blob.
3. Decrypt with the password → parse `AppStateSnapshot` → `store.applySnapshot()` clears known keys and repopulates them (mirrors the web's `applyState`). The returned revision is saved locally.

The user's password never leaves the device; the server stores the encrypted blob without any way to read it.

## What's NOT in this stage

- No FICO calculator.
- No debt-payoff chart.
- No weekly cash flow planner. (Mobile-friendly subset only — these tabs live on the web.)
- No backup file import/export (mobile can't realistically render the giant text the web's JSON backup produces).
- No offline upload queue — an upload while offline simply errors (same as the web). The encrypted snapshot is not retried later.

If a future need surfaces (e.g. "I want to log a debt payment from my phone"), the right move is to add a new minimal page on mobile and have it edit the same models — the snapshot carries the change to web on the next upload, and a download pulls web edits back.

## Sanity checks after `flutter pub get`

1. `flutter test` — passes the crypto + snapshot/model contract tests.
2. `flutter run --dart-define=OG_API_BASE=http://10.0.2.2:5080` — app starts, shows a brief splash while the saved session is restored, then lands on the login screen (`lib/pages/auth_gate.dart`).
3. Sign in. Bottom-nav loads. Add an income. Tap "Upload to Web", keep "Budget snapshot" ticked, tap Upload, enter password. The sheet should report "Saved to cloud".
4. On the web client, sign in as the same user → `/budget/sync` → "Load from cloud" with the same password. The web's local data should now reflect the income you added on mobile.
5. Back on mobile, tap the cloud-download icon, confirm, and enter the password. Any edits made on the web (then saved to cloud) should replace the device's data.
