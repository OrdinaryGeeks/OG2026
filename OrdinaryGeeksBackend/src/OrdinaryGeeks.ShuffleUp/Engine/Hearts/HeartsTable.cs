namespace OrdinaryGeeks.ShuffleUp.Engine.Hearts;

/// <summary>
/// Authoritative state + rules for one game of Hearts (cutthroat, four players,
/// no partnerships). Pure logic; the registry wraps it for threading/broadcast.
///
/// <para>Rules: pass three cards (L/R/across/hold, rotating); the 2♣ leads the
/// first trick; follow suit if able; no hearts or Q♠ on the first trick; hearts
/// can't be led until broken; hearts = 1 point, Q♠ = 13. Shooting the moon (all
/// 26) gives the other three players 26 each. Lowest score wins; game to
/// <see cref="TargetScore"/>.</para>
/// </summary>
public sealed class HeartsTable
{
    private static readonly Card TwoClubs = new(Rank.Two, Suit.Clubs);
    private static readonly Card QueenSpades = new(Rank.Queen, Suit.Spades);

    private readonly Random _rng;

    public Guid Id { get; } = Guid.NewGuid();
    public string Name { get; }
    public string HostUserId { get; }
    public bool IsPrivate { get; }
    public int TargetScore { get; }

    public HeartsSeat[] Seats { get; } =
        Enumerable.Range(0, 4).Select(i => new HeartsSeat { Index = i }).ToArray();

    public HeartsPhase Phase { get; private set; } = HeartsPhase.WaitingForPlayers;
    public int HandNumber { get; private set; }
    public PassDirection PassDirection { get; private set; } = PassDirection.Left;
    public int CurrentSeatIndex { get; private set; } = -1;
    public bool HeartsBroken { get; private set; }
    public List<TrickPlay> CurrentTrick { get; } = new();
    public int TrickNumber { get; private set; }
    public int? WinningSeat { get; private set; }
    public HeartsHandSummary? LastHand { get; private set; }

    public HeartsTable(string name, string hostUserId, bool isPrivate = false, int targetScore = 100, Random? rng = null)
    {
        Name = name;
        HostUserId = hostUserId;
        IsPrivate = isPrivate;
        TargetScore = targetScore < 20 ? 100 : targetScore;
        _rng = rng ?? Random.Shared;
    }

    public HeartsSeat? FindSeat(string userId) => Seats.FirstOrDefault(s => s.UserId == userId);
    public HeartsSeat CurrentSeat => Seats[CurrentSeatIndex];
    public bool HasHumanPlayers => Seats.Any(s => s.Occupied && !s.IsBot);
    public bool IsFull => Seats.All(s => s.Occupied);
    public Suit? LeadSuit => CurrentTrick.Count > 0 ? CurrentTrick[0].Card.Suit : null;

    public static int PenaltyOf(Card c) => c.Suit == Suit.Hearts ? 1 : (c == QueenSpades ? 13 : 0);

    // ---- Seating -----------------------------------------------------------

    public HeartsSeat Seat(string userId, string displayName, bool isBot = false)
    {
        if (FindSeat(userId) is { } existing) return existing;
        if (Phase != HeartsPhase.WaitingForPlayers) throw new HeartsRuleException("The game has already started.");
        var seat = Seats.FirstOrDefault(s => !s.Occupied) ?? throw new HeartsRuleException("Table is full.");
        seat.UserId = userId;
        seat.DisplayName = displayName;
        seat.IsBot = isBot;
        return seat;
    }

    public void FillEmptyWithBots()
    {
        var n = 1;
        foreach (var seat in Seats.Where(s => !s.Occupied))
        {
            seat.UserId = $"bot:{Guid.NewGuid():N}";
            seat.DisplayName = $"CPU {n++}";
            seat.IsBot = true;
        }
    }

