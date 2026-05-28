namespace OrdinaryGeeks.ShuffleUp.Engine.GinRummy;

/// <summary>
/// Lifecycle of a Gin Rummy table (two players). After the deal there's an
/// upcard-decision opening, then alternating draw/discard turns until someone
/// knocks, goes gin, or the stock is exhausted (a wash).
/// </summary>
public enum GinPhase { WaitingForPlayers, UpcardDecision, Playing, RoundComplete, GameOver }

/// <summary>Single-hand (one deal decides it) vs a running match to a target score.</summary>
public enum GinScoringMode { SingleHand, Match }

public sealed class GinRuleException : Exception
{
    public GinRuleException(string message) : base(message) { }
}

public sealed class GinSeat
{
    public int Index { get; init; }
    public string? UserId { get; set; }
    public string DisplayName { get; set; } = "";
    public bool IsBot { get; set; }

    public List<Card> Hand { get; } = new();

    /// <summary>Cumulative match score (higher wins). Single-hand mode ignores this.</summary>
    public int Score { get; set; }

    /// <summary>Rounds this seat has won — drives the per-box bonus at game end.</summary>
    public int RoundsWon { get; set; }

    /// <summary>True once the seat has drawn this turn and must now discard.</summary>
    public bool HasDrawn { get; set; }

    public bool Occupied => UserId is not null;

    public void ResetForNewRound()
    {
        Hand.Clear();
        HasDrawn = false;
    }
}

/// <summary>Gin Rummy card helpers: Ace is LOW (value 1, runs start A-2-3, no wrap).</summary>
public static class GinCard
{
    /// <summary>Deadwood value: Ace = 1, J/Q/K/10 = 10, pip otherwise.</summary>
    public static int Value(Card c) => c.Rank switch
    {
        Rank.Ace => 1,
        Rank.King or Rank.Queen or Rank.Jack or Rank.Ten => 10,
        _ => (int)c.Rank,
    };

    /// <summary>Sequence order for runs: Ace = 1, 2..10, J = 11, Q = 12, K = 13.</summary>
    public static int Order(Card c) => c.Rank == Rank.Ace ? 1 : (int)c.Rank;
}

/// <summary>One seat's contribution to a finished round, for the summary view.</summary>
public sealed class GinSeatResult
{
    public int Seat { get; init; }
    public int Deadwood { get; init; }
    public int Delta { get; init; }
    public IReadOnlyList<IReadOnlyList<string>> Melds { get; init; } = Array.Empty<IReadOnlyList<string>>();
    public IReadOnlyList<string> DeadwoodCards { get; init; } = Array.Empty<string>();
}

/// <summary>How a round ended — drives both scoring and the end-of-round panel.</summary>
public sealed class GinRoundSummary
{
    public int? KnockerSeat { get; init; }
    public int? WinnerSeat { get; init; }
    public bool Gin { get; init; }
    public bool Undercut { get; init; }
    public bool Wash { get; init; }
    public int Points { get; init; }
    public List<GinSeatResult> Seats { get; init; } = new();
}
