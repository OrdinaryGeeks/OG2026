namespace OrdinaryGeeks.ShuffleUp.Engine.Poker;

/// <summary>What a seat may legally do right now, and the chip bounds for a
/// bet/raise. <see cref="MinRaiseTo"/>/<see cref="MaxRaiseTo"/> are the *total*
/// the seat's round contribution becomes (poker "bet/raise to X").</summary>
public readonly record struct PokerLegalActions(
    bool CanFold, bool CanCheck, bool CanCall, bool CanBet, bool CanRaise,
    int CallAmount, int MinRaiseTo, int MaxRaiseTo);

/// <summary>
/// Authoritative state + rules shared by every poker variant: seating, blinds,
/// the betting machine (no-limit and limit sizing), side-pot construction, and
/// the showdown. Pure logic — no threading, persistence, or networking (the
/// registry wraps it). Subclasses supply card dealing, street progression, and
/// hand evaluation.
/// </summary>
public abstract class PokerTableBase
{
    private readonly Random _rng;
    private readonly List<Card> _deck = new(52);
    private int _deckPos;
    private int _raisesThisRound;

    public Guid Id { get; } = Guid.NewGuid();
    public string Name { get; }
    public string HostUserId { get; }
    public bool IsPrivate { get; }
    public BettingStructure Structure { get; }
    public ChipModel ChipModel { get; }
    public int MaxSeats { get; }
    public int SmallBlind { get; }
    public int BigBlind { get; }
    public int BuyIn { get; }

    public abstract PokerVariant Variant { get; }

    public PokerSeat[] Seats { get; }
    public PokerPhase Phase { get; protected set; } = PokerPhase.WaitingForPlayers;
    public int ButtonIndex { get; private set; } = -1;
    public int CurrentSeatIndex { get; protected set; } = -1;
    public int StreetIndex { get; protected set; }
    public int CurrentBet { get; private set; }
    public int MinRaiseAmount { get; private set; }
    public List<Card> Board { get; } = new();
    public PokerHandSummary? LastHand { get; private set; }
    public int? WinningSeatIndex { get; private set; }
    public Guid HandId { get; private set; }

    protected PokerTableBase(
        string name, string hostUserId, BettingStructure structure, ChipModel chipModel,
        int maxSeats, int smallBlind, int bigBlind, int buyIn, bool isPrivate, Random? rng)
    {
        Name = name;
        HostUserId = hostUserId;
        Structure = structure;
        ChipModel = chipModel;
        MaxSeats = Math.Clamp(maxSeats, 2, 6);
        SmallBlind = Math.Max(1, smallBlind);
        BigBlind = Math.Max(SmallBlind * 2, bigBlind);
        BuyIn = Math.Max(BigBlind * 2, buyIn);
        IsPrivate = isPrivate;
        _rng = rng ?? Random.Shared;
        Seats = Enumerable.Range(0, MaxSeats).Select(i => new PokerSeat { Index = i }).ToArray();
    }

    // ---- Queries -----------------------------------------------------------

    public PokerSeat? FindSeat(string userId) => Seats.FirstOrDefault(s => s.UserId == userId);
    public bool HasHumanPlayers => Seats.Any(s => s.Occupied && !s.IsBot);
    public int OccupiedCount => Seats.Count(s => s.Occupied);
    public bool IsFull => OccupiedCount >= MaxSeats;
    public int PotTotal => Seats.Sum(s => s.CommittedThisHand);
    public PokerSeat? CurrentSeat => CurrentSeatIndex >= 0 ? Seats[CurrentSeatIndex] : null;

    /// <summary>Bet size for the current street under a limit structure
    /// (small bet early, double on the later streets).</summary>
    public int StreetBet
    {
        get
        {
            var bigStreet = Variant == PokerVariant.Holdem ? StreetIndex >= 2 : StreetIndex >= 1;
            return bigStreet ? BigBlind * 2 : BigBlind;
        }
    }

    public string StreetLabel => Phase switch
    {
        PokerPhase.Drawing => "Draw",
        PokerPhase.Showdown or PokerPhase.HandComplete or PokerPhase.GameOver => "Showdown",
        _ => StreetName(StreetIndex),
    };

