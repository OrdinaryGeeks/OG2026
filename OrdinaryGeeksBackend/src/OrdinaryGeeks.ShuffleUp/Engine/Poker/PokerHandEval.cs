namespace OrdinaryGeeks.ShuffleUp.Engine.Poker;

/// <summary>The nine standard poker hand categories, ordered weakest to strongest.</summary>
public enum HandCategory
{
    HighCard = 0,
    Pair = 1,
    TwoPair = 2,
    ThreeOfAKind = 3,
    Straight = 4,
    Flush = 5,
    FullHouse = 6,
    FourOfAKind = 7,
    StraightFlush = 8,
}

/// <summary>
/// A fully-comparable rank for a five-card poker hand: its <see cref="Category"/>
/// plus an ordered list of tie-break ranks (high to low) that disambiguate two
/// hands of the same category. Larger compares as stronger.
/// </summary>
public readonly record struct HandRank(HandCategory Category, IReadOnlyList<int> Tiebreaks) : IComparable<HandRank>
{
    public int CompareTo(HandRank other)
    {
        if (Category != other.Category) return Category.CompareTo(other.Category);
        var n = Math.Min(Tiebreaks.Count, other.Tiebreaks.Count);
        for (var i = 0; i < n; i++)
        {
            var c = Tiebreaks[i].CompareTo(other.Tiebreaks[i]);
            if (c != 0) return c;
        }
        return Tiebreaks.Count.CompareTo(other.Tiebreaks.Count);
    }

    public string Describe() => Category switch
    {
        HandCategory.StraightFlush => Tiebreaks[0] == 14 ? "Royal Flush" : $"Straight Flush, {RankName(Tiebreaks[0])} high",
        HandCategory.FourOfAKind => $"Four of a Kind, {RankName(Tiebreaks[0])}s",
        HandCategory.FullHouse => $"Full House, {RankName(Tiebreaks[0])}s over {RankName(Tiebreaks[1])}s",
        HandCategory.Flush => $"Flush, {RankName(Tiebreaks[0])} high",
        HandCategory.Straight => $"Straight, {RankName(Tiebreaks[0])} high",
        HandCategory.ThreeOfAKind => $"Three of a Kind, {RankName(Tiebreaks[0])}s",
        HandCategory.TwoPair => $"Two Pair, {RankName(Tiebreaks[0])}s and {RankName(Tiebreaks[1])}s",
        HandCategory.Pair => $"Pair of {RankName(Tiebreaks[0])}s",
        _ => $"{RankName(Tiebreaks[0])} High",
    };

    private static string RankName(int r) => r switch
    {
        14 => "Ace", 13 => "King", 12 => "Queen", 11 => "Jack", 10 => "Ten",
        9 => "Nine", 8 => "Eight", 7 => "Seven", 6 => "Six", 5 => "Five",
        4 => "Four", 3 => "Three", 2 => "Two", _ => r.ToString(),
    };
}

/// <summary>
/// Evaluates the best five-card poker hand out of any 5–7 cards. Used for both
/// the showdown and the bot's hand-strength estimate. Pure and allocation-light
/// (at most C(7,5)=21 combinations are scored).
/// </summary>
public static class PokerHandEval
{
    /// <summary>The best <see cref="HandRank"/> obtainable from these cards
    /// (any count from 5 to 7). Throws if fewer than five cards are supplied.</summary>
    public static HandRank Best(IReadOnlyList<Card> cards)
    {
        if (cards.Count < 5)
            throw new ArgumentException("Need at least five cards to rank a poker hand.", nameof(cards));
        if (cards.Count == 5) return Score5(cards);

        HandRank best = default;
        var first = true;
        foreach (var combo in Combinations(cards.Count, 5))
        {
            var hand = new Card[5];
            for (var i = 0; i < 5; i++) hand[i] = cards[combo[i]];
            var rank = Score5(hand);
            if (first || rank.CompareTo(best) > 0) { best = rank; first = false; }
        }
        return best;
    }

    /// <summary>Ace-high rank value (2..14) for a card.</summary>
    private static int Val(Card c) => (int)c.Rank; // Rank enum already Two=2 .. Ace=14

