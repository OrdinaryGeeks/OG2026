using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Shared.Auth;
using OrdinaryGeeks.ShuffleUp.Dtos;
using OrdinaryGeeks.ShuffleUp.Persistence;
using OrdinaryGeeks.ShuffleUp.Services;

namespace OrdinaryGeeks.Api.Controllers.ShuffleUp;

[ApiController]
[Route("api/shuffleup/spades")]
[Authorize]
[Tags("ShuffleUp · Spades")]
public class SpadesController : ControllerBase
{
    private readonly SpadesTableRegistry _registry;
    private readonly ShuffleUpDbContext _db;

    public SpadesController(SpadesTableRegistry registry, ShuffleUpDbContext db)
    {
        _registry = registry;
        _db = db;
    }

    /// <summary>Open multiplayer Spades tables waiting for players.</summary>
    [HttpGet("tables")]
    public ActionResult<IReadOnlyList<SpadesTableSummaryDto>> Tables() => Ok(_registry.ListOpenTables());

    /// <summary>Creates a Spades game and returns its id. The client then connects
    /// to the spades hub and calls <c>JoinTable</c>. A vs-computer game seats three
    /// bots and starts immediately; a multiplayer game waits for players.</summary>
    [HttpPost("tables")]
    public ActionResult<object> CreateTable([FromBody] CreateSpadesTableRequest req)
    {
        var displayName = string.IsNullOrWhiteSpace(req.DisplayName) ? "Player" : req.DisplayName.Trim();
        var id = _registry.CreateTable(User.GetUserId(), displayName, req.VsComputer, req.TargetScore);
        return Ok(new { id });
    }

    /// <summary>The caller's recent Spades game results, newest first.</summary>
    [HttpGet("history")]
    public async Task<ActionResult<object>> History(CancellationToken ct)
    {
        var userId = User.GetUserId();
        var rows = await _db.SpadesGameResults.AsNoTracking()
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.PlayedAt)
            .Take(20)
            .Select(r => new { r.Won, r.TeamScore, r.OpponentScore, r.PlayedAt })
            .ToListAsync(ct);
        return Ok(rows);
    }
}
