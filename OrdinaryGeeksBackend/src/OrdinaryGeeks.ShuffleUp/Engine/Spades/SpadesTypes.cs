namespace OrdinaryGeeks.ShuffleUp.Engine.Spades;

/// <summary>Lifecycle of a Spades table. A game is a sequence of hands played to
/// a target score; each hand is Bidding then Playing then scored.</summary>
public enum SpadesPhase { WaitingForPlayers, Bidding, Playing, HandComplete, GameOver }

/// <summary>Thrown for an illegal action (out of turn, illegal card, bad bid).
/// The hub relays the message to the offending caller only.</summary>
public sealed class SpadesRuleException : Exception
{
    public SpadesRuleException(string message) : base(message) { }
}

/// <summary>One card played into the current trick.</summary>
public readonly record struct TrickPlay(int Seat, Card Card);

/// <summary>One seat (0..3). Partnerships are across the table: seats 0 &amp; 2 are
/// team 0, seats 1 &amp; 3 are team 1.</summary>
public sealed class SpadesSeat
{
    public int Index { get; init; }
    public string? UserId { get; set; }
    public string DisplayName { get; set; } = "";
    public bool IsBot { get; set; }

    public List<Card> Hand { get; } = new();

    /// <summary>Tricks bid this hand; null until placed, 0 means a nil bid.</summary>
    public int? Bid { get; set; }
    public int TricksWon { get; set; }

    public bool Occupied => UserId is not null;
    public int Team => Index % 2;

    public void ResetForNewHand()
    {
        Hand.Clear();
        Bid = null;
        TricksWon = 0;
    }
}

/// <summary>Per-team result of one scored hand, for display + history.</summary>
public sealed class TeamHandResult
{
    public int Team { get; init; }
    public int Bid { get; init; }
    public int Tricks { get; init; }
    public int Delta { get; init; }
    public bool MadeContract { get; init; }
    public int NilSuccess { get; init; }
    public int NilFailed { get; init; }
}

public sealed class HandSummary
{
    public List<TeamHandResult> Teams { get; init; } = new();
}
