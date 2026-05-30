# Deploy OrdinaryGeeks to Azure (from WinHost)

The minimum set of moves to get off WinHost shared hosting and onto Azure with no
rewrites. Everything below assumes you keep the current stack as-is:
**ASP.NET Core 9 + EF Core + SQL Server**, one site serving both the API and the
built React SPA from `wwwroot`.

You will end up with three Azure resources and nothing else:

1. **Azure SQL Database** (Serverless, General Purpose) — replaces the WinHost SQL DB.
2. **Azure App Service** (Windows, .NET 9) — replaces the WinHost IIS site.
3. **Azure Key Vault** (optional but recommended) — replaces the secrets currently
   sitting in `appsettings.Production.json`.

R2, FCM, and the domain registrar stay where they are. Nothing changes on the
mobile or frontend side except a single base-URL update at cutover.

---

## 0. Rotate every secret currently in the repo

`appsettings.Production.json` has the DB password, the R2 secret key, the JWT
signing key, the ImportantDocs master key, and the Budget server-encryption key
checked into git. Before anything else:

- [ ] Rotate the **R2 access key** in the Cloudflare dashboard. Keep the new
      values in a password manager — they go into Azure config below, not into
      the repo.
- [ ] Generate a fresh **JWT signing key** (`openssl rand -base64 48`).
      Rotating this invalidates every issued token, so plan to do it at cutover
      and accept that everyone gets logged out once.
- [ ] **Do NOT rotate** `ImportantDocs:MasterKey` or
      `Budget:ServerEncryption:Base64Key` — those keys decrypt data already
      stored in the DB. Reuse the current values; just move them out of git
      into Azure config.
- [ ] Once the deploy is up and reading from Azure config, delete
      `appsettings.Production.json` from the repo and add it to `.gitignore`.

---

## 1. Provision Azure SQL Database

One-time, ~15 minutes.

In the Azure portal:

1. **Create a SQL server** (the logical server, not the DB yet).
   - Authentication: **"Use both SQL and Microsoft Entra authentication"**.
   - Set a server admin login + password. Save them.
   - Region: pick the same one you'll use for the App Service.
2. **Create a SQL database** on that server.
   - Compute tier: **General Purpose → Serverless**.
   - Min vCores: 0.5. Max vCores: 2. Auto-pause delay: 1 hour.
   - Backup storage: Locally-redundant.
   - This is the cheapest way to run a real Azure SQL DB — when nothing hits it,
     it pauses. First request after a pause has ~30s cold start; subsequent
     requests are normal. Scale up later if it matters.
3. **Firewall** (Networking blade on the server):
   - Enable "Allow Azure services and resources to access this server".
   - Add your home/office IP so you can run migrations from your laptop.

Grab the **ADO.NET connection string** from the DB's "Connection strings" blade.
It will look like:

```
Server=tcp:og-prod.database.windows.net,1433;Initial Catalog=OrdinaryGeeks;Persist Security Info=False;User ID=<admin>;Password=<password>;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;
```

### Migrate the schema and data

The schema migration is straightforward — your EF migrations already work
against any SQL Server.

```powershell
# From OrdinaryGeeksBackend/
$AzureCS = "Server=tcp:og-prod.database.windows.net,1433;Initial Catalog=OrdinaryGeeks;User ID=<admin>;Password=<password>;Encrypt=True;TrustServerCertificate=False;"

# Apply every section's migrations to the new DB.
# (Same context list as migrate.ps1, but pointing at Azure.)
dotnet ef database update --connection $AzureCS --context AppDbContext       --project src/OrdinaryGeeks.Shared       --startup-project src/OrdinaryGeeks.Api
dotnet ef database update --connection $AzureCS --context ArcadeDbContext    --project src/OrdinaryGeeks.Arcade       --startup-project src/OrdinaryGeeks.Api
# ... repeat for every section in migrate.ps1
```

For the **existing data**, the cleanest path is the **Azure SQL Migration
extension for Azure Data Studio** (free, Microsoft-supported). It does an online
copy from a source SQL Server (WinHost) to Azure SQL, schema + data. Steps:

