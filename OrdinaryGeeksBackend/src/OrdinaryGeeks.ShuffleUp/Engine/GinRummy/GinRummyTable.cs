namespace OrdinaryGeeks.ShuffleUp.Engine.GinRummy;

/// <summary>
/// Authoritative state + rules for one game of Gin Rummy (two players). Pure
/// logic; <c>GinRummyTableRegistry</c> wraps it for threading/broadcast.
///
/// <para>Deal 10 each, flip an upcard. The non-dealer may take the upcard or
/// pass; then the dealer may; if both pass the non-dealer draws from stock and
/// play begins. Each turn: draw (stock or discard), then discard — optionally
/// knocking when deadwood ≤ 10 (gin at 0). Scoring is in
/// <see cref="GinRummyScoring"/>.</para>
/// </summary>
public sealed class GinRummyTable
{
    private readonly Random _rng;
    private readonly List<Card> _stock = new();
    private readonly List<Card> _discard = new();
    private Card? _drawnFromDiscard; // can't be discarded back on the same turn

    public Guid Id { get; } = Guid.NewGuid();
    public string Name { get; }
    public string HostUserId { get; }
    public bool IsPrivate { get; }
    public GinScoringMode ScoringMode { get; }
    public int TargetScore { get; }

    public GinSeat[] Seats { get; } =
        Enumerable.Range(0, 2).Select(i => new GinSeat { Index = i }).ToArray();

    public GinPhase Phase { get; private set; } = GinPhase.WaitingForPlayers;
    public int RoundNumber { get; private set; }
    public int DealerIndex { get; private set; } = 1; // seat 0 (first joiner) acts first
    public int CurrentSeatIndex { get; private set; } = -1;
    public int? WinningSeat { get; private set; }
    public GinRoundSummary? LastRound { get; private set; }

    public GinRummyTable(string name, string hostUserId, GinScoringMode mode,
        bool isPrivate = false, int targetScore = 100, Random? rng = null)
    {
        Name = name;
        HostUserId = hostUserId;
        ScoringMode = mode;
        IsPrivate = isPrivate;
        TargetScore = targetScore < 20 ? 100 : targetScore;
        _rng = rng ?? Random.Shared;
    }

    public GinSeat? FindSeat(string userId) => Seats.FirstOrDefault(s => s.UserId == userId);
    public GinSeat CurrentSeat => Seats[CurrentSeatIndex];
    public bool HasHumanPlayers => Seats.Any(s => s.Occupied && !s.IsBot);
    public bool IsFull => Seats.All(s => s.Occupied);

    public int StockCount => _stock.Count;
    public Card? DiscardTop => _discard.Count > 0 ? _discard[^1] : null;
    public Card? DrawnFromDiscard => _drawnFromDiscard;

    // ---- Seating -----------------------------------------------------------

    public GinSeat Seat(string userId, string displayName, bool isBot = false)
    {
        if (FindSeat(userId) is { } existing) return existing;
        if (Phase != GinPhase.WaitingForPlayers) throw new GinRuleException("The game has already started.");
        var seat = Seats.FirstOrDefault(s => !s.Occupied) ?? throw new GinRuleException("Table is full.");
        seat.UserId = userId;
        seat.DisplayName = displayName;
        seat.IsBot = isBot;
        return seat;
    }

    public void FillEmptyWithBots()
    {
        foreach (var seat in Seats.Where(s => !s.Occupied))
        {
            seat.UserId = $"bot:{Guid.NewGuid():N}";
            seat.DisplayName = "CPU";
            seat.IsBot = true;
        }
    }

    public void HandleLeave(string userId)
    {
        var seat = FindSeat(userId);
        if (seat is null) return;
        if (Phase == GinPhase.WaitingForPlayers)
        {
            seat.UserId = null;
            seat.IsBot = false;
            seat.DisplayName = "";
            seat.Hand.Clear();
        }
        else
        {
            seat.IsBot = true;
            seat.DisplayName = $"{seat.DisplayName} (CPU)";
        }
    }

