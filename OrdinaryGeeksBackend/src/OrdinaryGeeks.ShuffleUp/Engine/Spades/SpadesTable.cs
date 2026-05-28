namespace OrdinaryGeeks.ShuffleUp.Engine.Spades;

/// <summary>
/// Authoritative state + rules for one partnership Spades game. Pure logic: no
/// threading, persistence, or networking (the registry wraps it). Four seats,
/// partners across (teams {0,2} and {1,3}); spades are trump; a game is hands
/// played to <see cref="TargetScore"/>.
///
/// <para>House rules: 13 tricks, bid 0–13 (0 = nil, ±100), make the team's
/// combined bid for 10/trick, overtricks are +1 "bags", 10 bags = −100, dealer
/// stands... no, dealer rotates each hand; spades can't be led until broken.</para>
/// </summary>
public sealed class SpadesTable
{
    private readonly Random _rng;

    public Guid Id { get; } = Guid.NewGuid();
    public string Name { get; }
    public string HostUserId { get; }
    public bool IsPrivate { get; }
    public int TargetScore { get; }

    public SpadesSeat[] Seats { get; } =
        Enumerable.Range(0, 4).Select(i => new SpadesSeat { Index = i }).ToArray();

    public int DealerIndex { get; private set; } = 3; // so seat 0 (creator) bids first
    public SpadesPhase Phase { get; private set; } = SpadesPhase.WaitingForPlayers;
    public int CurrentSeatIndex { get; private set; } = -1;
    public bool SpadesBroken { get; private set; }
    public List<TrickPlay> CurrentTrick { get; } = new();
    public int TrickNumber { get; private set; }
    public int[] Scores { get; } = new int[2];
    public int[] Bags { get; } = new int[2];
    public int? WinningTeam { get; private set; }
    public HandSummary? LastHand { get; private set; }

    public SpadesTable(string name, string hostUserId, bool isPrivate = false, int targetScore = 250, Random? rng = null)
    {
        Name = name;
        HostUserId = hostUserId;
        IsPrivate = isPrivate;
        TargetScore = targetScore < 50 ? 250 : targetScore;
        _rng = rng ?? Random.Shared;
    }

    public SpadesSeat? FindSeat(string userId) => Seats.FirstOrDefault(s => s.UserId == userId);
    public SpadesSeat CurrentSeat => Seats[CurrentSeatIndex];
    public bool HasHumanPlayers => Seats.Any(s => s.Occupied && !s.IsBot);
    public bool IsFull => Seats.All(s => s.Occupied);
    public Suit? LeadSuit => CurrentTrick.Count > 0 ? CurrentTrick[0].Card.Suit : null;

    // ---- Seating -----------------------------------------------------------

