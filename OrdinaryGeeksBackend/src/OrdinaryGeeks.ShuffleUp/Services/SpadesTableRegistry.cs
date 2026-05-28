using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrdinaryGeeks.ShuffleUp.Domain;
using OrdinaryGeeks.ShuffleUp.Dtos;
using OrdinaryGeeks.ShuffleUp.Engine;
using OrdinaryGeeks.ShuffleUp.Engine.Spades;
using OrdinaryGeeks.ShuffleUp.Hubs;
using OrdinaryGeeks.ShuffleUp.Persistence;

namespace OrdinaryGeeks.ShuffleUp.Services;

/// <summary>
/// In-memory home of every live Spades game (singleton). Because hands are
/// private, broadcasts are per-connection: each player's connection receives a
/// view with only their own hand revealed. The registry serialises mutations
/// per table, drives computer seats and the bidding/turn/hand timers, and
/// records finished games.
/// </summary>
public sealed class SpadesTableRegistry
{
    private const int BidTurnSeconds = 25;
    private const int PlayTurnSeconds = 25;
    private const int HandBreakSeconds = 7;

    private readonly ConcurrentDictionary<Guid, Entry> _tables = new();
    private readonly ConcurrentDictionary<string, Guid> _connTable = new();
    private readonly IServiceScopeFactory _scopes;
    private readonly IHubContext<SpadesHub> _hub;
    private readonly ILogger<SpadesTableRegistry> _log;

    public SpadesTableRegistry(IServiceScopeFactory scopes, IHubContext<SpadesHub> hub, ILogger<SpadesTableRegistry> log)
    {
        _scopes = scopes;
        _hub = hub;
        _log = log;
    }

    private sealed class Entry
    {
        public required SpadesTable Table { get; init; }
        public SemaphoreSlim Lock { get; } = new(1, 1);
        public ConcurrentDictionary<string, string> Conns { get; } = new(); // connId -> userId
        public Timer? TurnTimer;
        public Timer? HandTimer;
        public int TurnTicket;
        public bool Persisted;
    }

    // ---- Lobby + lifecycle -------------------------------------------------

    public IReadOnlyList<SpadesTableSummaryDto> ListOpenTables() =>
        _tables.Values
            .Select(e => e.Table)
            .Where(t => !t.IsPrivate && t.Phase == SpadesPhase.WaitingForPlayers && !t.IsFull)
            .Select(SpadesStateMapper.ToSummary)
            .ToList();

    public Guid CreateTable(string userId, string displayName, bool vsComputer, int targetScore)
    {
        var table = new SpadesTable(
            string.IsNullOrWhiteSpace(displayName) ? "Spades Table" : $"{displayName}'s Spades",
            userId, isPrivate: vsComputer, targetScore: targetScore);
        table.Seat(userId, displayName);

        var entry = new Entry { Table = table };
        _tables[table.Id] = entry;

        if (vsComputer)
        {
            table.FillEmptyWithBots();
            table.StartGame();
        }
        _log.LogInformation("Spades table {TableId} created by {UserId} (vsComputer={Vs})", table.Id, userId, vsComputer);
        return table.Id;
    }

    public async Task JoinTableAsync(Guid tableId, string userId, string displayName, string connId)
    {
        var e = Require(tableId);
        await e.Lock.WaitAsync();
        try
        {
            e.Conns[connId] = userId;
            _connTable[connId] = tableId;

            var t = e.Table;
            if (t.FindSeat(userId) is null)
            {
                if (t.Phase != SpadesPhase.WaitingForPlayers)
                    throw new SpadesRuleException("This game has already started.");
                t.Seat(userId, displayName);
                if (t.IsFull) { t.StartGame(); await ProgressLocked(e); }
            }
            await BroadcastAsync(e);
        }
        finally { e.Lock.Release(); }
    }

    public async Task StartWithBotsAsync(Guid tableId, string userId)
    {
        var e = Require(tableId);
        await e.Lock.WaitAsync();
        try
        {
            var t = e.Table;
            if (t.HostUserId != userId) throw new SpadesRuleException("Only the host can start the game.");
            if (t.Phase != SpadesPhase.WaitingForPlayers) throw new SpadesRuleException("Already started.");
            t.FillEmptyWithBots();
            t.StartGame();
            await ProgressLocked(e);
            await BroadcastAsync(e);
        }
        finally { e.Lock.Release(); }
    }

    public async Task LeaveTableAsync(Guid tableId, string userId, string connId)
    {
        if (!_tables.TryGetValue(tableId, out var e)) return;
        var disposed = false;
        await e.Lock.WaitAsync();
        try
        {
            e.Conns.TryRemove(connId, out _);
            _connTable.TryRemove(connId, out _);
            e.Table.HandleLeave(userId);
            if (!e.Table.HasHumanPlayers)
            {
                DisposeEntry(tableId, e);
                disposed = true;
            }
            else
            {
                await ProgressLocked(e);
                await BroadcastAsync(e);
            }
        }
        finally { e.Lock.Release(); }
        if (disposed) _log.LogInformation("Spades table {TableId} disposed (no humans)", tableId);
    }

    public async Task DisconnectAsync(string connId)
    {
        if (!_connTable.TryRemove(connId, out var tableId)) return;
        if (_tables.TryGetValue(tableId, out var e)) e.Conns.TryRemove(connId, out _);
        await Task.CompletedTask;
    }

    // ---- Player actions ----------------------------------------------------

    public async Task PlaceBidAsync(Guid tableId, string userId, int bid)
    {
        var e = Require(tableId);
        await e.Lock.WaitAsync();
        try
        {
            CancelTurn(e);
            e.Table.PlaceBid(userId, bid);
            await ProgressLocked(e);
            await BroadcastAsync(e);
        }
        finally { e.Lock.Release(); }
    }

