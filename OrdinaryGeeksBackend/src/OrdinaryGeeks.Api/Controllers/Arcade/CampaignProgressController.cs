using System.Text.Json.Nodes;
using OrdinaryGeeks.Arcade.Events;
using OrdinaryGeeks.Arcade.Helpers;
using OrdinaryGeeks.Arcade.Domain.Entities;
using OrdinaryGeeks.Arcade.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace OrdinaryGeeks.Api.Controllers.Arcade;

/// <summary>
/// Per-player campaign progression for a specific game.
///
/// <para>
/// Endpoints:
/// <list type="bullet">
///   <item><c>POST /start</c>: enroll the player in a campaign. Inserts the
///   first chapter as the current progress row. If the campaign has only
///   one chapter, the row is marked complete immediately.</item>
///   <item><c>GET ?gameId={id}&amp;roomId={id}</c>: list campaigns the
///   player is currently in (one row per campaign — the latest chapter).</item>
///   <item><c>GET /{campaignId}?gameId={id}&amp;roomId={id}</c>: the full
///   chapter history for one campaign — useful for showing a chapter index
///   in-game with which chapters are seen.</item>
///   <item><c>POST /{campaignId}/acknowledge</c>: mark the latest chapter
///   as seen by the player (UI sets this after the narrative is shown).</item>
///   <item><c>DELETE /{campaignId}?gameId={id}&amp;roomId={id}</c>: abandon
///   the campaign — removes all chapter rows for this player.</item>
/// </list>
/// </para>
///
/// <para>
/// Chapter advancement happens out-of-band via the event bus
/// (see <see cref="CampaignTriggerEvaluator"/>). These endpoints don't
/// advance chapters directly.
/// </para>
/// </summary>
[ApiController]
[Route("api/arcade/v1/campaigns/progress")]
[Authorize]
public sealed class CampaignProgressController : ControllerBase
{
    private readonly ArcadeDbContext _db;

    public CampaignProgressController(ArcadeDbContext db)
    {
        _db = db;
    }

    public sealed record StartRequest(Guid GameId, string CampaignId, Guid? RoomId);

