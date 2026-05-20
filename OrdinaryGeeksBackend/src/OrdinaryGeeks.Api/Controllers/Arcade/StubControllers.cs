using OrdinaryGeeks.Arcade.Helpers;
using OrdinaryGeeks.Arcade.Domain.Entities;
using OrdinaryGeeks.Arcade.Dtos;
using OrdinaryGeeks.Arcade.Persistence;
using OrdinaryGeeks.Arcade.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace OrdinaryGeeks.Api.Controllers.Arcade;

// =============================================================================
// SAVES — typed snapshot envelope.
//
// Saves are per-(player, game, slot). The Snapshot is a versioned envelope
// (see <see cref="SaveSnapshot"/>) with a small set of platform-understood
// summary fields (player level, playtime, chapter id) and an opaque
// game-specific State node. List/Get surface the summary fields so the
// save-slot UI can render meaningfully without parsing the blob.
// =============================================================================
[ApiController]
[Route("api/arcade/v1/saves")]
[Authorize]
public class SavesController : ControllerBase
{
    /// <summary>
    /// Soft cap on the serialized snapshot. The DB column is nvarchar(max)
    /// so there's no hard storage limit, but we don't want a runaway game
    /// to write multi-megabyte saves on every checkpoint. Override with
    /// a configuration knob if a game needs more — for now, the constant
    /// is the single source of truth.
    /// </summary>
    public const int MaxSnapshotJsonChars = 1_000_000;

    private static readonly System.Text.Json.JsonSerializerOptions _snapshotOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly ArcadeDbContext _db;
    public SavesController(ArcadeDbContext db) { _db = db; }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] Guid gameId, CancellationToken ct)
    {
        var playerId = User.GetPlayerId() ?? Guid.Empty;
        if (playerId == Guid.Empty) return Problems.Unauthorized();
        var rows = await _db.Saves.AsNoTracking()
            .Where(s => s.PlayerId == playerId && s.GameId == gameId)
            .OrderBy(s => s.SlotId).ThenByDescending(s => s.UpdatedAt)
            .ToListAsync(ct);

        // Project a row to the list shape — surface the player + progress
        // summary parsed from the snapshot envelope so the slot UI can show
        // level/playtime/chapter without a separate GET per row.
        var dtos = rows.Select(s =>
        {
            var summary = TryParseSummary(s.SnapshotJson);
            return new
            {
                s.Id,
                s.SlotId,
                s.Label,
                s.ScreenshotRef,
                s.CreatedAt,
                s.UpdatedAt,
                player = summary?.Player,
                progress = summary?.Progress,
            };
        });
        return Ok(dtos);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var playerId = User.GetPlayerId() ?? Guid.Empty;
        var row = await _db.Saves.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, ct);
        if (row is null) return Problems.NotFound("Save");
        if (row.PlayerId != playerId && !User.IsAdmin()) return Problems.Forbidden();

        // Return the typed envelope when parseable; fall back to raw JSON
        // on parse failure so a corrupt legacy row still gives the client
        // something to work with rather than 500ing.
        SaveSnapshot? snapshot = null;
        System.Text.Json.Nodes.JsonNode? raw = null;
        try
        {
            snapshot = System.Text.Json.JsonSerializer.Deserialize<SaveSnapshot>(
                row.SnapshotJson, _snapshotOptions);
        }
        catch
        {
            raw = System.Text.Json.Nodes.JsonNode.Parse(row.SnapshotJson);
        }
        return Ok(new
        {
            row.Id,
            row.SlotId,
            row.Label,
            row.ScreenshotRef,
            row.CreatedAt,
            row.UpdatedAt,
            snapshot,
            raw,
        });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] SaveCreateRequest req, CancellationToken ct)
    {
        var playerId = User.GetPlayerId() ?? Guid.Empty;
        if (playerId == Guid.Empty) return Problems.Unauthorized();
        if (req.SlotId < 1) return Problems.Validation("slotId", "slotId must be >= 1.");
        if (req.Snapshot is null) return Problems.Validation("snapshot", "Required.");

        // Schema-version gate. Today we only accept v1; bumping requires a
        // backfill story so we deliberately fail fast on unknown values.
        if (req.Snapshot.SchemaVersion != SaveSnapshot.CurrentSchemaVersion)
            return Problems.Validation("snapshot.schemaVersion",
                $"Unsupported schemaVersion {req.Snapshot.SchemaVersion}; expected {SaveSnapshot.CurrentSchemaVersion}.");

        // The State node must be a JSON object — we don't validate its
        // internals, but a top-level string/number wouldn't be a save.
        if (req.Snapshot.State is not System.Text.Json.Nodes.JsonObject)
            return Problems.Validation("snapshot.state", "Must be a JSON object.");

        // Serialise the envelope to text once so we can both store it and
        // size-check it without re-walking the tree.
        var snapshotJson = System.Text.Json.JsonSerializer.Serialize(req.Snapshot, _snapshotOptions);
        if (snapshotJson.Length > MaxSnapshotJsonChars)
            return Problems.Validation("snapshot",
                $"Snapshot is {snapshotJson.Length} chars; max is {MaxSnapshotJsonChars}.");

        // LRU rotation: replace existing slot if present.
        var existing = await _db.Saves
            .FirstOrDefaultAsync(s => s.PlayerId == playerId && s.GameId == req.GameId && s.SlotId == req.SlotId, ct);
        if (existing is not null) _db.Saves.Remove(existing); // soft delete

        var row = new Save
        {
            PlayerId = playerId,
            GameId = req.GameId,
            SlotId = req.SlotId,
            Label = req.Label,
            ScreenshotRef = req.ScreenshotRef,
            SnapshotJson = snapshotJson,
        };
        _db.Saves.Add(row);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = row.Id }, new { id = row.Id });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var playerId = User.GetPlayerId() ?? Guid.Empty;
        var row = await _db.Saves.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (row is null) return Problems.NotFound("Save");
        if (row.PlayerId != playerId) return Problems.Forbidden();
        _db.Saves.Remove(row); await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>
    /// Parses just the summary fields out of a stored snapshot for the
    /// List projection. Tolerant of malformed or legacy rows: returns null
    /// if anything goes wrong rather than crashing the whole list.
    /// </summary>
    private static SaveSnapshot? TryParseSummary(string json)
    {
        try
        {
            return System.Text.Json.JsonSerializer.Deserialize<SaveSnapshot>(
                json, _snapshotOptions);
        }
        catch
        {
            return null;
        }
    }

    public sealed record SaveCreateRequest(
        Guid GameId,
        int SlotId,
        string? Label,
        string? ScreenshotRef,
        SaveSnapshot Snapshot);
}

