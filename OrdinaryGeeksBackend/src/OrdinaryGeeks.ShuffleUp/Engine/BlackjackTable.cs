namespace OrdinaryGeeks.ShuffleUp.Engine;

/// <summary>
/// The authoritative state and rules for one blackjack table. Pure game logic:
/// no threading, no persistence, no networking. The registry wraps it with a
/// lock, drives bots/timers, escrows chips, and broadcasts state.
///
/// <para>Money: the engine only tracks each hand's <see cref="PlayerHand.Wager"/>
/// and computes a gross <see cref="PlayerHand.Return"/> at settlement. The
/// registry is responsible for escrowing wagers out of the wallet (at bet /
/// double / split time) and crediting the returns back.</para>
///
/// <para>House rules: 6-deck shoe, blackjack pays 3:2, dealer stands on all 17
/// (including soft 17), dealer peeks for a natural, no re-splitting, double
/// allowed on any two cards and after a split, split aces draw one card each.</para>
/// </summary>
public sealed class BlackjackTable
{
    private readonly Deck _deck;

    public Guid Id { get; } = Guid.NewGuid();
    public string Name { get; }
    public string HostUserId { get; }
    public bool IsPrivate { get; }
    public int MaxSeats { get; }
    public int MinBet { get; }
    public int MaxBet { get; }

    public RoundPhase Phase { get; private set; } = RoundPhase.Betting;
    public Guid RoundId { get; private set; }
    public List<Seat> Seats { get; }
    public Hand Dealer { get; private set; } = new();
    public bool DealerHoleHidden { get; private set; }
    public int CurrentSeatIndex { get; private set; } = -1;

    public BlackjackTable(
        string name, string hostUserId, int maxSeats = 5, bool isPrivate = false,
        int minBet = 10, int maxBet = 500, Random? rng = null)
    {
        Name = name;
        HostUserId = hostUserId;
        MaxSeats = Math.Clamp(maxSeats, 1, 7);
        IsPrivate = isPrivate;
        MinBet = minBet;
        MaxBet = maxBet;
        _deck = new Deck(6, rng);
        Seats = Enumerable.Range(0, MaxSeats).Select(i => new Seat { Index = i }).ToList();
    }

    public Seat? FindSeat(string userId) => Seats.FirstOrDefault(s => s.UserId == userId);
    public Seat? CurrentSeat => CurrentSeatIndex >= 0 ? Seats[CurrentSeatIndex] : null;
    public bool HasHumanPlayers => Seats.Any(s => s.Occupied && !s.IsBot);

    // ---- Seating -----------------------------------------------------------

    public Seat Seat(string userId, string displayName, bool isBot = false)
    {
        if (FindSeat(userId) is { } existing) return existing;
        var seat = Seats.FirstOrDefault(s => !s.Occupied)
            ?? throw new BlackjackRuleException("Table is full.");
        seat.UserId = userId;
        seat.DisplayName = displayName;
        seat.IsBot = isBot;
        seat.ResetForNewRound();
        return seat;
    }

    /// <summary>Removes a player. Returns any still-escrowed pending bet that the
    /// caller (registry) should refund (only meaningful during the betting phase).</summary>
    public int Unseat(string userId)
    {
        var seat = FindSeat(userId);
        if (seat is null) return 0;
        var refund = Phase == RoundPhase.Betting ? seat.PendingBet : 0;
        seat.UserId = null;
        seat.IsBot = false;
        seat.DisplayName = "";
        seat.LeaveRequested = false;
        seat.ResetForNewRound();
        return refund;
    }

    /// <summary>Handle a leave request. During betting/settlement the seat is freed
    /// immediately (returning any pending bet to refund). Mid-round the seat is
    /// flagged and its hands auto-stood so the round can finish; the registry drops
    /// the seat at the next reset.</summary>
    public int RequestLeave(string userId)
    {
        var seat = FindSeat(userId);
        if (seat is null) return 0;
        if (Phase is RoundPhase.Betting or RoundPhase.Settled)
            return Unseat(userId);

        seat.LeaveRequested = true;
        var wasCurrent = CurrentSeat == seat;
        foreach (var h in seat.Hands) h.IsResolved = true;
        if (wasCurrent) AdvanceToNextActor();
        return 0;
    }

    // ---- Betting -----------------------------------------------------------

