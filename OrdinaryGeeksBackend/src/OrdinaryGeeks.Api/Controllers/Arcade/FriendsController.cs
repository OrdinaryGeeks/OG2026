using OrdinaryGeeks.Arcade.Dtos;
using OrdinaryGeeks.Arcade.Services;
using OrdinaryGeeks.Arcade.Helpers;
using OrdinaryGeeks.Arcade.Domain.Entities;
using OrdinaryGeeks.Arcade.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace OrdinaryGeeks.Api.Controllers.Arcade;

/// <summary>
/// Friends. Mirrors rest-api.md §11.
///
/// Storage invariant: a friendship row is canonicalized so PlayerAId &lt; PlayerBId.
/// The two players are symmetric — neither A nor B is privileged. <see cref="Friendship.InitiatorId"/>
/// records who sent the request, which is what drives "pending-incoming" vs
/// "pending-outgoing" labels.
///
/// Status transitions:
///   * (no row)   --request-->  pending      (set InitiatorId = caller)
///   * pending    --accept-->   accepted
///   * pending    --decline-->  (row soft-deleted)
///   * accepted   --remove-->   (row soft-deleted, either side)
///   * any        --block-->    blocked      (InitiatorId reset to blocker)
///   * blocked    --remove-->   only the blocker can clear; soft-deletes the row
/// </summary>
[ApiController]
[Route("api/arcade/v1/friends")]
[Authorize]
public class FriendsController : ControllerBase
{
    private readonly ArcadeDbContext _db;
    private readonly SocialEventDispatcher _events;