1. Install Azure Data Studio + the "Azure SQL Migration" extension.
2. Connect to WinHost as a source, Azure SQL as a target.
3. Run an **offline migration** during the cutover window — your DB is small
   enough that a full export/restore via BACPAC also works:

```powershell
# Alternative: BACPAC via sqlpackage (download from Microsoft).
sqlpackage /Action:Export `
  /SourceConnectionString:"Data Source=s32.winhost.com;Initial Catalog=DB_140510_og2026;User ID=DB_140510_og2026_user;Password=<pwd>;TrustServerCertificate=true;" `
  /TargetFile:"og.bacpac"

sqlpackage /Action:Import `
  /TargetConnectionString:$AzureCS `
  /SourceFile:"og.bacpac"
```

Verify row counts on a couple of tables before flipping the app over.

---

## 2. Provision App Service

One-time, ~10 minutes.

1. **Create an App Service** (Web App).
   - Publish: **Code**.
   - Runtime stack: **.NET 9 (LTS)**.
   - Operating System: **Windows** (your project already targets IIS-style
     hosting; Windows is the lowest-friction move).
   - Region: same as the SQL server.
   - Pricing tier: **B1** (Basic) is the starting point — $13/mo, supports
     custom domains + TLS + Always On. If you need staging slots or autoscale,
     **S1** is the next step up.
2. **Enable WebSockets** (Configuration → General settings → Web sockets: On).
   Required for SignalR (Arcade chat, TLife group chat, ShuffleUp tables).
3. **Always On**: turn it on. Without it the app idles out and the first request
   after idle takes ~10s. With it, the app stays warm.
4. **HTTPS Only**: turn it on.
5. **HTTP version**: 2.0.

### Configure secrets via Application Settings

App Service → Configuration → Application settings. Add one entry per key. Key
names use **double underscores** to map to nested config sections (Azure's
convention; works the same as `:` in `appsettings.json`).

Required keys:

