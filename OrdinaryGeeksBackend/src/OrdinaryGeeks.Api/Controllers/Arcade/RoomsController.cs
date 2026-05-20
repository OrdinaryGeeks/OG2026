using OrdinaryGeeks.Arcade.Dtos;
using OrdinaryGeeks.Arcade.Auth;
using OrdinaryGeeks.Arcade.Options;
using OrdinaryGeeks.Arcade.Helpers;
using OrdinaryGeeks.Arcade.Domain.Entities;
using OrdinaryGeeks.Shared.Auth;
using OrdinaryGeeks.Arcade.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace OrdinaryGeeks.Api.Controllers.Arcade;

/// <summary>
/// Multiplayer rooms. Mirrors rest-api.md §6.
///
/// Lifecycle:
///   1. POST /rooms — caller becomes the host, gets a RoomConnection
///      (wsUrl + short-lived hub token).
///   2. GET /rooms?gameId=... — discovery; lists open rooms.
///   3. POST /rooms/{id}/join — non-host caller joins; gets their own RoomConnection.
///   4. The actual gameplay happens over the WebSocket; the API isn't involved.
///   5. POST /rooms/{id}/leave — explicitly clean up. (Disconnecting also works.)
///
/// Storage: <c>arcade.Rooms</c> holds metadata. The GameServer process owns
/// the live actor and the in-memory world; the DB row's
/// <c>WorldStateJson</c> is a periodic best-effort persistence.
/// </summary>
[ApiController]
[Route("api/arcade/v1/rooms")]
[Authorize]
public class RoomsController : ControllerBase
{
    private readonly ArcadeDbContext _db;
    private readonly ITokenIssuer _tokens;
    private readonly GameServerOptions _gameServer;

