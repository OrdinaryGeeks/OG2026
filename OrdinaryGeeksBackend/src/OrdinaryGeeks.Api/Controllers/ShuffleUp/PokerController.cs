using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Shared.Auth;
using OrdinaryGeeks.ShuffleUp.Dtos;
using OrdinaryGeeks.ShuffleUp.Persistence;
using OrdinaryGeeks.ShuffleUp.Services;

namespace OrdinaryGeeks.Api.Controllers.ShuffleUp;

[ApiController]
[Route("api/shuffleup/poker")]
[Authorize]
[Tags("ShuffleUp · Poker")]
public class PokerController : ControllerBase
{
    private readonly PokerTableRegistry _registry;
    private readonly ShuffleUpDbContext _db;

    public PokerController(PokerTableRegistry registry, ShuffleUpDbContext db)
    {
        _registry = registry;
        _db = db;
    }

    /// <summary>Open multiplayer poker tables waiting for players.</summary>
    [HttpGet("tables")]
    public ActionResult<IReadOnlyList<PokerTableSummaryDto>> Tables() => Ok(_registry.ListOpenTables());

    /// <summary>Creates a poker game and returns its id. The client then connects to
    /// the poker hub and calls <c>JoinTable</c>. A vs-computer game seats the
    /// requested bots and starts immediately; a multiplayer game waits for players.</summary>
    [HttpPost("tables")]
    public async Task<ActionResult<object>> CreateTable([FromBody] CreatePokerTableRequest req)
    {
        var displayName = string.IsNullOrWhiteSpace(req.DisplayName) ? "Player" : req.DisplayName.Trim();
        var id = await _registry.CreateTableAsync(User.GetUserId(), displayName, req);
        return Ok(new { id });
    }

    /// <summary>The caller's recent poker results, newest first.</summary>
    [HttpGet("history")]
    public async Task<ActionResult<object>> History(CancellationToken ct)
    {
        var userId = User.GetUserId();
        var rows = await _db.PokerGameResults.AsNoTracking()
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.PlayedAt)
            .Take(20)
            .Select(r => new { r.Variant, r.Won, r.NetChips, r.BuyIn, r.PlayedAt })
            .ToListAsync(ct);
        return Ok(rows);
    }
}
