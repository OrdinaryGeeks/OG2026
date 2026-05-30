# OrdinaryGeeksBackend

One ASP.NET Core 9 web host that consolidates what began as six independent backends and has since grown to **13 section modules**:

- **ArcadeForge** — game-content authoring + multiplayer
- **TransformativeWorkoutLife (TLife)** — the four-pillar transformative-life app
  - **Body** — fitness & meal planning (workouts, meal entries, meal plans, grocery lists)
  - **Community** — accountability groups (feed + chat + reports + per-user blocks)
  - **Spirit** — The Steeple (curated tradition/track/lesson curricula with a private reflection journal)
  - **Mind** — Mental Challenges (word search, word scramble, brain teasers, admin-authored crosswords)
- **PriceProof** — crowdsourced fake-sale detection
- **Atelier** — vendor booking platform
- **CanvasVoices** — canvas-location tracking + group event proposals
- **ImportantDocs** — encrypted document vault (per-doc AES-GCM DEK, optional user-supplied password wraps the DEK)
- **Wardrobe** — clothing catalog + outfit backup blob
- **VersusConnect** — find nearby events to play with/against people (events, friends, ratings, geocode)
- **Budget** — income/bills/expenses, stored as one client-encrypted snapshot blob (server can't read it)
- **GrillCook** — grill/smoker knowledge cards + cook sessions
- **GroupNoteTake** — class study groups (notes, Q&A, quiz alerts, assignment updates)
- **Casino** — casino spending sessions + table events + win/loss stats
- **ShuffleUp** — real-time card games (Blackjack, Spades, Hearts, Gin Rummy, Poker) over SignalR

Plus a cross-cutting **Platform Admin** controller for user management — see [Platform Admin](#platform-admin) below.

## Solution layout

```
src/
  OrdinaryGeeks.Api/                 # the single web host
    Controllers/<Section>/           # one folder per section (Shared, Arcade, Atelier, TLife, …)
    Program.cs                       # registers all hubs + modules + CORS + auth
  OrdinaryGeeks.Shared/              # one Identity user, JWT issuer, AppDbContext, IStartupTask
  OrdinaryGeeks.Arcade/              # 18 entities + ArcadeDbContext + ChatHub + event bus
  OrdinaryGeeks.Atelier/             # vendors/bookings + AtelierDbContext
  OrdinaryGeeks.TLife/               # the four-pillar TLife product (see below) + TLifeDbContext
    Domain/                          # entities for all four pillars
    Hubs/GroupChatHub.cs             # SignalR hub for accountability-group live chat
    Services/                        # generators (WordSearch, WordScramble, Crossword) + seeders
  OrdinaryGeeks.PriceProof/          # items/prices + PriceProofDbContext + 4 hosted jobs
  OrdinaryGeeks.CanvasVoices/        # groups/locations/events/check-ins + CanvasVoicesDbContext
  OrdinaryGeeks.ImportantDocs/       # encrypted documents + ImportantDocsDbContext + DocumentCipher
  OrdinaryGeeks.Wardrobe/            # garment photos + wardrobe backup blob + WardrobeDbContext
  OrdinaryGeeks.VersusConnect/       # events/friends/ratings + VersusConnectDbContext
  OrdinaryGeeks.Budget/              # client-encrypted snapshot blob + BudgetDbContext
  OrdinaryGeeks.GrillCook/           # knowledge cards + cook sessions + GrillCookDbContext
  OrdinaryGeeks.GroupNoteTake/       # notes/Q&A/quiz/assignments + GroupNoteTakeDbContext
  OrdinaryGeeks.Casino/              # sessions + events + stats + CasinoDbContext
  OrdinaryGeeks.ShuffleUp/           # card-game engines + 5 hubs + ShuffleUpDbContext
tests/
  OrdinaryGeeks.ShuffleUp.Tests/     # card-game engine tests (the only backend test project)
tools/
  OrdinaryGeeks.DbMigrator/          # migration + Atelier user import runner
```

### TLife domain entities by pillar

| Pillar | Entities |
|---|---|
| Body | `UserFoodItem`, `GlobalFoodItem`, `WorkoutSession`, `ExerciseEntry`, `MealEntry`, `MealPlan`+`Day`+`Item`, `UserMealPlan`, `GroceryList`+`Item`, `DeviceRegistration` (FCM) |
| Community | `AccountabilityGroup`, `GroupMembership`, `GroupJoinRequest`, `GroupPost`, `GroupPostComment`, `GroupPostCheer`, `GroupChatMessage`, `GroupReport`, `UserBlock` |
| Spirit | `SteepleTradition`, `SteepleTrack`, `SteepleLesson`, `SteepleEnrollment`, `SteepleLessonProgress` |
| Mind | `MindWordList`, `MindBrainTeaser`, `MindCompletion`, `CrosswordPuzzle`, `CrosswordEntry`, `CrosswordCompletion`, `CrosswordDraft` |

Each section project has its own `*DbContext` (extends `DbContext`, not `IdentityDbContext`) and writes to its own SQL schema (`arcade`, `atelier`, `tlife`, `priceproof`, `canvasvoices`, `importantdocs`, `wardrobe`, `versusconnect`, `budget`, `grillcook`, `groupnotetake`, `casino`, `shuffleup`). Identity tables (`AspNetUsers`, `AspNetRoles`, etc.) are owned by the **Shared** `AppDbContext` in the default `dbo` schema.

All 14 DbContexts (13 section contexts + the Shared `AppDbContext`) share one SQL Server connection string, `ConnectionStrings:Default`.

## Section deep-dive

What follows is a reference-level walkthrough of every section module: its purpose, entities, controllers, services, and any background work. The URL-prefix table further down gives the same information as a quick lookup.

### Shared (`OrdinaryGeeks.Shared`)

The cross-cutting infrastructure every section consumes. Lives in `dbo` schema (default).

| Component | Where | Purpose |
|---|---|---|
| `ApplicationUser` | `Identity/ApplicationUser.cs` | Identity user with a `DisplayName` column on top of the stock `IdentityUser` |
| `AppRoles` | `Identity/AppRoles.cs` | Canonical role constants (`Admin`, `User`) |
| `AppDbContext` | `Persistence/AppDbContext.cs` | `IdentityDbContext<ApplicationUser>` — owns `AspNet*` tables in the `dbo` schema |
| `JwtTokenService` + `JwtOptions` | `Auth/` | Issues access tokens; reads `Jwt:SigningKey/Issuer/Audience/AccessTokenLifetimeMinutes` |
| `StartupTasksService` + `IStartupTask` | `Startup/` | IHostedService that runs every registered `IStartupTask` once on boot; also seeds canonical roles |
| `SchemaConstants` | `Persistence/SchemaConstants.cs` | Schema-name constants (`arcade`, `atelier`, `tlife`, `priceproof`, `canvasvoices`) — every section's DbContext reads from here |

**Controllers** (in `Api/Controllers/Shared/`):
- `AuthController` — `POST /api/auth/register`, `POST /api/auth/login` (the unified auth surface; section-specific auth controllers exist for legacy clients and delegate here)
- `MeController` — `GET /api/me` (current user + role claims)
- `HealthController` — `GET /api/health/live`, `GET /api/health/ready`

---

### Arcade (`OrdinaryGeeks.Arcade`)

The ArcadeForge game-content authoring + multiplayer platform, ported from the legacy `ArcadeForge` repo. Owns the `arcade` schema and a real-time `ChatHub`. Schema soft-deletes most entities (see `Domain/Common/EntityBase.cs` and the `ApplyAuditAndSoftDelete` override on `ArcadeDbContext`).

**Entities** (under `Domain/Entities/`):

| Entity | Purpose |
|---|---|
| `Game` | One published game (slug, display name, owner) — the root of most other relations |
| `DataFile` | Versioned JSON envelopes that describe a game's content (Map, Item, Quest, Dialogue, etc., per `Validation/EnvelopeValidator`) |
| `PlayerProfile` | One row per Identity user once they enter Arcade; carries `DisplayName`, `AvatarRef`, `IsAdmin` |
| `PlayerGame` | M:N — which players have which games unlocked / favourited |
| `Save` | Per-player save slots for a game (stub controller today) |
| `LeaderboardEntry` | Per-game per-key score row (read endpoint real; submit gated behind future room-token validation) |
| `MatchResult` | Per-(Room, Player) score row written by the leaderboard submit endpoint; consumed by `EloWritebackWorker` to compute pairwise Elo deltas once the room closes |
| `Room` | Multiplayer room metadata (game, mode, host, max players, created/closed timestamps, `EloProcessedAt`) |
| `MatchmakingQueueEntry` | Player+game+mode rows waiting to be matched; optional `PartyId` keeps party members inseparable in the matcher |
| `Challenge` + `ChallengeProgress` | Player progress against per-game challenge envelopes |
| `Friendship` | Friend graph — pair `(PlayerAId, PlayerBId)` canonicalised lo→hi; status = pending / accepted / blocked |
| `Guild` + `GuildMember` | Player-owned guilds with member roles |
| `PartyGroup` + `PartyGroupMember` | Transient party groups: owner invites, members can leave, owner disbands to delete |
| `ChatMessage` | One row per chat message; the `Channel` column is `general`, `guild:{id}`, `game:{id}`, or `friend:{loId}_{hiId}` |
| `CampaignProgress` | Per-player progress through a campaign envelope's nodes |
| `QuestProgress` | Per-player quest objective counters |
| `RefreshToken` | Per-user refresh-token records issued by Arcade's `AuthController` |
| `AdminAction` | Audit trail of admin-driven changes (promote/demote players, etc.) |
| `TelemetryEvent` | Client-submitted analytics rows (kind + opaque JSON payload), rate-limited at ingest |

**Controllers** (in `Api/Controllers/Arcade/`):
- `AuthController` — section-scoped `POST /api/arcade/v1/auth/{register,login,refresh,logout}`, `GET /me`; also `POST /dev-promote-self-to-admin` (development-only)
- `AdminController` — `GET /admin/players`, `POST /admin/players/{id}/{promote,demote}`, `GET /admin/audit`
- `GamesController` — full CRUD on `Game` (`GET /games`, `GET /games/{slug}`, `POST /games`, `PUT /games/{slug}`, `DELETE /games/{slug}`)
- `DataFilesController` — versioned envelope CRUD (`GET /games/{slug}/datafiles`, get/put/post/delete by `{kind}/{envelopeId}`, plus `POST .../duplicate`)
- `SchemasController` — `GET /schemas/envelope`, `GET /schemas/kinds`, `GET /schemas/kinds/{kind}` — serves the embedded contract schemas the admin UI consumes
- `RoomsController` — `GET /rooms`, `GET /rooms/{id}`, `POST /rooms`, `POST /rooms/{id}/{join,leave}` — mints WS room tokens via `TokenIssuer`
- `FriendsController` — `GET /friends`, `POST /friends/request` (was renamed from `Request` — see Known follow-ups #5), `POST /friends/{id}/{accept,decline,block}`, `DELETE /friends/{id}`
- `GuildsController` — list/detail/create/join/leave + member promote/demote/kick
- `CampaignProgressController` — `POST /campaigns/progress/start`, list, detail, acknowledge, delete
- `QuestProgressController` — start, list, detail, delete (per quest envelope id)
- `EventsController` — `POST /events`, `POST /events/batch` — clients submit telemetry/quest-trigger events that the `InProcessEventBus` fans out
- `SavesController` (`StubControllers.cs`) — `GET /saves?gameId=…`, `GET /saves/{id}`, `POST /saves` (per-slot LRU replacement), `DELETE /saves/{id}`. The snapshot body is now a typed `SaveSnapshot` envelope (`schemaVersion`, optional `gameVersion`/`engineVersion`/`capturedAt`, optional `player`/`progress` summary, opaque `state`). List + Get surface the parsed `player`/`progress` so the slot UI doesn't have to walk the blob. Server rejects unknown `schemaVersion`, non-object `state`, and snapshots larger than `MaxSnapshotJsonChars` (1 MB serialized).
- `MatchmakingController` — `POST /matchmaking/queue`, `GET /matchmaking/queue/{id}` (queued / assigned / expired), `DELETE /matchmaking/queue/{id}`, plus `GET /matchmaking/profile?gameId={guid}` returning the caller's current Elo, placed flag, bucket index, bucket width, starting Elo, and last-updated timestamp for the chosen game (drives the "your skill bracket" card on the matchmaking page). On submit, ranked queue entries get their `EloBucket` set from the caller's real `LeaderboardEntry` where `LeaderboardKey == "elo"` (defaulting to `MatchmakingOptions.StartingElo` when unplaced). The request body accepts an optional `partyId` — when set, the caller must be the party owner; the controller verifies the party fits the game's `MaxPlayers`, blocks if any member is already queued for the same `(GameId, Mode)`, and enqueues one row per member with the shared `PartyId`. The `MatchmakingWorker` hosted service ticks every ~3 s and runs an expanding-band, mutual-tolerance algorithm on the ranked path: tolerance = `min(MaxBucketTolerance, floor(secondsInQueue / ToleranceGrowthSeconds))`, and a pair only matches when both ends accept the gap. Inside each `(GameId, Mode)` group the worker collapses entries into "atoms" — solos are 1-element atoms, parties are N-element atoms ordered by their oldest member's `QueuedAt`. Atoms are taken whole or skipped; a party never gets split across rooms. Unranked entries use a greedy atom-packing FIFO. Ranked and unranked never mix even within the same `(GameId, Mode)` group. The worker hot-reloads tuning via `IOptionsMonitor<MatchmakingOptions>` so config changes take effect on the next tick.
- `LeaderboardsController` — `GET /leaderboards/{gameId}/{key}` paged ranked rows (`AllowAnonymous`). `POST /{gameId}/{key}/submit` accepts `{ score, roomId, eloRating?, metadata? }`; validates the caller was in `roomId` (via `RoomMembers`) and that the room is for `gameId`. "Best score wins" upsert into the leaderboard, **plus** an unconditional upsert into `MatchResults(roomId, playerId)` — the per-match score `EloWritebackWorker` reads to compute Elo deltas once the room closes (a player who submits multiple times for one room overwrites their previous match result with the latest score).
- `GroupsController` — full PartyGroup CRUD: `GET /groups` (mine), `POST /groups`, `GET /groups/{id}` (members included), `POST /groups/{id}/invite`, `POST /groups/{id}/leave` (owner can't leave — must disband), `DELETE /groups/{id}` (owner-only disband)
- `ChatController` — `GET /chat/{channel}/history` paginated with a real membership gate: `general` open, `guild:{id}` requires guild membership, `friend:{lo}_{hi}` requires the caller is one of the endpoints *and* an accepted friendship exists, `game:{id}` checks `RoomMembers` (any past or present room member can read history). Unknown channel shapes return 403.
- `ChallengesController` — `GET /challenges` (list, filters by `gameId` via `LIKE '%"<guid>"%'` against `ScopeGamesJson`), `GET /challenges/{envelopeId}/progress` (caller's progress; returns `state: "not_started" | "in_progress" | "completed"`)
- `TelemetryController` — `POST /telemetry/event` persists to `TelemetryEvents`. Rate-limited via `TelemetryRateLimiter` (60 events / minute / `(playerId, kind)`); over-limit returns 429 with a `rate_limited` problem body.

**Services + background work**:
- `TokenIssuer` (`Auth/`) — mints short-lived WS room tokens signed with `Arcade:Auth:SigningKey` (separate from the unified `Jwt:SigningKey` so room tokens can't be replayed against the main API)
- `EnvelopeValidator` (`Services/Validation/`) — runs every uploaded DataFile against the JSON schemas under `contracts/` (copied into the build output)
- `SocialEventDispatcher` (`Services/`) — fans social events (friend accept, guild invite, chat msg) into SignalR groups
- `TelemetryRateLimiter` (`Services/`) — singleton, in-memory per-`(player, kind)` sliding-window bucket consumed by `TelemetryController`
- `InProcessEventBus` + `EventBusDrainService` (`Events/`) — async pipe so controllers don't block on consumers
- `QuestProgressEvaluator`, `CampaignTriggerEvaluator` (`Events/`) — `IHostedService`s that subscribe to the event bus and update `QuestProgress` / `CampaignProgress` rows
- `EloWritebackWorker` (`Services/`) — `IHostedService` that ticks every `MatchmakingOptions.EloWritebackTickSeconds` (5 s default) and processes ranked rooms with `State == "closed" AND EloProcessedAt IS NULL AND COUNT(MatchResults) >= 2`. For each such room: reads every participant's current Elo from `LeaderboardEntry["elo"]` (defaulting to `StartingElo` for unplaced players), computes pairwise deltas `K × (actual − expected) / (n − 1)` (normalising by pair count so larger rooms don't swing scores N× wider than a 1v1), upserts the new Elo back to the leaderboard, and stamps `Room.EloProcessedAt` so the room is never reprocessed. Processes up to 50 rooms per tick.
- `ChatHub` (`Hubs/ChatHub.cs`) — SignalR hub at `/hubs/arcade/chat`; on connect, auto-joins `player:{id}`, every `guild:{id}` the user belongs to, and friend DM channels `friend:{lo}_{hi}`. Exposes `SendMessage(channel, body)`, `JoinChannel`, `LeaveChannel`, `SetTyping`, `MarkRead`

**Module wiring** (`Startup/ArcadeServiceCollectionExtensions.AddArcadeModule`):
- `ArcadeDbContext` with its own migrations-history table (`__EFMigrationsHistory_Arcade`)
- `ArcadeAuthOptions`, `GameServerOptions` bound to config sections
- `ITokenIssuer`, `IEnvelopeValidator`, `SocialEventDispatcher`
- `IGameEventBus` (singleton) + `EventBusDrainService`, `QuestProgressEvaluator`, `CampaignTriggerEvaluator` (all hosted)
- `TelemetryRateLimiter` (singleton) — backs the telemetry endpoint
- `services.AddSignalR()` — **the single call that enables SignalR for the whole host**, so TLife's `GroupChatHub` piggybacks on this registration

**Open follow-ups** (none are stubs anymore — every Arcade endpoint is wired):
- **In-browser room WS client** — the Rooms page surfaces the `RoomConnection` (WS URL + hub token) as text; a future iteration could open the WebSocket inline and render a basic game view.
- **Codegen for envelope types** — `OrdinaryGeeksFrontend/src/sections/arcade/types/api.ts` is hand-maintained and mirrors the JSON Schemas under `contracts/`. The header on that file already notes "in a future pass we can codegen these from the schemas to remove the duplication."

> **Recently closed** (kept here for the merge-window history):
> - **Party-aware queueing** — `MatchmakingQueueEntry.PartyId` (nullable FK to `Groups`) added; queue endpoint accepts `partyId` and enqueues one row per party member with the shared id; matcher collapses queue entries into atoms and never splits a party across rooms.
> - **Elo writeback after matches** — new `MatchResult` per-(room, player) entity; `EloWritebackWorker` consumes closed ranked rooms and writes K-factor pairwise deltas back to the `"elo"` leaderboard; `Room.EloProcessedAt` marks rooms as done so they aren't reprocessed.
> - **Stricter Challenges filter** — `ChallengesController.List` now matches `ScopeGamesJson` via `OPENJSON` (SQL Server 2016+) with a bound parameter instead of substring LIKE.
> - **`useGameId(slug)` hook** — `@arcade/hooks/useGameId.ts` owns the slug→Guid envelope read; Leaderboards, Matchmaking, Campaigns, and Quests all consume it.

#### Matchmaking tuning (`Arcade:Matchmaking:*`)

| Key | Default | Effect |
|---|---|---|
| `StartingElo` | `1200` | Elo assigned to an unplaced player on first ranked queue. Surfaces on the matchmaking page as the "starting at N" hint. |
| `EloBucketSize` | `100` | Score width of one bucket. `bucket = elo / EloBucketSize`. Smaller = tighter buckets, more separation but slower matching at low queue volume. |
| `ToleranceGrowthSeconds` | `30` | Seconds the leader must wait before its tolerance grows by one bucket. Lower = looser matches faster. |
| `MaxBucketTolerance` | `10` | Cap on tolerance growth. With defaults a player tops out at ±10 buckets (±1000 Elo) after 5 minutes. |
| `RankedLeaderboardKey` | `"elo"` | Which `LeaderboardEntry.LeaderboardKey` per game stores the canonical Elo. Override per deployment if your scoring rubric uses a different key name. |
| `EloK` | `32` | K-factor used by `EloWritebackWorker` for per-match Elo deltas. Lower stabilises veterans, higher swings new accounts faster. |
| `EloWritebackTickSeconds` | `5` | How often the Elo writeback worker scans for unprocessed closed ranked rooms. |

The frontend's matchmaking page reads these indirectly via `GET /matchmaking/profile` — the "30 seconds" and "10-bucket spread" copy on the ranked queue hint is hardcoded today; if you tune the server-side knobs, update [`MatchmakingPage.tsx`](../OrdinaryGeeksFrontend/src/sections/arcade/pages/MatchmakingPage.tsx) text to match.

---

### Atelier (`OrdinaryGeeks.Atelier`)

Vendor booking platform — services, subscriptions, bookings, reviews, schedules, calendar feeds. Owns the `atelier` schema.

**Entities**:

| Entity | File | Purpose |
|---|---|---|
| `Vendor` | `Entities.cs` | Service-provider profile: handle, display name, owner Identity user id, `Rating`, `ReviewCount` (auto-recomputed when reviews change) |
| `Service` | `Entities.cs` | One offering a vendor lists — title, duration, price |
| `Subscription` | `Entities.cs` | Client's recurring booking arrangement with a vendor — `Status` flows pending → active → cancelled |
| `Booking` | `Entities.cs` | Single appointment slot; tied to a subscription (or one-off); has `ScheduledAt`, `Status` (pending/confirmed/declined/completed), `CounterOfferAt` |
| `Review` | `ReviewEntities.cs` | Client's review of a completed booking — 1-5 stars + free text |
| `VendorScheduleRule` | `AvailabilityEntities.cs` | Vendor's weekly availability rule: day-of-week + start/end times |
| `VendorTimeOff` | `AvailabilityEntities.cs` | One-off block (vacation, holiday) overriding the weekly rules |
| `RefreshToken` | `AuthEntities.cs` | Per-vendor refresh tokens (legacy Atelier auth; coexists with unified Identity) |
| `DeviceRegistration` | `AuthEntities.cs` | FCM token for push (vendor + client apps both register) |
| `CalendarSecret` | `CalendarSecret.cs` | URL-safe opaque token that unlocks an unauthenticated `.ics` feed; stored as SHA-256 hash, single-secret-per-user model |

**Controllers** (in `Api/Controllers/Atelier/`):
- `VendorsController` — `GET /vendors` (list + search), `GET /vendors/{handle}` (by handle)
- `BookingsController` — `GET /bookings` (mine, filterable by status), `POST /bookings` (create), `POST /bookings/{id}/decide` (vendor confirm/decline/counter-offer)
- `SubscriptionsController` — `GET /subscriptions`, `POST /subscriptions` (client requests), `POST /subscriptions/{id}/decide` (vendor approves/declines), `DELETE /subscriptions/{id}` (cancel)
- `ReviewsController` — `GET /reviews` (filter by vendor or booking), `GET /reviews/vendors/{vendorId}/summary` (rating breakdown), `POST` (create — gated to the booking client), `PUT/DELETE` (edit own)
- `VendorScheduleController` — vendor-only: rules CRUD (`GET/POST /vendors/{id}/schedule/rules`, `PUT/DELETE /rules/{ruleId}`), time-off CRUD (`/timeoff`)
- `AvailabilityController` — `GET /vendors/{vendorId}/availability?from=...&to=...` — public, computes free slots from rules + time-off + existing bookings
- `CalendarController` — JWT-protected `.ics` feeds (`GET /calendar/client.ics`, `GET /calendar/vendor/{id}.ics`), secret minting (`POST /calendar/secret`, `DELETE /calendar/secret`), and anonymous feeds via secret (`GET /calendar/feed/{secret}/client.ics`, `.../vendor/{id}.ics`)
- `DevicesController` — `POST /devices` (register FCM token), `DELETE /devices` (unregister); idempotent on `FcmToken` unique index

**Services**:
- `CurrentUserAccessor` (`Services/CurrentUserAccessor.cs`) — wraps `IHttpContextAccessor` to expose the current user's id + roles + vendor id (read from the JWT)
- `AvailabilityService` (`Services/AvailabilityService.cs`) — pure function that resolves available slots between two timestamps for one vendor
- `IcsWriter` (`Services/IcsWriter.cs`) — composes RFC 5545 `.ics` payloads
- `PushService` (`Services/PushService.cs`) — sends booking notifications via FCM; reads `Push:*` config and uses `IHttpClientFactory("fcm")`
- `Mappers` (`Services/Mappers.cs`) — DTO ↔ entity projections

**Module wiring** (`Startup/AtelierServiceCollectionExtensions.AddAtelierModule`):
- `AtelierDbContext` (history table `__EFMigrationsHistory_Atelier`)
- `IHttpContextAccessor`, `CurrentUserAccessor`, `AvailabilityService`, `PushService`
- Named HTTP client `"fcm"` for the push sender
- Push options bound from `Push:*`

---

### TLife (`OrdinaryGeeks.TLife`)

The four-pillar transformative-life product (Body / Community / Spirit / Mind). The most complex section; see also the entity table at the top of this README.

**Entities** repeat the pillar split:

| Pillar | Entity | Purpose |
|---|---|---|
| Body | `UserFoodItem`, `GlobalFoodItem` | User-private and curated-global food library entries; share an owned `NutritionFacts` value object |
| Body | `WorkoutSession`, `ExerciseEntry` | One workout = one session + many exercise entries (sets/reps/distance/duration) |
| Body | `MealEntry` | One eaten/drunk item on a date with optional `FoodItemId` link back to the library and an embedded `NutritionFacts` snapshot |
| Body | `MealPlan` + `MealPlanDay` + `MealPlanItem` | Admin-curated meal-plan templates (versioned, goal-tagged) |
| Body | `UserMealPlan` | Enrolment of a user in a plan with a start date |
| Body | `GroceryList` + `GroceryListItem` | Aggregated grocery list, optionally derived from a meal plan |
| Body | `DeviceRegistration` | FCM token per (user, device) for TLife push |
| Community | `AccountabilityGroup` | Group metadata + privacy (`open` / `request` / `secret`) + denormalised `MemberCount` |
| Community | `GroupMembership` | (group, user) row with role (`owner` / `moderator` / `member`); unique index per pair |
| Community | `GroupJoinRequest` | Pending request to join a `request`-privacy group |
| Community | `GroupPost`, `GroupPostComment`, `GroupPostCheer` | Feed posts + comments + one-cheer-per-user reactions |
| Community | `GroupChatMessage` | Persisted chat history for the SignalR live channel |
| Community | `GroupReport` | User-submitted moderation reports (post/comment/chat/user) |
| Community | `UserBlock` | Symmetric block list; feed/chat reads filter both directions |
| Spirit | `SteepleTradition` | Christianity / Islam / Hinduism / Buddhism — slug, color, teacher-note |
| Spirit | `SteepleTrack` | Curriculum bundle inside a tradition (e.g. 5-day intro) with source attribution |
| Spirit | `SteepleLesson` | One day's reading: scripture reference + verbatim text + context + reflection prompt + optional practice |
| Spirit | `SteepleEnrollment` | User's enrollment with a start-date timestamp (drives "what day is unlocked") |
| Spirit | `SteepleLessonProgress` | Per-(user, lesson) private reflection journal entry + completion timestamp |
| Mind | `MindWordList`, `MindBrainTeaser` | Themed word bundles (for word search + scramble) and brain-teaser content bank |
| Mind | `MindCompletion` | Per-(user, game-type, source) completion log; drives streaks/stats |
| Mind | `CrosswordPuzzle`, `CrosswordEntry` | Admin-authored crosswords (the grid is derived from the `Entry` rows, not stored) |
| Mind | `CrosswordCompletion` | First-completion record + best duration per (user, puzzle); auto-bumps best on improvement |
| Mind | `CrosswordDraft` | In-progress per-(user, puzzle) grid (autosaved every ~1.5 s); also tracks `HintsUsed` and `RevealedCellsJson` for the hint UI |

**Controllers** (in `Api/Controllers/TLife/`):
- Body: `AuthController` (`/api/tlife/auth/{register,login,me}` — section-scoped wrapper), `FoodsController`, `MealsController`, `MealPlansController`, `WorkoutsController`, `BackupController`, `DevicesController` (FCM), `AdminController` (user list + food promotion)
- Community: `GroupsController` (browse/CRUD/membership/join-requests), `GroupFeedController` (posts/comments/cheers), `GroupChatController` (history + REST send fallback), `GroupReportsController` + `UserBlocksController` (moderation)
- Spirit: `SteepleController` (traditions, tracks, enrolment, lesson read/complete/reflect)
- Mind: `MindController` (word-lists, generate puzzles, check answers, brain teasers, stats), `CrosswordsController` (player play + complete + draft autosave + per-cell hint + word reveal; admin generate/save/list/delete)

**Services** (`Services/`):
- `WordSearchGenerator` — pure 8-direction placement with constraint checking; drops words that can't fit
- `WordScrambleGenerator` — Fisher-Yates shuffle per word; retries up to 8 times to avoid landing on the original
- `CrosswordGenerator` — longest-first interlocking layout: place longest horizontally in the centre, then for each subsequent word maximise intersection count; renumber the result in standard crossword order
- `IdentitySeeder`, `MealPlanSeeder` (manual), `SteepleSeeder`, `MindSeeder`, `CrosswordSeeder` — see Seeders table
- `JwtTokenService` — section-scoped variant used by TLife's legacy login flow (the unified `/api/auth/login` is the preferred path)

**Hubs**:
- `GroupChatHub` (`Hubs/GroupChatHub.cs`) — mounted at `/hubs/tlife/group-chat`; on connect auto-subscribes the user to every group they belong to (`group:{guid:N}`); exposes `SendMessage(groupId, body)`, `JoinGroup`, `LeaveGroup`, `SetTyping`. `Clients.Group(...)` fan-out from the REST `GroupChatController.Send` mirrors live sends so REST + WS paths produce identical persisted messages.

**Module wiring** (`Startup/TLifeServiceCollectionExtensions.AddTLifeModule`):
- `TLifeDbContext` (history table `__EFMigrationsHistory_TLife`)
- `JwtTokenService` (scoped)
- `IStartupTask` registrations: `SteepleSeeder`, `MindSeeder`, `CrosswordSeeder` — all idempotent

---

### PriceProof (`OrdinaryGeeks.PriceProof`)

Crowdsourced fake-sale detection: users submit prices for items, the system surfaces suspicious "sales" that aren't actually lower than recent history. Owns the `priceproof` schema. The most background-process-heavy section.

**Entities**:

| Entity | File | Purpose |
|---|---|---|
| `Retailer` | `Entities.cs` | Store / brand identity (Amazon, Walmart, etc.) |
| `Item` | `Entities.cs` | Canonical product — name, slug, retailer, photo url |
| `Source` | `Entities.cs` | Where a price came from (`UserSubmission` / `Scrape`); enum on `SourceType` |
| `PriceEntry` | `Entities.cs` | One observed price at one timestamp; carries optional photo and `Status` (active/disputed/removed) |
| `ItemPriceAnalysis` | `Entities.cs` | Cached per-item analysis (median, p25/p75, "current sale fakeness") refreshed by `AnalysisRefreshService` |
| `SaleEvent` | `Entities.cs` | Detected sale window (start, end, severity) — output of the `FakeSaleDetector` |
| `FakeSaleFlag` | `Entities.cs` | Specific (item, retailer, observed-at) flag with explanation |
| `PriceEntryReport` | `Entities.cs` | User report on a `PriceEntry` (wrong-price, spam, photo-fake) — reviewable in admin |
| `UserReputation` | `Entities.cs` | Per-user reputation score + tier (`Newcomer` / `Trusted` / `Veteran`) maintained by `ReputationService` |
| `Watchlist` | `Phase3Entities.cs` | Per-user item watch with target price + active flag |
| `NotificationDevice` | `Phase3Entities.cs` | FCM token registration; carries `DevicePlatform` enum |
| `NotificationEvent` | `Phase3Entities.cs` | Outbox row — what we sent to whom and when (drives `NotificationsController`) |
| `ScrapeTarget` | `Phase3Entities.cs` | Configured URL + parser strategy; the scrape worker picks rows where `NextRunAt <= now` |

**Controllers** (in `Api/Controllers/PriceProof/`):
- `AuthController` — legacy section-scoped `POST /api/priceproof/auth/{register,login}` (the unified `/api/auth/login` is preferred for new clients)
- `ItemsController` — `POST /items` (create), `GET /items/{id}`, `GET /items/by-slug/{slug}`, `GET /items/search`
- `PriceEntriesController` — `POST /api/items/{itemId}/prices` (submit a price, optional photo upload), `POST /prices/photo` (separate photo upload), `GET /api/items/{itemId}/prices` (list)
- `PublicAnalysisController` — anonymous `GET /api/priceproof/public/items/{slug}` (cached analysis) and `GET /public/items` (browse)
- `ReportsController` — `POST /api/prices/{priceEntryId}/reports`, plus admin-scoped `/api/priceproof/admin/reports/open`, `POST /{reportId}/{uphold,dismiss}`
- `WatchlistController` — `GET /watchlist`, `POST /watchlist` (add), `DELETE /watchlist/{id}`
- `DevicesController` — `POST /devices/register`, `DELETE /devices/{id}`
- `NotificationsController` — `GET /notifications` (list events for the caller — drives the in-app inbox)
- `ScrapeTargetsController` — admin: list/create/delete scrape configs

**Services** (under top-level subfolders):
- `Reputation/ReputationService` — recalculates score on relevant events (entry submitted, report upheld/dismissed)
- `Detection/FakeSaleDetector` (+ `DetectorOptions`) — pure function: given price history, returns `SaleEvent`s where the "sale" price isn't meaningfully below the recent median
- `Photos/IPhotoStorage` + `AzureBlobPhotoStorage` — uploads + signed-url generation for receipt photos
- `Notifications/IPushSender` — pluggable: `FcmPushSender` (production, with `GoogleServiceAccountTokenProvider`) or `LoggingPushSender` (dev, logs payloads instead of sending)
- `Scraping/IPriceParser` + `ParserRegistry` + `Parsers/{JsonLdPriceParser, FallbackParsers}` — extracts prices from scraped HTML using JSON-LD, OpenGraph, or Microdata strategies
- `Util/SlugGenerator` — deterministic kebab-case slugifier for `Item.Slug`

**Background jobs** (all `IHostedService`s, registered in `Startup/`):

| Service | What it does | Config section |
|---|---|---|
| `AnalysisRefreshService` | Recomputes `ItemPriceAnalysis` rows on a cadence | `PriceProof:Analysis` |
| `SitemapBuilder` | Emits a public sitemap of items for SEO | `PriceProof:Sitemap` |
| `WatchAlertService` | Fires push notifications when a watched item's price drops below the target | `PriceProof:WatchAlerts` |
| `ScrapeWorkerService` | Polls `ScrapeTarget` rows whose `NextRunAt` has passed, runs the appropriate parser, writes `PriceEntry` rows of `Source=Scrape` | `PriceProof:Scraping` |

**Module wiring** (`Startup/PriceProofServiceCollectionExtensions.AddPriceProofModule`):
- `PriceProofDbContext` (history table `__EFMigrationsHistory_PriceProof`)
- `IReputationService`, `DetectorOptions`, `FakeSaleDetector`
- `IPhotoStorage` (Azure Blob), `IPushSender` (selects FCM vs Logging based on `PriceProof:Push:Mode`)
- All three `IPriceParser` implementations + `ParserRegistry`
- The four hosted services with their option records

---

### CanvasVoices (`OrdinaryGeeks.CanvasVoices`)

Canvas-location tracking: groups own one or more locations, members can propose events at those locations, admins approve, and members check in via browser/device geolocation. Owns the `canvasvoices` schema.

**Entities**:

| Entity | File | Purpose |
|---|---|---|
| `Group` | `Group.cs` | Canvas group with name, description, public/private flag, invite-code (rotatable) |
| `GroupMembership` | `GroupMembership.cs` | (group, user) with role (`owner` / `admin` / `member`) |
| `Location` | `Location.cs` | Geographic point owned by a group (lat/lng, name, radius); check-ins validate proximity |
| `CanvasEvent` | `CanvasEvent.cs` | Proposed event at a location — `Status` (proposed / approved / declined), proposer id, scheduled time |
| `CheckIn` | `CheckIn.cs` | Per-(user, location, timestamp) record — includes the device's reported lat/lng and a flag for whether the geo-check passed |
| `DeviceRegistration` | `DeviceRegistration.cs` | FCM token registration for push (admin approval / event reminders) |

**Controllers** (in `Api/Controllers/CanvasVoices/`):
- `GroupsController` — `GET /groups` (mine + public discovery), `GET /groups/{id}`, `POST /groups` (create), `PUT /groups/{id}` (update), `POST /groups/{id}/rotate-invite` (mint a new join code), `POST /groups/join` (with code), `POST /groups/{id}/join-public` (no code needed for public groups), `POST /groups/{id}/leave`, `GET /groups/{id}/members`, `PUT /groups/{id}/members/{userId}` (role change — owner-gated)
- `LocationsController` — `GET /groups/{groupId}/locations`, `POST /groups/{groupId}/locations`, `DELETE /groups/{groupId}/locations/{id}`
- `EventsController` — `GET /groups/{groupId}/events` (filterable by status), `POST /groups/{groupId}/events` (propose), `POST /groups/{groupId}/events/{id}/decide` (admin approve/decline), `DELETE /groups/{groupId}/events/{id}`
- `CheckInsController` — `GET /checkins/mine` (your history), `GET /checkins/group/{groupId}` (group-wide; admin-gated), `POST /checkins` (with lat/lng/locationId — server validates against the stored radius), `DELETE /checkins/{id}` (self only)
- `DevicesController` — `POST /devices`, `DELETE /devices` — FCM token register/unregister, same shape as Atelier/PriceProof

**Services** — `CanvasVoicesUserDataPurger` is the only one (under `Services/`); business logic for controllers lives directly in the controllers, with the geo-proximity check inlined in `CheckInsController.Create`.

**Module wiring** (`Startup/CanvasVoicesServiceCollectionExtensions.AddCanvasVoicesModule`):
- `CanvasVoicesDbContext` (history table `__EFMigrationsHistory_CanvasVoices`)
- `IUserDataPurger` → `CanvasVoicesUserDataPurger` (scoped) — see [Platform Admin & User-data Purger](#platform-admin--user-data-purger) below

---

### Wardrobe (`OrdinaryGeeks.Wardrobe`)

Garment photos (private R2 objects) plus a whole-wardrobe JSON blob the mobile app uploads and the React Zustand store hydrates from. Owns the `wardrobe` schema.

**Entities**:

| Entity | File | Purpose |
|---|---|---|
| `GarmentPhoto` | `Domain/GarmentPhoto.cs` | One R2-backed photo per row; `ContentType`, optional caption/category/colour-hex, `UploadConfirmed` (false until the client posts back to `/confirm` after the presigned PUT) |
| `WardrobeBackup` | `Domain/WardrobeBackup.cs` | One row per user (`UserId` unique index) holding a JSON blob of the mobile app's clothing + outfits + tags + custom-types export; `nvarchar(max)` so the blob can grow without a row-size cap |

**Controllers** (in `Api/Controllers/Wardrobe/`):
- `WardrobePhotosController` — presigned-PUT photo upload (`POST /api/wardrobe/photos/upload-url`), `POST /{id}/confirm`, `GET /api/wardrobe/photos`, `GET/PATCH/DELETE /{id}`. Each list/get hands back a fresh 15-min signed view URL.
- `WardrobeBackupController` — `GET /api/wardrobe/backup` returns the latest blob (or 204), `POST /api/wardrobe/backup` replaces it, `DELETE /api/wardrobe/backup/clear` drops it.
  - **POST (not PUT) on purpose** — WinHost's IIS WebDAV module intercepts PUT/DELETE on bare resource paths and returns 405 before ASP.NET sees the request. Every other PUT endpoint in this codebase has a path segment after the resource (e.g. `/{id:guid}`); bare PUT on `/api/wardrobe/backup` would 405 in prod even though it works locally. The DELETE endpoint similarly has the `/clear` suffix to slip past WebDAV. See [Hosting / IIS notes](#hosting--iis-notes) for the project-root `web.config` that also removes WebDAV server-side.

**Module wiring** (`Startup/WardrobeServiceCollectionExtensions.AddWardrobeModule`):
- `WardrobeDbContext` (history table `__EFMigrationsHistory_Wardrobe`)
- `AddR2ObjectStorage(cfg)` — shared R2 client (idempotent registration)
- `IUserDataPurger` → `WardrobeUserDataPurger` (scoped)

---

### ImportantDocs (`OrdinaryGeeks.ImportantDocs`)

Encrypted personal document vault. Each document is encrypted server-side with a per-document AES-GCM data-encryption key (DEK); the DEK is itself wrapped either by a master server key or by a key derived from the user's per-document password (PBKDF2 over the salt persisted with the row). Plaintext only exists transiently in process memory during upload and download. Owns the `importantdocs` schema.

**Entities**:

| Entity | File | Purpose |
|---|---|---|
| `ImportantDocument` | `Domain/ImportantDocument.cs` | Metadata for one encrypted document — R2 `ObjectKey`, `ContentType`, `FileName`, `Description`, `HasPassword` flag, and the crypto envelope: `KdfSalt`, `KdfIterations`, `WrappedDek`, `WrapNonce`, `ContentNonce`, `PasswordVerifier` (when password-protected). Plaintext bytes are never persisted; the row plus the ciphertext blob in R2 are the only durable artifacts. |

**Controllers** (in `Api/Controllers/ImportantDocs/`):
- `DocumentsController` — `GET /api/important-docs` (list metadata), `GET /{id}` (one), `POST /api/important-docs` (multipart upload — server encrypts and writes to R2), `POST /{id}/unlock` (verify password without returning bytes), `POST /{id}/content` (download decrypted bytes; body carries password if `HasPassword`), `PATCH /{id}` (description), `DELETE /{id}` (best-effort R2 delete + row remove). 50 MiB per-upload cap.
- **Strict ownership** — every endpoint scopes by `userId == row.UserId`. Admins cannot read another user's documents through this controller; the deletion path also strips the ciphertext from R2.

**Services**:
- `Crypto/DocumentCipher` (singleton) — AES-GCM encrypt/decrypt, PBKDF2 password verification, DEK wrapping. Configured via `ImportantDocs:MasterKey` + `ImportantDocs:KdfIterations` (defaults shipped).

**Module wiring** (`Startup/ImportantDocsServiceCollectionExtensions.AddImportantDocsModule`):
- `ImportantDocsDbContext` (history table `__EFMigrationsHistory_ImportantDocs`)
- `DocumentCipher` (singleton) + `DocumentCipherOptions` (bound from `ImportantDocs:*`)
- `AddR2ObjectStorage(cfg)` — shared R2 client
- `IUserDataPurger` → `ImportantDocsUserDataPurger` (scoped) — also nukes the R2 ciphertext on user delete

---

## Platform Admin & User-data Purger

A cross-cutting admin surface for managing user accounts, plus a per-section purger pattern that cascades deletion across every section's schema and R2-backed storage. The admin can promote/demote the Admin role and delete accounts — but **cannot view another user's photos, encrypted documents, or any content bytes**. The per-section controllers already gate content on `User.GetUserId() == row.UserId`, and the admin endpoints intentionally add no surface that bypasses those checks.

### `Api/Controllers/Admin/UsersController.cs`

| Verb | Route | Notes |
|---|---|---|
| GET | `/api/admin/users` | Lists every user with email, displayName, joined/last-seen dates, role-flags, and the list of section names they have data in. No content, no URLs, no counts that would leak content shape. |
| GET | `/api/admin/users/{id}` | Single-user detail (same fields). |
| POST | `/api/admin/users/{id}/promote` | Add the Admin role. Idempotent. |
| POST | `/api/admin/users/{id}/demote` | Remove the Admin role. Refuses to demote yourself or the last remaining admin. |
| DELETE | `/api/admin/users/{id}` | Runs every registered `IUserDataPurger` first, then `UserManager.DeleteAsync`. Refuses to delete yourself or the last admin. Returns a `DeleteUserResult` with per-section row counts, R2-object counts, and warnings. |

All routes gated by `[Authorize(Roles = IdentitySeeder.AdminRole)]`.

### `IUserDataPurger` (in `OrdinaryGeeks.Shared.Identity`)

Section modules implement this interface to wipe a user's footprint when the admin deletes them. The admin controller resolves `IEnumerable<IUserDataPurger>` from DI and runs each in turn; a purger that crashes is logged + surfaced as a warning, never blocks the rest.

```csharp
public interface IUserDataPurger {
    string SectionName { get; }
    Task<UserDataPurgeReport> PurgeAsync(string userId, CancellationToken ct);
}
```

Each purger must be idempotent, must survive an unknown user-id (return zeros), and must NOT throw on per-table failures — surface them as warnings on the report.

| Section | Implementation | Covers |
|---|---|---|
| TLife | `TLifeUserDataPurger` | 25 tables: foods, sessions, exercises, live workouts, meals, meal plans, grocery lists, device regs, accountability groups (owned + memberships + posts + comments + cheers + chat + reports + blocks + join requests), Steeple enrollment/progress, Mind completions, crossword completions/drafts, diary. **R2:** progress photos. |
| Wardrobe | `WardrobeUserDataPurger` | `GarmentPhotos`, `WardrobeBackups`. **R2:** garment photos. |
| PriceProof | `PriceProofUserDataPurger` | Watchlists, notification devices/events, reports filed, reputation row, submitted price entries. Items the user created (public crowdsourced records) are intentionally kept. |
| Atelier | `AtelierUserDataPurger` | Reviews authored, bookings, subscriptions, refresh tokens, device regs, calendar secrets, **vendors they own** (cascades to services + schedule + time-off via FK). |
| CanvasVoices | `CanvasVoicesUserDataPurger` | Check-ins, memberships, device regs, **groups they own** (cascades to other members). |
| ImportantDocs | `ImportantDocsUserDataPurger` | `Documents`. **R2:** encrypted ciphertext blobs. |

Each section's `Add{Section}Module` registers its purger as `IUserDataPurger` (scoped lifetime).

**Open follow-up:** Arcade. Its DbContext has ~20 user-keyed tables plus a soft-delete pattern (`ApplyAuditAndSoftDelete` on `ArcadeDbContext`); writing the purger without breaking its invariants needs more care than the other sections required. Deleting a user with Arcade data today leaves those rows orphaned (the existing platform behavior before purgers existed).

---

## URL prefixes

| Section | Prefix |
|---|---|
| Shared (auth, me, health) | `/api/auth/*`, `/api/me`, `/api/health/*` |
| Platform Admin | `/api/admin/users[/{id}{/promote,/demote}]` |
| Arcade | `/api/arcade/v1/*` |
| Atelier | `/api/atelier/*`, including `/api/atelier/backup` (GET — client data-takeout: every booking + review for the signed-in user) |
| TLife — Body | `/api/tlife/{foods,meals,meal-plans,workouts,grocery-lists,backup,devices,admin/*}` |
| TLife — Community | `/api/tlife/groups/*`, `/api/tlife/blocks/*` |
| TLife — Spirit | `/api/tlife/steeple/*` |
| TLife — Mind | `/api/tlife/mind/*` (word lists, brain teasers), `/api/tlife/crosswords/*` (play + draft + hints + admin builder) |
| PriceProof | `/api/priceproof/*`, including `/api/priceproof/backup` (GET — data-takeout: every submission for the signed-in user) |
| CanvasVoices | `/api/canvasvoices/*`, including `/api/canvasvoices/backup` (GET — data-takeout: every check-in for the signed-in user) |
| Wardrobe | `/api/wardrobe/photos/*` (presigned-PUT photos), `/api/wardrobe/backup` (per-user JSON blob — GET / POST; DELETE at `/clear`) |
| ImportantDocs | `/api/important-docs/*` (encrypted multipart upload + signed-bytes download), including `/api/important-docs/backup` (GET — metadata-only takeout; crypto material intentionally not exposed) |
| VersusConnect | `/api/versusconnect/{profile,avatars,events,events/{id}/signups,ratings,friends,devices,geocode}/*` |
| Budget | `/api/budget/data` (GET / PUT the client-encrypted snapshot with optimistic-concurrency `expectedRevision`) |
| GrillCook | `/api/grillcook/{knowledge,sessions}/*` (sessions end via `/sessions/{id}/end`) |
| GroupNoteTake | `/api/groupnotetake/groups/{id}/{notes,questions,quiz-alerts,assignment-updates}` (mutations are POST + sub-segment) |
| Casino | `/api/casino/{sessions,sessions/{id}/events,stats,backup}` (`/backup` is GET — data-takeout: every session + nested events for the signed-in user) |
| ShuffleUp | `/api/shuffleup/{wallet,tables}` (blackjack) + `/api/shuffleup/{spades,hearts,ginrummy,poker}/tables` |
| SignalR — Arcade chat | `/hubs/arcade/chat` |
| SignalR — TLife group chat | `/hubs/tlife/group-chat` (per-group rooms; clients invoke `JoinGroup`/`SendMessage`/`SetTyping`) |
| SignalR — ShuffleUp tables | `/hubs/shuffleup/{blackjack,spades,hearts,ginrummy,poker}` (clients `JoinTable`/`LeaveTable` + per-game actions) |

## Env vars / appsettings keys

| Key | Notes |
|---|---|
| `ConnectionStrings:Default` | SQL Server connection — one DB hosts all 13 section schemas + Identity (`dbo`). |
| `Jwt:SigningKey` | Required, ≥32 chars (256 bits). |
| `Jwt:Issuer`, `Jwt:Audience`, `Jwt:AccessTokenLifetimeMinutes` | Defaults shipped. |
| `Arcade:Auth:SigningKey` | Separate signing key for room tokens (legacy ArcadeForge feature). |
| `Arcade:GameServer:WsBaseUrl` | WebSocket URL for the multiplayer game server. |
| `PriceProof:BlobStorage:ConnectionString`, `PriceProof:BlobStorage:ContainerName` | Azure Blob for receipt photos. Defaults to dev storage. |
| `PriceProof:Push:Mode` | `Fcm` or `Logging`. |
| `PriceProof:Push:Fcm:ProjectId`, `PriceProof:Push:Fcm:ServiceAccountKeyPath` | Required when `Mode=Fcm`. |
| `PriceProof:Analysis`, `PriceProof:Sitemap`, `PriceProof:WatchAlerts`, `PriceProof:Scraping` | Hosted job tuning. |
| `Cors:AllowedOrigins` | Array of origins for the default CORS policy. Falls back to `http://localhost:5173` when omitted. |
| `AtelierUserImport:ConnectionString` | Optional. Separate source DB for the legacy Atelier `Users` table. Falls back to `ConnectionStrings:Default` when unset. |
| `AtelierUserImport:Schema`, `AtelierUserImport:Table` | Source schema/table names for the legacy `Users` table. Defaults: `atelier_legacy.Users`. |
| `R2:AccountId`, `R2:AccessKeyId`, `R2:SecretAccessKey`, `R2:BucketName`, `R2:PublicBaseUrl` | Cloudflare R2 credentials. Backs `IObjectStorage` shared by TLife progress photos, Wardrobe garment photos, ImportantDocs encrypted blobs, and the per-section presigned-PUT flows. |
| `ImportantDocs:MasterKey` | Required server-held key used to wrap per-document DEKs when no per-doc password is set. Must be ≥32 bytes (base64). Without it, `DocumentCipher` throws on first use. |
| `ImportantDocs:KdfIterations` | PBKDF2 iteration count for password-derived keys. Defaults shipped. |
| `AdminUser:Email`, `AdminUser:Password` | Optional one-time seed: on first boot, if the email isn't already in `AspNetUsers`, `IdentitySeeder` creates the account and grants the Admin role. Subsequent boots no-op if the user exists. |

## Seeders

Section modules register `IStartupTask` implementations that run once at app start through the shared `StartupTasksService`. All are idempotent — they check for any existing row in their target table and exit if found. Re-running on a populated DB is a no-op.

| Seeder | Seeds | When |
|---|---|---|
| `IdentitySeeder` (Shared) | Canonical roles (Admin, User) | Always — `RoleManager.RoleExistsAsync` short-circuits |
| `SteepleSeeder` | 4 traditions × 1 introductory 5-day track each (KJV / Pickthall / Arnold / Müller) | On first boot of a fresh DB |
| `MindSeeder` | 6 themed word lists + 15 brain teasers | On first boot of a fresh DB |
| `CrosswordSeeder` | One "Transformation Words — Starter" puzzle laid out by `CrosswordGenerator` | On first boot of a fresh DB |

The `MealPlanSeeder` exists in `Services/` but is NOT currently registered as an `IStartupTask`. Wire it in `TLifeServiceCollectionExtensions.AddTLifeModule` if you want seed meal plans.

## Build & run

```
dotnet build
dotnet run --project src/OrdinaryGeeks.Api
```

The host comes up on `http://localhost:5080` by default with Swagger UI at `/swagger`.

### DbMigrator (operational tasks)

```
# Apply pending migrations to all 5 contexts (Identity-first).
dotnet run --project tools/OrdinaryGeeks.DbMigrator -- migrate

# Import legacy atelier.Users rows into AspNetUsers, rebinding Atelier
# section FKs (Vendors.OwnerId, Subscriptions/Bookings/Reviews.ClientId).
# Add --dry-run first to verify the legacy column mapping.
dotnet run --project tools/OrdinaryGeeks.DbMigrator -- import-atelier-users --dry-run
dotnet run --project tools/OrdinaryGeeks.DbMigrator -- import-atelier-users
```

## Migrations: gotchas and recovery

Each section has its **own history table** — not the default `__EFMigrationsHistory`. Look at `Startup/<Section>ServiceCollectionExtensions.cs` for the name:

| Section | History table |
|---|---|
| Shared (Identity) | `__EFMigrationsHistory_Shared` |
| Arcade | `__EFMigrationsHistory_Arcade` |
| Atelier | `__EFMigrationsHistory_Atelier` |
| TLife | `__EFMigrationsHistory_TLife` |
| PriceProof | `__EFMigrationsHistory_PriceProof` |
| CanvasVoices | `__EFMigrationsHistory_CanvasVoices` |
| Wardrobe | `__EFMigrationsHistory_Wardrobe` |
| ImportantDocs | `__EFMigrationsHistory_ImportantDocs` |
| VersusConnect | `__EFMigrationsHistory_VersusConnect` |

**Always pass `--context` to `dotnet ef`** so it touches the right history table. Targeting the wrong context will produce wrong-looking pending lists and corrupt the wrong history table.

### Diagnostic queries

Before doing anything destructive, run these two against your DB to see what each side believes is applied vs. what physically exists:

```sql
-- What EF thinks is applied (substitute the right section name).
SELECT * FROM [__EFMigrationsHistory_TLife] ORDER BY [MigrationId];

-- What's actually in the schema.
SELECT name FROM sys.tables WHERE schema_id = SCHEMA_ID('tlife') ORDER BY name;
```

### "There is already an object named 'X' in the database."

The migration is trying to CREATE something that already exists. The history table doesn't have a row for that migration even though the DB does. Backfill the history row instead of recreating the object:

```sql
-- Repeat one per migration whose effects are already in the DB.
INSERT INTO [__EFMigrationsHistory_TLife] ([MigrationId], [ProductVersion])
SELECT N'<MigrationId>', N'9.0.0'
WHERE NOT EXISTS (
    SELECT 1 FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'<MigrationId>'
);
```

### "Cannot find the object 'schema.Table' because it does not exist…"

The migration you're running expects an earlier migration's effects to already be present, but that earlier migration was never actually applied — usually because a previous backfill marked it applied when it wasn't. The fix is the inverse: delete the bogus history row so EF re-runs the prior migration too.

```sql
DELETE FROM [__EFMigrationsHistory_TLife]
WHERE [MigrationId] = N'<MigrationId-that-never-ran>';
```

Then re-run `database update`; EF will execute the missing migration and the dependent one in order.

**Rule of thumb:** a history row should exist if and only if the migration's effects are physically in the database. Mismatch is what causes both failure modes above.

### "The migration 'XYZ' was not found."

EF discovers migrations via the `[Migration("…")]` attribute, which lives in the `<timestamp>_<Name>.Designer.cs` file — **not** the main `<timestamp>_<Name>.cs` file. A hand-written migration needs all three:

- `<timestamp>_<Name>.cs` — `Up()` / `Down()` body
- `<timestamp>_<Name>.Designer.cs` — `[DbContext(typeof(<Ctx>))]` + `[Migration("<id>")]` + the model snapshot at this migration's point in time
- `<Ctx>ModelSnapshot.cs` — updated to reflect the post-migration model

If you forget the Designer file, EF reports "migration not found" even though the .cs is sitting right there. The simplest way to author one is to copy `<Ctx>ModelSnapshot.cs` into a new `<timestamp>_<Name>.Designer.cs`, then in the header:
- add `using Microsoft.EntityFrameworkCore.Migrations;`
- add `[Migration("<timestamp>_<Name>")]` below the existing `[DbContext(...)]`
- change `partial class <Ctx>ModelSnapshot : ModelSnapshot` to `partial class <Name>`
- change `protected override void BuildModel(ModelBuilder modelBuilder)` to `BuildTargetModel`

After adding migration files by hand, **rebuild the section project** before invoking any `dotnet ef` command — otherwise the EF tools read a stale assembly and the new migration won't show up.

```powershell
dotnet build src\OrdinaryGeeks.TLife
dotnet ef migrations list `
  --project src\OrdinaryGeeks.TLife `
  --startup-project src\OrdinaryGeeks.Api `
  --context TLifeDbContext
```

Anything marked `(Pending)` will be applied on the next `database update`.

### Generating SQL for just one migration

When you want to inspect / hand-run a single migration's SQL in SSMS, give `from → to` (the `from` is **exclusive**, so the output is only the `to` migration's changes):

```powershell
dotnet ef migrations script `
  <previous-migration-id> `
  <new-migration-id> `
  --project src\OrdinaryGeeks.TLife `
  --startup-project src\OrdinaryGeeks.Api `
  --context TLifeDbContext `
  --output my-migration.sql
```

`--output` is valid on `migrations script`, **not** on `database update`. Running them together gives the parser error `The output stream for this command is already redirected`.

### Common flags reference

| Flag | What it does |
|---|---|
| `--project src\OrdinaryGeeks.<Section>` | Where the migrations + DbContext live |
| `--startup-project src\OrdinaryGeeks.Api` | Where `Program.cs` configures the DI container EF needs |
| `--context <Name>DbContext` | Which DbContext (and therefore which history table) to target |
| `--connection "<cs>"` | Override the appsettings connection string (useful when running against prod from a dev machine) |
| `--idempotent` | On `migrations script`, wraps each statement in an `IF NOT EXISTS` against the history table |

To pull the connection string from user-secrets in one line:

```powershell
$cs = (dotnet user-secrets list --project src/OrdinaryGeeks.Api |
       Select-String 'ConnectionStrings:Default').Line.Split('=',2)[1].Trim()
```

## Hosting / IIS notes

The production deploy target is WinHost shared IIS (`www.ordinarygeeks.com` — see `Properties/PublishProfiles/winhost.pubxml`). Two hosting gotchas worth keeping front-of-mind:

### WebDAV intercepts bare PUT / DELETE — use POST or add a path segment

WinHost (and most off-the-shelf IIS deployments) keeps **WebDAV in the global handler chain**. WebDAV intercepts PUT and DELETE on resource-level paths and returns **405 Method Not Allowed** before ASP.NET Core's routing can match the action. The handful of working PUT endpoints in this codebase (`TLife.AdminController`, `TLife.CrosswordsController`, `Atelier.ReviewsController`) all have a path segment after the resource — e.g. `[HttpPut("{id:guid}")]` or `[HttpPut("{id:guid}/draft")]`. That extra segment slips past WebDAV's matcher; bare `[HttpPut]` on the controller's route does not.

There are two mitigations layered on top of each other:

1. **Project-root `src/OrdinaryGeeks.Api/web.config`** removes `WebDAVModule` + the `WebDAV` handler from the IIS pipeline. The publish process keeps this file's `<system.webServer>` settings and adds the ASP.NET Core handler on top of it. Belt-and-suspenders — effective after a publish/redeploy.
2. **Prefer POST for write-the-whole-resource endpoints** that don't fit naturally under a path segment. The Wardrobe backup is the canonical example: `POST /api/wardrobe/backup` replaces the user's blob, `DELETE /api/wardrobe/backup/clear` (path-segmented) drops it. This matches the `BackupController.Import` pattern in TLife (`POST /api/tlife/backup/import`). Bare **GET** on a resource path is safe (WebDAV only intercepts PUT/DELETE), which is why the cross-section data-takeout endpoints below all live at `GET /api/<section>/backup` with no trailing segment.

### Backup endpoint convention (mobile "Download from cloud")

Every section whose mobile app opts into `SyncDriver.supportsDownload` has a paired `BackupController` at `GET /api/<section>/backup`. Examples shipped: [Atelier](src/OrdinaryGeeks.Api/Controllers/Atelier/BackupController.cs), [CanvasVoices](src/OrdinaryGeeks.Api/Controllers/CanvasVoices/BackupController.cs), [Casino](src/OrdinaryGeeks.Api/Controllers/Casino/BackupController.cs), [ImportantDocs](src/OrdinaryGeeks.Api/Controllers/ImportantDocs/BackupController.cs), [PriceProof](src/OrdinaryGeeks.Api/Controllers/PriceProof/BackupController.cs); the pre-existing snapshot endpoints in [TLife](src/OrdinaryGeeks.Api/Controllers/TLife/BackupController.cs), [Wardrobe](src/OrdinaryGeeks.Api/Controllers/Wardrobe/WardrobeBackupController.cs), and [Budget](src/OrdinaryGeeks.Api/Controllers/Budget/BudgetDataController.cs) play the same role for their snapshot-shaped sections.

Hard conventions for a new `BackupController`:

- `[ApiController]` + `[Authorize]` + `[Route("api/<section>/backup")]`. **Always scope to `User.GetUserId()`** — never accept a `userId` query param.
- Return a versioned envelope record: `{ Version: 1, ExportedAt, UserId, <payload-list(s)> }`. Reuse existing per-row DTOs in the payload — don't invent new shapes just for backup.
- **Bare `GET` is safe** under WinHost IIS WebDAV, so no trailing path segment is needed (and none of the existing controllers add one).
- **No POST counterpart for queue-style sections** (Atelier client, CanvasVoices, Casino, PriceProof). Their capture-time events have soft links to server-managed state (vendor availability, location resolution, etc.) — bulk reimport would create stale duplicates with no way to verify authenticity. Snapshot sections that already have an `import`/`POST` path (TLife, Wardrobe, Budget) keep both directions.
- **Never expose crypto material** (KDF salts, wrapped DEKs, password verifiers, content nonces). See `ImportantDocs/BackupController.cs` for the right shape — it returns the same `DocumentSummary` the list endpoint already exposes, and decryption stays behind the existing `/{id}/content` endpoint.

For the mobile-side conventions (driver `extends SyncDriver`, `supportsDownload`/`download()` overrides, `onAfterDownload` callbacks, where each app saves its downloaded JSON), see [OrdinaryGeeksMobile/README.md § Phone ↔ Web sync](../OrdinaryGeeksMobile/README.md#phone--web-sync-uploadbutton--offline-queues) and [ARCHITECTURE.md §3](../ARCHITECTURE.md).

**Symptom to watch for:** a route that works under `dotnet run` locally but returns 405 in production for a verb other than GET. If the route exists, isn't auth-guarded, and isn't a POST, suspect WebDAV first — confirm the route shows up under `/swagger` on the deployed host before chasing client-side URL bugs.

### Publish overrides the bin/`web.config`

The Microsoft.NET.Sdk.Web publish process generates a `web.config` in the publish output that wires the ASP.NET Core handler. The project-root `web.config` is **merged** with that auto-generated file's `<aspNetCore>` element — the publish process preserves the rest of `<system.webServer>` (our handlers/modules removals). If a publish ever drops the WebDAV remove lines, check that the project-root `web.config` is being included in the publish output and isn't being excluded by a `<DefaultItemExcludes>` pattern.

## Known follow-ups

1. ~~**Atelier controllers**: only `VendorsController` (list/detail) and `BookingsController` (list/create) are wired. The full suite — Subscriptions, Reviews, VendorSchedule, Availability, Calendar, Devices — was deleted during the custom-auth → Identity migration and needs to be re-implemented against the new `CurrentUserAccessor` + `UserManager<ApplicationUser>` pattern.~~ **Re-scaffolded.** Six controllers now exist under `Controllers/Atelier/`: `SubscriptionsController` (list/create/decide/delete), `ReviewsController` (list/create/update/delete + vendor-rating summary, auto-recomputes `Vendor.Rating`/`ReviewCount`), `VendorScheduleController` (CRUD on weekly rules + time-off, vendor-owner gated), `AvailabilityController` (public read via `AvailabilityService`), `CalendarController` (RFC 5545 `.ics` feeds for client + vendor via `IcsWriter`), `DevicesController` (FCM token register/unregister, idempotent on the unique index). Caveats: not compiled in this session; calendar feeds are JWT-protected — true subscribable URLs need a per-user opaque token entity (listed as new follow-up #6).
2. ~~**Atelier legacy-user importer**: planned `DbMigrator.AtelierUserImport` step is not implemented.~~ **Implemented in `tools/OrdinaryGeeks.DbMigrator`.** Run `dotnet run --project tools/OrdinaryGeeks.DbMigrator -- import-atelier-users [--dry-run]`. Two phases: (1) read legacy `atelier_legacy.Users` rows via raw SQL (override schema/table via `AtelierUserImport:Schema|Table|ConnectionString`), create `AspNetUsers` entries with null `PasswordHash` so first-login forces password reset; (2) rebind Atelier `Vendors.OwnerId` / `Subscriptions.ClientId` / `Bookings.ClientId` / `Reviews.ClientId` strings whose current value is the legacy Guid. Idempotent on Email (case-insensitive) — re-runnable. Caveats: assumed legacy column shape is documented on `LegacyUserRow`; if the real table differs, edit that record + the SELECT. Not compiled in this session.
3. ~~**EF migrations**: no migrations have been generated yet.~~ **Migrations exist for all 5 contexts** under `src/*/Persistence/Migrations/` (timestamped `*_Initial.cs` from 2026-05-13). Apply them all with `dotnet run --project tools/OrdinaryGeeks.DbMigrator -- migrate`, which iterates the five contexts in dependency order (Identity first) and is a no-op when current.
4. ~~**CORS**: only `http://localhost:5173` is allowlisted in `Program.cs`.~~ **Configurable**. Set `Cors:AllowedOrigins` in appsettings (or env var) to a JSON array of allowed origins; falls back to `http://localhost:5173` when not set. Production deployments add their origin to the array — no code change.
5. ~~**Compile warnings**: one in `Arcade.FriendsController.Request` (shadowing `ControllerBase.Request`), one in `PriceProof.AuthController` (null displayName). Pre-existing from source.~~ **Both fixed.** `FriendsController.Request` renamed to `SendRequest` (route literal `request` preserved, no wire-contract change); `AuthController` falls back to `user.UserName` when `DisplayName` is null.
6. ~~**Atelier calendar feed tokens**: `CalendarController` is JWT-protected…~~ **Implemented.** New `CalendarSecret` entity (`UserId`, `TokenHash`, `CreatedAt`, `RevokedAt`) with a unique index on `TokenHash`. `POST /api/atelier/calendar/secret` mints a fresh 256-bit URL-safe token (revoking the prior — single-secret-per-user model), returns the cleartext exactly once plus a ready-to-paste `client.ics` URL. `DELETE /api/atelier/calendar/secret` revokes. Two new anonymous endpoints — `GET /api/atelier/calendar/feed/{secret}/client.ics` and `.../vendor/{id}.ics` — resolve the secret via SHA-256 hash lookup (cleartext never stored) and return the same feeds the JWT-gated endpoints do. Unknown/revoked secrets get 404, never a distinguishable error, so feed URLs can't be used as a probe. **Migration** `20260519120000_AddCalendarSecrets` ships in `src/OrdinaryGeeks.Atelier/Persistence/Migrations/` (hand-written); apply via `dotnet run --project tools/OrdinaryGeeks.DbMigrator -- migrate`.
7. **Arcade `IUserDataPurger`.** Every other section module registers a purger so the platform admin's delete sweeps that section's user-keyed rows + R2 blobs (see [Platform Admin & User-data Purger](#platform-admin--user-data-purger)). Arcade is the only section without one — its DbContext has ~20 user-keyed tables (`PlayerProfile`, `PlayerGame`, `Save`, `LeaderboardEntry`, `MatchResult`, `RoomMember`, `MatchmakingQueueEntry`, `ChallengeProgress`, `Friendship`, `Guild`, `GuildMember`, `PartyGroup`, `PartyGroupMember`, `ChatMessage`, `CampaignProgress`, `QuestProgress`, `RefreshToken`, `AdminAction`, `TelemetryEvent`) plus the `ApplyAuditAndSoftDelete` override on `ArcadeDbContext`. Writing the purger without breaking those invariants (e.g. friendships are bidirectional and key on `min(A,B)`/`max(A,B)`; chat channels embed user-ids in the channel name) needs more care than the other sections required. Deleting a user with Arcade data today leaves those rows orphaned.
8. **R2 orphan sweeper.** All four R2-backed purgers (TLife progress photos, Wardrobe garment photos, ImportantDocs encrypted blobs, plus any user-uploaded R2 keys for failed/never-confirmed photo uploads) delete on a best-effort basis — if the R2 call fails, the DB row still goes away and the report records a warning. There is no background job today that sweeps unreachable R2 keys. Worth adding as a nightly/weekly hosted service in `OrdinaryGeeks.Shared` once we see real warning volume.
9. **Audit log for admin actions.** `UsersController.Delete` logs warnings/errors via `ILogger`, and the response includes per-section row counts, but there's no persisted audit trail — a future operator looking at "who deleted user X" has only the application logs. A small `AdminAuditEntry` table in the Shared schema (`Actor`, `Action`, `TargetUserId`, `Detail`, `Timestamp`) plus a feed in the admin UI would close this.