    public void PlaceBet(string userId, int amount)
    {
        if (Phase != RoundPhase.Betting)
            throw new BlackjackRuleException("Betting is closed for this round.");
        var seat = FindSeat(userId) ?? throw new BlackjackRuleException("You are not seated.");
        if (amount < MinBet || amount > MaxBet)
            throw new BlackjackRuleException($"Bet must be between {MinBet} and {MaxBet}.");
        seat.PendingBet = amount;
    }

    public bool AllSeatedHaveBet =>
        Seats.Any(s => s.Occupied) && Seats.Where(s => s.Occupied).All(s => s.PendingBet > 0);

    /// <summary>Deals a new round from the seats that have a pending bet. Seats
    /// without a bet sit the round out. Throws if nobody has bet.</summary>
    public void StartRound()
    {
        if (Phase != RoundPhase.Betting)
            throw new BlackjackRuleException("Round already in progress.");
        var bettors = Seats.Where(s => s.Occupied && s.PendingBet > 0).ToList();
        if (bettors.Count == 0)
            throw new BlackjackRuleException("No bets placed.");

        _deck.MaybeReshuffle();
        RoundId = Guid.NewGuid();
        Dealer = new Hand();
        DealerHoleHidden = true;

        foreach (var seat in bettors)
        {
            seat.Hands.Clear();
            seat.ActiveHandIndex = 0;
            seat.Hands.Add(new PlayerHand { Wager = seat.PendingBet });
        }

        // Standard deal order: one card to each player, one up to dealer,
        // a second to each player, the dealer hole card.
        foreach (var seat in bettors) seat.Hands[0].Cards.Add(_deck.Draw());
        Dealer.Add(_deck.Draw());
        foreach (var seat in bettors) seat.Hands[0].Cards.Add(_deck.Draw());
        Dealer.Add(_deck.Draw());

        Phase = RoundPhase.PlayerTurns;

        // Player naturals can't act.
        foreach (var seat in bettors)
            if (seat.Hands[0].Cards.IsBlackjack) seat.Hands[0].IsResolved = true;

        // Dealer peek: a dealer natural ends the round before anyone acts.
        if (Dealer.IsBlackjack)
        {
            Settle();
            return;
        }

        AdvanceToNextActor(startFresh: true);
    }

    // ---- Player actions ----------------------------------------------------

    public bool IsPlayersTurn(string userId) =>
        Phase == RoundPhase.PlayerTurns && CurrentSeat?.UserId == userId;

    /// <summary>The chips the registry must escrow before a double/split is
    /// applied (equal to the active hand's current wager). 0 if not applicable.</summary>
    public int ExtraWagerFor(string userId, PlayerAction action)
    {
        var hand = RequireActiveHand(userId);
        return action is PlayerAction.DoubleDown or PlayerAction.Split ? hand.Wager : 0;
    }

    public void Act(string userId, PlayerAction action)
    {
        var seat = CurrentSeat;
        if (Phase != RoundPhase.PlayerTurns || seat is null || seat.UserId != userId)
            throw new BlackjackRuleException("It is not your turn.");
        var hand = seat.ActiveHand ?? throw new BlackjackRuleException("No active hand.");

        switch (action)
        {
            case PlayerAction.Hit:
                hand.Cards.Add(_deck.Draw());
                if (hand.Cards.IsBust)
                {
                    hand.IsResolved = true;
                    AdvanceToNextActor();
                }
                break;

            case PlayerAction.Stand:
                hand.IsResolved = true;
                AdvanceToNextActor();
                break;

            case PlayerAction.DoubleDown:
                if (hand.Cards.Cards.Count != 2)
                    throw new BlackjackRuleException("Double down only on the first two cards.");
                hand.Wager *= 2;
                hand.IsDoubled = true;
                hand.Cards.Add(_deck.Draw());
                hand.IsResolved = true;
                AdvanceToNextActor();
                break;

            case PlayerAction.Split:
                Split(seat, hand);
                break;
        }
    }