// =============================================================================
// ROOMS — scaffolded; full integration with GameServer happens in a later pass.
// =============================================================================
// ROOMS — moved to RoomsController.cs (real implementation).
// MATCHMAKING — ranked play uses real Elo from the "elo" leaderboard;
// MatchmakingWorker pairs entries with expanding-band tolerance.
// =============================================================================
[ApiController]
[Route("api/arcade/v1/matchmaking")]
[Authorize]
public class MatchmakingController : ControllerBase
{
    private readonly ArcadeDbContext _db;
    private readonly Microsoft.Extensions.Options.IOptions<OrdinaryGeeks.Arcade.Options.MatchmakingOptions> _opts;

    public MatchmakingController(
        ArcadeDbContext db,
        Microsoft.Extensions.Options.IOptions<OrdinaryGeeks.Arcade.Options.MatchmakingOptions> opts)
    {
        _db = db;
        _opts = opts;
    }

    public sealed record QueueRequest(Guid GameId, string Mode, bool Ranked, Guid? PartyId = null);

    [HttpPost("queue")]
    public async Task<IActionResult> Queue([FromBody] QueueRequest req, CancellationToken ct)
    {
        var playerId = User.GetPlayerId() ?? Guid.Empty;
        if (playerId == Guid.Empty) return Problems.Unauthorized();

        // ── Solo path ────────────────────────────────────────────────────
        if (req.PartyId is null)
        {
            var open = await _db.MatchmakingQueue.AsNoTracking()
                .AnyAsync(q => q.PlayerId == playerId && q.GameId == req.GameId && q.Mode == req.Mode && q.RoomId == null, ct);
            if (open) return Problems.Conflict("Already queued for this game/mode.");

            int? eloBucket = null;
            if (req.Ranked)
            {
                var opts = _opts.Value;
                var elo = await ResolveEloAsync(_db, opts, playerId, req.GameId, ct);
                eloBucket = elo / opts.EloBucketSize;
            }

            var entry = new MatchmakingQueueEntry
            {
                PlayerId = playerId,
                GameId = req.GameId,
                Mode = req.Mode,
                EloBucket = eloBucket,
            };
            _db.MatchmakingQueue.Add(entry);
            await _db.SaveChangesAsync(ct);
            return Accepted(new { queueEntryId = entry.Id });
        }

        // ── Party path ───────────────────────────────────────────────────
        // Only the party owner can submit the whole party. We enqueue one
        // row per current member so the matcher can keep them together via
        // the shared PartyId.
        var party = await _db.PartyGroups.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == req.PartyId, ct);
        if (party is null) return Problems.NotFound("Party");
        if (party.OwnerId != playerId)
            return Problems.Forbidden("Only the party owner can submit the party to matchmaking.");

