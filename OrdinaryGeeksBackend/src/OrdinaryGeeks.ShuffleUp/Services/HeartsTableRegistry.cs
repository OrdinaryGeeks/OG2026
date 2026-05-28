using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrdinaryGeeks.ShuffleUp.Domain;
using OrdinaryGeeks.ShuffleUp.Dtos;
using OrdinaryGeeks.ShuffleUp.Engine;
using OrdinaryGeeks.ShuffleUp.Engine.Hearts;
using OrdinaryGeeks.ShuffleUp.Hubs;
using OrdinaryGeeks.ShuffleUp.Persistence;

namespace OrdinaryGeeks.ShuffleUp.Services;

/// <summary>
/// In-memory home of every live Hearts game (singleton). Hands are private, so
/// state is broadcast per-connection. Serialises mutations per table, drives
/// bots through passing and trick play, runs the pass/turn/hand timers, and
/// records finished games.
/// </summary>
public sealed class HeartsTableRegistry
{
    private const int PassDeadlineSeconds = 30;
    private const int TurnSeconds = 25;
    private const int HandBreakSeconds = 7;

    private readonly ConcurrentDictionary<Guid, Entry> _tables = new();
    private readonly ConcurrentDictionary<string, Guid> _connTable = new();
    private readonly IServiceScopeFactory _scopes;
    private readonly IHubContext<HeartsHub> _hub;
    private readonly ILogger<HeartsTableRegistry> _log;

    public HeartsTableRegistry(IServiceScopeFactory scopes, IHubContext<HeartsHub> hub, ILogger<HeartsTableRegistry> log)
    {
        _scopes = scopes;
        _hub = hub;
        _log = log;
    }

    private sealed class Entry
    {
        public required HeartsTable Table { get; init; }
        public SemaphoreSlim Lock { get; } = new(1, 1);
        public ConcurrentDictionary<string, string> Conns { get; } = new();
        public Timer? ActionTimer;
        public Timer? HandTimer;
        public int ActionTicket;
        public bool Persisted;
    }

    // ---- Lobby + lifecycle -------------------------------------------------

    public IReadOnlyList<HeartsTableSummaryDto> ListOpenTables() =>
        _tables.Values
            .Select(e => e.Table)
            .Where(t => !t.IsPrivate && t.Phase == HeartsPhase.WaitingForPlayers && !t.IsFull)
            .Select(HeartsStateMapper.ToSummary)
            .ToList();

    public Guid CreateTable(string userId, string displayName, bool vsComputer, int targetScore)
    {
        var table = new HeartsTable(
            string.IsNullOrWhiteSpace(displayName) ? "Hearts Table" : $"{displayName}'s Hearts",
            userId, isPrivate: vsComputer, targetScore: targetScore);
        table.Seat(userId, displayName);

        var entry = new Entry { Table = table };
        _tables[table.Id] = entry;

        if (vsComputer)
        {
            table.FillEmptyWithBots();
            table.StartGame();
        }
        _log.LogInformation("Hearts table {TableId} created by {UserId} (vsComputer={Vs})", table.Id, userId, vsComputer);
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
                if (t.Phase != HeartsPhase.WaitingForPlayers)
                    throw new HeartsRuleException("This game has already started.");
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
            if (t.HostUserId != userId) throw new HeartsRuleException("Only the host can start the game.");
            if (t.Phase != HeartsPhase.WaitingForPlayers) throw new HeartsRuleException("Already started.");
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
        if (disposed) _log.LogInformation("Hearts table {TableId} disposed (no humans)", tableId);
    }

    public async Task DisconnectAsync(string connId)
    {
        if (!_connTable.TryRemove(connId, out var tableId)) return;
        if (_tables.TryGetValue(tableId, out var e)) e.Conns.TryRemove(connId, out _);
        await Task.CompletedTask;
    }

    // ---- Player actions ----------------------------------------------------

