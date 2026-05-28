using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrdinaryGeeks.ShuffleUp.Domain;
using OrdinaryGeeks.ShuffleUp.Dtos;
using OrdinaryGeeks.ShuffleUp.Engine;
using OrdinaryGeeks.ShuffleUp.Engine.Poker;
using OrdinaryGeeks.ShuffleUp.Hubs;
using OrdinaryGeeks.ShuffleUp.Persistence;

namespace OrdinaryGeeks.ShuffleUp.Services;

/// <summary>
/// In-memory home of every live poker game (singleton). Hands are private, so
/// state is pushed per-connection (each player sees only their own hole cards
/// until showdown). The registry serialises mutations per table, drives computer
/// seats and the turn / draw / hand timers, escrows + pays the wallet buy-in for
/// the <see cref="ChipModel.WalletBuyIn"/> model, and records finished games.
/// </summary>
public sealed class PokerTableRegistry
{
    private const int ActSeconds = 30;
    private const int DrawSeconds = 30;
    private const int HandBreakSeconds = 6;

    private readonly ConcurrentDictionary<Guid, Entry> _tables = new();
    private readonly ConcurrentDictionary<string, Guid> _connTable = new();
    private readonly IServiceScopeFactory _scopes;
    private readonly IHubContext<PokerHub> _hub;
    private readonly ILogger<PokerTableRegistry> _log;

    public PokerTableRegistry(IServiceScopeFactory scopes, IHubContext<PokerHub> hub, ILogger<PokerTableRegistry> log)
    {
        _scopes = scopes;
        _hub = hub;
        _log = log;
    }

    private sealed class Entry
    {
        public required PokerTableBase Table { get; init; }
        public SemaphoreSlim Lock { get; } = new(1, 1);
        public ConcurrentDictionary<string, string> Conns { get; } = new(); // connId -> userId
        public Timer? TurnTimer;
        public Timer? HandTimer;
        public int TurnTicket;
        public bool Persisted;
    }

    // ---- Lobby + lifecycle -------------------------------------------------

    public IReadOnlyList<PokerTableSummaryDto> ListOpenTables() =>
        _tables.Values
            .Select(e => e.Table)
            .Where(t => !t.IsPrivate && t.Phase == PokerPhase.WaitingForPlayers && !t.IsFull)
            .Select(PokerStateMapper.ToSummary)
            .ToList();