    [HttpPost("start")]
    public async Task<IActionResult> Start([FromBody] StartRequest req, CancellationToken ct)
    {
        var playerId = User.GetPlayerId() ?? Guid.Empty;
        if (playerId == Guid.Empty) return Problems.Unauthorized();
        if (req.GameId == Guid.Empty) return Problems.Validation("gameId", "Required.");
        if (string.IsNullOrWhiteSpace(req.CampaignId)) return Problems.Validation("campaignId", "Required.");

        var def = await _db.DataFiles.AsNoTracking()
            .FirstOrDefaultAsync(df => df.GameId == req.GameId
                                    && df.Kind == "CampaignDefinition"
                                    && df.EnvelopeId == req.CampaignId, ct);
        if (def is null) return Problems.NotFound("CampaignDefinition");

        var chapters = CampaignTriggerEvaluator.ExtractChapters(def.PayloadJson);
        if (chapters is null || chapters.Count == 0)
        {
            return Problems.Validation("campaign", "Campaign has no chapters.");
        }
        var firstChapterId = chapters[0]["id"]?.GetValue<string>();
        if (string.IsNullOrEmpty(firstChapterId))
        {
            return Problems.Validation("campaign", "Campaign's first chapter has no id.");
        }

        // Idempotency: if any progress row already exists for this player +
        // campaign + room, return the latest without inserting.
        var existing = await _db.CampaignProgress
            .Where(cp => cp.PlayerId == playerId
                      && cp.GameId == req.GameId
                      && cp.CampaignId == req.CampaignId
                      && cp.RoomId == req.RoomId)
            .OrderByDescending(cp => cp.UpdatedAt)
            .FirstOrDefaultAsync(ct);
        if (existing is not null)
        {
            return Ok(Project(existing));
        }

        var now = DateTime.UtcNow;
        var row = new CampaignProgress
        {
            PlayerId = playerId,
            GameId = req.GameId,
            CampaignId = req.CampaignId,
            ChapterId = firstChapterId,
            RoomId = req.RoomId,
            SeenByPlayer = false,
            UpdatedAt = now,
            // Single-chapter campaigns are immediately complete.
            CompletedAt = chapters.Count == 1 ? now : null,
        };
        _db.CampaignProgress.Add(row);
        await _db.SaveChangesAsync(ct);

        return Created(
            $"/api/v1/campaigns/progress/{req.CampaignId}?gameId={req.GameId}",
            Project(row));
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] Guid gameId, [FromQuery] Guid? roomId, CancellationToken ct)
    {
        var playerId = User.GetPlayerId() ?? Guid.Empty;
        if (playerId == Guid.Empty) return Problems.Unauthorized();
        if (gameId == Guid.Empty) return Problems.Validation("gameId", "Required.");

        // Latest row per campaign — the player's "current chapter" view.
        var rows = await _db.CampaignProgress.AsNoTracking()
            .Where(cp => cp.PlayerId == playerId && cp.GameId == gameId && cp.RoomId == roomId)
            .ToListAsync(ct);

        var latestPerCampaign = rows
            .GroupBy(cp => cp.CampaignId)
            .Select(g => g.OrderByDescending(cp => cp.UpdatedAt).First())
            .OrderByDescending(cp => cp.UpdatedAt)
            .ToList();

        return Ok(latestPerCampaign.Select(Project));
    }

    [HttpGet("{campaignId}")]
    public async Task<IActionResult> Get(string campaignId,
        [FromQuery] Guid gameId, [FromQuery] Guid? roomId, CancellationToken ct)
    {
        var playerId = User.GetPlayerId() ?? Guid.Empty;
        if (playerId == Guid.Empty) return Problems.Unauthorized();
        if (gameId == Guid.Empty) return Problems.Validation("gameId", "Required.");
        if (string.IsNullOrWhiteSpace(campaignId)) return Problems.Validation("campaignId", "Required.");

        var rows = await _db.CampaignProgress.AsNoTracking()
            .Where(cp => cp.PlayerId == playerId
                      && cp.GameId == gameId
                      && cp.CampaignId == campaignId
                      && cp.RoomId == roomId)
            .OrderBy(cp => cp.UpdatedAt)
            .ToListAsync(ct);
        if (rows.Count == 0) return Problems.NotFound("CampaignProgress");

        return Ok(new
        {
            campaignId,
            chapters = rows.Select(Project),
        });
    }

    [HttpPost("{campaignId}/acknowledge")]
    public async Task<IActionResult> Acknowledge(string campaignId,
        [FromQuery] Guid gameId, [FromQuery] Guid? roomId, CancellationToken ct)
    {
        var playerId = User.GetPlayerId() ?? Guid.Empty;
        if (playerId == Guid.Empty) return Problems.Unauthorized();
        if (gameId == Guid.Empty) return Problems.Validation("gameId", "Required.");
        if (string.IsNullOrWhiteSpace(campaignId)) return Problems.Validation("campaignId", "Required.");

        var latest = await _db.CampaignProgress
            .Where(cp => cp.PlayerId == playerId
                      && cp.GameId == gameId
                      && cp.CampaignId == campaignId
                      && cp.RoomId == roomId)
            .OrderByDescending(cp => cp.UpdatedAt)
            .FirstOrDefaultAsync(ct);
        if (latest is null) return Problems.NotFound("CampaignProgress");

        if (!latest.SeenByPlayer)
        {
            latest.SeenByPlayer = true;
            latest.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
        }
        return Ok(Project(latest));
    }

    [HttpDelete("{campaignId}")]
    public async Task<IActionResult> Abandon(string campaignId,
        [FromQuery] Guid gameId, [FromQuery] Guid? roomId, CancellationToken ct)
    {
        var playerId = User.GetPlayerId() ?? Guid.Empty;
        if (playerId == Guid.Empty) return Problems.Unauthorized();
        if (gameId == Guid.Empty) return Problems.Validation("gameId", "Required.");

        var rows = await _db.CampaignProgress
            .Where(cp => cp.PlayerId == playerId
                      && cp.GameId == gameId
                      && cp.CampaignId == campaignId
                      && cp.RoomId == roomId)
            .ToListAsync(ct);
        if (rows.Count == 0) return Problems.NotFound("CampaignProgress");

        _db.CampaignProgress.RemoveRange(rows);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private static object Project(CampaignProgress cp) => new
    {
        cp.Id,
        cp.CampaignId,
        cp.ChapterId,
        cp.RoomId,
        cp.SeenByPlayer,
        cp.CompletedAt,
        cp.UpdatedAt,
    };
}
