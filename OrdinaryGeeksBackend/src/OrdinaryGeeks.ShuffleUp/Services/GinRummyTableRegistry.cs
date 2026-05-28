using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrdinaryGeeks.ShuffleUp.Domain;
using OrdinaryGeeks.ShuffleUp.Dtos;
using OrdinaryGeeks.ShuffleUp.Engine;
using OrdinaryGeeks.ShuffleUp.Engine.GinRummy;
using OrdinaryGeeks.ShuffleUp.Hubs;
using OrdinaryGeeks.ShuffleUp.Persistence;

namespace OrdinaryGeeks.ShuffleUp.Services;

/// <summary>
/// In-memory home of every live Gin Rummy game (singleton). Hands are private,
/// so state is broadcast per-connection. Serialises mutations per table, drives
/// the bot through the upcard decision and its turns, runs the turn / round-break
/// timers, and records finished games.
/// </summary>
public sealed class GinRummyTableRegistry
{
    private const int TurnSeconds = 30;
    private const int RoundBreakSeconds = 7;

    private readonly ConcurrentDictionary<Guid, Entry> _tables = new();
    private readonly ConcurrentDictionary<string, Guid> _connTable = new();
    private readonly IServiceScopeFactory _scopes;
    private readonly IHubContext<GinRummyHub> _hub;
    private readonly ILogger<GinRummyTableRegistry> _log;

    public GinRummyTableRegistry(IServiceScopeFactory scopes, IHubContext<GinRummyHub> hub, ILogger<GinRummyTableRegistry> log)
    {
        _scopes = scopes;
        _hub = hub;
        _log = log;
    }

    private sealed class Entry
    {
        public required GinRummyTable Table { get; init; }
        public SemaphoreSlim Lock { get; } = new(1, 1);
        public ConcurrentDictionary<string, string> Conns { get; } = new();
        public Timer? ActionTimer;
        public Timer? RoundTimer;
        public int ActionTicket;
        public bool Persisted;
    }

    // ---- Lobby + lifecycle -------------------------------------------------

    public IReadOnlyList<GinRummyTableSummaryDto> ListOpenTables() =>
        _tables.Values
            .Select(e => e.Table)
            .Where(t => !t.IsPrivate && t.Phase == GinPhase.WaitingForPlayers && !t.IsFull)
            .Select(GinRummyStateMapper.ToSummary)
            .ToList();

