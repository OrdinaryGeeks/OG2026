using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Shared.Auth;
using OrdinaryGeeks.ShuffleUp.Dtos;
using OrdinaryGeeks.ShuffleUp.Engine.GinRummy;
using OrdinaryGeeks.ShuffleUp.Persistence;
using OrdinaryGeeks.ShuffleUp.Services;

namespace OrdinaryGeeks.Api.Controllers.ShuffleUp;

[ApiController]
[Route("api/shuffleup/ginrummy")]
[Authorize]
[Tags("ShuffleUp · Gin Rummy")]
public class GinRummyController : ControllerBase
{
    private readonly GinRummyTableRegistry _registry;
    private readonly ShuffleUpDbContext _db;

    public GinRummyController(GinRummyTableRegistry registry, ShuffleUpDbContext db)
    {
        _registry = registry;
        _db = db;
    }

    /// <summary>Open multiplayer Gin Rummy tables waiting for a second player.</summary>
    [HttpGet("tables")]
    public ActionResult<IReadOnlyList<GinRummyTableSummaryDto>> Tables() => Ok(_registry.ListOpenTables());

    /// <summary>Creates a Gin Rummy game and returns its id. The client then connects
    /// to the ginrummy hub and calls <c>JoinTable</c>. A vs-computer game seats a bot
    /// and starts immediately; a multiplayer game waits for a second player.</summary>
    [HttpPost("tables")]
    public ActionResult<object> CreateTable([FromBody] CreateGinRummyTableRequest req)
    {
        var displayName = string.IsNullOrWhiteSpace(req.DisplayName) ? "Player" : req.DisplayName.Trim();
        var mode = string.Equals(req.ScoringMode, "SingleHand", StringComparison.OrdinalIgnoreCase)
            ? GinScoringMode.SingleHand
            : GinScoringMode.Match;
        var id = _registry.CreateTable(User.GetUserId(), displayName, req.VsComputer, mode, req.TargetScore);
        return Ok(new { id });
    }

    /// <summary>The caller's recent Gin Rummy results, newest first.</summary>
    [HttpGet("history")]
    public async Task<ActionResult<object>> History(CancellationToken ct)
    {
        var userId = User.GetUserId();
        var rows = await _db.GinRummyGameResults.AsNoTracking()
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.PlayedAt)
            .Take(20)
            .Select(r => new { r.Won, r.Score, r.PlayedAt })
            .ToListAsync(ct);
        return Ok(rows);
    }
}