    public RoomsController(ArcadeDbContext db, ITokenIssuer tokens, IOptions<GameServerOptions> gameServer)
    {
        _db = db;
        _tokens = tokens;
        _gameServer = gameServer.Value;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<RoomSummary>>> List(
        [FromQuery] string? gameId, [FromQuery] string state = "open", CancellationToken ct = default)
    {
        // Resolve game slug (from query) to Guid for the Rooms.GameId column.
        Guid? gameGuid = null;
        if (!string.IsNullOrEmpty(gameId))
        {
            gameGuid = await _db.Games.AsNoTracking()
                .Where(g => g.Slug == gameId)
                .Select(g => (Guid?)g.Id)
                .FirstOrDefaultAsync(ct);
            if (gameGuid is null) return Ok(Array.Empty<RoomSummary>());
        }

        var rows = await _db.Rooms.AsNoTracking()
            .Where(r => r.State == state)
            .Where(r => gameGuid == null || r.GameId == gameGuid)
            .OrderByDescending(r => r.CreatedAt)
            .Take(100)
            .Join(_db.Games.AsNoTracking(),
                r => r.GameId, g => g.Id,
                (r, g) => new { r.Id, GameSlug = g.Slug, r.Mode, r.MaxPlayers, r.IsRanked, r.CreatedAt })
            .ToListAsync(ct);

        // We don't track playersCount in the DB (the GameServer owns connection state).
        // Reporting 0 is honest until a metrics endpoint surfaces it.
        return Ok(rows.Select(r => new RoomSummary(
            r.Id, r.GameSlug, r.Mode, PlayersCount: 0, r.MaxPlayers, r.IsRanked, r.CreatedAt)));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<RoomSummary>> Get(Guid id, CancellationToken ct)
    {
        var row = await _db.Rooms.AsNoTracking()
            .Where(r => r.Id == id)
            .Join(_db.Games.AsNoTracking(),
                r => r.GameId, g => g.Id,
                (r, g) => new { r.Id, GameSlug = g.Slug, r.Mode, r.MaxPlayers, r.IsRanked, r.CreatedAt })
            .FirstOrDefaultAsync(ct);
        if (row is null) return Problems.NotFound("Room");
        return Ok(new RoomSummary(row.Id, row.GameSlug, row.Mode, 0, row.MaxPlayers, row.IsRanked, row.CreatedAt));
    }

    [HttpPost]
    public async Task<ActionResult<RoomConnection>> Create([FromBody] RoomCreateRequest body, CancellationToken ct)
    {
        Guid me = User.GetPlayerId() ?? Guid.Empty;
        if (me == Guid.Empty) return Problems.Unauthorized();
        if (string.IsNullOrWhiteSpace(body.GameId)) return Problems.Validation("gameId", "Required.");
        if (string.IsNullOrWhiteSpace(body.Mode)) return Problems.Validation("mode", "Required.");
        if (body.MaxPlayers is < 1 or > 32) return Problems.Validation("maxPlayers", "Must be 1..32.");

        var game = await _db.Games.AsNoTracking()
            .FirstOrDefaultAsync(g => g.Slug == body.GameId, ct);
        if (game is null) return Problems.NotFound("Game");

        var room = new Room
        {
            GameId = game.Id,
            Mode = body.Mode,
            MaxPlayers = body.MaxPlayers,
            IsRanked = body.IsRanked,
            HostPlayerId = me,
            State = "open",
        };
        _db.Rooms.Add(room);
        // The host is the first roster member. Subsequent /join calls add more.
        _db.RoomMembers.Add(new RoomMember { RoomId = room.Id, PlayerId = me });
        await _db.SaveChangesAsync(ct);

        return Ok(BuildConnection(room.Id, me));
    }

    [HttpPost("{id:guid}/join")]
    public async Task<ActionResult<RoomConnection>> Join(Guid id, CancellationToken ct)
    {
        Guid me = User.GetPlayerId() ?? Guid.Empty;
        if (me == Guid.Empty) return Problems.Unauthorized();

        var room = await _db.Rooms.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, ct);
        if (room is null) return Problems.NotFound("Room");
        if (room.State != "open") return Problems.Conflict($"Room is {room.State}.");

        // Roster: idempotent upsert. If the player already has a row (perhaps
        // they previously left and are re-joining), we clear LeftAt and bump
        // JoinedAt rather than inserting a duplicate (the composite PK would
        // reject that anyway).
        var existing = await _db.RoomMembers
            .FirstOrDefaultAsync(m => m.RoomId == id && m.PlayerId == me, ct);
        if (existing is null)
        {
            _db.RoomMembers.Add(new RoomMember { RoomId = id, PlayerId = me });
        }
        else if (existing.LeftAt is not null)
        {
            existing.LeftAt = null;
            existing.JoinedAt = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync(ct);

        return Ok(BuildConnection(room.Id, me));
    }

    [HttpPost("{id:guid}/leave")]
    public async Task<IActionResult> Leave(Guid id, CancellationToken ct)
    {
        Guid me = User.GetPlayerId() ?? Guid.Empty;
        if (me == Guid.Empty) return Problems.Unauthorized();

        var room = await _db.Rooms.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (room is null) return Problems.NotFound("Room");

        // Roster: mark this player as having left (keep the row for history —
        // leaderboard-submit needs "was this player ever in this room?").
        var membership = await _db.RoomMembers
            .FirstOrDefaultAsync(m => m.RoomId == id && m.PlayerId == me, ct);
        if (membership is not null && membership.LeftAt is null)
        {
            membership.LeftAt = DateTime.UtcNow;
        }

        // If the host explicitly leaves, we mark the room closed. Other players
        // can still finish out their session via WS but no new joins land.
        // (The GameServer keeps the actor alive until the last connection drops.)
        if (room.HostPlayerId == me && room.State == "open")
        {
            room.State = "closed";
            room.ClosedAt = DateTime.UtcNow;
        }

        if (_db.ChangeTracker.HasChanges()) await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------
    private RoomConnection BuildConnection(Guid roomId, Guid playerId)
    {
        var (token, expiresAt) = _tokens.IssueRoomToken(playerId, roomId);
        var url = $"{_gameServer.WsBaseUrl}/ws/room/{roomId}?access_token={Uri.EscapeDataString(token)}";
        return new RoomConnection(roomId, url, token, expiresAt);
    }
}
