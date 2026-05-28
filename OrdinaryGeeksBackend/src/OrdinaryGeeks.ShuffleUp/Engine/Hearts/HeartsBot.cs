namespace OrdinaryGeeks.ShuffleUp.Engine.Hearts;

/// <summary>
/// Heuristic computer player for Hearts. Passes its most dangerous cards
/// (Queen of Spades, high spades, high hearts), leads low, ducks under the
/// current winner when following, and dumps danger when void. Only ever returns
/// a legal play.
/// </summary>
public static class HeartsBot
{
    private static readonly Card QueenSpades = new(Rank.Queen, Suit.Spades);

    public static List<Card> ChoosePass(IReadOnlyList<Card> hand)
        => hand.OrderByDescending(PassDanger).Take(3).ToList();

    private static int PassDanger(Card c)
    {
        if (c == QueenSpades) return 1000;
        if (c.Suit == Suit.Spades && c.Rank is Rank.Ace or Rank.King) return 500 + (int)c.Rank;
        if (c.Suit == Suit.Hearts) return 100 + (int)c.Rank;
        return (int)c.Rank;
    }

    public static Card ChooseCard(HeartsTable table, int seatIndex)
    {
        var legal = table.LegalCards(seatIndex);
        if (legal.Count == 0) throw new HeartsRuleException("No legal card for bot.");

        // Leading: play the lowest card available (safe, avoids winning).
        if (table.CurrentTrick.Count == 0)
            return legal.MinBy(c => (int)c.Rank);

        var lead = table.CurrentTrick[0].Card.Suit;
        var following = legal.Any(c => c.Suit == lead);

        if (following)
        {
            var winnerRank = table.CurrentTrick.Where(p => p.Card.Suit == lead).Max(p => (int)p.Card.Rank);
            var duckers = legal.Where(c => c.Suit == lead && (int)c.Rank < winnerRank).ToList();
            // Shed the highest safe card; if we can't duck, win as cheaply as possible.
            if (duckers.Count > 0) return duckers.MaxBy(c => (int)c.Rank);
            return legal.Where(c => c.Suit == lead).MinBy(c => (int)c.Rank);
        }

        // Void in the lead suit — dump the most dangerous card we can.
        return legal.MaxBy(DumpDanger);
    }

    private static int DumpDanger(Card c)
    {
        if (c == QueenSpades) return 1000;
        if (c.Suit == Suit.Spades && c.Rank is Rank.Ace or Rank.King) return 500 + (int)c.Rank;
        if (c.Suit == Suit.Hearts) return 100 + (int)c.Rank;
        return (int)c.Rank;
    }
}