    protected abstract string StreetName(int streetIndex);

    public int ToCall(int seatIndex)
    {
        var seat = Seats[seatIndex];
        return Math.Min(Math.Max(0, CurrentBet - seat.CommittedThisRound), seat.Stack);
    }

    // ---- Seating -----------------------------------------------------------

    public PokerSeat SeatPlayer(string userId, string displayName, int stack, bool isBot = false)
    {
        if (FindSeat(userId) is { } existing) return existing;
        if (Phase != PokerPhase.WaitingForPlayers)
            throw new PokerRuleException("The game has already started.");
        var seat = Seats.FirstOrDefault(s => !s.Occupied)
            ?? throw new PokerRuleException("Table is full.");
        seat.UserId = userId;
        seat.DisplayName = displayName;
        seat.IsBot = isBot;
        seat.Stack = stack;
        seat.BoughtIn = stack;
        seat.CashedOut = false;
        return seat;
    }

    public void FillEmptyWithBots(int stack)
    {
        var n = 1;
        foreach (var seat in Seats.Where(s => !s.Occupied))
        {
            seat.UserId = $"bot:{Guid.NewGuid():N}";
            seat.DisplayName = $"CPU {n++}";
            seat.IsBot = true;
            seat.Stack = stack;
            seat.BoughtIn = stack;
        }
    }

    /// <summary>Flags a player to leave. Pre-game / between hands the seat is freed
    /// at once; mid-hand the player is folded so the pot can settle and the seat is
    /// freed at the next deal.</summary>
    public void RequestLeave(string userId)
    {
        var seat = FindSeat(userId);
        if (seat is null) return;
        seat.LeaveRequested = true;

        if (Phase is PokerPhase.WaitingForPlayers or PokerPhase.HandComplete or PokerPhase.GameOver)
        {
            FreeSeat(seat);
            return;
        }

        if (!seat.Folded && seat.InHand)
        {
            seat.Folded = true;
            seat.HasActedThisRound = true;
            var wasCurrent = CurrentSeatIndex == seat.Index;
            if (Phase == PokerPhase.Betting && wasCurrent) AfterAction();
            else if (Phase == PokerPhase.Drawing && wasCurrent) AdvanceDraw();
        }
    }

    private static void FreeSeat(PokerSeat seat)
    {
        seat.UserId = null;
        seat.IsBot = false;
        seat.DisplayName = "";
        seat.Stack = 0;
        seat.LeaveRequested = false;
        seat.CashedOut = false;
        seat.BoughtIn = 0;
        seat.ResetForNewHand();
    }

    // ---- Hand lifecycle ----------------------------------------------------

    public void StartGame()
    {
        if (Phase != PokerPhase.WaitingForPlayers) throw new PokerRuleException("Already started.");
        if (Seats.Count(s => s.Occupied && s.Stack > 0) < 2)
            throw new PokerRuleException("Need at least two funded players to start.");
        ButtonIndex = Seats.First(s => s.Occupied && s.Stack > 0).Index;
        DealHand();
    }

    public void StartNextHand()
    {
        if (Phase != PokerPhase.HandComplete) throw new PokerRuleException("Hand is not complete.");
        foreach (var s in Seats.Where(s => s.LeaveRequested || (s.Occupied && s.Stack <= 0)))
        {
            if (s.LeaveRequested) FreeSeat(s);
        }
        if (Seats.Count(s => s.Occupied && s.Stack > 0) < 2) { EnterGameOver(); return; }
        DealHand();
    }

