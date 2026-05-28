namespace OrdinaryGeeks.ShuffleUp.Engine.Poker;

/// <summary>Which poker game a table is playing.</summary>
public enum PokerVariant { Holdem, FiveCardDraw }

/// <summary>How bet sizes are constrained. No-limit allows any bet up to a player's
/// whole stack; limit fixes the bet to the street's bet size and caps the raises.</summary>
public enum BettingStructure { NoLimit, Limit }

/// <summary>Where a seat's chips come from. <see cref="WalletBuyIn"/> debits a buy-in
/// from the shared ShuffleUp wallet and cashes the remaining stack back out on
/// leave; <see cref="FixedStack"/> just hands every seat an equal play stack.</summary>
public enum ChipModel { WalletBuyIn, FixedStack }

/// <summary>Lifecycle of a poker table. A table is a sequence of hands; each hand
/// runs through one or more betting rounds (with a draw step in Five-Card Draw)
/// and ends at showdown.</summary>
public enum PokerPhase
{
    WaitingForPlayers,
    Betting,
    Drawing,
    Showdown,
    HandComplete,
    GameOver,
}

/// <summary>A betting action a player may take. An all-in is expressed as a Call,
/// Bet or Raise whose amount happens to commit the player's whole stack.</summary>
public enum PokerActionType { Fold, Check, Call, Bet, Raise }

/// <summary>Thrown for an illegal action (out of turn, illegal amount, wrong phase).
/// The hub relays the message to the offending caller only.</summary>
public sealed class PokerRuleException : Exception
{
    public PokerRuleException(string message) : base(message) { }
}

/// <summary>One seat at a poker table. A seat holds a chip <see cref="Stack"/> that
/// lives at the table (separate from the wallet), the player's private cards, and
/// the per-hand / per-round betting bookkeeping.</summary>
public sealed class PokerSeat
{
    public int Index { get; init; }
    public string? UserId { get; set; }
    public string DisplayName { get; set; } = "";
    public bool IsBot { get; set; }

    /// <summary>Chips in front of the player at the table.</summary>
    public int Stack { get; set; }

    /// <summary>The seat's private cards (hole cards in Hold'em, the full hand in Draw).</summary>
    public List<Card> Cards { get; } = new();

    public bool Folded { get; set; }
    public bool AllIn { get; set; }

    /// <summary>Chips committed to the pot in the current betting round.</summary>
    public int CommittedThisRound { get; set; }

    /// <summary>Chips committed to the pot across the whole hand (drives side pots).</summary>
    public int CommittedThisHand { get; set; }

    /// <summary>Has the seat acted at least once in the current betting round?
    /// (The big blind is reset to false pre-flop so it still gets its option.)</summary>
    public bool HasActedThisRound { get; set; }

    /// <summary>True when the seat is in the current hand (dealt cards, not yet out).</summary>
    public bool InHand { get; set; }

    /// <summary>Set when a human asks to leave; the seat is kept through the current
    /// hand so the pot can settle, then removed at the next deal.</summary>
    public bool LeaveRequested { get; set; }

    /// <summary>For the wallet chip model: how much was bought in (for net accounting),
    /// and whether the remaining stack has already been paid back out.</summary>
    public int BoughtIn { get; set; }
    public bool CashedOut { get; set; }

    public bool Occupied => UserId is not null;

    /// <summary>A seat that can still act this round (in the hand, not folded, has chips).</summary>
    public bool CanAct => InHand && !Folded && !AllIn;

    public void ResetForNewHand()
    {
        Cards.Clear();
        Folded = false;
        AllIn = false;
        CommittedThisRound = 0;
        CommittedThisHand = 0;
        HasActedThisRound = false;
        InHand = false;
    }

    public void ResetForNewRound()
    {
        CommittedThisRound = 0;
        HasActedThisRound = false;
    }
}

/// <summary>A (possibly side-) pot and the set of seat indexes eligible to win it.</summary>
public sealed class Pot
{
    public int Amount { get; set; }
    public List<int> EligibleSeats { get; } = new();
}

/// <summary>The per-seat outcome of a settled hand, for display + history.</summary>
public sealed class PokerSeatResult
{
    public int Seat { get; init; }
    public int NetChips { get; init; }
    public bool Won { get; init; }
    public bool ShowedDown { get; init; }
    public string? HandLabel { get; init; }
    public IReadOnlyList<string>? RevealedCards { get; init; }
}

/// <summary>The summary of a settled hand: who won, how much, and the showdown
/// reveal (when there was one).</summary>
public sealed class PokerHandSummary
{
    public IReadOnlyList<string> Board { get; init; } = Array.Empty<string>();
    public List<PokerSeatResult> Seats { get; } = new();
    public int Pot { get; init; }
}
