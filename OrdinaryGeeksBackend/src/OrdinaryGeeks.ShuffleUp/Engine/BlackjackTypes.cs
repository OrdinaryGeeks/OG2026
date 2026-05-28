namespace OrdinaryGeeks.ShuffleUp.Engine;

/// <summary>What a player (or bot) may do on their active hand.</summary>
public enum PlayerAction { Hit, Stand, DoubleDown, Split }

/// <summary>Where a table is in the round lifecycle.</summary>
public enum RoundPhase { Betting, PlayerTurns, DealerPlay, Settled }

/// <summary>Result of one settled hand versus the dealer.</summary>
public enum HandOutcome { Pending, Win, Lose, Push, Blackjack, Bust }

/// <summary>Thrown when an action is illegal for the current state (wrong turn,
/// bet out of range, can't split, etc.). The hub turns this into an
/// <c>Error</c> message to the offending caller without disturbing the table.</summary>
public sealed class BlackjackRuleException : Exception
{
    public BlackjackRuleException(string message) : base(message) { }
}

/// <summary>One wagered hand belonging to a seat. A seat normally has one hand;
/// a split produces a second.</summary>
public sealed class PlayerHand
{
    public Hand Cards { get; } = new();

    /// <summary>Total chips at risk on this hand (doubles to 2× on a double-down,
    /// and a split hand carries its own equal wager).</summary>
    public int Wager { get; set; }

    public bool IsDoubled { get; set; }
    public bool FromSplit { get; set; }

    /// <summary>Player is done acting on this hand (stood, busted, doubled, or a
    /// natural / split-ace auto-stand).</summary>
    public bool IsResolved { get; set; }

    public HandOutcome Outcome { get; set; } = HandOutcome.Pending;

    /// <summary>Gross chips returned to the player at settlement. Net = Return − Wager.</summary>
    public int Return { get; set; }
}

/// <summary>A seat at the table. Empty when <see cref="UserId"/> is null.</summary>
public sealed class Seat
{
    public int Index { get; init; }
    public string? UserId { get; set; }
    public string DisplayName { get; set; } = "";
    public bool IsBot { get; set; }

    /// <summary>Chips committed for the upcoming/active round; 0 means "not betting".</summary>
    public int PendingBet { get; set; }

    public List<PlayerHand> Hands { get; } = new();
    public int ActiveHandIndex { get; set; }

    /// <summary>Set when a player asks to leave mid-round; the seat is kept through
    /// settlement (so wins still pay) and dropped at the next reset.</summary>
    public bool LeaveRequested { get; set; }

    public bool Occupied => UserId is not null;

    public PlayerHand? ActiveHand =>
        ActiveHandIndex >= 0 && ActiveHandIndex < Hands.Count ? Hands[ActiveHandIndex] : null;

    public void ResetForNewRound()
    {
        PendingBet = 0;
        Hands.Clear();
        ActiveHandIndex = 0;
    }
}