    private void DealHand()
    {
        var funded = Seats.Where(s => s.Occupied && s.Stack > 0 && !s.LeaveRequested).ToList();
        if (funded.Count < 2) { EnterGameOver(); return; }

        ButtonIndex = NextSeat(ButtonIndex, s => s.Occupied && s.Stack > 0 && !s.LeaveRequested);

        foreach (var s in Seats) s.ResetForNewHand();
        foreach (var s in funded) s.InHand = true;

        Board.Clear();
        LastHand = null;
        WinningSeatIndex = null;
        CurrentBet = 0;
        MinRaiseAmount = BigBlind;
        StreetIndex = 0;
        _raisesThisRound = 0;
        HandId = Guid.NewGuid();

        BuildDeck();
        DealNewHand();

        // Blinds. Heads-up: the button is the small blind and acts first pre-flop.
        var headsUp = funded.Count == 2;
        var sbSeat = headsUp ? ButtonIndex : NextSeat(ButtonIndex, s => s.InHand);
        var bbSeat = NextSeat(sbSeat, s => s.InHand);
        PostBlind(Seats[sbSeat], SmallBlind);
        PostBlind(Seats[bbSeat], BigBlind);
        CurrentBet = BigBlind;
        MinRaiseAmount = BigBlind;

        Phase = PokerPhase.Betting;
        var firstToAct = headsUp ? ButtonIndex : NextSeat(bbSeat, s => s.InHand);
        CurrentSeatIndex = firstToAct;
        if (!Seats[CurrentSeatIndex].CanAct) AfterAction();
    }

    private void PostBlind(PokerSeat seat, int amount)
    {
        var pay = Math.Min(amount, seat.Stack);
        seat.Stack -= pay;
        seat.CommittedThisRound += pay;
        seat.CommittedThisHand += pay;
        if (seat.Stack == 0) seat.AllIn = true;
    }

    // ---- Betting -----------------------------------------------------------

    public PokerLegalActions LegalActions(int seatIndex)
    {
        if (Phase != PokerPhase.Betting || seatIndex != CurrentSeatIndex)
            return default;
        var seat = Seats[seatIndex];
        if (!seat.CanAct) return default;

        var toCall = ToCall(seatIndex);
        var canCheck = toCall == 0;
        var canCall = toCall > 0;
        var canFold = true;

        var raisesCapped = Structure == BettingStructure.Limit && _raisesThisRound >= 4;
        var canAggress = seat.Stack > toCall && !raisesCapped;

        var isBet = CurrentBet == 0;
        var canBet = isBet && canAggress;
        var canRaise = !isBet && canAggress;

        var (minTo, maxTo) = (0, 0);
        if (canBet || canRaise)
        {
            var maxRaiseTo = seat.CommittedThisRound + seat.Stack; // all-in ceiling
            if (Structure == BettingStructure.Limit)
            {
                var to = CurrentBet + StreetBet;
                minTo = maxTo = Math.Min(to, maxRaiseTo);
            }
            else
            {
                minTo = Math.Min(CurrentBet + MinRaiseAmount, maxRaiseTo);
                maxTo = maxRaiseTo;
            }
        }

        return new PokerLegalActions(canFold, canCheck, canCall, canBet, canRaise,
            seat.CommittedThisRound + toCall, minTo, maxTo);
    }

    public void Act(string userId, PokerActionType type, int amount = 0)
    {
        if (Phase != PokerPhase.Betting) throw new PokerRuleException("Not a betting round.");
        var seat = Seats[CurrentSeatIndex];
        if (seat.UserId != userId) throw new PokerRuleException("It is not your turn.");
        if (!seat.CanAct) throw new PokerRuleException("You cannot act right now.");

        var legal = LegalActions(seat.Index);
        var toCall = ToCall(seat.Index);

        switch (type)
        {
            case PokerActionType.Fold:
                seat.Folded = true;
                seat.HasActedThisRound = true;
                break;

            case PokerActionType.Check:
                if (toCall != 0) throw new PokerRuleException("You can't check facing a bet.");
                seat.HasActedThisRound = true;
                break;

            case PokerActionType.Call:
                if (toCall == 0) throw new PokerRuleException("Nothing to call — check instead.");
                Commit(seat, toCall);
                seat.HasActedThisRound = true;
                break;

            case PokerActionType.Bet:
            case PokerActionType.Raise:
                ApplyAggression(seat, type, amount, legal);
                break;

            default:
                throw new PokerRuleException("Unknown action.");
        }

        AfterAction();
    }