    public async Task<Guid> CreateTableAsync(string userId, string displayName, CreatePokerTableRequest req)
    {
        var variant = ParseEnum(req.Variant, PokerVariant.Holdem);
        var structure = ParseEnum(req.Structure, BettingStructure.NoLimit);
        var chipModel = ParseEnum(req.ChipModel, ChipModel.WalletBuyIn);

        var maxSeats = req.VsComputer
            ? Math.Clamp(req.BotCount + 1, 2, 6)
            : Math.Clamp(req.MaxSeats, 2, 6);

        var name = string.IsNullOrWhiteSpace(req.Name) ? $"{displayName}'s Poker" : req.Name.Trim();
        var sb = Math.Max(1, req.SmallBlind);
        var bb = Math.Max(sb * 2, req.BigBlind);
        var buyIn = Math.Max(bb * 2, req.BuyIn);

        PokerTableBase table = variant == PokerVariant.FiveCardDraw
            ? new DrawTable(name, userId, structure, chipModel, maxSeats, sb, bb, buyIn, isPrivate: req.VsComputer)
            : new HoldemTable(name, userId, structure, chipModel, maxSeats, sb, bb, buyIn, isPrivate: req.VsComputer);

        await SeatHumanAsync(table, userId, displayName);

        if (req.VsComputer)
        {
            table.FillEmptyWithBots(table.BuyIn);
            table.StartGame();
        }

        var entry = new Entry { Table = table };
        _tables[table.Id] = entry;
        _log.LogInformation("Poker table {TableId} ({Variant}/{Structure}) created by {UserId} (vsComputer={Vs})",
            table.Id, variant, structure, userId, req.VsComputer);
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
                if (t.Phase != PokerPhase.WaitingForPlayers)
                    throw new PokerRuleException("This game has already started.");
                await SeatHumanAsync(t, userId, displayName);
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
            if (t.HostUserId != userId) throw new PokerRuleException("Only the host can start the game.");
            if (t.Phase != PokerPhase.WaitingForPlayers) throw new PokerRuleException("Already started.");
            t.FillEmptyWithBots(t.BuyIn);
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

            await CashOutAsync(e.Table, userId);
            e.Table.RequestLeave(userId);

            if (!e.Table.HasHumanPlayers)
            {
                await PersistGameLocked(e);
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
        if (disposed) _log.LogInformation("Poker table {TableId} disposed (no humans)", tableId);
    }

    public async Task DisconnectAsync(string connId)
    {
        if (!_connTable.TryRemove(connId, out var tableId)) return;
        if (_tables.TryGetValue(tableId, out var e)) e.Conns.TryRemove(connId, out _);
        await Task.CompletedTask;
    }

    // ---- Player actions ----------------------------------------------------

    public async Task ActAsync(Guid tableId, string userId, PokerActionType type, int amount)
    {
        var e = Require(tableId);
        await e.Lock.WaitAsync();
        try
        {
            CancelTurn(e);
            e.Table.Act(userId, type, amount);
            await ProgressLocked(e);
            await BroadcastAsync(e);
        }
        finally { e.Lock.Release(); }
    }

    public async Task DiscardAsync(Guid tableId, string userId, IReadOnlyList<string> cardCodes)
    {
        var e = Require(tableId);
        await e.Lock.WaitAsync();
        try
        {
            List<Card> cards;
            try { cards = cardCodes.Select(Card.Parse).ToList(); }
            catch (FormatException) { throw new PokerRuleException("Invalid card."); }

            CancelTurn(e);
            e.Table.Discard(userId, cards);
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
        while (steps++ < 800)
        {
            if (t.Phase == PokerPhase.Betting && t.CurrentSeat is { IsBot: true } bot)
                SafeBotAct(t, bot);
            else if (t.Phase == PokerPhase.Drawing && t.CurrentSeat is { IsBot: true } drawer)
                t.Discard(drawer.UserId!, PokerBot.ChooseDiscards(drawer));
            else
                break;
        }

        switch (t.Phase)
        {
            case PokerPhase.HandComplete:
                CancelTurn(e);
                ScheduleHandBreak(t.Id, e);
                break;
            case PokerPhase.GameOver:
                CancelTurn(e);
                await PersistGameLocked(e);
                break;
            case PokerPhase.Betting or PokerPhase.Drawing:
                if (t.CurrentSeat is { IsBot: false }) ScheduleTurn(t.Id, e);
                break;
        }
    }

    private void SafeBotAct(PokerTableBase t, PokerSeat bot)
    {
        try
        {
            var (type, amount) = PokerBot.Decide(t, bot.Index);
            t.Act(bot.UserId!, type, amount);
        }
        catch (PokerRuleException)
        {
            // Defensive fallback so a misjudged size never stalls the table.
            var safe = t.ToCall(bot.Index) == 0 ? PokerActionType.Check : PokerActionType.Fold;
            t.Act(bot.UserId!, safe);
        }
    }

    // ---- Wallet (buy-in / cash-out) ---------------------------------------

    private async Task SeatHumanAsync(PokerTableBase table, string userId, string displayName)
    {
        if (table.ChipModel == ChipModel.WalletBuyIn)
        {
            using var scope = _scopes.CreateScope();
            var wallets = scope.ServiceProvider.GetRequiredService<WalletService>();
            if (!await wallets.TryDebitAsync(userId, table.BuyIn))
                throw new PokerRuleException("Not enough chips for the buy-in.");
            await NotifyChipsAsync(userId);
        }
        table.SeatPlayer(userId, displayName, table.BuyIn);
    }

    private async Task CashOutAsync(PokerTableBase table, string userId)
    {
        if (table.ChipModel != ChipModel.WalletBuyIn) return;
        var seat = table.FindSeat(userId);
        if (seat is null || seat.IsBot || seat.CashedOut) return;
        var amount = seat.Stack;
        seat.CashedOut = true;
        seat.Stack = 0;
        if (amount > 0)
        {
            using var scope = _scopes.CreateScope();
            var wallets = scope.ServiceProvider.GetRequiredService<WalletService>();
            await wallets.CreditAsync(userId, amount);
        }
        await NotifyChipsAsync(userId);
    }

    private async Task PersistGameLocked(Entry e)
    {
        if (e.Persisted) return;
        e.Persisted = true;
        var t = e.Table;

        using var scope = _scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ShuffleUpDbContext>();
        var wallets = scope.ServiceProvider.GetRequiredService<WalletService>();

        foreach (var seat in t.Seats.Where(s => s.Occupied && !s.IsBot))
        {
            var net = seat.Stack - seat.BoughtIn;
            if (t.ChipModel == ChipModel.WalletBuyIn && !seat.CashedOut && seat.Stack > 0)
            {
                await wallets.CreditAsync(seat.UserId!, seat.Stack);
                seat.CashedOut = true;
                await NotifyChipsAsync(seat.UserId!);
            }

            db.PokerGameResults.Add(new PokerGameResult
            {
                UserId = seat.UserId!,
                TableId = t.Id,
                Variant = t.Variant.ToString(),
                Won = t.WinningSeatIndex == seat.Index,
                NetChips = net,
                BuyIn = seat.BoughtIn,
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
        var seconds = e.Table.Phase == PokerPhase.Drawing ? DrawSeconds : ActSeconds;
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
            if (t.CurrentSeat is not { IsBot: false } seat) return;

            if (t.Phase == PokerPhase.Betting)
            {
                var safe = t.ToCall(seat.Index) == 0 ? PokerActionType.Check : PokerActionType.Fold;
                t.Act(seat.UserId!, safe);
            }
            else if (t.Phase == PokerPhase.Drawing)
            {
                t.Discard(seat.UserId!, Array.Empty<Card>()); // stand pat
            }
            else return;

            await ProgressLocked(e);
            await BroadcastAsync(e);
        }
        catch (Exception ex) { _log.LogError(ex, "Poker turn timeout failed for {TableId}", tableId); }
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
            if (e.Table.Phase != PokerPhase.HandComplete) return;
            e.Table.StartNextHand();
            await ProgressLocked(e);
            await BroadcastAsync(e);
        }
        catch (Exception ex) { _log.LogError(ex, "Poker next-hand failed for {TableId}", tableId); }
        finally { e.Lock.Release(); }
    }

    // ---- Helpers -----------------------------------------------------------

    private Entry Require(Guid tableId) =>
        _tables.TryGetValue(tableId, out var e) ? e : throw new PokerRuleException("Table not found.");

    private async Task BroadcastAsync(Entry e)
    {
        foreach (var (connId, userId) in e.Conns)
        {
            var dto = PokerStateMapper.ToDto(e.Table, userId);
            await _hub.Clients.Client(connId).SendAsync("PokerState", dto);
        }
    }

    private async Task NotifyChipsAsync(string userId)
    {
        using var scope = _scopes.CreateScope();
        var wallets = scope.ServiceProvider.GetRequiredService<WalletService>();
        var chips = await wallets.GetChipsAsync(userId);
        await _hub.Clients.User(userId).SendAsync("ChipsUpdated", chips);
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

    private static TEnum ParseEnum<TEnum>(string? value, TEnum fallback) where TEnum : struct =>
        Enum.TryParse<TEnum>(value, ignoreCase: true, out var parsed) ? parsed : fallback;
}