        var memberIds = await _db.PartyGroupMembers.AsNoTracking()
            .Where(m => m.GroupId == req.PartyId)
            .Select(m => m.PlayerId)
            .ToListAsync(ct);
        if (memberIds.Count == 0)
            return Problems.Validation("partyId", "Party has no members.");

        var game = await _db.Games.AsNoTracking().FirstOrDefaultAsync(g => g.Id == req.GameId, ct);
        if (game is null) return Problems.NotFound("Game");
        if (memberIds.Count > game.MaxPlayers)
            return Problems.Validation("partyId",
                $"Party size {memberIds.Count} exceeds game max {game.MaxPlayers}.");

        // Block if any party member is already queued elsewhere for this
        // game/mode. Same guard the unique filtered index enforces for solos.
        var anyOpen = await _db.MatchmakingQueue.AsNoTracking()
            .AnyAsync(q => memberIds.Contains(q.PlayerId)
                        && q.GameId == req.GameId && q.Mode == req.Mode
                        && q.RoomId == null, ct);
        if (anyOpen)
            return Problems.Conflict("At least one party member is already queued for this game/mode.");

        // For ranked, resolve each member's real Elo so per-member buckets
        // remain accurate. The matcher uses the leader's tolerance across
        // the chunk; per-member buckets keep tolerance comparisons
        // truthful for the mutual-tolerance gate.
        var memberBuckets = new Dictionary<Guid, int?>();
        if (req.Ranked)
        {
            var optsLocal = _opts.Value;
            foreach (var mid in memberIds)
            {
                var elo = await ResolveEloAsync(_db, optsLocal, mid, req.GameId, ct);
                memberBuckets[mid] = elo / optsLocal.EloBucketSize;
            }
        }

        Guid ownerEntryId = Guid.Empty;
        foreach (var mid in memberIds)
        {
            var entry = new MatchmakingQueueEntry
            {
                PlayerId = mid,
                GameId = req.GameId,
                Mode = req.Mode,
                EloBucket = req.Ranked ? memberBuckets[mid] : (int?)null,
                PartyId = req.PartyId,
            };
            _db.MatchmakingQueue.Add(entry);
            if (mid == playerId) ownerEntryId = entry.Id;
        }
        await _db.SaveChangesAsync(ct);

        // After save, `entry.Id` is populated by NEWSEQUENTIALID — the
        // ownerEntryId we tracked is now resolved on the persisted row.
        return Accepted(new { queueEntryId = ownerEntryId });
    }

    [HttpGet("queue/{id}")]
    public async Task<IActionResult> Status(Guid id, CancellationToken ct)
    {
        var e = await _db.MatchmakingQueue.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e is null) return Problems.NotFound("Queue entry");
        var status = e.RoomId is not null ? "assigned" : (e.ExpiresAt < DateTime.UtcNow ? "expired" : "queued");
        return Ok(new { status, roomId = e.RoomId });
    }

    [HttpDelete("queue/{id}")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        var e = await _db.MatchmakingQueue.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e is null) return Problems.NotFound("Queue entry");
        var playerId = User.GetPlayerId();
        if (e.PlayerId != playerId) return Problems.Forbidden();
        _db.MatchmakingQueue.Remove(e); await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>
    /// Returns the caller's ranked profile for one game — their Elo, the
    /// bucket they'd land in, and the configured starting Elo (the default
    /// for unranked players). The UI uses this on the matchmaking screen
    /// to render "your skill bracket" before the player commits to queue.
    /// </summary>
    [HttpGet("profile")]
    public async Task<IActionResult> Profile([FromQuery] Guid gameId, CancellationToken ct)
    {
        var playerId = User.GetPlayerId() ?? Guid.Empty;
        if (playerId == Guid.Empty) return Problems.Unauthorized();
        if (gameId == Guid.Empty) return Problems.Validation("gameId", "Required.");

        var opts = _opts.Value;
        // Read the row directly so we can tell "no row yet" apart from
        // "has a row whose Score happens to equal StartingElo".
        var row = await _db.Leaderboards.AsNoTracking()
            .Where(l => l.GameId == gameId
                     && l.LeaderboardKey == opts.RankedLeaderboardKey
                     && l.PlayerId == playerId)
            .Select(l => new { l.Score, l.SubmittedAt })
            .FirstOrDefaultAsync(ct);

        var elo = row is null ? opts.StartingElo : (int)row.Score;
        return Ok(new
        {
            playerId,
            gameId,
            elo,
            placed = row is not null,
            bucket = elo / opts.EloBucketSize,
            bucketSize = opts.EloBucketSize,
            startingElo = opts.StartingElo,
            lastUpdated = row?.SubmittedAt,
        });
    }

    /// <summary>
    /// Reads the caller's Elo from the "elo" leaderboard for the given
    /// game, or returns the configured starting Elo when no row exists.
    /// Shared by Queue and Profile so both apply the same convention.
    /// </summary>
    internal static async Task<int> ResolveEloAsync(
        ArcadeDbContext db,
        OrdinaryGeeks.Arcade.Options.MatchmakingOptions opts,
        Guid playerId,
        Guid gameId,
        CancellationToken ct)
    {
        var score = await db.Leaderboards.AsNoTracking()
            .Where(l => l.GameId == gameId
                     && l.LeaderboardKey == opts.RankedLeaderboardKey
                     && l.PlayerId == playerId)
            .Select(l => (long?)l.Score)
            .FirstOrDefaultAsync(ct);
        return score is null ? opts.StartingElo : (int)score.Value;
    }
}