    public void HandleLeave(string userId)
    {
        var seat = FindSeat(userId);
        if (seat is null) return;
        if (Phase == HeartsPhase.WaitingForPlayers)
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

    // ---- Game / hand lifecycle --------------------------------------------

    public void StartGame()
    {
        if (!IsFull) throw new HeartsRuleException("Need four players to start.");
        if (Phase != HeartsPhase.WaitingForPlayers) throw new HeartsRuleException("Already started.");
        DealHand();
    }

    private void DealHand()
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

        foreach (var seat in Seats) seat.ResetForNewHand();
        for (var i = 0; i < 52; i++) Seats[i % 4].Hand.Add(deck[i]);
        foreach (var seat in Seats) SortHand(seat.Hand);

        CurrentTrick.Clear();
        TrickNumber = 0;
        HeartsBroken = false;
        PassDirection = DirectionFor(HandNumber);

        if (PassDirection == PassDirection.Hold)
        {
            Phase = HeartsPhase.Playing;
            SetLeaderToTwoClubs();
        }
        else
        {
            Phase = HeartsPhase.Passing;
            CurrentSeatIndex = -1;
        }
    }

    public void StartNextHand()
    {
        if (Phase != HeartsPhase.HandComplete) throw new HeartsRuleException("Hand is not complete.");
        HandNumber++;
        DealHand();
    }

    private static PassDirection DirectionFor(int handNumber) => (handNumber % 4) switch
    {
        0 => PassDirection.Left,
        1 => PassDirection.Right,
        2 => PassDirection.Across,
        _ => PassDirection.Hold,
    };

    private static void SortHand(List<Card> hand) =>
        hand.Sort((a, b) => a.Suit != b.Suit ? a.Suit.CompareTo(b.Suit) : b.Rank.CompareTo(a.Rank));

    private void SetLeaderToTwoClubs() =>
        CurrentSeatIndex = Array.FindIndex(Seats, s => s.Hand.Contains(TwoClubs));

    // ---- Passing -----------------------------------------------------------

    public void SelectPass(string userId, IReadOnlyList<Card> cards)
    {
        if (Phase != HeartsPhase.Passing) throw new HeartsRuleException("Not in the passing phase.");
        var seat = FindSeat(userId) ?? throw new HeartsRuleException("You are not seated here.");
        if (seat.HasPassed) throw new HeartsRuleException("You already passed.");
        if (cards.Count != 3 || cards.Distinct().Count() != 3)
            throw new HeartsRuleException("Choose exactly three different cards to pass.");
        if (cards.Any(c => !seat.Hand.Contains(c)))
            throw new HeartsRuleException("You can only pass cards you hold.");

        seat.SelectedPass.Clear();
        seat.SelectedPass.AddRange(cards);
        seat.HasPassed = true;

        if (Seats.All(s => s.HasPassed)) ExecutePass();
    }

    private void ExecutePass()
    {
        var moves = Seats.Select(s => (to: PassTarget(s.Index), cards: s.SelectedPass.ToList())).ToArray();
        for (var i = 0; i < 4; i++)
            foreach (var c in moves[i].cards) Seats[i].Hand.Remove(c);
        for (var i = 0; i < 4; i++)
            Seats[moves[i].to].Hand.AddRange(moves[i].cards);

        foreach (var seat in Seats)
        {
            seat.SelectedPass.Clear();
            SortHand(seat.Hand);
        }

        Phase = HeartsPhase.Playing;
        HeartsBroken = false;
        TrickNumber = 0;
        CurrentTrick.Clear();
        SetLeaderToTwoClubs();
    }

    private int PassTarget(int from) => PassDirection switch
    {
        PassDirection.Left => (from + 1) % 4,
        PassDirection.Right => (from + 3) % 4,
        PassDirection.Across => (from + 2) % 4,
        _ => from,
    };

    // ---- Trick play --------------------------------------------------------