    public async Task PassCardsAsync(Guid tableId, string userId, IReadOnlyList<string> codes)
    {
        var e = Require(tableId);
        await e.Lock.WaitAsync();
        try
        {
            List<Card> cards;
            try { cards = codes.Select(Card.Parse).ToList(); }
            catch (FormatException) { throw new HeartsRuleException("Invalid card."); }

            e.Table.SelectPass(userId, cards);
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
            catch (FormatException) { throw new HeartsRuleException("Invalid card."); }

            CancelAction(e);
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

        // Bots pass immediately.
        if (t.Phase == HeartsPhase.Passing)
            foreach (var seat in t.Seats.Where(s => s.IsBot && !s.HasPassed).ToList())
                t.SelectPass(seat.UserId!, HeartsBot.ChoosePass(seat.Hand));

        // Bots play in turn.
        var steps = 0;
        while (t.Phase == HeartsPhase.Playing && t.CurrentSeat.IsBot && steps++ < 400)
            t.PlayCard(t.CurrentSeat.UserId!, HeartsBot.ChooseCard(t, t.CurrentSeat.Index));

        switch (t.Phase)
        {
            case HeartsPhase.Passing:
                if (t.Seats.Any(s => s.Occupied && !s.IsBot && !s.HasPassed)) ScheduleAction(t.Id, e);
                break;
            case HeartsPhase.Playing:
                if (!t.CurrentSeat.IsBot) ScheduleAction(t.Id, e);
                break;
            case HeartsPhase.HandComplete:
                CancelAction(e);
                ScheduleHandBreak(t.Id, e);
                break;
            case HeartsPhase.GameOver:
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
            db.HeartsGameResults.Add(new HeartsGameResult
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
        var seconds = e.Table.Phase == HeartsPhase.Passing ? PassDeadlineSeconds : TurnSeconds;
        e.ActionTimer = new Timer(_ => _ = OnActionTimeout(tableId, ticket), null, seconds * 1000, Timeout.Infinite);
    }

    private async Task OnActionTimeout(Guid tableId, int ticket)
    {
        if (!_tables.TryGetValue(tableId, out var e)) return;
        await e.Lock.WaitAsync();
        try
        {
            if (ticket != e.ActionTicket) return;
            var t = e.Table;
            if (t.Phase == HeartsPhase.Passing)
            {
                foreach (var seat in t.Seats.Where(s => s.Occupied && !s.IsBot && !s.HasPassed).ToList())
                    t.SelectPass(seat.UserId!, HeartsBot.ChoosePass(seat.Hand));
            }
            else if (t.Phase == HeartsPhase.Playing && !t.CurrentSeat.IsBot)
            {
                t.PlayCard(t.CurrentSeat.UserId!, HeartsBot.ChooseCard(t, t.CurrentSeat.Index));
            }
            else return;

            await ProgressLocked(e);
            await BroadcastAsync(e);
        }
        catch (Exception ex) { _log.LogError(ex, "Hearts action timeout failed for {TableId}", tableId); }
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
            if (e.Table.Phase != HeartsPhase.HandComplete) return;
            e.Table.StartNextHand();
            await ProgressLocked(e);
            await BroadcastAsync(e);
        }
        catch (Exception ex) { _log.LogError(ex, "Hearts next-hand failed for {TableId}", tableId); }
        finally { e.Lock.Release(); }
    }

    // ---- Helpers -----------------------------------------------------------

    private Entry Require(Guid tableId) =>
        _tables.TryGetValue(tableId, out var e) ? e : throw new HeartsRuleException("Table not found.");

    private async Task BroadcastAsync(Entry e)
    {
        foreach (var (connId, userId) in e.Conns)
        {
            var dto = HeartsStateMapper.ToDto(e.Table, userId);
            await _hub.Clients.Client(connId).SendAsync("HeartsState", dto);
        }
    }

    private void DisposeEntry(Guid tableId, Entry e)
    {
        CancelAction(e);
        e.HandTimer?.Dispose();
        e.HandTimer = null;
        foreach (var connId in e.Conns.Keys) _connTable.TryRemove(connId, out _);
        _tables.TryRemove(tableId, out _);
    }

    private static void CancelAction(Entry e)
    {
        e.ActionTimer?.Dispose();
        e.ActionTimer = null;
    }
}