    public Guid CreateTable(string userId, string displayName, bool vsComputer, GinScoringMode mode, int targetScore)
    {
        var table = new GinRummyTable(
            string.IsNullOrWhiteSpace(displayName) ? "Gin Rummy" : $"{displayName}'s Gin Rummy",
            userId, mode, isPrivate: vsComputer, targetScore: targetScore);
        table.Seat(userId, displayName);

        var entry = new Entry { Table = table };
        _tables[table.Id] = entry;

        if (vsComputer)
        {
            table.FillEmptyWithBots();
            table.StartGame();
        }
        _log.LogInformation("Gin Rummy table {TableId} created by {UserId} (vsComputer={Vs})", table.Id, userId, vsComputer);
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
                if (t.Phase != GinPhase.WaitingForPlayers)
                    throw new GinRuleException("This game has already started.");
                t.Seat(userId, displayName);
                if (t.IsFull) t.StartGame();
            }
            await ProgressLocked(e);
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
            if (t.HostUserId != userId) throw new GinRuleException("Only the host can start the game.");
            if (t.Phase != GinPhase.WaitingForPlayers) throw new GinRuleException("Already started.");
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
        if (disposed) _log.LogInformation("Gin Rummy table {TableId} disposed (no humans)", tableId);
    }

    public async Task DisconnectAsync(string connId)
    {
        if (!_connTable.TryRemove(connId, out var tableId)) return;
        if (_tables.TryGetValue(tableId, out var e)) e.Conns.TryRemove(connId, out _);
        await Task.CompletedTask;
    }

    // ---- Player actions ----------------------------------------------------

    /// <summary>Runs a simple table mutation (take/pass upcard, draw) under the
    /// table lock, then progresses bots + broadcasts. The action closure carries
    /// the acting user id and the table enforces whose turn it is.</summary>
    public async Task ActAsync(Guid tableId, Action<GinRummyTable> action)
    {
        var e = Require(tableId);
        await e.Lock.WaitAsync();
        try
        {
            CancelAction(e);
            action(e.Table);
            await ProgressLocked(e);
            await BroadcastAsync(e);
        }
        finally { e.Lock.Release(); }
    }

    public async Task DiscardAsync(Guid tableId, string userId, string cardCode, bool knock)
    {
        var e = Require(tableId);
        await e.Lock.WaitAsync();
        try
        {
            Card card;
            try { card = Card.Parse(cardCode); }
            catch (FormatException) { throw new GinRuleException("Invalid card."); }

            CancelAction(e);
            e.Table.Discard(userId, card, knock);
            await ProgressLocked(e);
            await BroadcastAsync(e);
        }
        finally { e.Lock.Release(); }
    }

    // ---- Progression (lock held) ------------------------------------------

    private async Task ProgressLocked(Entry e)
    {
        var t = e.Table;

        // Drive the bot through the upcard decision and its turns.
        var steps = 0;
        while ((t.Phase == GinPhase.UpcardDecision || t.Phase == GinPhase.Playing)
               && t.CurrentSeatIndex >= 0 && t.CurrentSeat.IsBot && steps++ < 200)
        {
            GinRummyBot.Act(t, t.CurrentSeatIndex);
        }

        switch (t.Phase)
        {
            case GinPhase.UpcardDecision:
            case GinPhase.Playing:
                if (t.CurrentSeatIndex >= 0 && !t.CurrentSeat.IsBot) ScheduleAction(t.Id, e);
                break;
            case GinPhase.RoundComplete:
                CancelAction(e);
                ScheduleRoundBreak(t.Id, e);
                break;
            case GinPhase.GameOver:
                CancelAction(e);
                await PersistGameLocked(e);
                break;
        }
    }

    private async Task PersistGameLocked(Entry e)
    {
        if (e.Persisted) return;
        e.Persisted = true;
        var t = e.Table;
        if (t.WinningSeat is not { } winner) return;

        using var scope = _scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ShuffleUpDbContext>();
        foreach (var seat in t.Seats.Where(s => s.Occupied && !s.IsBot))
        {
            db.GinRummyGameResults.Add(new GinRummyGameResult
            {
                UserId = seat.UserId!,
                TableId = t.Id,
                Won = seat.Index == winner,
                Score = seat.Score,
                PlayedAt = DateTime.UtcNow,
            });
        }
        await db.SaveChangesAsync();
    }

    // ---- Timers ------------------------------------------------------------

    private void ScheduleAction(Guid tableId, Entry e)
    {
        CancelAction(e);
        var ticket = ++e.ActionTicket;
        e.ActionTimer = new Timer(_ => _ = OnActionTimeout(tableId, ticket), null, TurnSeconds * 1000, Timeout.Infinite);
    }

    private async Task OnActionTimeout(Guid tableId, int ticket)
    {
        if (!_tables.TryGetValue(tableId, out var e)) return;
        await e.Lock.WaitAsync();
        try
        {
            if (ticket != e.ActionTicket) return;
            var t = e.Table;
            if ((t.Phase == GinPhase.UpcardDecision || t.Phase == GinPhase.Playing)
                && t.CurrentSeatIndex >= 0 && !t.CurrentSeat.IsBot)
            {
                // Auto-play the timed-out human's pending action with the bot logic.
                GinRummyBot.Act(t, t.CurrentSeatIndex);
                await ProgressLocked(e);
                await BroadcastAsync(e);
            }
        }
        catch (Exception ex) { _log.LogError(ex, "Gin Rummy action timeout failed for {TableId}", tableId); }
        finally { e.Lock.Release(); }
    }

    private void ScheduleRoundBreak(Guid tableId, Entry e)
    {
        e.RoundTimer?.Dispose();
        e.RoundTimer = new Timer(_ => _ = OnRoundBreak(tableId), null, RoundBreakSeconds * 1000, Timeout.Infinite);
    }

    private async Task OnRoundBreak(Guid tableId)
    {
        if (!_tables.TryGetValue(tableId, out var e)) return;
        await e.Lock.WaitAsync();
        try
        {
            if (e.Table.Phase != GinPhase.RoundComplete) return;
            e.Table.StartNextRound();
            await ProgressLocked(e);
            await BroadcastAsync(e);
        }
        catch (Exception ex) { _log.LogError(ex, "Gin Rummy next-round failed for {TableId}", tableId); }
        finally { e.Lock.Release(); }
    }

    // ---- Helpers -----------------------------------------------------------

    private Entry Require(Guid tableId) =>
        _tables.TryGetValue(tableId, out var e) ? e : throw new GinRuleException("Table not found.");

    private async Task BroadcastAsync(Entry e)
    {
        foreach (var (connId, userId) in e.Conns)
        {
            var dto = GinRummyStateMapper.ToDto(e.Table, userId);
            await _hub.Clients.Client(connId).SendAsync("GinState", dto);
        }
    }

    private void DisposeEntry(Guid tableId, Entry e)
    {
        CancelAction(e);
        e.RoundTimer?.Dispose();
        e.RoundTimer = null;
        foreach (var connId in e.Conns.Keys) _connTable.TryRemove(connId, out _);
        _tables.TryRemove(tableId, out _);
    }

    private static void CancelAction(Entry e)
    {
        e.ActionTimer?.Dispose();
        e.ActionTimer = null;
    }
}
