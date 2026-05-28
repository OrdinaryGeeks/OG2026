# Stage 1 — Budget section module (`OrdinaryGeeks.Budget`)

This stage produces the backend section module per architecture doc §2.1 + §4 (recipe). It replaces the standalone `BudgetAPI` project entirely — its auth flow is dropped in favor of the unified `/api/auth/*`, its `AppDbContext` is dropped in favor of a section-scoped `BudgetDbContext`, and its `UserData` table becomes `budget.Snapshots`. A new `budget.Captures` table is added to support the mobile queue-drain "Upload to Web" flow (architecture doc §3) — see "Encryption + mobile" below for why each capture is itself an encrypted whole-state snapshot.

## What's in this stage

```
OrdinaryGeeksBackend/
  src/
    OrdinaryGeeks.Budget/
      OrdinaryGeeks.Budget.csproj
      Domain/
        BudgetSnapshot.cs                  # one row per user; doubly-encrypted blob
        BudgetCapture.cs                   # queued mobile uploads, drained oldest-first
      Persistence/
        BudgetDbContext.cs                 # extends DbContext; schema "budget"
      Services/
        BudgetServerEncryption.cs          # AES-GCM outer wrapper, keyed via config
        BudgetUserDataPurger.cs            # IUserDataPurger impl
      Startup/
        BudgetServiceCollectionExtensions.cs   # AddBudgetModule(IServiceCollection, IConfiguration)
      Models/
        Dtos.cs                            # request/response records
    OrdinaryGeeks.Api/
      Controllers/Budget/
        BudgetDataController.cs            # /api/budget/data — snapshot CRUD
        BudgetCapturesController.cs        # /api/budget/captures — mobile queue
```

## Conventions followed (architecture doc §2.1 checklist)

| Convention | Status |
|---|---|
| Own SQL schema `budget` | ✓ — `mb.HasDefaultSchema("budget")` |
| Own migrations history table `__EFMigrationsHistory_Budget` | ✓ — set in `AddBudgetModule` via `sql.MigrationsHistoryTable(...)` |
| URL prefix `/api/budget/*` | ✓ — `BudgetDataController` at `/api/budget/data`, captures at `/api/budget/captures` |
| `AddBudgetModule(IServiceCollection, IConfiguration)` | ✓ — `BudgetServiceCollectionExtensions` |
| `IUserDataPurger` registered scoped | ✓ — `services.AddScoped<IUserDataPurger, BudgetUserDataPurger>()` |
| Connection string read from `ConnectionStrings:Default` | ✓ |
| Doesn't call `services.AddSignalR()` | ✓ — no SignalR in this module |
| Class library has no ASP.NET dep | ✓ — controllers live in `OrdinaryGeeks.Api` |
| User id via `User.GetUserId()` from `OrdinaryGeeks.Shared` | ✓ |
| URL prefix not already taken (architecture doc §5) | ✓ — `/api/budget/*` is new |
| IIS WebDAV note (architecture doc §6) | ✓ — capture-clear uses POST `/captures/clear`; apply uses POST `/captures/{id}/apply` |

## Integration steps

These are the recipe §4 steps adapted to this module:

### 1. Add the project to the solution

```bash
cd OrdinaryGeeksBackend
dotnet sln OrdinaryGeeksBackend.slnx add src/OrdinaryGeeks.Budget/OrdinaryGeeks.Budget.csproj
dotnet sln OrdinaryGeeksBackend.slnx add ... # (api project, if not already)
```

`OrdinaryGeeks.Api` needs a `<ProjectReference Include="..\OrdinaryGeeks.Budget\OrdinaryGeeks.Budget.csproj" />` so the controllers under `Controllers/Budget/` can resolve the DbContext, encryption service, and DTOs.

### 2. Wire `AddBudgetModule` into `Program.cs`

In `src/OrdinaryGeeks.Api/Program.cs`, alongside the other section calls:

```csharp
builder.Services.AddBudgetModule(builder.Configuration);
```

### 3. Configure the server-side encryption key

Generate a 32-byte base64 key, then put it in user-secrets (dev) or your prod config:

```bash
# Generate a key (one-time, then keep it forever — rotating it makes existing blobs unreadable):
openssl rand -base64 32

# Dev: user-secrets in the Api project
cd src/OrdinaryGeeks.Api
dotnet user-secrets set "Budget:ServerEncryption:Base64Key" "<paste-base64-here>"
```

In production, set `Budget__ServerEncryption__Base64Key` as an env var (App Service / container).

### 4. Register `BudgetDbContext` in the migration runner

In `tools/OrdinaryGeeks.DbMigrator/`, add `BudgetDbContext` to the context list the migrator iterates. Architecture doc recipe step 7 — same pattern every section follows.

### 5. Generate the initial migration

```bash
dotnet ef migrations add Initial \
  --project src/OrdinaryGeeks.Budget \
  --startup-project src/OrdinaryGeeks.Api \
  --context BudgetDbContext
```

