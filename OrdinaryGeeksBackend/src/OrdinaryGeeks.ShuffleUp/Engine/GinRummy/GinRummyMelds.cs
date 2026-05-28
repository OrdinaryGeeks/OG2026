namespace OrdinaryGeeks.ShuffleUp.Engine.GinRummy;

/// <summary>Result of partitioning a hand into melds: the chosen melds, the
/// leftover deadwood cards, and the total deadwood value.</summary>
public sealed record MeldAnalysis(
    List<List<Card>> Melds,
    List<Card> Deadwood,
    int DeadwoodValue);

/// <summary>
/// Meld detection + deadwood minimisation for Gin Rummy. A meld is a set
/// (3-4 of a rank) or a run (3+ consecutive cards of one suit, Ace low). A
/// card belongs to at most one meld; <see cref="Analyze"/> finds the partition
/// that leaves the least deadwood. Single 52-card deck, so every card is unique.
/// </summary>
public static class GinRummyMelds
{
    /// <summary>Best (minimum-deadwood) meld partition of a hand.</summary>
    public static MeldAnalysis Analyze(IReadOnlyList<Card> hand)
    {
        var cards = hand.ToList();
        var n = cards.Count;
        var candidates = Candidates(cards); // (mask, value)
        var total = cards.Sum(GinCard.Value);

        var bestMelded = 0;
        var bestChosen = new List<int>();
        var chosen = new List<int>();

        void Dfs(int idx, int usedMask, int meldedValue)
        {
            if (meldedValue > bestMelded)
            {
                bestMelded = meldedValue;
                bestChosen = new List<int>(chosen);
            }
            for (var i = idx; i < candidates.Count; i++)
            {
                if ((candidates[i].mask & usedMask) != 0) continue;
                chosen.Add(i);
                Dfs(i + 1, usedMask | candidates[i].mask, meldedValue + candidates[i].value);
                chosen.RemoveAt(chosen.Count - 1);
            }
        }
        Dfs(0, 0, 0);

        var melds = new List<List<Card>>();
        var meldedMask = 0;
        foreach (var ci in bestChosen)
        {
            melds.Add(MaskToCards(candidates[ci].mask, cards));
            meldedMask |= candidates[ci].mask;
        }
        var deadwood = new List<Card>();
        for (var i = 0; i < n; i++)
            if ((meldedMask & (1 << i)) == 0) deadwood.Add(cards[i]);

        return new MeldAnalysis(melds, deadwood, total - bestMelded);
    }

    /// <summary>Minimum deadwood value of a hand.</summary>
    public static int Deadwood(IReadOnlyList<Card> hand) => Analyze(hand).DeadwoodValue;

    /// <summary>
    /// Lays the defender's deadwood off onto the knocker's melds (extending sets
    /// to 4 and runs at either end). Mutates nothing of the caller's; returns the
    /// reduced deadwood value and, via <paramref name="remaining"/>, the cards
    /// that couldn't be laid off. Only legal after a non-gin knock.
    /// </summary>
    public static int LayOff(
        IReadOnlyList<Card> defenderDeadwood,
        IReadOnlyList<List<Card>> knockerMelds,
        out List<Card> remaining)
    {
        var dead = defenderDeadwood.ToList();
        var melds = knockerMelds.Select(m => m.ToList()).ToList();

        var changed = true;
        while (changed)
        {
            changed = false;
            foreach (var card in dead.ToList())
            {
                var meld = melds.FirstOrDefault(m => CanExtend(m, card));
                if (meld is null) continue;
                meld.Add(card);
                dead.Remove(card);
                changed = true;
                break; // re-scan from the top after each successful lay-off
            }
        }

        remaining = dead;
        return dead.Sum(GinCard.Value);
    }

    private static bool CanExtend(List<Card> meld, Card card)
    {
        if (meld.Count == 0) return false;

        var isSet = meld.All(c => c.Rank == meld[0].Rank);
        if (isSet)
            return meld.Count < 4 && card.Rank == meld[0].Rank;

        // Run: same suit, contiguous order — extend at either end.
        if (card.Suit != meld[0].Suit) return false;
        var min = meld.Min(GinCard.Order);
        var max = meld.Max(GinCard.Order);
        var o = GinCard.Order(card);
        return o == min - 1 || o == max + 1;
    }

    // ---- Candidate generation ---------------------------------------------

    private static List<(int mask, int value)> Candidates(List<Card> cards)
    {
        var result = new List<(int, int)>();
        var n = cards.Count;

        // Sets: same rank, 3 or 4 cards.
        foreach (var grp in Enumerable.Range(0, n).GroupBy(i => cards[i].Rank))
        {
            var idx = grp.ToList();
            if (idx.Count < 3) continue;
            // every 3-combo
            for (var a = 0; a < idx.Count; a++)
                for (var b = a + 1; b < idx.Count; b++)
                    for (var c = b + 1; c < idx.Count; c++)
                        result.Add(MaskOf(cards, idx[a], idx[b], idx[c]));
            // the full 4-combo
            if (idx.Count == 4)
                result.Add(MaskOf(cards, idx[0], idx[1], idx[2], idx[3]));
        }

        // Runs: same suit, consecutive order; every contiguous sub-run length >= 3.
        foreach (var grp in Enumerable.Range(0, n).GroupBy(i => cards[i].Suit))
        {
            var ordered = grp.OrderBy(i => GinCard.Order(cards[i])).ToList();
            var blockStart = 0;
            for (var k = 1; k <= ordered.Count; k++)
            {
                var breakHere = k == ordered.Count ||
                    GinCard.Order(cards[ordered[k]]) != GinCard.Order(cards[ordered[k - 1]]) + 1;
                if (!breakHere) continue;

                var block = ordered.GetRange(blockStart, k - blockStart);
                for (var start = 0; start < block.Count; start++)
                    for (var len = 3; start + len <= block.Count; len++)
                        result.Add(MaskOf(cards, block.GetRange(start, len).ToArray()));
                blockStart = k;
            }
        }

        return result;
    }

    private static (int mask, int value) MaskOf(List<Card> cards, params int[] idx)
    {
        var mask = 0;
        var value = 0;
        foreach (var i in idx)
        {
            mask |= 1 << i;
            value += GinCard.Value(cards[i]);
        }
        return (mask, value);
    }

    private static List<Card> MaskToCards(int mask, List<Card> cards)
    {
        var list = new List<Card>();
        for (var i = 0; i < cards.Count; i++)
            if ((mask & (1 << i)) != 0) list.Add(cards[i]);
        return list;
    }
}
