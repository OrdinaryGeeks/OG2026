using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrdinaryGeeks.ShuffleUp.Domain;
using OrdinaryGeeks.ShuffleUp.Dtos;
using OrdinaryGeeks.ShuffleUp.Engine;
using OrdinaryGeeks.ShuffleUp.Hubs;
using OrdinaryGeeks.ShuffleUp.Persistence;

namespace OrdinaryGeeks.ShuffleUp.Services;

/// <summary>
/// In-memory home of every live blackjack table (singleton). It owns the
/// authoritative <see cref="BlackjackTable"/> state, serialises mutations per
/// table, drives computer seats and the dealer, runs the betting / turn /
/// reset timers, escrows + pays chips through <see cref="WalletService"/>, and
/// broadcasts redacted state over the SignalR hub.
///
/// <para>Live state is intentionally process-local — a single host, no Redis
/// backplane (matches the platform's deployment). Horizontal scaling would need
/// a shared backplane; out of scope for now.</para>
/// </summary>
public sealed class BlackjackTableRegistry
{
    private const int BettingSeconds = 20;
    private const int TurnSeconds = 30;
    private const int ResetSeconds = 6;

    private readonly ConcurrentDictionary<Guid, Entry> _tables = new();
    private readonly IServiceScopeFactory _scopes;
    private readonly IHubContext<BlackjackHub> _hub;
    private readonly ILogger<BlackjackTableRegistry> _log;

    public BlackjackTableRegistry(
        IServiceScopeFactory scopes,
        IHubContext<BlackjackHub> hub,
        ILogger<BlackjackTableRegistry> log)
    {
        _scopes = scopes;
        _hub = hub;
        _log = log;
    }

    private sealed class Entry
    {
        public required BlackjackTable Table { get; init; }
        public SemaphoreSlim Lock { get; } = new(1, 1);
        public Timer? BettingTimer;
        public Timer? TurnTimer;
        public Timer? ResetTimer;
        public int TurnTicket;
        public int BettingTicket;
    }

    public static string GroupName(Guid tableId) => $"table:{tableId}";

    // ---- Lobby -------------------------------------------------------------

    public IReadOnlyList<TableSummaryDto> ListOpenTables() =>
        _tables.Values
            .Select(e => e.Table)
            .Where(t => !t.IsPrivate && t.Seats.Count(s => s.Occupied) < t.MaxSeats)
            .Select(StateMapper.ToSummary)
            .ToList();

    public TableStateDto? TryGetState(Guid tableId) =>
        _tables.TryGetValue(tableId, out var e) ? StateMapper.ToDto(e.Table) : null;

    // ---- Lifecycle ---------------------------------------------------------

    /// <summary>Creates a table and seats the creator (plus bots for a vs-computer
    /// table). Does not broadcast — the hub adds the caller to the group first,
    /// then calls <see cref="BroadcastStateAsync"/>.</summary>
    public Guid CreateTable(string userId, string displayName, CreateTableOptions opts)
    {
        var maxSeats = opts.VsComputer
            ? Math.Clamp(opts.BotCount + 1, 2, 7)
            : Math.Clamp(opts.MaxSeats, 1, 7);

        var table = new BlackjackTable(
            string.IsNullOrWhiteSpace(opts.Name) ? "Blackjack Table" : opts.Name.Trim(),
            userId,
            maxSeats: maxSeats,
            isPrivate: opts.VsComputer || opts.MaxSeats <= 1,
            minBet: Math.Max(1, opts.MinBet),
            maxBet: Math.Max(Math.Max(1, opts.MinBet), opts.MaxBet));

        var entry = new Entry { Table = table };
        _tables[table.Id] = entry;

        table.Seat(userId, displayName);
        if (opts.VsComputer)
        {
            var bots = Math.Clamp(opts.BotCount, 1, maxSeats - 1);
            for (var i = 0; i < bots; i++)
                table.Seat($"bot:{Guid.NewGuid():N}", $"CPU {i + 1}", isBot: true);
        }

        _log.LogInformation("ShuffleUp table {TableId} created by {UserId} (vsComputer={Vs})",
            table.Id, userId, opts.VsComputer);
        return table.Id;
    }