    private static HandRank Score5(IReadOnlyList<Card> cards)
    {
        var ranks = cards.Select(Val).OrderByDescending(r => r).ToList();
        var isFlush = cards.Select(c => c.Suit).Distinct().Count() == 1;

        // Straight detection (incl. the 5-high "wheel" where the Ace plays low).
        var distinct = ranks.Distinct().OrderByDescending(r => r).ToList();
        var straightHigh = StraightHigh(distinct);

        // Group by rank, ordered by (count desc, rank desc) for tie-breaks.
        var groups = ranks
            .GroupBy(r => r)
            .Select(g => (Rank: g.Key, Count: g.Count()))
            .OrderByDescending(g => g.Count)
            .ThenByDescending(g => g.Rank)
            .ToList();

        if (isFlush && straightHigh > 0)
            return new HandRank(HandCategory.StraightFlush, new[] { straightHigh });

        if (groups[0].Count == 4)
        {
            var quad = groups[0].Rank;
            var kicker = ranks.Where(r => r != quad).Max();
            return new HandRank(HandCategory.FourOfAKind, new[] { quad, kicker });
        }

        if (groups[0].Count == 3 && groups.Count > 1 && groups[1].Count >= 2)
            return new HandRank(HandCategory.FullHouse, new[] { groups[0].Rank, groups[1].Rank });

        if (isFlush)
            return new HandRank(HandCategory.Flush, ranks.Take(5).ToList());

        if (straightHigh > 0)
            return new HandRank(HandCategory.Straight, new[] { straightHigh });

        if (groups[0].Count == 3)
        {
            var trips = groups[0].Rank;
            var kickers = ranks.Where(r => r != trips).Take(2).ToList();
            return new HandRank(HandCategory.ThreeOfAKind, Prepend(trips, kickers));
        }

        if (groups[0].Count == 2 && groups.Count > 1 && groups[1].Count == 2)
        {
            var hi = Math.Max(groups[0].Rank, groups[1].Rank);
            var lo = Math.Min(groups[0].Rank, groups[1].Rank);
            var kicker = ranks.Where(r => r != hi && r != lo).Max();
            return new HandRank(HandCategory.TwoPair, new[] { hi, lo, kicker });
        }

        if (groups[0].Count == 2)
        {
            var pair = groups[0].Rank;
            var kickers = ranks.Where(r => r != pair).Take(3).ToList();
            return new HandRank(HandCategory.Pair, Prepend(pair, kickers));
        }

        return new HandRank(HandCategory.HighCard, ranks.Take(5).ToList());
    }

    /// <summary>The high card of a 5-card straight within the distinct ranks, or 0
    /// if there is none. Handles the wheel (A-2-3-4-5 → high card 5).</summary>
    private static int StraightHigh(List<int> distinctDesc)
    {
        if (distinctDesc.Count < 5) return 0;

        for (var i = 0; i + 4 < distinctDesc.Count; i++)
        {
            if (distinctDesc[i] - distinctDesc[i + 4] == 4)
                return distinctDesc[i];
        }

        // Wheel: treat Ace as 1 below the Two.
        if (distinctDesc.Contains(14) &&
            distinctDesc.Contains(5) && distinctDesc.Contains(4) &&
            distinctDesc.Contains(3) && distinctDesc.Contains(2))
            return 5;

        return 0;
    }

    private static int[] Prepend(int head, IReadOnlyList<int> tail)
    {
        var result = new int[1 + tail.Count];
        result[0] = head;
        for (var i = 0; i < tail.Count; i++) result[i + 1] = tail[i];
        return result;
    }

    private static IEnumerable<int[]> Combinations(int n, int k)
    {
        var idx = new int[k];
        for (var i = 0; i < k; i++) idx[i] = i;
        while (true)
        {
            yield return (int[])idx.Clone();
            var pos = k - 1;
            while (pos >= 0 && idx[pos] == n - k + pos) pos--;
            if (pos < 0) yield break;
            idx[pos]++;
            for (var i = pos + 1; i < k; i++) idx[i] = idx[i - 1] + 1;
        }
    }
}