| App Setting | Value |
|---|---|
| `ConnectionStrings__Default` | The Azure SQL connection string from §1 |
| `Jwt__SigningKey` | New random key from §0 |
| `Jwt__Issuer` | `ordinarygeeks` |
| `Jwt__Audience` | `ordinarygeeks` |
| `Jwt__AccessTokenLifetimeMinutes` | `60` |
| `R2__AccountId` | (from Cloudflare) |
| `R2__AccessKeyId` | New value from §0 |
| `R2__SecretAccessKey` | New value from §0 |
| `R2__Bucket` | `ordinarygeeksllc` |
| `R2__PublicBaseUrl` | `https://pub-a3d82ad1e34a48d49370fea1af400744.r2.dev` |
| `Push__ProjectId` | `atelier-ordinary-geeks` |
| `Push__ServiceAccountJsonPath` | `secrets\firebase-service-account.json` (deployed alongside the app) |
| `Push__DryRun` | `False` (or `True` until you're ready to send) |
| `ImportantDocs__MasterKey` | **The original value** — must not change |
| `Budget__ServerEncryption__Base64Key` | **The original value** — must not change |
| `Cors__AllowedOrigins__0` | `https://www.ordinarygeeks.com` |
| `Cors__AllowedOrigins__1` | `https://ordinarygeeks.com` |
| `ASPNETCORE_ENVIRONMENT` | `Production` |

> See [project_og_prod_secrets_in_appsettings](../../../Users/alect/.claude/projects/c--MayProjects/memory/project_og_prod_secrets_in_appsettings.md)
> — a missing key 500s every endpoint in that section. Double-check the list
> before cutover.

---

## 3. Build and publish the app

The current setup compiles the React SPA into `wwwroot` during
`dotnet publish` (see the npm-build target in `OrdinaryGeeks.Api.csproj`). That
keeps working — App Service is happy serving the SPA from `wwwroot` exactly
the way IIS does today.

```powershell
# From OrdinaryGeeksBackend/
dotnet publish src/OrdinaryGeeks.Api -c Release -o publish

# Copy the Firebase service account JSON into publish/secrets/
# (or upload it separately via Kudu after deploy).

# Option A: zip deploy (simplest)
Compress-Archive -Path publish/* -DestinationPath og.zip -Force
az webapp deploy --resource-group <rg> --name <appname> --src-path og.zip --type zip

# Option B: GitHub Actions (set up later — the portal's Deployment Center
# scaffolds a workflow file for you).
```

Browse to `https://<appname>.azurewebsites.net/swagger` — if Swagger loads,
the backend is up. Hit `/api/health` if you have one.

---

## 4. Custom domain + TLS

In App Service → Custom domains:

1. Add `ordinarygeeks.com` and `www.ordinarygeeks.com`.
2. Azure shows you the DNS records to create (a TXT for verification, then a
   CNAME for `www` and an A record for the apex).
3. At your registrar, add those records. Wait for DNS to propagate.
4. Back in App Service, add a **App Service Managed Certificate** (free) for
   each hostname. Bind it.
5. Toggle **HTTPS Only** if you haven't yet.

---

## 5. Cutover checklist

The point-in-time switch:

- [ ] Put a maintenance message on the WinHost site (optional — the cutover
      itself is fast).
- [ ] Run the final BACPAC export from WinHost and import to Azure SQL.
- [ ] Verify a couple of representative tables on the Azure DB.
- [ ] Hit a few endpoints on `https://<appname>.azurewebsites.net` against the
      new DB (login, list, write) to confirm everything works before flipping
      DNS.
- [ ] Update the registrar's A/CNAME to point at the App Service. TTL was
      probably set low ahead of time — propagation usually completes within an
      hour.
- [ ] Frontend: nothing to do (same-origin SPA, served from the new App
      Service).
- [ ] Mobile: bump `OG_API_BASE` in each app's release build config to the
      new host **only if you weren't already pointing at
      `https://www.ordinarygeeks.com`**. If you were, no rebuild needed.

---

## 6. After cutover — cleanup

- [ ] Delete `appsettings.Production.json` from the repo (now that App Service
      Configuration owns the values). Add it to `.gitignore`.
- [ ] Revoke the old WinHost DB credentials.
- [ ] Cancel the WinHost plan once you've verified a week of uptime on Azure
      and the WebDAV PUT/DELETE quirk
      ([project_og_iis_webdav_eats_put](../../../Users/alect/.claude/projects/c--MayProjects/memory/project_og_iis_webdav_eats_put.md))
      is no longer biting you on Azure.
- [ ] (Optional) Move secrets out of App Settings and into **Key Vault**, then
      replace each App Setting value with a Key Vault reference of the form
      `@Microsoft.KeyVault(SecretUri=https://<vault>.vault.azure.net/secrets/<name>/)`.
      Requires turning on the App Service's system-assigned managed identity
      and granting it `get` on the vault's secrets. This is a hardening step,
      not a launch blocker.

---

## What we deliberately are NOT doing

- **Not migrating to Postgres / Cosmos.** Azure SQL is the same engine as
  WinHost SQL Server — the schema, the per-section schemas, the migration
  history tables, and EF Core code all keep working unchanged.
- **Not switching to App Service Linux.** Windows is the path of least
  resistance for an existing IIS-hosted ASP.NET Core app; Linux works too but
  has minor pitfalls (case-sensitive paths, slightly different config) that
  aren't worth opening at cutover time.
- **Not adopting Azure Front Door / API Management / containers.** None
  needed at this traffic level. One App Service + one DB serves the whole
  platform.
- **Not splitting the SPA off to Static Web Apps.** The current single-origin
  serving model is simpler and avoids re-introducing CORS for the frontend.

---

## Rough monthly cost (USD)

| Resource | Tier | ~Cost |
|---|---|---|
| Azure SQL DB | Serverless GP, 0.5–2 vCore, auto-pause | $5–30 depending on traffic |
| App Service | B1 Windows | $13 |
| Key Vault | Standard | <$1 |
| Egress | — | usually <$5 at this scale |
| **Total** | | **~$25–50/mo** |

That's in the same ballpark as the WinHost plan, with real backups, real TLS,
real metrics, and no WebDAV-eats-your-PUT surprises.
