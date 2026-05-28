namespace OrdinaryGeeks.ShuffleUp.Engine.Poker;

/// <summary>
/// Heuristic computer player. Estimates hand strength (a pre-flop hole-card score
/// in Hold'em, otherwise the made-hand category), then bets/calls/folds against
/// rough pot odds with a little randomness so bots aren't fully predictable.
/// Only ever returns legal actions (it reads <see cref="PokerTableBase.LegalActions"/>).
/// </summary>
public static class PokerBot
{
    public static (PokerActionType Type, int Amount) Decide(PokerTableBase t, int seatIndex)
    {
        var seat = t.Seats[seatIndex];
        var legal = t.LegalActions(seatIndex);
        var toCall = t.ToCall(seatIndex);
        var pot = Math.Max(t.BigBlind, t.PotTotal);
        var strength = Strength(t, seat);
        var r = Random.Shared.NextDouble();

        if (toCall == 0)
        {
            if (legal.CanBet && (strength > 0.62 || (strength > 0.45 && r < 0.25)))
                return (PokerActionType.Bet, BetSize(t, legal, pot, strength));
            return (PokerActionType.Check, 0);
        }

        var potOdds = (double)toCall / (pot + toCall);

        if (legal.CanRaise && strength > 0.80 && r < 0.6)
            return (PokerActionType.Raise, BetSize(t, legal, pot, strength));

        if (strength >= potOdds + 0.08 || (strength > 0.5 && toCall <= t.BigBlind * 2))
            return (PokerActionType.Call, 0);

        // Occasionally call a very cheap bet to stay unpredictable.
        if (toCall <= t.BigBlind && r < 0.3)
            return (PokerActionType.Call, 0);

        return (PokerActionType.Fold, 0);
    }

    /// <summary>Cards the bot discards in Five-Card Draw (at most three). Keeps made
    /// hands, pairs/trips/two-pair, and four-card flush draws; otherwise tosses the
    /// low cards.</summary>
    public static List<Card> ChooseDiscards(PokerSeat seat)
    {
        var cards = seat.Cards;
        var made = PokerHandEval.Best(cards.ToList());
        if (made.Category >= HandCategory.Straight) return new List<Card>(); // straight or better — stand pat

        var byRank = cards.GroupBy(c => c.Rank).ToDictionary(g => g.Key, g => g.Count());
        var matched = cards.Where(c => byRank[c.Rank] >= 2).ToList();
        if (matched.Count >= 2)
            return cards.Where(c => byRank[c.Rank] < 2).Take(3).ToList();

        var flushDraw = cards.GroupBy(c => c.Suit).FirstOrDefault(g => g.Count() == 4);
        if (flushDraw is not null)
            return cards.Where(c => c.Suit != flushDraw.Key).Take(3).ToList();

        // High-card junk: keep the two highest, discard the rest.
        return cards.OrderBy(c => (int)c.Rank).Take(3).ToList();
    }

    private static int BetSize(PokerTableBase t, PokerLegalActions legal, int pot, double strength)
    {
        if (legal.MinRaiseTo == legal.MaxRaiseTo) return legal.MinRaiseTo; // limit: fixed

        var extra = (int)(pot * (strength > 0.85 ? 0.9 : 0.55));
        var target = Math.Max(legal.MinRaiseTo, t.CurrentBet + extra);
        if (strength > 0.93 && Random.Shared.NextDouble() < 0.3) target = legal.MaxRaiseTo;
        return Math.Clamp(target, legal.MinRaiseTo, legal.MaxRaiseTo);
    }

    private static double Strength(PokerTableBase t, PokerSeat seat)
    {
        if (t.Variant == PokerVariant.Holdem && t.Board.Count == 0)
            return Preflop(seat.Cards);

        var cards = t.Variant == PokerVariant.Holdem
            ? seat.Cards.Concat(t.Board).ToList()
            : seat.Cards.ToList();
        return CategoryStrength(PokerHandEval.Best(cards));
    }

    private static double Preflop(IReadOnlyList<Card> hole)
    {
        var a = (int)hole[0].Rank;
        var b = (int)hole[1].Rank;
        var hi = Math.Max(a, b);
        var lo = Math.Min(a, b);
        var suited = hole[0].Suit == hole[1].Suit;
        var gap = hi - lo;

        if (a == b) return Math.Clamp(0.50 + (hi - 2) / 12.0 * 0.45, 0.5, 0.97);

        var s = (hi + lo) / 28.0 * 0.45;
        if (suited) s += 0.06;
        if (gap == 1) s += 0.05;
        else if (gap == 2) s += 0.02;
        if (hi == 14) s += 0.05;
        return Math.Clamp(s, 0.05, 0.6);
    }

    private static double CategoryStrength(HandRank rank) => rank.Category switch
    {
        HandCategory.StraightFlush => 1.0,
        HandCategory.FourOfAKind => 0.97,
        HandCategory.FullHouse => 0.90,
        HandCategory.Flush => 0.82,
        HandCategory.Straight => 0.75,
        HandCategory.ThreeOfAKind => 0.66,
        HandCategory.TwoPair => 0.56,
        HandCategory.Pair => 0.36 + (rank.Tiebreaks[0] - 2) / 12.0 * 0.12,
        _ => 0.12 + (rank.Tiebreaks[0] - 2) / 12.0 * 0.16,
    };
}
