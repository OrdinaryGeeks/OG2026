# OrdinaryGeeks

A monorepo housing one consolidated backend, one web frontend, and a suite of mobile apps — all sharing a single Identity user and JWT issuer, with a platform-wide admin surface on top.

## What's in here

| Folder | What | README |
|---|---|---|
| [OrdinaryGeeksBackend/](OrdinaryGeeksBackend/) | One ASP.NET Core 9 host for 13 section modules (Arcade, Atelier, TLife, PriceProof, CanvasVoices, Wardrobe, ImportantDocs, VersusConnect, Budget, GrillCook, GroupNoteTake, Casino, ShuffleUp) plus shared auth and a cross-cutting `/api/admin/users` controller | [README](OrdinaryGeeksBackend/README.md) |
| [OrdinaryGeeksFrontend/](OrdinaryGeeksFrontend/) | Vite + React 18 SPA fronting the backend; 14 sections under `src/sections/` (13 product sections + a role-gated `admin/`) reachable from a shared shell | [README](OrdinaryGeeksFrontend/README.md) |
| [OrdinaryGeeksMobile/](OrdinaryGeeksMobile/) | Melos workspace with 12 Flutter app folders (13 installables — Atelier ships a client + a vendor app) + a shared `ordinarygeeks_auth` package (auth client, R2 uploader, `SyncDriver`/`UploadButton` for the bidirectional phone ↔ web sync flow — upload + opt-in download) | [README](OrdinaryGeeksMobile/README.md) |
| [ArcadeForge/](ArcadeForge/) | The legacy ArcadeForge project (game-content authoring + multiplayer); kept for the Unity SDK and the multiplayer game-server | [README](ArcadeForge/README.md) · [RUNNING](ArcadeForge/RUNNING.md) |

## The TLife product

[TransformativeWorkoutLife](OrdinaryGeeksBackend/src/OrdinaryGeeks.TLife/) — the most fully-developed section — is organised around four pillars:

- **Body** — workouts, meal entries, curated meal plans, grocery lists
- **Community** — accountability groups with a feed, live chat (SignalR on web, polling on mobile), reports, per-user blocks
- **Spirit** — *The Steeple*: tradition/track/lesson curricula across Christianity, Islam, Hinduism, Buddhism, sourced from public-domain translations, with a private reflection journal
- **Mind** — *Mental Challenges*: word search, word scramble, brain teasers, and admin-authored crosswords with resume-in-progress, per-cell hints, and whole-word reveals

## Cross-cutting features

Two flows span every section and live in shared infrastructure rather than any one product. Details for each are in the per-folder READMEs.

### Phone ↔ Web sync

Every mobile app surfaces a unified **"Cloud sync"** button (`UploadButton` widget in `packages/ordinarygeeks_auth`) that runs both directions: push the device's local data so the React SPA can render it, or pull the cloud copy down so a reinstalled app can restore. Different apps use the same pattern around different payloads — TLife/Wardrobe/Budget push and restore a whole-snapshot JSON blob; PriceProof/CanvasVoices/ImportantDocs/Atelier/Casino drain a persistent on-disk queue on the upload side and either restore the local metadata cache (ImportantDocs) or save a data-takeout JSON to app docs on the download side. Every downloadable section has a matching `GET /api/<section>/backup` controller on the backend. See [OrdinaryGeeksMobile/README.md § Phone ↔ Web sync](OrdinaryGeeksMobile/README.md#phone--web-sync-uploadbutton--offline-queues) and [ARCHITECTURE.md §3](ARCHITECTURE.md).

### Platform admin + user-data purger

`/api/admin/users` is the cross-section user-management surface — list / promote / demote / delete, role-gated by `Admin`. **Admins never see user content** (photos, encrypted documents, etc.) — the per-section controllers gate that on `userId == row.UserId` and the admin endpoints add no surface that bypasses those checks.

Delete cascades through every section's `IUserDataPurger` registered in DI — every section module now ships one (TLife, Wardrobe, PriceProof, Atelier, CanvasVoices, ImportantDocs, VersusConnect, Budget, GrillCook, GroupNoteTake, Casino, ShuffleUp); only Arcade is still pending. Each purger wipes the user's rows from its own DbContext and deletes any R2-backed objects (progress photos, garment photos, encrypted documents). The admin UI shows per-section row + R2-object counts in a follow-up dialog after delete. See [OrdinaryGeeksBackend/README.md § Platform Admin & User-data Purger](OrdinaryGeeksBackend/README.md#platform-admin--user-data-purger).

## Running everything

See [RUNNING.md](RUNNING.md). It walks through:

- Backend + Frontend locally (the main path)
- Backend only (Swagger-driven API testing)
- Frontend against a remote backend
- The Flutter mobile apps
- Production deployment notes

The quick "did I install everything" command:

```bash
dotnet run --project OrdinaryGeeksBackend/src/OrdinaryGeeks.Api/OrdinaryGeeks.Api.csproj --launch-profile http
```

That assumes you've already created the database, set `ConnectionStrings:Default` and `Jwt:SigningKey`, and run the migrator. If you haven't, start with [RUNNING.md](RUNNING.md) Path 1.