    private void ApplyAggression(PokerSeat seat, PokerActionType type, int amount, PokerLegalActions legal)
    {
        var wantBet = CurrentBet == 0;
        if (type == PokerActionType.Bet && !wantBet) throw new PokerRuleException("There's already a bet — raise instead.");
        if (type == PokerActionType.Raise && wantBet) throw new PokerRuleException("Nothing to raise — bet instead.");
        if (!legal.CanBet && !legal.CanRaise) throw new PokerRuleException("You can't raise right now.");

        if (Structure == BettingStructure.Limit) amount = legal.MinRaiseTo;

        var maxTo = seat.CommittedThisRound + seat.Stack;
        var isAllIn = amount >= maxTo;
        if (isAllIn) amount = maxTo;
        else if (amount < legal.MinRaiseTo)
            throw new PokerRuleException($"Minimum is {legal.MinRaiseTo}.");
        if (amount <= seat.CommittedThisRound)
            throw new PokerRuleException("Raise must exceed your current bet.");

        var raiseIncrement = amount - CurrentBet;
        var add = amount - seat.CommittedThisRound;
        Commit(seat, add);

        // A full raise re-opens the action and resets the minimum raise.
        if (raiseIncrement >= MinRaiseAmount || CurrentBet == 0)
            MinRaiseAmount = Math.Max(MinRaiseAmount, Math.Max(raiseIncrement, BigBlind));

        CurrentBet = Math.Max(CurrentBet, amount);
        _raisesThisRound++;

        foreach (var other in Seats.Where(o => o.CanAct && o.Index != seat.Index))
            other.HasActedThisRound = false;
        seat.HasActedThisRound = true;
    }

    private static void Commit(PokerSeat seat, int chips)
    {
        chips = Math.Min(chips, seat.Stack);
        seat.Stack -= chips;
        seat.CommittedThisRound += chips;
        seat.CommittedThisHand += chips;
        if (seat.Stack == 0) seat.AllIn = true;
    }

    private void AfterAction()
    {
        var live = Seats.Where(s => s.InHand && !s.Folded).ToList();
        if (live.Count <= 1)
        {
            AwardToLastStanding(live.Count == 1 ? live[0] : null);
            return;
        }

        if (BettingRoundComplete())
            CloseRound();
        else
        {
            var next = NextToAct(CurrentSeatIndex);
            if (next < 0) CloseRound();
            else CurrentSeatIndex = next;
        }
    }

    private bool BettingRoundComplete()
    {
        var actors = Seats.Where(s => s.CanAct).ToList();
        if (actors.Count == 0) return true;
        return actors.All(s => s.HasActedThisRound && s.CommittedThisRound == CurrentBet);
    }

    private int NextToAct(int from)
    {
        for (var offset = 1; offset <= MaxSeats; offset++)
        {
            var i = (from + offset) % MaxSeats;
            var s = Seats[i];
            if (s.CanAct && (!s.HasActedThisRound || s.CommittedThisRound < CurrentBet))
                return i;
        }
        return -1;
    }

    private void CloseRound()
    {
        foreach (var s in Seats) s.ResetForNewRound();
        CurrentBet = 0;
        MinRaiseAmount = BigBlind;
        _raisesThisRound = 0;
        OnStreetClosed();
    }

    /// <summary>Opens a fresh betting round on a post-flop / post-draw street. If
    /// fewer than two players can still act, there is no betting — the subclass
    /// should keep advancing streets toward showdown.</summary>
    protected bool TryOpenBettingRound()
    {
        if (Seats.Count(s => s.CanAct) < 2) return false;
        Phase = PokerPhase.Betting;
        CurrentSeatIndex = NextSeat(ButtonIndex, s => s.CanAct);
        return true;
    }

    // ---- Draw step (used by Five-Card Draw) --------------------------------

