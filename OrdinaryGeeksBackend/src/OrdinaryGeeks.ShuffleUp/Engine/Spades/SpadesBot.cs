namespace OrdinaryGeeks.ShuffleUp.Engine.Spades;

/// <summary>
/// Heuristic computer player for Spades. Bids by counting likely winners and
/// trump length; plays by winning cheaply when an opponent is ahead, ducking
/// under a partner who already holds the trick, and conserving spades. Never
/// returns an illegal play (it only ever chooses from <see cref="SpadesTable.LegalCards"/>).
/// </summary>
public static class SpadesBot
{
    public static int ChooseBid(IReadOnlyList<Card> hand)
    {
        var spades = hand.Where(c => c.Suit == Suit.Spades).ToList();
        double estimate = 0;

        // High trumps.
        if (spades.Any(c => c.Rank == Rank.Ace)) estimate += 1;
        if (spades.Any(c => c.Rank == Rank.King)) estimate += spades.Count >= 2 ? 1 : 0.5;
        if (spades.Any(c => c.Rank == Rank.Queen)) estimate += spades.Count >= 3 ? 1 : 0.5;
        // Long-trump length beyond three.
        if (spades.Count > 3) estimate += spades.Count - 3;

        // Side-suit honours.
        foreach (var suit in new[] { Suit.Clubs, Suit.Diamonds, Suit.Hearts })
        {
            var inSuit = hand.Where(c => c.Suit == suit).ToList();
            if (inSuit.Any(c => c.Rank == Rank.Ace)) estimate += 1;
            if (inSuit.Any(c => c.Rank == Rank.King)) estimate += inSuit.Count >= 2 ? 1 : 0.5;
        }

        var bid = (int)Math.Round(estimate);
        return Math.Clamp(bid, 1, 13); // bots don't go nil in this build
    }

    public static Card ChooseCard(SpadesTable table, int seatIndex)
    {
        var legal = table.LegalCards(seatIndex);
        if (legal.Count == 0) throw new SpadesRuleException("No legal card for bot.");

        // Leading: grab a trick with the highest non-spade, else the lowest spade.
        if (table.CurrentTrick.Count == 0)
        {
            var nonSpades = legal.Where(c => c.Suit != Suit.Spades).ToList();
            if (nonSpades.Count > 0) return nonSpades.MaxBy(c => (int)c.Rank);
            return legal.MinBy(Cheapness);
        }

        var partner = (seatIndex + 2) % 4;
        var winningSeat = SpadesTable.TrickWinner(table.CurrentTrick);

        // Partner already winning — duck with the cheapest card.
        if (winningSeat == partner) return legal.MinBy(Cheapness);

        // Opponent ahead — win as cheaply as possible, otherwise dump cheap.
        var winners = legal.Where(c => WouldWin(table.CurrentTrick, seatIndex, c)).ToList();
        if (winners.Count > 0) return winners.MinBy(Cheapness);
        return legal.MinBy(Cheapness);
    }

    private static bool WouldWin(IReadOnlyList<TrickPlay> trick, int seat, Card card)
    {
        var hypothetical = new List<TrickPlay>(trick) { new(seat, card) };
        return SpadesTable.TrickWinner(hypothetical) == seat;
    }

    // Lower is "cheaper": prefer parting with non-spades, and with low ranks.
    private static int Cheapness(Card c) => (c.Suit == Suit.Spades ? 100 : 0) + (int)c.Rank;
}