    // ---- Lifecycle ---------------------------------------------------------

    public void StartGame()
    {
        if (!IsFull) throw new GinRuleException("Need two players to start.");
        if (Phase != GinPhase.WaitingForPlayers) throw new GinRuleException("Already started.");
        RoundNumber = 0;
        DealerIndex = 1;
        Deal();
    }

    public void StartNextRound()
    {
        if (Phase != GinPhase.RoundComplete) throw new GinRuleException("Round is not complete.");
        RoundNumber++;
        DealerIndex = 1 - DealerIndex;
        Deal();
    }

    private void Deal()
    {
        var deck = new List<Card>(52);
        foreach (var s in Enum.GetValues<Suit>())
            foreach (var r in Enum.GetValues<Rank>())
                deck.Add(new Card(r, s));
        for (var i = deck.Count - 1; i > 0; i--)
        {
            var j = _rng.Next(i + 1);
            (deck[i], deck[j]) = (deck[j], deck[i]);
        }

        foreach (var seat in Seats) seat.ResetForNewRound();
        _stock.Clear();
        _discard.Clear();
        _drawnFromDiscard = null;

        var nonDealer = 1 - DealerIndex;
        var idx = 0;
        for (var i = 0; i < 10; i++)
        {
            Seats[nonDealer].Hand.Add(deck[idx++]);
            Seats[DealerIndex].Hand.Add(deck[idx++]);
        }
        _discard.Add(deck[idx++]); // upcard
        for (; idx < deck.Count; idx++) _stock.Add(deck[idx]);

        foreach (var seat in Seats) Sort(seat.Hand);

        Phase = GinPhase.UpcardDecision;
        CurrentSeatIndex = nonDealer;
        WinningSeat = null;
    }

    private static void Sort(List<Card> hand) =>
        hand.Sort((a, b) => a.Suit != b.Suit ? a.Suit.CompareTo(b.Suit) : GinCard.Order(a).CompareTo(GinCard.Order(b)));

    // ---- Opening (upcard) --------------------------------------------------

    public void TakeUpcard(string userId)
    {
        if (Phase != GinPhase.UpcardDecision) throw new GinRuleException("Not the upcard decision.");
        var seat = RequireTurn(userId);
        var card = _discard[^1];
        _discard.RemoveAt(_discard.Count - 1);
        seat.Hand.Add(card);
        Sort(seat.Hand);
        seat.HasDrawn = true;
        _drawnFromDiscard = card;
        Phase = GinPhase.Playing; // same seat must now discard
    }

    public void PassUpcard(string userId)
    {
        if (Phase != GinPhase.UpcardDecision) throw new GinRuleException("Not the upcard decision.");
        var seat = RequireTurn(userId);
        var nonDealer = 1 - DealerIndex;

        if (seat.Index == nonDealer)
        {
            // Non-dealer passed — offer it to the dealer.
            CurrentSeatIndex = DealerIndex;
        }
        else
        {
            // Both passed — the non-dealer draws from stock and play begins.
            CurrentSeatIndex = nonDealer;
            var c = _stock[^1];
            _stock.RemoveAt(_stock.Count - 1);
            Seats[nonDealer].Hand.Add(c);
            Sort(Seats[nonDealer].Hand);
            Seats[nonDealer].HasDrawn = true;
            _drawnFromDiscard = null;
            Phase = GinPhase.Playing;
        }
    }

    // ---- Turn (draw / discard) --------------------------------------------

    public void DrawStock(string userId)
    {
        var seat = RequirePlayTurn(userId);
        if (seat.HasDrawn) throw new GinRuleException("You've already drawn — discard now.");
        if (_stock.Count == 0) { Wash(); return; }
        var c = _stock[^1];
        _stock.RemoveAt(_stock.Count - 1);
        seat.Hand.Add(c);
        Sort(seat.Hand);
        seat.HasDrawn = true;
        _drawnFromDiscard = null;
    }

