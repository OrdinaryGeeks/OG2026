namespace OrdinaryGeeks.ShuffleUp.Domain;

/// <summary>A player's play-money chip balance. One row per Identity user,
/// created lazily (seeded with <see cref="StartingChips"/>) on first access.</summary>
public class PlayerWallet
{
    public const int StartingChips = 1000;

    public string UserId { get; set; } = string.Empty;
    public int Chips { get; set; } = StartingChips;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>The outcome of one settled hand, kept for history / leaderboards.
/// <see cref="NetChips"/> is the signed change to the wallet (sum of returns
/// minus wagers across the seat's hands for that round).</summary>
public class HandResult
{
    public long HandResultId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public Guid TableId { get; set; }
    public Guid RoundId { get; set; }

    /// <summary>e.g. "Blackjack", "Win", "Lose", "Push", "Bust" — the headline
    /// outcome for the seat (the best of its hands when split).</summary>
    public string Outcome { get; set; } = string.Empty;

    public int Wagered { get; set; }
    public int NetChips { get; set; }

    /// <summary>JSON snapshot of the seat's final hands + dealer hand, for replay.</summary>
    public string? DetailsJson { get; set; }

    public DateTime PlayedAt { get; set; }
}

/// <summary>Result of one completed Spades game, recorded per human player.</summary>
public class SpadesGameResult
{
    public long SpadesGameResultId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public Guid TableId { get; set; }
    public int Team { get; set; }
    public bool Won { get; set; }
    public int TeamScore { get; set; }
    public int OpponentScore { get; set; }
    public DateTime PlayedAt { get; set; }
}

/// <summary>Result of one completed Hearts game, recorded per human player.
/// In Hearts the lowest score wins.</summary>
public class HeartsGameResult
{
    public long HeartsGameResultId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public Guid TableId { get; set; }
    public bool Won { get; set; }
    public int Score { get; set; }
    public DateTime PlayedAt { get; set; }
}

/// <summary>Result of one completed Gin Rummy game, recorded per human player.</summary>
public class GinRummyGameResult
{
    public long GinRummyGameResultId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public Guid TableId { get; set; }
    public bool Won { get; set; }
    public int Score { get; set; }
    public DateTime PlayedAt { get; set; }
}

/// <summary>Result of one completed poker game, recorded per human player.
/// <see cref="NetChips"/> is the signed change to the player's chips for the
/// session (final table stack minus what they bought in).</summary>
public class PokerGameResult
{
    public long PokerGameResultId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public Guid TableId { get; set; }

    /// <summary>"Holdem" or "FiveCardDraw".</summary>
    public string Variant { get; set; } = string.Empty;

    public bool Won { get; set; }
    public int NetChips { get; set; }
    public int BuyIn { get; set; }
    public DateTime PlayedAt { get; set; }
}
