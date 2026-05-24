# OrdinaryGeeks.ImportantDocs

Backend module for the Important-Document-Tracker product. Stores receipts,
contracts, and other documents encrypted at rest in Cloudflare R2, with
optional per-document passwords.

## What it owns

- `Domain/ImportantDocument.cs` — the EF entity that records crypto material
  (wrapped DEK, nonces, salt, password verifier) alongside the R2 object key
  and the freeform "business reason" description.
- `Persistence/ImportantDocsDbContext.cs` — schema `importantdocs`, separate
  migrations history table.
- `Crypto/DocumentCipher.cs` — AES-GCM encrypt/decrypt of the bytes plus
  PBKDF2-derived key wrap of the DEK.
- `Startup/ImportantDocsServiceCollectionExtensions.cs` — DI wiring;
  reuses `IObjectStorage` from `OrdinaryGeeks.Shared.Media`.

The HTTP surface lives in
`OrdinaryGeeks.Api/Controllers/ImportantDocs/DocumentsController.cs`.

## Configuration

Add to `appsettings.json` (or User Secrets in dev):

```json
{
  "ImportantDocs": {
    "MasterKey": "<base64 32-byte key>"
  }
}
```

Generate the master key once and keep it stable — rotating it would
orphan all docs that weren't password-protected. On a fresh setup:

```bash
# bash / git-bash
openssl rand -base64 32
```

```powershell
# Windows PowerShell 5.1 (static GetBytes(int) is .NET 6+ only — use the instance method)
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$bytes = New-Object byte[] 32
$rng.GetBytes($bytes)
[Convert]::ToBase64String($bytes)

# PowerShell 7+ — the one-liner works
[Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
```

R2 credentials live in the shared `R2` configuration section already used by
PriceProof / Wardrobe / Transform — no new keys needed.

## Migrations

The module owns its own migrations history table
(`__EFMigrationsHistory_ImportantDocs`). To regenerate:

```bash
dotnet ef migrations add <Name> \
  --project src/OrdinaryGeeks.ImportantDocs/OrdinaryGeeks.ImportantDocs.csproj \
  --startup-project src/OrdinaryGeeks.Api/OrdinaryGeeks.Api.csproj \
  --context ImportantDocsDbContext \
  -o Persistence/Migrations
```

To apply, run the existing migrator — it now includes this context:

```bash
dotnet run --project tools/OrdinaryGeeks.DbMigrator -- migrate
```

## API summary

| Verb | Path | Notes |
|------|------|-------|
| GET    | `/api/important-docs`             | List the caller's docs (metadata only) |
| GET    | `/api/important-docs/{id}`        | One doc's metadata |
| POST   | `/api/important-docs`             | Multipart upload: `file`, `description`, optional `password`, `fileName` |
| POST   | `/api/important-docs/{id}/unlock` | Verify per-doc password without downloading |
| POST   | `/api/important-docs/{id}/content`| Download decrypted bytes (body: `{"password": ...}` when locked) |
| PATCH  | `/api/important-docs/{id}`        | Update `description` |
| DELETE | `/api/important-docs/{id}`        | Remove the row and best-effort delete from R2 |

## Crypto model in brief

- Each document gets a fresh AES-256-GCM data-encryption key (DEK).
- The DEK is wrapped with either:
  - The user-supplied password (KEK = PBKDF2-SHA256, 200k iters, 16-byte salt)
  - The server master key (when no password is set)
- Wrapped DEK + GCM tag + the wrap nonce + the content nonce + a separate
  PBKDF2 verifier go into the DB row.
- Bytes go through `IObjectStorage.PutBytesAsync` to R2 as opaque ciphertext.

Per-doc passwords give end-to-end secrecy from anyone who breaches only the
DB or only R2. The master-key path is at-rest defence-in-depth, not E2E —
someone who compromises the server can decrypt unprotected docs.
