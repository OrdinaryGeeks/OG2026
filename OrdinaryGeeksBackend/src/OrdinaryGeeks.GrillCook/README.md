# Stage 1 — GrillCook backend section module

Drops into `OrdinaryGeeksBackend/`:

```
src/
  OrdinaryGeeks.GrillCook/
    OrdinaryGeeks.GrillCook.csproj
    Domain/
      CookingMethod.cs              # enum + ToWire/FromWire helpers
      KnowledgeEntry.cs             # cooking-knowledge card (system or user)
      CookSession.cs                # one cook
    Persistence/
      GrillCookDbContext.cs         # schema "grillcook"
    Services/
      KnowledgeSeederHostedService.cs   # idempotent system-card upsert at boot
      GrillCookUserDataPurger.cs        # implements IUserDataPurger
    Startup/
      GrillCookServiceCollectionExtensions.cs   # AddGrillCookModule(...)
    Models/
      Dtos.cs                       # wire DTOs
    Seed/
      DefaultKnowledgeSeed.cs       # curated chicken/beef/pork/seafood/veggie cards
  OrdinaryGeeks.Api/
    Controllers/GrillCook/
      GrillCookKnowledgeController.cs   # /api/grillcook/knowledge
      GrillCookSessionsController.cs    # /api/grillcook/sessions
```

## Wiring (host's Program.cs)

```csharp
builder.Services.AddGrillCookModule(builder.Configuration);

// If your host registers controllers per-section via application parts:
builder.Services.AddControllers()
    .AddApplicationPart(typeof(OrdinaryGeeks.Api.Controllers.GrillCook.GrillCookKnowledgeController).Assembly);

// First-run migrations (if you run them automatically):
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<GrillCookDbContext>();
    await db.Database.MigrateAsync();
}
```

The hosted service that seeds curated cards runs on every boot — it's idempotent. New seed entries are inserted, existing ones are updated by stable Guid, user cards are never touched.

## Migrations

From the backend solution root:

```
dotnet ef migrations add InitialCreate \
    --project src/OrdinaryGeeks.GrillCook \
    --startup-project src/OrdinaryGeeks.Api \
    --output-dir Persistence/Migrations
```

The migration history table is `grillcook.__EFMigrationsHistory_GrillCook` — it does not collide with Budget's table or anyone else's.

## Endpoints

| Method | Route | Notes |
|---|---|---|
| GET    | `/api/grillcook/knowledge?food=&method=&source=` | List visible cards (system + own). Max 500. |
| GET    | `/api/grillcook/knowledge/{id}` | One card |
| POST   | `/api/grillcook/knowledge` | Create user card |
| PUT    | `/api/grillcook/knowledge/{id}` | Update — user cards only |
| DELETE | `/api/grillcook/knowledge/{id}` | Remove — user cards only |
| POST   | `/api/grillcook/sessions` | Start a live cook |
| GET    | `/api/grillcook/sessions?active=&limit=` | My sessions, newest first |
| GET    | `/api/grillcook/sessions/{id}` | One session |
| PATCH  | `/api/grillcook/sessions/{id}` | Live-edit any field |
| POST   | `/api/grillcook/sessions/{id}/end` | Mark done; infers ActualTimeMinutes if missing |
| DELETE | `/api/grillcook/sessions/{id}` | Remove |

All routes require `[Authorize]`.

## Visibility rules

System cards (`source=system`, `UserId=null`) are visible to every signed-in user. User cards (`source=user`) are only visible to their owner. A user "overriding" a system card means creating their own user card with the same food/method/cut combo; the React UI prefers user cards when both exist.

## Two integration assumptions (same as Stage 1 of Budget)

1. `User.GetUserId()` extension lives in `OrdinaryGeeks.Shared.Auth` and returns a `string` JWT subject id.
2. `IUserDataPurger` shape in `OrdinaryGeeks.Shared.UserData` is:
   ```csharp
   public interface IUserDataPurger {
       string SectionName { get; }
       Task<UserDataPurgeResult> PurgeAsync(string userId, CancellationToken ct);
   }
   public record UserDataPurgeResult(string SectionName, int RowsDeleted, IReadOnlyCollection<string> Warnings);
   ```

If either differs, only `GrillCookUserDataPurger.cs` and the controllers need a one-line adjustment per file.

## What's different vs Budget Stage 1

**Simpler — by design**: cooking data isn't financial, so:

- No client-side encryption layer (no `BudgetServerEncryption` equivalent).
- No doubly-encrypted blob — DTOs are plain JSON.
- No captures queue / no `BudgetCapturesController` equivalent. Mobile writes the same REST endpoints directly.
- No optimistic-concurrency `expectedRevision` field on `PUT` — rowversion is still tracked at the row level so concurrent edits get a `409`, but the round-trip mental model is "last write wins after a refresh."

**Has, on the other hand**:

- Curated seed data via the hosted service.
- `source=system|user` visibility model with the "user can override a system card" pattern.
- `PATCH` semantics on sessions for live updates (only-set-fields-are-updated).
- Path-segmented `POST /sessions/{id}/end` to dodge IIS WebDAV per the same operational note as Budget's captures.