The migration files land under `src/OrdinaryGeeks.Budget/Persistence/Migrations/`. The history table is `budget.__EFMigrationsHistory_Budget` (the migrator records it in the section's own schema, not `dbo`).

### 6. Apply migrations

```bash
dotnet run --project tools/OrdinaryGeeks.DbMigrator -- migrate
```

### 7. Verify

```bash
dotnet run --project src/OrdinaryGeeks.Api --launch-profile http
# Open http://localhost:5080/swagger
# Look for "Budget" endpoints under /api/budget/data and /api/budget/captures
```

## API surface

All endpoints require `[Authorize]` (Identity-issued JWT, unified flow).

| Method | Route | Purpose |
|---|---|---|
| GET | `/api/budget/data` | Load the user's snapshot. 204 if none yet. |
| PUT | `/api/budget/data` | Save snapshot. Optimistic concurrency via `expectedRevision`; 409 on mismatch. |
| DELETE | `/api/budget/data` | Delete snapshot only (capture queue untouched). |
| POST | `/api/budget/captures` | Phone submits one queued capture. |
| GET | `/api/budget/captures?onlyUnapplied=true&limit=50` | Web client lists pending captures. |
| GET | `/api/budget/captures/{id}` | Fetch one capture's payload. |
| POST | `/api/budget/captures/{id}/apply` | Promote a capture into the snapshot. |
| DELETE | `/api/budget/captures/{id}` | Discard one capture. |
| POST | `/api/budget/captures/clear` | Discard all of the user's captures. |

## Encryption + mobile (the design tension, recorded for posterity)

The original `BudgetAPI` stored each user's state as a doubly-encrypted blob: client-side AES-GCM with a key derived from the user's password (PBKDF2), wrapped again with a server-side AES-GCM key. The property "server cannot read user data even with a full DB dump" is intentional and worth preserving — we kept it.

But that property conflicts with the OG mobile sync pattern. "Queue-drain" (architecture doc §3) normally means the phone captures *individual events* (one accountability entry, one expense log) and the server appends them to a real table. The server can't do that here, because each event would have to be decrypted into a row schema the server understands — defeating the encryption.

Resolution chosen: **queue-of-encrypted-snapshots, last-write-wins.** The phone captures a whole-state encrypted snapshot at each interesting moment, writes it to its on-disk queue (`<id>.json + <id>.json.tmp` atomic write per convention), and drains it oldest-first. The server stores each as a `BudgetCapture` row. The web client lists them, picks the newest, and POSTs `/apply` to promote it. The phone never gets per-event merge; the user gets robust "the latest state I had on my phone made it to the web."

## What's NOT in this stage

- **Frontend (React section).** Stage 2.
- **Flutter app.** Stage 3.
- **R2 / object storage.** Not used — no images or files in this section.
- **SignalR.** Not used — no real-time features here.
- **FCM push.** Not used — Budget is not push-driven. If you later want notifications (e.g. "weekly summary ready"), see architecture doc §3 for the `IPushSender` + `<Section>:Push:*` pattern; add the hook into `AddBudgetModule`.

## Things to verify on the receiving end

These are bets the module is making about your `OrdinaryGeeks.Shared` project that you should confirm match reality (architecture doc references them but doesn't show their signatures):

1. **`User.GetUserId()` extension** in `OrdinaryGeeks.Shared.Auth` returning the Identity user id as a `string`. Recipe §4 step 9 mentions it by name. If yours is different (e.g. `User.GetSubject()` or returns `Guid`), search/replace in both controllers.
2. **`IUserDataPurger` interface** with shape `Task<UserDataPurgeResult> PurgeAsync(string userId, CancellationToken)` and a string `SectionName` property, plus a `UserDataPurgeResult(string SectionName, int RowsDeleted, IReadOnlyCollection<string> Warnings)` record. If yours has a slightly different shape (the architecture doc just says "implement `IUserDataPurger`" without showing the signature), `BudgetUserDataPurger.cs` is the only file that needs adjusting.

If either of those is wrong, those are the two files to touch:
- `src/OrdinaryGeeks.Api/Controllers/Budget/*.cs` (for `GetUserId`)
- `src/OrdinaryGeeks.Budget/Services/BudgetUserDataPurger.cs` (for the purger contract)

## Removed from the old `BudgetAPI`

- `Controllers/AuthController.cs` — replaced by the unified `/api/auth/*` (architecture doc §3 Identity). Anyone who was hitting `POST /api/auth/login` on the old standalone API continues to work, because the unified flow uses the same route prefix.
- `Data/AppDbContext.cs` — replaced by `BudgetDbContext` (section-scoped) + the shared `AppDbContext` for Identity.
- `Models/User.cs` — replaced by the shared `ApplicationUser` (no per-section user table).
- `Services/PasswordHasher.cs`, `Services/TokenService.cs` — Identity handles both centrally now.
- `Models/UserData.cs` — renamed `BudgetSnapshot` and moved into the section.

## Migration from the standalone API (if you have existing users)

If anyone is running `BudgetAPI` in production with real data:
1. **Users**: not directly transferrable — Identity's user table is different. Users will re-register against the unified flow. Their email can carry over.
2. **Encrypted blobs**: `UserData.EncryptedBlob` → `BudgetSnapshot.EncryptedBlob` is a byte-for-byte copy, *provided you reuse the same `ServerEncryption` key as the value of `Budget:ServerEncryption:Base64Key`*. If the key matches, the wrapper still decrypts; if the user's password is still right, the inner layer still decrypts; nothing in the inner JSON had to change. The only field swap is `Guid UserId` → `string UserId` (the new Identity id).

A one-off migration script that joins on email + copies blobs would do it; not provided here.

---

**Next: Stage 2 — React section `OrdinaryGeeksFrontend/src/sections/budget/`.**