    public FriendsController(ArcadeDbContext db, SocialEventDispatcher events)
    {
        _db = db;
        _events = events;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<FriendDto>>> List(CancellationToken ct)
    {
        Guid me = User.GetPlayerId() ?? Guid.Empty;
        if (me == Guid.Empty) return Problems.Unauthorized();

        // Pull every row where caller is one of the two parties. Project to
        // a caller-relative status string in-memory so the SQL stays simple.
        var rows = await _db.Friendships
            .AsNoTracking()
            .Where(f => f.PlayerAId == me || f.PlayerBId == me)
            .Join(_db.PlayerProfiles.AsNoTracking(),
                f => f.PlayerAId == me ? f.PlayerBId : f.PlayerAId,
                p => p.Id,
                (f, p) => new { f, p })
            .ToListAsync(ct);

        var dtos = rows.Select(x => new FriendDto(
            x.p.Id,
            x.p.DisplayName,
            CallerRelativeStatus(x.f, me),
            x.f.UpdatedAt
        )).ToList();
        return Ok(dtos);
    }

    // Renamed from `Request` so it no longer shadows ControllerBase.Request
    // (the HttpRequest property). The route literal "request" preserves the
    // wire contract; only the C# method name changed.
    [HttpPost("request")]
    public async Task<IActionResult> SendRequest([FromBody] FriendRequestBody body, CancellationToken ct)
    {
        Guid me = User.GetPlayerId() ?? Guid.Empty;
        if (me == Guid.Empty) return Problems.Unauthorized();
        if (body.TargetPlayerId == Guid.Empty) return Problems.Validation("targetPlayerId", "Required.");
        if (body.TargetPlayerId == me) return Problems.Validation("targetPlayerId", "Cannot friend yourself.");

        // Verify the target exists. Without this check the foreign-key constraint
        // would catch it, but we'd rather return a clean 404.
        bool targetExists = await _db.PlayerProfiles.AsNoTracking()
            .AnyAsync(p => p.Id == body.TargetPlayerId, ct);
        if (!targetExists) return Problems.NotFound("Player");

        var (a, b) = Friendship.Canonicalize(me, body.TargetPlayerId);
        var existing = await _db.Friendships
            .FirstOrDefaultAsync(f => f.PlayerAId == a && f.PlayerBId == b, ct);

        if (existing is not null)
        {
            switch (existing.Status)
            {
                case "accepted":
                    return Problems.Conflict("Already friends.");
                case "blocked":
                    // Don't reveal which side did the blocking.
                    return Problems.Forbidden("Cannot send a friend request right now.");
                case "pending":
                    if (existing.InitiatorId == me)
                        return Problems.Conflict("Friend request already pending.");
                    // The other side already requested — auto-accept symmetrically.
                    existing.Status = "accepted";
                    await _db.SaveChangesAsync(ct);
                    await _events.ToPlayerAsync(body.TargetPlayerId, "friend.accepted", actorId: me, subjectId: body.TargetPlayerId, payload: null!);
                    return NoContent();
            }
        }

        var fr = new Friendship
        {
            PlayerAId = a,
            PlayerBId = b,
            Status = "pending",
            InitiatorId = me
        };
        _db.Friendships.Add(fr);
        await _db.SaveChangesAsync(ct);

        await _events.ToPlayerAsync(body.TargetPlayerId, "friend.request", actorId: me, subjectId: body.TargetPlayerId, payload: null!);
        return NoContent();
    }

    [HttpPost("{playerId:guid}/accept")]
    public async Task<IActionResult> Accept(Guid playerId, CancellationToken ct)
    {
        Guid me = User.GetPlayerId() ?? Guid.Empty;
        if (me == Guid.Empty) return Problems.Unauthorized();

        var fr = await LoadPair(me, playerId, ct);
        if (fr is null) return Problems.NotFound("Friendship");
        if (fr.Status != "pending") return Problems.Conflict("No pending request to accept.");
        if (fr.InitiatorId == me) return Problems.Conflict("Cannot accept your own request.");

        fr.Status = "accepted";
        await _db.SaveChangesAsync(ct);

        await _events.ToPlayerAsync(playerId, "friend.accepted", actorId: me, subjectId: playerId, payload: null!);
        return NoContent();
    }

    [HttpPost("{playerId:guid}/decline")]
    public async Task<IActionResult> Decline(Guid playerId, CancellationToken ct)
    {
        Guid me = User.GetPlayerId() ?? Guid.Empty;
        if (me == Guid.Empty) return Problems.Unauthorized();

        var fr = await LoadPair(me, playerId, ct);
        if (fr is null) return Problems.NotFound("Friendship");
        if (fr.Status != "pending") return Problems.Conflict("No pending request to decline.");
        if (fr.InitiatorId == me) return Problems.Conflict("Cannot decline your own request — use remove instead.");

        // Friendship is marked IAlwaysHardDelete, so Remove() actually hard-deletes.
        // We must hard-delete (not soft) because the composite PK would block
        // the same pair from being inserted again.
        _db.Friendships.Remove(fr);
        await _db.SaveChangesAsync(ct);
        // No event to the requester — declined requests are deliberately silent.
        return NoContent();
    }

    [HttpDelete("{playerId:guid}")]
    public async Task<IActionResult> Remove(Guid playerId, CancellationToken ct)
    {
        Guid me = User.GetPlayerId() ?? Guid.Empty;
        if (me == Guid.Empty) return Problems.Unauthorized();

        var fr = await LoadPair(me, playerId, ct);
        if (fr is null) return Problems.NotFound("Friendship");

        // Blocked rows can only be cleared by the blocker.
        if (fr.Status == "blocked" && fr.InitiatorId != me)
            return Problems.Forbidden("Cannot remove a friendship blocked by the other party.");

        // Friendship hard-deletes (see IAlwaysHardDelete on the entity).
        _db.Friendships.Remove(fr);
        await _db.SaveChangesAsync(ct);

        // Tell the other party they've been removed (only meaningful if they
        // were accepted; for pending-outgoing it's "you withdrew"). Either way,
        // their UI should refresh.
        await _events.ToPlayerAsync(playerId, "friend.removed", actorId: me, subjectId: playerId, payload: null!);
        return NoContent();
    }

    [HttpPost("{playerId:guid}/block")]
    public async Task<IActionResult> Block(Guid playerId, CancellationToken ct)
    {
        Guid me = User.GetPlayerId() ?? Guid.Empty;
        if (me == Guid.Empty) return Problems.Unauthorized();
        if (playerId == me) return Problems.Validation("playerId", "Cannot block yourself.");

        bool targetExists = await _db.PlayerProfiles.AsNoTracking()
            .AnyAsync(p => p.Id == playerId, ct);
        if (!targetExists) return Problems.NotFound("Player");

        var (a, b) = Friendship.Canonicalize(me, playerId);
        var fr = await _db.Friendships.FirstOrDefaultAsync(f => f.PlayerAId == a && f.PlayerBId == b, ct);

        if (fr is null)
        {
            fr = new Friendship { PlayerAId = a, PlayerBId = b, Status = "blocked", InitiatorId = me };
            _db.Friendships.Add(fr);
        }
        else if (fr.Status == "blocked" && fr.InitiatorId != me)
        {
            // The other side has already blocked us. Don't let us silently
            // claim the block (which would let us clear it later, invalidating
            // their original intent). Functionally, we're already in a
            // blocked state — return success without touching the row.
            return NoContent();
        }
        else
        {
            fr.Status = "blocked";
            fr.InitiatorId = me;       // the blocker
        }
        await _db.SaveChangesAsync(ct);

        // Tell the blocked party their friendship state changed. We deliberately
        // send "friend.removed" rather than "friend.blocked" — telling someone
        // they've been blocked is hostile UX. Their list refreshes; the row
        // disappears for them. Their own block-attempt later would learn that
        // a row exists.
        await _events.ToPlayerAsync(playerId, "friend.removed", actorId: me, subjectId: playerId, payload: null!);
        return NoContent();
    }

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    /// <summary>Loads a friendship row for caller + other (canonicalized lookup), or null.</summary>
    private Task<Friendship?> LoadPair(Guid me, Guid other, CancellationToken ct)
    {
        var (a, b) = Friendship.Canonicalize(me, other);
        return _db.Friendships.FirstOrDefaultAsync(f => f.PlayerAId == a && f.PlayerBId == b, ct);
    }

    /// <summary>Computes the caller-relative status label for a friendship row.</summary>
    private static string CallerRelativeStatus(Friendship f, Guid me)
    {
        return f.Status switch
        {
            "accepted" => "accepted",
            "pending" => f.InitiatorId == me ? "pending-outgoing" : "pending-incoming",
            "blocked" => f.InitiatorId == me ? "blocked-by-me" : "blocked-by-them",
            _ => f.Status
        };
    }
}