    private void Split(Seat seat, PlayerHand hand)
    {
        if (!hand.Cards.IsPair)
            throw new BlackjackRuleException("You can only split a matching pair.");
        if (seat.Hands.Count != 1)
            throw new BlackjackRuleException("Re-splitting is not allowed.");

        var wasAces = hand.Cards.Cards[0].Rank == Rank.Ace;
        var second = hand.Cards.Cards[1];

        var newHand = new PlayerHand { Wager = hand.Wager, FromSplit = true };
        hand.FromSplit = true;

        // Rebuild the first hand to keep just its first card, then deal one to each.
        var first = hand.Cards.Cards[0];
        hand.Cards.Clear();
        hand.Cards.Add(first);
        newHand.Cards.Add(second);
        seat.Hands.Add(newHand);

        hand.Cards.Add(_deck.Draw());
        newHand.Cards.Add(_deck.Draw());

        if (wasAces)
        {
            // Split aces get exactly one card each and stand automatically.
            hand.IsResolved = true;
            newHand.IsResolved = true;
            AdvanceToNextActor();
        }
        // Otherwise the player keeps acting on the first split hand.
    }

    // ---- Turn progression --------------------------------------------------

    private void AdvanceToNextActor(bool startFresh = false)
    {
        if (!startFresh && CurrentSeat is { } seat)
        {
            // Move to the next unresolved hand within the current seat first.
            for (var h = seat.ActiveHandIndex + 1; h < seat.Hands.Count; h++)
            {
                if (!seat.Hands[h].IsResolved)
                {
                    seat.ActiveHandIndex = h;
                    return;
                }
            }
        }

        var from = startFresh ? 0 : CurrentSeatIndex + 1;
        for (var i = from; i < Seats.Count; i++)
        {
            var s = Seats[i];
            if (!s.Occupied || s.Hands.Count == 0) continue;
            var idx = s.Hands.FindIndex(h => !h.IsResolved);
            if (idx >= 0)
            {
                CurrentSeatIndex = i;
                s.ActiveHandIndex = idx;
                return;
            }
        }

        // No one left to act.
        CurrentSeatIndex = -1;
        PlayDealer();
    }

    private void PlayDealer()
    {
        Phase = RoundPhase.DealerPlay;
        DealerHoleHidden = false;

        var anyLive = Seats.SelectMany(s => s.Hands).Any(h => !h.Cards.IsBust);
        if (anyLive)
        {
            while (Dealer.Value < 17)
                Dealer.Add(_deck.Draw());
        }

        Settle();
    }

    private void Settle()
    {
        DealerHoleHidden = false;
        var dealerBlackjack = Dealer.IsBlackjack;
        var dealerValue = Dealer.Value;
        var dealerBust = Dealer.IsBust;

        foreach (var seat in Seats.Where(s => s.Occupied))
        {
            foreach (var hand in seat.Hands)
            {
                if (hand.Cards.IsBust)
                {
                    hand.Outcome = HandOutcome.Bust;
                    hand.Return = 0;
                }
                else if (hand.Cards.IsBlackjack && !hand.FromSplit)
                {
                    if (dealerBlackjack) { hand.Outcome = HandOutcome.Push; hand.Return = hand.Wager; }
                    else { hand.Outcome = HandOutcome.Blackjack; hand.Return = hand.Wager + (hand.Wager * 3) / 2; }
                }
                else if (dealerBlackjack)
                {
                    hand.Outcome = HandOutcome.Lose;
                    hand.Return = 0;
                }
                else if (dealerBust || hand.Cards.Value > dealerValue)
                {
                    hand.Outcome = HandOutcome.Win;
                    hand.Return = hand.Wager * 2;
                }
                else if (hand.Cards.Value == dealerValue)
                {
                    hand.Outcome = HandOutcome.Push;
                    hand.Return = hand.Wager;
                }
                else
                {
                    hand.Outcome = HandOutcome.Lose;
                    hand.Return = 0;
                }
            }
        }

        Phase = RoundPhase.Settled;
    }

    /// <summary>Clears hands and reopens betting for the next round. Empty/bot
    /// bookkeeping is reset; the registry decides who stays seated.</summary>
    public void ResetForNextRound()
    {
        foreach (var seat in Seats)
        {
            if (seat.LeaveRequested)
            {
                seat.UserId = null;
                seat.IsBot = false;
                seat.DisplayName = "";
                seat.LeaveRequested = false;
            }
            seat.ResetForNewRound();
        }
        Dealer = new Hand();
        DealerHoleHidden = false;
        CurrentSeatIndex = -1;
        Phase = RoundPhase.Betting;
    }

    private PlayerHand RequireActiveHand(string userId)
    {
        var seat = FindSeat(userId) ?? throw new BlackjackRuleException("You are not seated.");
        return seat.ActiveHand ?? throw new BlackjackRuleException("No active hand.");
    }
}