    public SpadesSeat Seat(string userId, string displayName, bool isBot = false)
    {
        if (FindSeat(userId) is { } existing) return existing;
        if (Phase != SpadesPhase.WaitingForPlayers)
            throw new SpadesRuleException("The game has already started.");
        var seat = Seats.FirstOrDefault(s => !s.Occupied)
            ?? throw new SpadesRuleException("Table is full.");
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

    /// <summary>Handle a player leaving. Before the game starts the seat is freed;
    /// once underway the seat is taken over by a bot so the 4-handed game continues.</summary>
    public void HandleLeave(string userId)
    {
        var seat = FindSeat(userId);
        if (seat is null) return;
        if (Phase == SpadesPhase.WaitingForPlayers)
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
        if (!IsFull) throw new SpadesRuleException("Need four players to start.");
        if (Phase != SpadesPhase.WaitingForPlayers) throw new SpadesRuleException("Already started.");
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
        for (var i = 0; i < 52; i++)
            Seats[i % 4].Hand.Add(deck[i]);
        foreach (var seat in Seats) SortHand(seat.Hand);

        CurrentTrick.Clear();
        TrickNumber = 0;
        SpadesBroken = false;
        Phase = SpadesPhase.Bidding;
        CurrentSeatIndex = (DealerIndex + 1) % 4; // left of dealer bids first
    }

    public void StartNextHand()
    {
        if (Phase != SpadesPhase.HandComplete) throw new SpadesRuleException("Hand is not complete.");
        DealerIndex = (DealerIndex + 1) % 4;
        DealHand();
    }

    private static void SortHand(List<Card> hand) =>
        hand.Sort((a, b) => a.Suit != b.Suit ? a.Suit.CompareTo(b.Suit) : b.Rank.CompareTo(a.Rank));

    // ---- Bidding -----------------------------------------------------------

    public void PlaceBid(string userId, int bid)
    {
        if (Phase != SpadesPhase.Bidding) throw new SpadesRuleException("Not in the bidding phase.");
        var seat = RequireTurn(userId);
        if (bid < 0 || bid > 13) throw new SpadesRuleException("Bid must be between 0 and 13.");
        seat.Bid = bid;

        if (Seats.All(s => s.Bid is not null))
        {
            Phase = SpadesPhase.Playing;
            CurrentSeatIndex = (DealerIndex + 1) % 4; // left of dealer leads first trick
        }
        else
        {
            CurrentSeatIndex = (CurrentSeatIndex + 1) % 4;
        }
    }

    // ---- Trick play --------------------------------------------------------

    /// <summary>The cards the seat may legally play right now (empty unless it is
    /// their turn during the playing phase).</summary>
    public IReadOnlyList<Card> LegalCards(int seatIndex)
    {
        if (Phase != SpadesPhase.Playing || seatIndex != CurrentSeatIndex) return Array.Empty<Card>();
        var hand = Seats[seatIndex].Hand;

        if (CurrentTrick.Count == 0)
        {
            if (SpadesBroken || hand.All(c => c.Suit == Suit.Spades)) return hand.ToList();
            var nonSpades = hand.Where(c => c.Suit != Suit.Spades).ToList();
            return nonSpades.Count > 0 ? nonSpades : hand.ToList();
        }

        var lead = CurrentTrick[0].Card.Suit;
        var followers = hand.Where(c => c.Suit == lead).ToList();
        return followers.Count > 0 ? followers : hand.ToList();
    }

    public void PlayCard(string userId, Card card)
    {
        if (Phase != SpadesPhase.Playing) throw new SpadesRuleException("Not in the playing phase.");
        var seat = RequireTurn(userId);
        if (!seat.Hand.Contains(card)) throw new SpadesRuleException("You don't hold that card.");
        if (!LegalCards(seat.Index).Contains(card)) throw new SpadesRuleException("That card isn't legal to play now.");

        seat.Hand.Remove(card);
        CurrentTrick.Add(new TrickPlay(seat.Index, card));
        if (card.Suit == Suit.Spades) SpadesBroken = true;

        if (CurrentTrick.Count == 4) ResolveTrick();
        else CurrentSeatIndex = (CurrentSeatIndex + 1) % 4;
    }

    private void ResolveTrick()
    {
        var winner = TrickWinner(CurrentTrick);
        Seats[winner].TricksWon++;
        CurrentTrick.Clear();
        TrickNumber++;

        if (TrickNumber == 13) ScoreHand();
        else CurrentSeatIndex = winner;
    }

    /// <summary>The seat that wins a completed (or in-progress) trick: highest
    /// spade if any spade is present, otherwise the highest card of the lead suit.</summary>
    public static int TrickWinner(IReadOnlyList<TrickPlay> trick)
    {
        var lead = trick[0].Card.Suit;
        var anySpade = trick.Any(p => p.Card.Suit == Suit.Spades);
        var contenders = trick.Where(p => p.Card.Suit == (anySpade ? Suit.Spades : lead));
        return contenders.MaxBy(p => (int)p.Card.Rank).Seat;
    }

    // ---- Scoring -----------------------------------------------------------

    private void ScoreHand()
    {
        var summary = new HandSummary();

        for (var team = 0; team < 2; team++)
        {
            var members = Seats.Where(s => s.Team == team).ToArray();
            var teamTricks = members.Sum(s => s.TricksWon);
            var contract = members.Where(s => s.Bid is > 0).Sum(s => s.Bid!.Value);
            var nilSuccess = members.Count(s => s.Bid == 0 && s.TricksWon == 0);
            var nilFailed = members.Count(s => s.Bid == 0 && s.TricksWon > 0);

            var (delta, newBags) = SpadesScoring.ScoreTeam(
                members[0].Bid ?? 0, members[0].TricksWon,
                members[1].Bid ?? 0, members[1].TricksWon,
                Bags[team]);
            Bags[team] = newBags;
            Scores[team] += delta;

            summary.Teams.Add(new TeamHandResult
            {
                Team = team,
                Bid = contract,
                Tricks = teamTricks,
                Delta = delta,
                MadeContract = contract > 0 && teamTricks >= contract,
                NilSuccess = nilSuccess,
                NilFailed = nilFailed,
            });
        }

        LastHand = summary;

        if ((Scores[0] >= TargetScore || Scores[1] >= TargetScore) && Scores[0] != Scores[1])
        {
            WinningTeam = Scores[0] > Scores[1] ? 0 : 1;
            Phase = SpadesPhase.GameOver;
        }
        else
        {
            Phase = SpadesPhase.HandComplete;
        }
        CurrentSeatIndex = -1;
    }

    private SpadesSeat RequireTurn(string userId)
    {
        var seat = FindSeat(userId) ?? throw new SpadesRuleException("You are not seated here.");
        if (seat.Index != CurrentSeatIndex) throw new SpadesRuleException("It is not your turn.");
        return seat;
    }
}
