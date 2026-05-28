using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Shared.Auth;
using OrdinaryGeeks.ShuffleUp.Dtos;
using OrdinaryGeeks.ShuffleUp.Persistence;
using OrdinaryGeeks.ShuffleUp.Services;

namespace OrdinaryGeeks.Api.Controllers.ShuffleUp;

[ApiController]
[Route("api/shuffleup")]
[Authorize]
[Tags("ShuffleUp · Blackjack")]
public class ShuffleUpController : ControllerBase
{
    private readonly ShuffleUpDbContext _db;
    private readonly WalletService _wallets;
    private readonly BlackjackTableRegistry _registry;

    public ShuffleUpController(ShuffleUpDbContext db, WalletService wallets, BlackjackTableRegistry registry)
    {
        _db = db;
        _wallets = wallets;
        _registry = registry;
    }

    /// <summary>Current chip balance (creates a wallet seeded with the starting
    /// stack on first call).</summary>
    [HttpGet("wallet")]
    public async Task<ActionResult<object>> Wallet(CancellationToken ct)
    {
        var chips = await _wallets.GetChipsAsync(User.GetUserId(), ct);
        return Ok(new { chips });
    }

    /// <summary>Open, joinable public tables for the lobby. Live (in-memory) listing.</summary>
    [HttpGet("tables")]
    public ActionResult<IReadOnlyList<TableSummaryDto>> Tables() => Ok(_registry.ListOpenTables());

    /// <summary>Creates a table and returns its id. The client then connects to the
    /// blackjack hub and calls <c>JoinTable</c> to take a seat. A vs-computer table
    /// is private (kept out of the lobby) and seats the requested number of bots.</summary>
    [HttpPost("tables")]
    public ActionResult<object> CreateTable([FromBody] CreateTableRequest req)
    {
        var displayName = string.IsNullOrWhiteSpace(req.DisplayName) ? "Player" : req.DisplayName.Trim();
        var options = new CreateTableOptions(
            req.Name, req.VsComputer, req.BotCount, req.MaxSeats, req.MinBet, req.MaxBet);
        var id = _registry.CreateTable(User.GetUserId(), displayName, options);
        return Ok(new { id });
    }

    /// <summary>The caller's most recent settled hands, newest first.</summary>
    [HttpGet("history")]
    public async Task<ActionResult<IReadOnlyList<HandResultDto>>> History(CancellationToken ct)
    {
        var userId = User.GetUserId();
        var rows = await _db.HandResults.AsNoTracking()
            .Where(h => h.UserId == userId)
            .OrderByDescending(h => h.PlayedAt)
            .Take(50)
            .Select(h => new HandResultDto(h.HandResultId, h.TableId, h.Outcome, h.Wagered, h.NetChips, h.PlayedAt))
            .ToListAsync(ct);
        return Ok(rows);
    }

    /// <summary>Top chip balances. User ids are returned masked; the client shows
    /// "You" for the caller.</summary>
    [HttpGet("leaderboard")]
    public async Task<ActionResult<IReadOnlyList<LeaderboardEntryDto>>> Leaderboard(CancellationToken ct)
    {
        var rows = await _db.Wallets.AsNoTracking()
            .OrderByDescending(w => w.Chips)
            .Take(20)
            .Select(w => new LeaderboardEntryDto(w.UserId, w.Chips))
            .ToListAsync(ct);
        return Ok(rows);
    }
}