    public async Task PlayCardAsync(Guid tableId, string userId, string cardCode)
    {
        var e = Require(tableId);
        await e.Lock.WaitAsync();
        try
        {
            Card card;
            try { card = Card.Parse(cardCode); }
            catch (FormatException) { throw new SpadesRuleException("Invalid card."); }

            CancelTurn(e);
            e.Table.PlayCard(userId, card);
            await ProgressLocked(e);
            await BroadcastAsync(e);
        }
        finally { e.Lock.Release(); }
    }

    // ---- Progression (lock held) ------------------------------------------

    private async Task ProgressLocked(Entry e)
    {
        var t = e.Table;
        var steps = 0;
        while (steps++ < 400)
        {
            if (t.Phase == SpadesPhase.Bidding && t.CurrentSeat.IsBot)
                t.PlaceBid(t.CurrentSeat.UserId!, SpadesBot.ChooseBid(t.CurrentSeat.Hand));
            else if (t.Phase == SpadesPhase.Playing && t.CurrentSeat.IsBot)
                t.PlayCard(t.CurrentSeat.UserId!, SpadesBot.ChooseCard(t, t.CurrentSeat.Index));
            else
                break;
        }

        switch (t.Phase)
        {
            case SpadesPhase.HandComplete:
                CancelTurn(e);
                ScheduleHandBreak(t.Id, e);
                break;
            case SpadesPhase.GameOver:
                CancelTurn(e);
                await PersistGameLocked(e);
                break;
            case SpadesPhase.Bidding:
            case SpadesPhase.Playing:
                if (!t.CurrentSeat.IsBot) ScheduleTurn(t.Id, e);
                break;
        }
    }

    private async Task PersistGameLocked(Entry e)
    {
        if (e.Persisted) return;
        e.Persisted = true;
        var t = e.Table;
        if (t.WinningTeam is not { } winner) return;

        using var scope = _scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ShuffleUpDbContext>();
        foreach (var seat in t.Seats.Where(s => s.Occupied && !s.IsBot))
        {
            db.SpadesGameResults.Add(new SpadesGameResult
            {
                UserId = seat.UserId!,
                TableId = t.Id,
                Team = seat.Team,
                Won = seat.Team == winner,
                TeamScore = t.Scores[seat.Team],
                OpponentScore = t.Scores[1 - seat.Team],
                PlayedAt = DateTime.UtcNow,
            });
        }
        await db.SaveChangesAsync();
    }

    // ---- Timers ------------------------------------------------------------

    private void ScheduleTurn(Guid tableId, Entry e)
    {
        CancelTurn(e);
        var ticket = ++e.TurnTicket;
        var seconds = e.Table.Phase == SpadesPhase.Bidding ? BidTurnSeconds : PlayTurnSeconds;
        e.TurnTimer = new Timer(_ => _ = OnTurnTimeout(tableId, ticket), null, seconds * 1000, Timeout.Infinite);
    }

    private async Task OnTurnTimeout(Guid tableId, int ticket)
    {
        if (!_tables.TryGetValue(tableId, out var e)) return;
        await e.Lock.WaitAsync();
        try
        {
            if (ticket != e.TurnTicket) return;
            var t = e.Table;
            // Auto-act for the idle human using the bot's choice.
            if (t.Phase == SpadesPhase.Bidding && !t.CurrentSeat.IsBot)
                t.PlaceBid(t.CurrentSeat.UserId!, SpadesBot.ChooseBid(t.CurrentSeat.Hand));
            else if (t.Phase == SpadesPhase.Playing && !t.CurrentSeat.IsBot)
                t.PlayCard(t.CurrentSeat.UserId!, SpadesBot.ChooseCard(t, t.CurrentSeat.Index));
            else
                return;
            await ProgressLocked(e);
            await BroadcastAsync(e);
        }
        catch (Exception ex) { _log.LogError(ex, "Spades turn timeout failed for {TableId}", tableId); }
        finally { e.Lock.Release(); }
    }

    private void ScheduleHandBreak(Guid tableId, Entry e)
    {
        e.HandTimer?.Dispose();
        e.HandTimer = new Timer(_ => _ = OnHandBreak(tableId), null, HandBreakSeconds * 1000, Timeout.Infinite);
    }

    private async Task OnHandBreak(Guid tableId)
    {
        if (!_tables.TryGetValue(tableId, out var e)) return;
        await e.Lock.WaitAsync();
        try
        {
            if (e.Table.Phase != SpadesPhase.HandComplete) return;
            e.Table.StartNextHand();
            await ProgressLocked(e);
            await BroadcastAsync(e);
        }
        catch (Exception ex) { _log.LogError(ex, "Spades next-hand failed for {TableId}", tableId); }
        finally { e.Lock.Release(); }
    }

    // ---- Helpers -----------------------------------------------------------

    private Entry Require(Guid tableId) =>
        _tables.TryGetValue(tableId, out var e) ? e : throw new SpadesRuleException("Table not found.");

    private async Task BroadcastAsync(Entry e)
    {
        foreach (var (connId, userId) in e.Conns)
        {
            var dto = SpadesStateMapper.ToDto(e.Table, userId);
            await _hub.Clients.Client(connId).SendAsync("SpadesState", dto);
        }
    }

    private void DisposeEntry(Guid tableId, Entry e)
    {
        CancelTurn(e);
        e.HandTimer?.Dispose();
        e.HandTimer = null;
        foreach (var connId in e.Conns.Keys) _connTable.TryRemove(connId, out _);
        _tables.TryRemove(tableId, out _);
    }

    private static void CancelTurn(Entry e)
    {
        e.TurnTimer?.Dispose();
        e.TurnTimer = null;
    }
}