    public async Task BroadcastStateAsync(Guid tableId)
    {
        if (!_tables.TryGetValue(tableId, out var e)) return;
        await e.Lock.WaitAsync();
        try { await BroadcastAsync(e); }
        finally { e.Lock.Release(); }
    }

    public async Task JoinTableAsync(Guid tableId, string userId, string displayName)
    {
        var e = Require(tableId);
        await e.Lock.WaitAsync();
        try
        {
            e.Table.Seat(userId, displayName);
            await BroadcastAsync(e);
        }
        finally { e.Lock.Release(); }
    }

    public async Task LeaveTableAsync(Guid tableId, string userId)
    {
        if (!_tables.TryGetValue(tableId, out var e)) return;
        var refund = 0;
        var disposed = false;
        await e.Lock.WaitAsync();
        try
        {
            refund = e.Table.RequestLeave(userId);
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

        if (refund > 0) await CreditAndNotifyAsync(userId, refund);
        if (disposed) _log.LogInformation("ShuffleUp table {TableId} disposed (empty)", tableId);
    }

    // ---- Betting -----------------------------------------------------------

    public async Task PlaceBetAsync(Guid tableId, string userId, int amount)
    {
        var e = Require(tableId);
        await e.Lock.WaitAsync();
        try
        {
            var t = e.Table;
            if (t.Phase != RoundPhase.Betting)
                throw new BlackjackRuleException("Betting is closed for this round.");
            var seat = t.FindSeat(userId) ?? throw new BlackjackRuleException("You are not seated.");
            if (seat.PendingBet > 0)
                throw new BlackjackRuleException("You already placed a bet this round.");
            if (amount < t.MinBet || amount > t.MaxBet)
                throw new BlackjackRuleException($"Bet must be between {t.MinBet} and {t.MaxBet}.");

            if (!await TryDebitAsync(userId, amount))
                throw new BlackjackRuleException("Not enough chips for that bet.");

            t.PlaceBet(userId, amount);
            await NotifyChipsAsync(userId);

            // Bots match in with a flat bet so the round can fill.
            foreach (var bot in t.Seats.Where(s => s.Occupied && s.IsBot && s.PendingBet == 0))
                t.PlaceBet(bot.UserId!, BlackjackBot.ChooseBet(t.MinBet, t.MaxBet));

            if (t.AllSeatedHaveBet)
            {
                Cancel(ref e.BettingTimer);
                t.StartRound();
                await ProgressLocked(e);
            }
            else
            {
                ScheduleBetting(tableId, e);
            }

            await BroadcastAsync(e);
        }
        finally { e.Lock.Release(); }
    }

    // ---- Player actions ----------------------------------------------------

    public async Task ActAsync(Guid tableId, string userId, PlayerAction action)
    {
        var e = Require(tableId);
        await e.Lock.WaitAsync();
        try
        {
            var t = e.Table;
            if (!t.IsPlayersTurn(userId))
                throw new BlackjackRuleException("It is not your turn.");

            var seat = t.CurrentSeat!;
            var hand = seat.ActiveHand!;

            if (action == PlayerAction.DoubleDown && hand.Cards.Cards.Count != 2)
                throw new BlackjackRuleException("Double down only on the first two cards.");
            if (action == PlayerAction.Split && !(hand.Cards.IsPair && seat.Hands.Count == 1))
                throw new BlackjackRuleException("You can only split a matching pair once.");

            if (action is PlayerAction.DoubleDown or PlayerAction.Split)
            {
                var extra = t.ExtraWagerFor(userId, action);
                if (extra > 0 && !await TryDebitAsync(userId, extra))
                    throw new BlackjackRuleException("Not enough chips for that move.");
                await NotifyChipsAsync(userId);
            }

            Cancel(ref e.TurnTimer);
            t.Act(userId, action);
            await ProgressLocked(e);
            await BroadcastAsync(e);
        }
        finally { e.Lock.Release(); }
    }

    // ---- Round progression (lock held by caller) ---------------------------

    private async Task ProgressLocked(Entry e)
    {
        var t = e.Table;

        var steps = 0;
        while (t.Phase == RoundPhase.PlayerTurns && t.CurrentSeat is { IsBot: true } bot && steps++ < 200)
        {
            var hand = bot.ActiveHand!;
            var canDouble = hand.Cards.Cards.Count == 2;
            var canSplit = hand.Cards.IsPair && bot.Hands.Count == 1;
            var up = t.Dealer.Cards.Count > 0 ? t.Dealer.Cards[0] : new Card(Rank.Ten, Suit.Spades);
            var action = BlackjackBot.Decide(hand, up, canDouble, canSplit);
            t.Act(bot.UserId!, action);
        }

        if (t.Phase == RoundPhase.Settled)
        {
            Cancel(ref e.TurnTimer);
            await SettleLocked(e);
            ScheduleReset(t.Id, e);
        }
        else if (t.Phase == RoundPhase.PlayerTurns && t.CurrentSeat is { IsBot: false })
        {
            ScheduleTurn(t.Id, e);
        }
    }

    private async Task SettleLocked(Entry e)
    {
        var t = e.Table;
        using var scope = _scopes.CreateScope();
        var wallets = scope.ServiceProvider.GetRequiredService<WalletService>();
        var db = scope.ServiceProvider.GetRequiredService<ShuffleUpDbContext>();

        foreach (var seat in t.Seats.Where(s => s.Occupied && !s.IsBot))
        {
            var wagered = seat.Hands.Sum(h => h.Wager);
            var returned = seat.Hands.Sum(h => h.Return);
            var net = returned - wagered;
            var outcome = Headline(seat);

            if (returned > 0)
            {
                var balance = await wallets.CreditAsync(seat.UserId!, returned);
                await _hub.Clients.User(seat.UserId!).SendAsync("ChipsUpdated", balance);
            }

            db.HandResults.Add(new HandResult
            {
                UserId = seat.UserId!,
                TableId = t.Id,
                RoundId = t.RoundId,
                Outcome = outcome,
                Wagered = wagered,
                NetChips = net,
                PlayedAt = DateTime.UtcNow,
                DetailsJson = JsonSerializer.Serialize(new
                {
                    dealer = t.Dealer.Cards.Select(c => c.Code),
                    dealerValue = t.Dealer.Value,
                    hands = seat.Hands.Select(h => new
                    {
                        cards = h.Cards.Cards.Select(c => c.Code),
                        value = h.Cards.Value,
                        h.Wager,
                        outcome = h.Outcome.ToString(),
                    }),
                }),
            });
        }

        await db.SaveChangesAsync();
    }

    private static string Headline(Seat seat)
    {
        var outcomes = seat.Hands.Select(h => h.Outcome).ToList();
        if (outcomes.Contains(HandOutcome.Blackjack)) return "Blackjack";
        if (outcomes.Contains(HandOutcome.Win)) return "Win";
        if (outcomes.Contains(HandOutcome.Push)) return "Push";
        if (outcomes.All(o => o == HandOutcome.Bust)) return "Bust";
        return "Lose";
    }

    // ---- Timers ------------------------------------------------------------

    private void ScheduleBetting(Guid tableId, Entry e)
    {
        if (e.BettingTimer is not null) return; // already counting down
        var ticket = ++e.BettingTicket;
        e.BettingTimer = new Timer(_ => _ = OnBettingDeadline(tableId, ticket),
            null, BettingSeconds * 1000, Timeout.Infinite);
    }

    private async Task OnBettingDeadline(Guid tableId, int ticket)
    {
        if (!_tables.TryGetValue(tableId, out var e)) return;
        await e.Lock.WaitAsync();
        try
        {
            if (ticket != e.BettingTicket) return;
            Cancel(ref e.BettingTimer);
            var t = e.Table;
            if (t.Phase != RoundPhase.Betting) return;
            if (!t.Seats.Any(s => s.Occupied && s.PendingBet > 0)) return;
            t.StartRound();
            await ProgressLocked(e);
            await BroadcastAsync(e);
        }
        catch (Exception ex) { _log.LogError(ex, "Betting deadline failed for {TableId}", tableId); }
        finally { e.Lock.Release(); }
    }

    private void ScheduleTurn(Guid tableId, Entry e)
    {
        Cancel(ref e.TurnTimer);
        var ticket = ++e.TurnTicket;
        e.TurnTimer = new Timer(_ => _ = OnTurnTimeout(tableId, ticket),
            null, TurnSeconds * 1000, Timeout.Infinite);
    }

    private async Task OnTurnTimeout(Guid tableId, int ticket)
    {
        if (!_tables.TryGetValue(tableId, out var e)) return;
        await e.Lock.WaitAsync();
        try
        {
            if (ticket != e.TurnTicket) return;
            var t = e.Table;
            if (t.Phase != RoundPhase.PlayerTurns || t.CurrentSeat is not { IsBot: false } seat) return;
            // Auto-stand the idle player's active hand.
            t.Act(seat.UserId!, PlayerAction.Stand);
            await ProgressLocked(e);
            await BroadcastAsync(e);
        }
        catch (Exception ex) { _log.LogError(ex, "Turn timeout failed for {TableId}", tableId); }
        finally { e.Lock.Release(); }
    }

    private void ScheduleReset(Guid tableId, Entry e)
    {
        Cancel(ref e.ResetTimer);
        e.ResetTimer = new Timer(_ => _ = OnResetDeadline(tableId),
            null, ResetSeconds * 1000, Timeout.Infinite);
    }

    private async Task OnResetDeadline(Guid tableId)
    {
        if (!_tables.TryGetValue(tableId, out var e)) return;
        await e.Lock.WaitAsync();
        var disposed = false;
        try
        {
            var t = e.Table;
            if (t.Phase != RoundPhase.Settled) return;
            t.ResetForNextRound();
            if (!t.HasHumanPlayers)
            {
                DisposeEntry(tableId, e);
                disposed = true;
            }
            else
            {
                await BroadcastAsync(e);
            }
        }
        catch (Exception ex) { _log.LogError(ex, "Reset failed for {TableId}", tableId); }
        finally { e.Lock.Release(); }

        if (disposed) _log.LogInformation("ShuffleUp table {TableId} disposed after empty reset", tableId);
    }

    // ---- Helpers -----------------------------------------------------------

    private Entry Require(Guid tableId) =>
        _tables.TryGetValue(tableId, out var e) ? e : throw new BlackjackRuleException("Table not found.");

    private async Task BroadcastAsync(Entry e)
    {
        var dto = StateMapper.ToDto(e.Table);
        await _hub.Clients.Group(GroupName(e.Table.Id)).SendAsync("TableState", dto);
    }

    private async Task<bool> TryDebitAsync(string userId, int amount)
    {
        using var scope = _scopes.CreateScope();
        var wallets = scope.ServiceProvider.GetRequiredService<WalletService>();
        return await wallets.TryDebitAsync(userId, amount);
    }

    private async Task NotifyChipsAsync(string userId)
    {
        using var scope = _scopes.CreateScope();
        var wallets = scope.ServiceProvider.GetRequiredService<WalletService>();
        var chips = await wallets.GetChipsAsync(userId);
        await _hub.Clients.User(userId).SendAsync("ChipsUpdated", chips);
    }

    private async Task CreditAndNotifyAsync(string userId, int amount)
    {
        using var scope = _scopes.CreateScope();
        var wallets = scope.ServiceProvider.GetRequiredService<WalletService>();
        var balance = await wallets.CreditAsync(userId, amount);
        await _hub.Clients.User(userId).SendAsync("ChipsUpdated", balance);
    }

    private void DisposeEntry(Guid tableId, Entry e)
    {
        Cancel(ref e.BettingTimer);
        Cancel(ref e.TurnTimer);
        Cancel(ref e.ResetTimer);
        _tables.TryRemove(tableId, out _);
    }

    private static void Cancel(ref Timer? timer)
    {
        timer?.Dispose();
        timer = null;
    }
}