    protected void EnterDrawPhase()
    {
        Phase = PokerPhase.Drawing;
        var first = NextSeat(ButtonIndex, s => s.InHand && !s.Folded);
        CurrentSeatIndex = Seats[first].InHand && !Seats[first].Folded ? first : -1;
        // skip players who can't draw (folded) handled by InHand && !Folded filter
        foreach (var s in Seats) s.HasActedThisRound = false;
        if (CurrentSeat is null || CurrentSeat.Folded) AdvanceDraw();
    }

    public void Discard(string userId, IReadOnlyList<Card> cards)
    {
        if (Phase != PokerPhase.Drawing) throw new PokerRuleException("Not the draw phase.");
        var seat = Seats[CurrentSeatIndex];
        if (seat.UserId != userId) throw new PokerRuleException("It is not your turn to draw.");
        if (cards.Count > 3) throw new PokerRuleException("You may discard at most three cards.");
        foreach (var c in cards)
            if (!seat.Cards.Contains(c)) throw new PokerRuleException("You don't hold that card.");

        foreach (var c in cards.Distinct())
        {
            seat.Cards.Remove(c);
            seat.Cards.Add(Draw());
        }
        seat.HasActedThisRound = true;
        AdvanceDraw();
    }

    private void AdvanceDraw()
    {
        for (var offset = 1; offset <= MaxSeats; offset++)
        {
            var i = (CurrentSeatIndex + offset) % MaxSeats;
            var s = Seats[i];
            if (s.InHand && !s.Folded && !s.HasActedThisRound)
            {
                CurrentSeatIndex = i;
                return;
            }
        }
        FinishDraw();
    }

    private void FinishDraw()
    {
        StreetIndex = 1;
        foreach (var s in Seats) s.ResetForNewRound();
        CurrentBet = 0;
        MinRaiseAmount = BigBlind;
        _raisesThisRound = 0;
        if (!TryOpenBettingRound()) GoToShowdown();
    }

    // ---- Showdown / settlement --------------------------------------------

    protected void GoToShowdown()
    {
        Phase = PokerPhase.Showdown;
        var pots = BuildPots();
        var live = Seats.Where(s => s.InHand && !s.Folded).ToList();

        var summary = new PokerHandSummary
        {
            Board = Board.Select(c => c.Code).ToList(),
            Pot = pots.Sum(p => p.Amount),
        };

        var winnings = new int[MaxSeats];
        var ranks = new Dictionary<int, HandRank>();
        foreach (var s in live) ranks[s.Index] = Evaluate(s);

        foreach (var pot in pots)
        {
            var contenders = pot.EligibleSeats.Where(i => ranks.ContainsKey(i)).ToList();
            if (contenders.Count == 0) continue;
            var best = contenders.Max(i => ranks[i]);
            var winners = contenders.Where(i => ranks[i].CompareTo(best) == 0).ToList();
            DistributePot(pot.Amount, winners, winnings);
        }

        for (var i = 0; i < MaxSeats; i++) Seats[i].Stack += winnings[i];

        foreach (var s in live)
        {
            summary.Seats.Add(new PokerSeatResult
            {
                Seat = s.Index,
                NetChips = winnings[s.Index] - s.CommittedThisHand,
                Won = winnings[s.Index] > 0,
                ShowedDown = live.Count > 1,
                HandLabel = ranks[s.Index].Describe(),
                RevealedCards = s.Cards.Select(c => c.Code).ToList(),
            });
        }
        foreach (var s in Seats.Where(s => s.InHand && s.Folded))
            summary.Seats.Add(new PokerSeatResult
            {
                Seat = s.Index,
                NetChips = -s.CommittedThisHand,
                Won = false,
                ShowedDown = false,
            });

        LastHand = summary;
        Settle();
    }

    private void AwardToLastStanding(PokerSeat? winner)
    {
        Phase = PokerPhase.Showdown;
        var pot = PotTotal;
        var summary = new PokerHandSummary
        {
            Board = Board.Select(c => c.Code).ToList(),
            Pot = pot,
        };
        if (winner is not null)
        {
            winner.Stack += pot;
            summary.Seats.Add(new PokerSeatResult
            {
                Seat = winner.Index,
                NetChips = pot - winner.CommittedThisHand,
                Won = true,
                ShowedDown = false,
            });
            foreach (var s in Seats.Where(s => s.InHand && s.Index != winner.Index))
                summary.Seats.Add(new PokerSeatResult
                {
                    Seat = s.Index, NetChips = -s.CommittedThisHand, Won = false, ShowedDown = false,
                });
        }
        LastHand = summary;
        Settle();
    }

