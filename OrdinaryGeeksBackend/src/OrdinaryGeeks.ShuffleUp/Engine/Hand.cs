namespace OrdinaryGeeks.ShuffleUp.Engine;

/// <summary>
/// A blackjack hand. Tracks its cards and computes the best (highest not-busting)
/// total, demoting Aces from 11 to 1 as needed.
/// </summary>
public sealed class Hand
{
    private readonly List<Card> _cards = new();

    public IReadOnlyList<Card> Cards => _cards;

    public void Add(Card card) => _cards.Add(card);

    public void Clear() => _cards.Clear();

    /// <summary>Best total ≤ 21 when possible; otherwise the busting total.</summary>
    public int Value
    {
        get
        {
            var total = 0;
            var aces = 0;
            foreach (var c in _cards)
            {
                total += c.BlackjackValue;
                if (c.Rank == Rank.Ace) aces++;
            }
            while (total > 21 && aces > 0)
            {
                total -= 10;
                aces--;
            }
            return total;
        }
    }

    /// <summary>True when an Ace is still counted as 11 (the total is "soft").</summary>
    public bool IsSoft
    {
        get
        {
            var total = 0;
            var aces = 0;
            foreach (var c in _cards)
            {
                total += c.BlackjackValue;
                if (c.Rank == Rank.Ace) aces++;
            }
            while (total > 21 && aces > 0)
            {
                total -= 10;
                aces--;
            }
            return aces > 0;
        }
    }

    public bool IsBust => Value > 21;

    /// <summary>A natural: exactly two cards totalling 21.</summary>
    public bool IsBlackjack => _cards.Count == 2 && Value == 21;

    /// <summary>Two cards of equal blackjack value (e.g. 8+8, or K+Q).</summary>
    public bool IsPair => _cards.Count == 2 && _cards[0].BlackjackValue == _cards[1].BlackjackValue;
}
