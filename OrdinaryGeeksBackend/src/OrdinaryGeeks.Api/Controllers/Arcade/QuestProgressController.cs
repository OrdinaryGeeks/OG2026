using OrdinaryGeeks.Arcade.Events;
using OrdinaryGeeks.Arcade.Helpers;
using OrdinaryGeeks.Arcade.Domain.Entities;
using OrdinaryGeeks.Arcade.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace OrdinaryGeeks.Api.Controllers.Arcade;

/// <summary>
/// Per-player quest progress for a specific game.
///
/// <para>
/// Endpoints:
/// <list type="bullet">
///   <item><c>POST /start</c>: register a new quest for the current player.
///   Loads the QuestDefinition envelope, initializes step state, persists.</item>
///   <item><c>GET ?gameId={id}</c>: list this player's progress for a game.</item>
///   <item><c>GET /{questId}?gameId={id}</c>: fetch a single quest's progress.</item>
///   <item><c>DELETE /{questId}?gameId={id}</c>: abandon a quest (deletes the
///   progress row). The player can re-start to begin again from step 0.</item>
/// </list>
/// </para>
///
/// <para>
/// Progress advancement happens out-of-band via the event bus
/// (see <see cref="QuestProgressEvaluator"/>). These endpoints don't mutate
/// step state directly.
/// </para>
/// </summary>
[ApiController]
[Route("api/arcade/v1/quests/progress")]
[Authorize]
public sealed class QuestProgressController : ControllerBase
{
    private readonly ArcadeDbContext _db;

    public QuestProgressController(ArcadeDbContext db)
    {
        _db = db;
    }

    public sealed record StartRequest(Guid GameId, string QuestId, Guid? RoomId);

    [HttpPost("start")]
    public async Task<IActionResult> Start([FromBody] StartRequest req, CancellationToken ct)
    {
        var playerId = User.GetPlayerId() ?? Guid.Empty;
        if (playerId == Guid.Empty) return Problems.Unauthorized();
        if (req.GameId == Guid.Empty) return Problems.Validation("gameId", "Required.");
        if (string.IsNullOrWhiteSpace(req.QuestId)) return Problems.Validation("questId", "Required.");

        var def = await _db.DataFiles.AsNoTracking()
            .FirstOrDefaultAsync(df => df.GameId == req.GameId
                                    && df.Kind == "QuestDefinition"
                                    && df.EnvelopeId == req.QuestId, ct);
        if (def is null) return Problems.NotFound("QuestDefinition");

        // Idempotency: if progress already exists (singleplayer or this same
        // room), return it without re-initializing.
        var existing = await _db.QuestProgress
            .FirstOrDefaultAsync(qp => qp.PlayerId == playerId
                                    && qp.GameId == req.GameId
                                    && qp.QuestId == req.QuestId
                                    && qp.RoomId == req.RoomId, ct);
        if (existing is not null)
        {
            return Ok(Project(existing));
        }

        var row = new QuestProgress
        {
            PlayerId = playerId,
            GameId = req.GameId,
            QuestId = req.QuestId,
            RoomId = req.RoomId,
            StepProgressJson = QuestStarter.Initialize(def.PayloadJson),
        };
        _db.QuestProgress.Add(row);
        await _db.SaveChangesAsync(ct);

        return Created($"/api/v1/quests/progress/{req.QuestId}?gameId={req.GameId}", Project(row));
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] Guid gameId, [FromQuery] Guid? roomId, CancellationToken ct)
    {
        var playerId = User.GetPlayerId() ?? Guid.Empty;
        if (playerId == Guid.Empty) return Problems.Unauthorized();
        if (gameId == Guid.Empty) return Problems.Validation("gameId", "Required.");

        var rows = await _db.QuestProgress.AsNoTracking()
            .Where(qp => qp.PlayerId == playerId && qp.GameId == gameId && qp.RoomId == roomId)
            .OrderByDescending(qp => qp.UpdatedAt)
            .ToListAsync(ct);
        return Ok(rows.Select(Project));
    }

    [HttpGet("{questId}")]
    public async Task<IActionResult> Get(string questId, [FromQuery] Guid gameId, [FromQuery] Guid? roomId, CancellationToken ct)
    {
        var playerId = User.GetPlayerId() ?? Guid.Empty;
        if (playerId == Guid.Empty) return Problems.Unauthorized();
        if (gameId == Guid.Empty) return Problems.Validation("gameId", "Required.");
        if (string.IsNullOrWhiteSpace(questId)) return Problems.Validation("questId", "Required.");

        var row = await _db.QuestProgress.AsNoTracking()
            .FirstOrDefaultAsync(qp => qp.PlayerId == playerId
                                    && qp.GameId == gameId
                                    && qp.QuestId == questId
                                    && qp.RoomId == roomId, ct);
        if (row is null) return Problems.NotFound("QuestProgress");
        return Ok(Project(row));
    }

    [HttpDelete("{questId}")]
    public async Task<IActionResult> Abandon(string questId, [FromQuery] Guid gameId, [FromQuery] Guid? roomId, CancellationToken ct)
    {
        var playerId = User.GetPlayerId() ?? Guid.Empty;
        if (playerId == Guid.Empty) return Problems.Unauthorized();
        if (gameId == Guid.Empty) return Problems.Validation("gameId", "Required.");

        var row = await _db.QuestProgress
            .FirstOrDefaultAsync(qp => qp.PlayerId == playerId
                                    && qp.GameId == gameId
                                    && qp.QuestId == questId
                                    && qp.RoomId == roomId, ct);
        if (row is null) return Problems.NotFound("QuestProgress");

        _db.QuestProgress.Remove(row);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private static object Project(QuestProgress qp) => new
    {
        qp.Id,
        qp.QuestId,
        qp.RoomId,
        qp.StartedAt,
        qp.CompletedAt,
        qp.UpdatedAt,
        steps = System.Text.Json.Nodes.JsonNode.Parse(qp.StepProgressJson),
    };
}
