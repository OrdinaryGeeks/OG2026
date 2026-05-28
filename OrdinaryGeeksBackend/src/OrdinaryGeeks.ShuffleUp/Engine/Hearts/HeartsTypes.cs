namespace OrdinaryGeeks.ShuffleUp.Engine.Hearts;

/// <summary>Lifecycle of a Hearts table. Each hand optionally passes three cards,
/// then plays 13 tricks, then is scored.</summary>
public enum HeartsPhase { WaitingForPlayers, Passing, Playing, HandComplete, GameOver }

/// <summary>Pass direction, rotating each hand: left, right, across, then a
/// "hold" hand with no passing.</summary>
public enum PassDirection { Left, Right, Across, Hold }

public sealed class HeartsRuleException : Exception
{
    public HeartsRuleException(string message) : base(message) { }
}

public readonly record struct TrickPlay(int Seat, Card Card);

public sealed class HeartsSeat
{
    public int Index { get; init; }
    public string? UserId { get; set; }
    public string DisplayName { get; set; } = "";
    public bool IsBot { get; set; }

    public List<Card> Hand { get; } = new();

    /// <summary>Cards chosen to pass this hand (cleared once the pass executes).</summary>
    public List<Card> SelectedPass { get; } = new();
    public bool HasPassed { get; set; }

    /// <summary>Penalty points collected this hand (hearts + Q♠).</summary>
    public int HandPoints { get; set; }

    /// <summary>Cumulative game score (penalty points; lowest wins).</summary>
    public int Score { get; set; }

    public bool Occupied => UserId is not null;

    public void ResetForNewHand()
    {
        Hand.Clear();
        SelectedPass.Clear();
        HasPassed = false;
        HandPoints = 0;
    }
}

public sealed class HeartsSeatResult
{
    public int Seat { get; init; }
    public int PointsTaken { get; init; }
    public int Delta { get; init; }
}

public sealed class HeartsHandSummary
{
    public List<HeartsSeatResult> Seats { get; init; } = new();
    public int? MoonSeat { get; init; }
}