// =============================================================================
// LEADERBOARDS — read endpoints real; submit gated to room-scoped tokens (TODO).
// =============================================================================
[ApiController]
[Route("api/arcade/v1/leaderboards")]
public class LeaderboardsController : ControllerBase
{
    private readonly ArcadeDbContext _db;
    public LeaderboardsController(ArcadeDbContext db) { _db = db; }

    [HttpGet("{gameId}/{key}")]
    [AllowAnonymous]
    public async Task<IActionResult> Top(Guid gameId, string key, [FromQuery] int limit = 100, [FromQuery] int offset = 0, CancellationToken ct = default)
    {
        if (limit < 1 || limit > 500) limit = 100;
        var rows = await _db.Leaderboards.AsNoTracking()
            .Where(l => l.GameId == gameId && l.LeaderboardKey == key)
            .OrderByDescending(l => l.Score)
            .Skip(offset).Take(limit)
            .Join(_db.PlayerProfiles.AsNoTracking(),
                l => l.PlayerId, p => p.Id,
                (l, p) => new { l.PlayerId, p.DisplayName, l.Score, l.EloRating, l.SubmittedAt })
            .ToListAsync(ct);
        var ranked = rows.Select((r, i) => new { rank = offset + i + 1, r.PlayerId, r.DisplayName, r.Score, r.EloRating, r.SubmittedAt });
        return Ok(ranked);
    }

    public sealed record SubmitRequest(
        long Score,
        Guid? RoomId,
        int? EloRating,
        System.Text.Json.Nodes.JsonNode? Metadata);

