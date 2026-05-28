namespace OrdinaryGeeks.ShuffleUp.Engine;

public enum Suit { Clubs, Diamonds, Hearts, Spades }

public enum Rank
{
    Two = 2, Three, Four, Five, Six, Seven, Eight, Nine, Ten,
    Jack, Queen, King, Ace
}

/// <summary>
/// An immutable playing card. <see cref="BlackjackValue"/> treats every Ace as
/// 11; <see cref="Hand"/> is responsible for demoting Aces to 1 when a hand
/// would otherwise bust.
/// </summary>
public readonly record struct Card(Rank Rank, Suit Suit)
{
    public int BlackjackValue => Rank switch
    {
        Rank.Ace => 11,
        Rank.King or Rank.Queen or Rank.Jack or Rank.Ten => 10,
        _ => (int)Rank,
    };

    /// <summary>Compact wire code, e.g. "AS" (ace of spades), "10H", "KC".</summary>
    public string Code => $"{RankCode}{SuitCode}";

    private string RankCode => Rank switch
    {
        Rank.Ten => "10",
        Rank.Jack => "J",
        Rank.Queen => "Q",
        Rank.King => "K",
        Rank.Ace => "A",
        _ => ((int)Rank).ToString(),
    };

    private char SuitCode => Suit switch
    {
        Suit.Clubs => 'C',
        Suit.Diamonds => 'D',
        Suit.Hearts => 'H',
        _ => 'S',
    };

    /// <summary>Parses a wire code such as "AS", "10H", "KC" back into a card.
    /// Throws <see cref="FormatException"/> on a malformed code.</summary>
    public static Card Parse(string code)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Length < 2)
            throw new FormatException($"Invalid card code '{code}'.");

        var suit = code[^1] switch
        {
            'C' => Suit.Clubs,
            'D' => Suit.Diamonds,
            'H' => Suit.Hearts,
            'S' => Suit.Spades,
            _ => throw new FormatException($"Invalid suit in '{code}'."),
        };

        var rankPart = code[..^1];
        var rank = rankPart switch
        {
            "A" => Rank.Ace,
            "K" => Rank.King,
            "Q" => Rank.Queen,
            "J" => Rank.Jack,
            "10" => Rank.Ten,
            _ when int.TryParse(rankPart, out var n) && n is >= 2 and <= 9 => (Rank)n,
            _ => throw new FormatException($"Invalid rank in '{code}'."),
        };

        return new Card(rank, suit);
    }
}