    public IReadOnlyList<Card> LegalCards(int seatIndex)
    {
        if (Phase != HeartsPhase.Playing || seatIndex != CurrentSeatIndex) return Array.Empty<Card>();
        var hand = Seats[seatIndex].Hand;
        var firstTrick = TrickNumber == 0;
        var leading = CurrentTrick.Count == 0;

        if (leading)
        {
            if (firstTrick)
                return hand.Contains(TwoClubs) ? new[] { TwoClubs } : hand.ToList(); // 2♣ must lead

            if (HeartsBroken || hand.All(c => c.Suit == Suit.Hearts)) return hand.ToList();
            var nonHearts = hand.Where(c => c.Suit != Suit.Hearts).ToList();
            return nonHearts.Count > 0 ? nonHearts : hand.ToList();
        }

        var lead = CurrentTrick[0].Card.Suit;
        var followers = hand.Where(c => c.Suit == lead).ToList();
        if (followers.Count > 0)
        {
            // Following suit is always fine, even with points on the first trick
            // (e.g. forced to play a heart of the lead suit — but hearts aren't
            // the lead on trick one since 2♣ leads clubs).
            return followers;
        }

        // Void in the lead suit.
        if (firstTrick)
        {
            var noPoints = hand.Where(c => PenaltyOf(c) == 0).ToList();
            return noPoints.Count > 0 ? noPoints : hand.ToList();
        }
        return hand.ToList();
    }

    public void PlayCard(string userId, Card card)
    {
        if (Phase != HeartsPhase.Playing) throw new HeartsRuleException("Not in the playing phase.");
        var seat = RequireTurn(userId);
        if (!seat.Hand.Contains(card)) throw new HeartsRuleException("You don't hold that card.");
        if (!LegalCards(seat.Index).Contains(card)) throw new HeartsRuleException("That card isn't legal to play now.");

        seat.Hand.Remove(card);
        CurrentTrick.Add(new TrickPlay(seat.Index, card));
        if (card.Suit == Suit.Hearts) HeartsBroken = true;

        if (CurrentTrick.Count == 4) ResolveTrick();
        else CurrentSeatIndex = (CurrentSeatIndex + 1) % 4;
    }

    private void ResolveTrick()
    {
        var winner = TrickWinner(CurrentTrick);
        var points = CurrentTrick.Sum(p => PenaltyOf(p.Card));
        Seats[winner].HandPoints += points;
        CurrentTrick.Clear();
        TrickNumber++;

        if (TrickNumber == 13) ScoreHand();
        else CurrentSeatIndex = winner;
    }

    /// <summary>Highest card of the lead suit wins — Hearts has no trump.</summary>
    public static int TrickWinner(IReadOnlyList<TrickPlay> trick)
    {
        var lead = trick[0].Card.Suit;
        return trick.Where(p => p.Card.Suit == lead).MaxBy(p => (int)p.Card.Rank).Seat;
    }

    private void ScoreHand()
    {
        var points = Seats.Select(s => s.HandPoints).ToArray();
        var deltas = HeartsScoring.HandDeltas(points);
        var moon = Array.FindIndex(points, p => p == HeartsScoring.MoonPoints);

        var summary = new HeartsHandSummary { MoonSeat = moon >= 0 ? moon : null };
        for (var i = 0; i < 4; i++)
        {
            Seats[i].Score += deltas[i];
            summary.Seats.Add(new HeartsSeatResult { Seat = i, PointsTaken = points[i], Delta = deltas[i] });
        }
        LastHand = summary;
        CurrentSeatIndex = -1;

        if (Seats.Any(s => s.Score >= TargetScore))
        {
            var best = Seats.MinBy(s => s.Score)!;
            WinningSeat = best.Index;
            Phase = HeartsPhase.GameOver;
        }
        else
        {
            Phase = HeartsPhase.HandComplete;
        }
    }

    private HeartsSeat RequireTurn(string userId)
    {
        var seat = FindSeat(userId) ?? throw new HeartsRuleException("You are not seated here.");
        if (seat.Index != CurrentSeatIndex) throw new HeartsRuleException("It is not your turn.");
        return seat;
    }
}