    /// <summary>
    /// Record a score on the named leaderboard.
    ///
    /// <para>Anti-abuse: the caller must produce a <c>roomId</c> they were
    /// actually in (a row in <c>RoomMembers</c>) <em>and</em> that room
    /// must be for the <c>gameId</c> the leaderboard belongs to. Without
    /// that check, anyone could POST arbitrary scores against any
    /// (game, key) pair.</para>
    ///
    /// <para>"Best score wins": if the caller already has a row for
    /// (game, key), we replace it only when the new score is higher.
    /// Lower-or-equal submissions return 200 with the existing row so
    /// the client can update its display without a separate read.</para>
    /// </summary>
    [HttpPost("{gameId:guid}/{key}/submit")]
    [Authorize]
    public async Task<IActionResult> Submit(
        Guid gameId, string key, [FromBody] SubmitRequest body, CancellationToken ct)
    {
        var playerId = User.GetPlayerId();
        if (playerId is null) return Problems.Unauthorized();

        if (string.IsNullOrWhiteSpace(key) || key.Length > 64)
            return Problems.Validation("key", "Required, ≤64 chars.");
        if (body.RoomId is null || body.RoomId == Guid.Empty)
            return Problems.Validation("roomId", "Required — scores must come from a real room you played in.");

        // Verify the (game, room) pair is real and the caller was in it.
        // Join the room row with the membership row in one shot.
        var wasInRoom = await _db.Rooms.AsNoTracking()
            .Where(r => r.Id == body.RoomId && r.GameId == gameId)
            .Join(_db.RoomMembers.AsNoTracking(),
                r => r.Id, m => m.RoomId,
                (r, m) => m.PlayerId)
            .AnyAsync(pid => pid == playerId, ct);
        if (!wasInRoom)
            return Problems.Forbidden("You weren't in that room for this game — score rejected.");

        // Record the per-match score so EloWritebackWorker can compute
        // pairwise deltas once the room closes. Upsert on (roomId, playerId)
        // — a player who submits twice for the same room overwrites their
        // previous submission with the latest score and timestamp.
        var matchResult = await _db.MatchResults
            .FirstOrDefaultAsync(m => m.RoomId == body.RoomId && m.PlayerId == playerId, ct);
        if (matchResult is null)
        {
            _db.MatchResults.Add(new MatchResult
            {
                RoomId = body.RoomId.Value,
                PlayerId = playerId.Value,
                Score = body.Score,
            });
        }
        else
        {
            matchResult.Score = body.Score;
            matchResult.SubmittedAt = DateTime.UtcNow;
        }

        // Best-score-wins upsert. Look up the caller's existing row for the
        // (game, key) pair; replace it only when the new score is strictly
        // better, otherwise return the existing one untouched.
        var existing = await _db.Leaderboards
            .FirstOrDefaultAsync(l => l.GameId == gameId && l.LeaderboardKey == key && l.PlayerId == playerId, ct);

        if (existing is null)
        {
            var row = new LeaderboardEntry
            {
                GameId = gameId,
                LeaderboardKey = key,
                PlayerId = playerId.Value,
                Score = body.Score,
                EloRating = body.EloRating,
                MetadataJson = body.Metadata?.ToJsonString(),
            };
            _db.Leaderboards.Add(row);
            await _db.SaveChangesAsync(ct);
            return CreatedAtAction(nameof(Top), new { gameId, key }, new
            {
                playerId, gameId, key, score = body.Score,
                eloRating = body.EloRating, submittedAt = row.SubmittedAt,
                replaced = false,
            });
        }

        if (body.Score > existing.Score)
        {
            existing.Score = body.Score;
            existing.EloRating = body.EloRating ?? existing.EloRating;
            existing.MetadataJson = body.Metadata?.ToJsonString() ?? existing.MetadataJson;
            existing.SubmittedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
            return Ok(new
            {
                playerId, gameId, key, score = existing.Score,
                eloRating = existing.EloRating, submittedAt = existing.SubmittedAt,
                replaced = true,
            });
        }

        // Score wasn't an improvement — keep the existing row, tell the client.
        return Ok(new
        {
            playerId, gameId, key, score = existing.Score,
            eloRating = existing.EloRating, submittedAt = existing.SubmittedAt,
            replaced = false,
        });
    }
}

// =============================================================================
// FRIENDS / GUILDS — moved to dedicated controllers (see FriendsController.cs, GuildsController.cs).
// GROUPS / CHAT history — still scaffolded below.
// =============================================================================

/// <summary>
/// Transient party groups — short-lived, no roles beyond owner-vs-member.
/// Distinct from <c>Guild</c>: a party is "the people you're playing with
/// right now", not a long-term clan. The model is intentionally minimal:
/// owners invite (no acceptance step — accept-by-staying), members can
/// leave any time, and the group disbands when the owner deletes it.
/// </summary>
[ApiController]
[Route("api/arcade/v1/groups")]
[Authorize]
public class GroupsController : ControllerBase
{
    private readonly ArcadeDbContext _db;
    public GroupsController(ArcadeDbContext db) { _db = db; }

    /// <summary>List every party the caller currently belongs to.</summary>
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var playerId = User.GetPlayerId();
        if (playerId is null) return Problems.Unauthorized();