    /// <summary>Builds the main + side pots from each seat's total contribution.
    /// Folded seats' chips stay in the pots but they aren't eligible to win.</summary>
    private List<Pot> BuildPots()
    {
        var remaining = Seats.ToDictionary(s => s.Index, s => s.CommittedThisHand);
        var pots = new List<Pot>();

        while (remaining.Values.Any(v => v > 0))
        {
            var contributors = remaining.Where(kv => kv.Value > 0).Select(kv => kv.Key).ToList();
            var level = contributors.Min(i => remaining[i]);
            var pot = new Pot { Amount = level * contributors.Count };
            foreach (var i in contributors)
            {
                remaining[i] -= level;
                if (Seats[i].InHand && !Seats[i].Folded) pot.EligibleSeats.Add(i);
            }
            // Merge into the previous pot when the eligible set is identical.
            if (pots.Count > 0 && pots[^1].EligibleSeats.SequenceEqual(pot.EligibleSeats))
                pots[^1].Amount += pot.Amount;
            else
                pots.Add(pot);
        }
        return pots;
    }

    private void DistributePot(int amount, List<int> winners, int[] winnings)
    {
        if (winners.Count == 0) return;
        var share = amount / winners.Count;
        var remainder = amount % winners.Count;
        // Order winners starting left of the button so the odd chip goes there.
        var ordered = winners
            .OrderBy(i => (i - ButtonIndex - 1 + MaxSeats) % MaxSeats)
            .ToList();
        foreach (var i in ordered) winnings[i] += share;
        for (var r = 0; r < remainder; r++) winnings[ordered[r]] += 1;
    }

    private void Settle()
    {
        if (Seats.Count(s => s.Occupied && s.Stack > 0 && !s.LeaveRequested) < 2)
            EnterGameOver();
        else
            Phase = PokerPhase.HandComplete;
        CurrentSeatIndex = -1;
    }

    private void EnterGameOver()
    {
        Phase = PokerPhase.GameOver;
        CurrentSeatIndex = -1;
        var standing = Seats.Where(s => s.Occupied && s.Stack > 0).ToList();
        WinningSeatIndex = standing.Count == 1 ? standing[0].Index : null;
    }

    // ---- Deck helpers (subclasses deal) ------------------------------------

    private void BuildDeck()
    {
        _deck.Clear();
        foreach (var s in Enum.GetValues<Suit>())
            foreach (var r in Enum.GetValues<Rank>())
                _deck.Add(new Card(r, s));
        for (var i = _deck.Count - 1; i > 0; i--)
        {
            var j = _rng.Next(i + 1);
            (_deck[i], _deck[j]) = (_deck[j], _deck[i]);
        }
        _deckPos = 0;
    }

    protected Card Draw() => _deck[_deckPos++];

    protected int NextSeat(int from, Func<PokerSeat, bool> predicate)
    {
        for (var offset = 1; offset <= MaxSeats; offset++)
        {
            var i = (from + offset) % MaxSeats;
            if (predicate(Seats[i])) return i;
        }
        return from;
    }

    // ---- Subclass hooks ----------------------------------------------------

    /// <summary>Deal the opening cards for a new hand (hole cards / full hands).</summary>
    protected abstract void DealNewHand();

    /// <summary>Advance past the just-closed betting round: deal the next community
    /// cards / enter the draw / go to showdown. Implementations use
    /// <see cref="TryOpenBettingRound"/>, <see cref="EnterDrawPhase"/>,
    /// <see cref="GoToShowdown"/>.</summary>
    protected abstract void OnStreetClosed();

    /// <summary>Best five-card rank for a live seat at showdown.</summary>
    protected abstract HandRank Evaluate(PokerSeat seat);
}
