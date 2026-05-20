# OrdinaryGeeks

A monorepo housing one consolidated backend, one web frontend, and six mobile apps — all sharing a single Identity user and JWT issuer.

## What's in here

| Folder | What | README |
|---|---|---|
| [OrdinaryGeeksBackend/](OrdinaryGeeksBackend/) | One ASP.NET Core 9 host for six section modules (Arcade, Atelier, TLife, PriceProof, CanvasVoices, plus shared auth) | [README](OrdinaryGeeksBackend/README.md) |
| [OrdinaryGeeksFrontend/](OrdinaryGeeksFrontend/) | Vite + React 18 SPA fronting the backend; six sections under `src/sections/` reachable from a shared shell | [README](OrdinaryGeeksFrontend/README.md) |
| [OrdinaryGeeksMobile/](OrdinaryGeeksMobile/) | Melos workspace with six Flutter apps + a shared `ordinarygeeks_auth` package | [README](OrdinaryGeeksMobile/README.md) |
| [ArcadeForge/](ArcadeForge/) | The legacy ArcadeForge project (game-content authoring + multiplayer); kept for the Unity SDK and the multiplayer game-server | [README](ArcadeForge/README.md) · [RUNNING](ArcadeForge/RUNNING.md) |

## The TLife product

[TransformativeWorkoutLife](OrdinaryGeeksBackend/src/OrdinaryGeeks.TLife/) — the most fully-developed section — is organised around four pillars:

- **Body** — workouts, meal entries, curated meal plans, grocery lists
- **Community** — accountability groups with a feed, live chat (SignalR on web, polling on mobile), reports, per-user blocks
- **Spirit** — *The Steeple*: tradition/track/lesson curricula across Christianity, Islam, Hinduism, Buddhism, sourced from public-domain translations, with a private reflection journal
- **Mind** — *Mental Challenges*: word search, word scramble, brain teasers, and admin-authored crosswords with resume-in-progress, per-cell hints, and whole-word reveals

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