        var groups = await _db.PartyGroupMembers.AsNoTracking()
            .Where(m => m.PlayerId == playerId)
            .Join(_db.PartyGroups.AsNoTracking().Where(g => !g.IsDeleted),
                m => m.GroupId, g => g.Id,
                (m, g) => new { g.Id, g.Name, g.OwnerId, g.CreatedAt, JoinedAt = m.JoinedAt })
            .OrderByDescending(x => x.JoinedAt)
            .ToListAsync(ct);
        return Ok(groups);
    }

    public sealed record CreateGroupRequest(string? Name);

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateGroupRequest req, CancellationToken ct)
    {
        var playerId = User.GetPlayerId();
        if (playerId is null) return Problems.Unauthorized();

        var group = new PartyGroup
        {
            Name = string.IsNullOrWhiteSpace(req.Name) ? null : req.Name.Trim(),
            OwnerId = playerId.Value,
        };
        _db.PartyGroups.Add(group);
        // Owner auto-joins so List/Get always show them.
        _db.PartyGroupMembers.Add(new PartyGroupMember
        {
            GroupId = group.Id,
            PlayerId = playerId.Value,
        });
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(Get), new { id = group.Id },
            new { id = group.Id, group.Name, group.OwnerId });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var playerId = User.GetPlayerId();
        if (playerId is null) return Problems.Unauthorized();

        var group = await _db.PartyGroups.AsNoTracking()
            .FirstOrDefaultAsync(g => g.Id == id && !g.IsDeleted, ct);
        if (group is null) return Problems.NotFound("Party");

        // Only members can read group detail.
        var isMember = await _db.PartyGroupMembers.AsNoTracking()
            .AnyAsync(m => m.GroupId == id && m.PlayerId == playerId, ct);
        if (!isMember) return Problems.Forbidden("Not a member of this party.");

        var members = await _db.PartyGroupMembers.AsNoTracking()
            .Where(m => m.GroupId == id)
            .Join(_db.PlayerProfiles.AsNoTracking(),
                m => m.PlayerId, p => p.Id,
                (m, p) => new { p.Id, p.DisplayName, p.AvatarRef, m.JoinedAt })
            .OrderBy(x => x.JoinedAt)
            .ToListAsync(ct);

        return Ok(new
        {
            group.Id,
            group.Name,
            group.OwnerId,
            group.CreatedAt,
            members,
        });
    }

    public sealed record InviteRequest(Guid PlayerId);

    /// <summary>
    /// Add a player to the group. Only the owner may invite. The invitee
    /// becomes a member immediately (the transient-party model — no
    /// acceptance step; if they don't want to be in, they call Leave).
    /// </summary>
    [HttpPost("{id:guid}/invite")]
    public async Task<IActionResult> Invite(Guid id, [FromBody] InviteRequest req, CancellationToken ct)
    {
        var callerId = User.GetPlayerId();
        if (callerId is null) return Problems.Unauthorized();

        var group = await _db.PartyGroups.FirstOrDefaultAsync(g => g.Id == id && !g.IsDeleted, ct);
        if (group is null) return Problems.NotFound("Party");
        if (group.OwnerId != callerId) return Problems.Forbidden("Only the owner can invite.");

        // No-op if already in the party. Returns 200 with the existing membership
        // shape so the client can treat invite + already-member identically.
        var existing = await _db.PartyGroupMembers
            .FirstOrDefaultAsync(m => m.GroupId == id && m.PlayerId == req.PlayerId, ct);
        if (existing is not null)
            return Ok(new { groupId = id, playerId = req.PlayerId, joinedAt = existing.JoinedAt });

        // Confirm the invitee actually exists as a player.
        var invitee = await _db.PlayerProfiles.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == req.PlayerId, ct);
        if (invitee is null) return Problems.NotFound("Player");

        var member = new PartyGroupMember
        {
            GroupId = id,
            PlayerId = req.PlayerId,
            JoinedAt = DateTime.UtcNow,
        };
        _db.PartyGroupMembers.Add(member);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(Get), new { id }, new
        {
            groupId = id,
            playerId = req.PlayerId,
            joinedAt = member.JoinedAt,
        });
    }

    /// <summary>
    /// Leave a party. The owner cannot leave via this endpoint —
    /// they must <see cref="Disband"/> instead so the group state
    /// stays consistent (no ownerless rows).
    /// </summary>
    [HttpPost("{id:guid}/leave")]
    public async Task<IActionResult> Leave(Guid id, CancellationToken ct)
    {
        var playerId = User.GetPlayerId();
        if (playerId is null) return Problems.Unauthorized();

        var group = await _db.PartyGroups.AsNoTracking()
            .FirstOrDefaultAsync(g => g.Id == id && !g.IsDeleted, ct);
        if (group is null) return Problems.NotFound("Party");
        if (group.OwnerId == playerId)
            return Problems.Conflict("Owner can't leave — delete the party to disband.");

        var membership = await _db.PartyGroupMembers
            .FirstOrDefaultAsync(m => m.GroupId == id && m.PlayerId == playerId, ct);
        if (membership is null) return Problems.NotFound("Membership");

        _db.PartyGroupMembers.Remove(membership);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>Owner-only. Soft-deletes the party + drops every membership row.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Disband(Guid id, CancellationToken ct)
    {
        var playerId = User.GetPlayerId();
        if (playerId is null) return Problems.Unauthorized();

        var group = await _db.PartyGroups
            .Include(g => g.Members)
            .FirstOrDefaultAsync(g => g.Id == id && !g.IsDeleted, ct);
        if (group is null) return Problems.NotFound("Party");
        if (group.OwnerId != playerId) return Problems.Forbidden("Only the owner can disband the party.");

        // PartyGroupMember has no soft-delete fields, so remove its rows hard;
        // PartyGroup soft-deletes via ArcadeDbContext.SaveChanges override.
        _db.PartyGroupMembers.RemoveRange(group.Members);
        _db.PartyGroups.Remove(group);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}

[ApiController]
[Route("api/arcade/v1/chat")]
[Authorize]
public class ChatController : ControllerBase
{
    private readonly ArcadeDbContext _db;
    public ChatController(ArcadeDbContext db) { _db = db; }

    [HttpGet("{channel}/history")]
    public async Task<IActionResult> History(string channel, [FromQuery] DateTime? before, [FromQuery] int limit = 50, CancellationToken ct = default)
    {
        var playerId = User.GetPlayerId();
        if (playerId is null) return Problems.Unauthorized();
        if (limit < 1 || limit > 200) limit = 50;
        channel = Uri.UnescapeDataString(channel);

        // Membership gate — channel naming mirrors ChatHub:
        //   "general"            open to any authenticated caller
        //   "guild:{guid}"       caller must belong to that guild
        //   "friend:{lo}_{hi}"   caller's id must be one of the two endpoints
        //   "game:{guid}"        caller must own (have created) that room
        // Unknown channel shapes return 403 so future channel types don't
        // accidentally leak messages until they're explicitly gated.
        if (!await CanReadChannelAsync(channel, playerId.Value, ct))
            return Problems.Forbidden("Not a member of this channel.");

        var q = _db.ChatMessages.AsNoTracking()
            .Where(m => m.Channel == channel && !m.IsDeleted);
        if (before is not null) q = q.Where(m => m.SentAt < before);
        var rows = await q.OrderByDescending(m => m.SentAt).Take(limit)
            .Select(m => new { m.Id, m.SenderId, m.Body, m.SentAt })
            .ToListAsync(ct);
        return Ok(rows);
    }

    private async Task<bool> CanReadChannelAsync(string channel, Guid playerId, CancellationToken ct)
    {
        if (channel == "general") return true;

        if (channel.StartsWith("guild:", StringComparison.Ordinal))
        {
            var rest = channel["guild:".Length..];
            if (!Guid.TryParse(rest, out var guildId)) return false;
            return await _db.GuildMembers.AsNoTracking()
                .AnyAsync(m => m.GuildId == guildId && m.PlayerId == playerId, ct);
        }

        if (channel.StartsWith("friend:", StringComparison.Ordinal))
        {
            // Channel id is "{lo}_{hi}" — the two players' GUIDs canonicalised lo→hi.
            var rest = channel["friend:".Length..];
            var underscore = rest.IndexOf('_');
            if (underscore <= 0 || underscore >= rest.Length - 1) return false;
            if (!Guid.TryParse(rest[..underscore], out var lo)) return false;
            if (!Guid.TryParse(rest[(underscore + 1)..], out var hi)) return false;
            if (playerId != lo && playerId != hi) return false;
            return await _db.Friendships.AsNoTracking().AnyAsync(f =>
                f.Status == "accepted" &&
                ((f.PlayerAId == lo && f.PlayerBId == hi) ||
                 (f.PlayerAId == hi && f.PlayerBId == lo)), ct);
        }

        if (channel.StartsWith("game:", StringComparison.Ordinal))
        {
            var rest = channel["game:".Length..];
            if (!Guid.TryParse(rest, out var roomId)) return false;
            // RoomMember is the canonical roster — any player ever paired into
            // this room (current or past) can read its chat. Rows are kept
            // after LeftAt so post-match recap still resolves.
            return await _db.RoomMembers.AsNoTracking()
                .AnyAsync(m => m.RoomId == roomId && m.PlayerId == playerId, ct);
        }

        return false;
    }
}

// =============================================================================
// CHALLENGES — read-only scaffolding; cross-game progress tracking is its own worker.
// =============================================================================
[ApiController]
[Route("api/arcade/v1/challenges")]
public class ChallengesController : ControllerBase
{
    private readonly ArcadeDbContext _db;
    public ChallengesController(ArcadeDbContext db) { _db = db; }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> List([FromQuery] Guid? gameId, CancellationToken ct)
    {
        IQueryable<Challenge> q;
        if (gameId.HasValue)
        {
            // ScopeGamesJson is a JSON array of game GUIDs. SQL Server ships
            // OPENJSON (2016+), so we can match the requested gameId against
            // any element of the array directly — no substring hack, and the
            // parameter is bound rather than interpolated into the LIKE
            // pattern. Raw SQL bypasses the global !IsDeleted filter so we
            // inline IsDeleted = 0; the LINQ chain below composes as a
            // subquery for the OrderBy/Take.
            var needle = gameId.Value.ToString();
            q = _db.Challenges.FromSqlInterpolated($@"
                SELECT * FROM [arcade].[Challenges]
                WHERE [IsDeleted] = 0 AND EXISTS (
                    SELECT 1 FROM OPENJSON([ScopeGamesJson])
                    WHERE [value] = {needle}
                )");
        }
        else
        {
            q = _db.Challenges;
        }

        var rows = await q.AsNoTracking()
            .OrderByDescending(c => c.CreatedAt)
            .Take(100)
            .ToListAsync(ct);
        return Ok(rows);
    }

    /// <summary>
    /// The caller's current progress against the named challenge envelope.
    /// 404 when the challenge is unknown; 200 with a "not_started" body
    /// when the challenge exists but the caller hasn't begun.
    /// </summary>
    [HttpGet("{envelopeId}/progress")]
    [Authorize]
    public async Task<IActionResult> Progress(string envelopeId, CancellationToken ct)
    {
        var playerId = User.GetPlayerId();
        if (playerId is null) return Problems.Unauthorized();

        var challenge = await _db.Challenges.AsNoTracking()
            .Where(c => c.EnvelopeId == envelopeId)
            .Select(c => new { c.Id, c.EnvelopeId, c.Name, c.ExpiresAt })
            .FirstOrDefaultAsync(ct);
        if (challenge is null) return Problems.NotFound("Challenge");

        var progress = await _db.ChallengeProgress.AsNoTracking()
            .FirstOrDefaultAsync(p => p.PlayerId == playerId && p.ChallengeId == challenge.Id, ct);

        if (progress is null)
        {
            return Ok(new
            {
                challenge.EnvelopeId,
                challenge.Name,
                state = "not_started",
                stepProgress = (System.Text.Json.Nodes.JsonNode?)null,
                completedAt = (DateTime?)null,
                updatedAt = (DateTime?)null,
            });
        }

        return Ok(new
        {
            challenge.EnvelopeId,
            challenge.Name,
            state = progress.CompletedAt != null ? "completed" : "in_progress",
            stepProgress = System.Text.Json.Nodes.JsonNode.Parse(progress.StepProgressJson),
            completedAt = progress.CompletedAt,
            updatedAt = progress.UpdatedAt,
        });
    }
}

// =============================================================================
// TELEMETRY — persists submitted events with a per-(player, kind) rate limit.
// =============================================================================
[ApiController]
[Route("api/arcade/v1/telemetry")]
[Authorize]
public class TelemetryController : ControllerBase
{
    private readonly ArcadeDbContext _db;
    private readonly TelemetryRateLimiter _limiter;

    public TelemetryController(ArcadeDbContext db, TelemetryRateLimiter limiter)
    {
        _db = db;
        _limiter = limiter;
    }

    public sealed record EventRequest(string Kind, System.Text.Json.Nodes.JsonNode Payload);

    /// <summary>
    /// Record one telemetry event. The payload is opaque JSON; the Kind
    /// names the shape and is used by the rate limiter. Accepts up to
    /// <c>TelemetryRateLimiter.WindowMaxEvents</c> per minute per
    /// (player, kind); over that returns 429.
    /// </summary>
    [HttpPost("event")]
    public async Task<IActionResult> Event([FromBody] EventRequest req, CancellationToken ct)
    {
        var playerId = User.GetPlayerId();
        if (playerId is null) return Problems.Unauthorized();

        if (string.IsNullOrWhiteSpace(req.Kind))
            return Problems.Validation("kind", "kind is required.");
        var kind = req.Kind.Trim();
        if (kind.Length > 64)
            return Problems.Validation("kind", "kind must be ≤64 chars.");

        if (!_limiter.TryAccept(playerId.Value, kind, DateTime.UtcNow))
        {
            // 429 Too Many Requests — keep the shape consistent with the
            // other ProblemError responses so clients have one code path.
            return new ObjectResult(new ProblemBody(new ProblemError(
                "rate_limited",
                $"Too many '{kind}' events in the last minute (max {TelemetryRateLimiter.WindowMaxEvents}).")))
            { StatusCode = 429 };
        }

        _db.TelemetryEvents.Add(new TelemetryEvent
        {
            PlayerId = playerId.Value,
            Kind = kind,
            PayloadJson = req.Payload.ToJsonString(),
        });
        await _db.SaveChangesAsync(ct);
        return Accepted();
    }
}