    public void DrawDiscard(string userId)
    {
        var seat = RequirePlayTurn(userId);
        if (seat.HasDrawn) throw new GinRuleException("You've already drawn — discard now.");
        if (_discard.Count == 0) throw new GinRuleException("The discard pile is empty.");
        var c = _discard[^1];
        _discard.RemoveAt(_discard.Count - 1);
        seat.Hand.Add(c);
        Sort(seat.Hand);
        seat.HasDrawn = true;
        _drawnFromDiscard = c;
    }

    public void Discard(string userId, Card card, bool knock)
    {
        var seat = RequirePlayTurn(userId);
        if (!seat.HasDrawn) throw new GinRuleException("Draw a card before discarding.");
        if (!seat.Hand.Contains(card)) throw new GinRuleException("You don't hold that card.");
        if (_drawnFromDiscard is { } drawn && drawn == card)
            throw new GinRuleException("You can't discard the card you just took from the discard pile.");

        seat.Hand.Remove(card);
        _discard.Add(card);
        seat.HasDrawn = false;
        _drawnFromDiscard = null;

        if (knock)
        {
            var deadwood = GinRummyMelds.Deadwood(seat.Hand);
            if (deadwood > GinRummyScoring.KnockThreshold)
                throw new GinRuleException($"Can't knock with {deadwood} deadwood (max {GinRummyScoring.KnockThreshold}).");
            ScoreRound(seat.Index);
            return;
        }

        // Hand to the opponent; if the stock is gone, the round washes out.
        if (_stock.Count == 0) { Wash(); return; }
        CurrentSeatIndex = 1 - seat.Index;
    }

    // ---- Scoring -----------------------------------------------------------

    private void ScoreRound(int knockerSeat)
    {
        var defender = 1 - knockerSeat;
        var summary = GinRummyScoring.ScoreKnock(
            knockerSeat, defender, Seats[knockerSeat].Hand, Seats[defender].Hand);

        var winner = summary.WinnerSeat!.Value;
        Seats[winner].Score += summary.Points;
        Seats[winner].RoundsWon++;
        LastRound = summary;
        CurrentSeatIndex = -1;

        if (ScoringMode == GinScoringMode.SingleHand)
        {
            WinningSeat = winner;
            Phase = GinPhase.GameOver;
        }
        else if (Seats.Any(s => s.Score >= TargetScore))
        {
            // Match over: game bonus to the reacher, box bonus per round won.
            Seats[winner].Score += GinRummyScoring.GameBonus;
            foreach (var s in Seats) s.Score += GinRummyScoring.BoxBonus * s.RoundsWon;
            WinningSeat = Seats.MaxBy(s => s.Score)!.Index;
            Phase = GinPhase.GameOver;
        }
        else
        {
            Phase = GinPhase.RoundComplete;
        }
    }

    private void Wash()
    {
        var seats = Seats.Select(s => new GinSeatResult
        {
            Seat = s.Index,
            Deadwood = GinRummyMelds.Deadwood(s.Hand),
            Delta = 0,
        }).ToList();

        LastRound = new GinRoundSummary { Wash = true, WinnerSeat = null, Points = 0, Seats = seats };
        CurrentSeatIndex = -1;
        Phase = GinPhase.RoundComplete;
    }

    // ---- Helpers -----------------------------------------------------------

    private GinSeat RequireTurn(string userId)
    {
        var seat = FindSeat(userId) ?? throw new GinRuleException("You are not seated here.");
        if (seat.Index != CurrentSeatIndex) throw new GinRuleException("It is not your turn.");
        return seat;
    }

    private GinSeat RequirePlayTurn(string userId)
    {
        if (Phase != GinPhase.Playing) throw new GinRuleException("Not in the playing phase.");
        return RequireTurn(userId);
    }
}
