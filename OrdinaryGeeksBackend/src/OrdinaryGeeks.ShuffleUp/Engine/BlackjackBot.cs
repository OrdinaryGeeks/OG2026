namespace OrdinaryGeeks.ShuffleUp.Engine;

/// <summary>
/// Deterministic basic-strategy player for computer-controlled seats (rules:
/// dealer stands on soft 17, double on any two, double after split). The
/// registry passes whether double/split are currently legal so the bot never
/// returns an action the table would reject.
/// </summary>
public static class BlackjackBot
{
    /// <summary>Flat bet for bots — clamped into the table's range.</summary>
    public static int ChooseBet(int minBet, int maxBet) => Math.Clamp(minBet * 2, minBet, maxBet);

    public static PlayerAction Decide(PlayerHand hand, Card dealerUpcard, bool canDouble, bool canSplit)
    {
        var up = dealerUpcard.BlackjackValue; // Ace = 11
        var cards = hand.Cards.Cards;

        if (canSplit && hand.Cards.IsPair)
        {
            var pairVal = cards[0].BlackjackValue;
            var split = pairVal switch
            {
                11 => true,                        // aces
                8 => true,                         // eights
                10 or 5 => false,                  // never split tens or fives
                9 => up is >= 2 and <= 9 && up != 7,
                7 or 3 or 2 => up is >= 2 and <= 7,
                6 => up is >= 2 and <= 6,
                4 => up is 5 or 6,
                _ => false,
            };
            if (split) return PlayerAction.Split;
        }

        if (hand.Cards.IsSoft)
            return SoftStrategy(hand, up, canDouble);

        return HardStrategy(hand, up, canDouble);
    }

    private static PlayerAction SoftStrategy(PlayerHand hand, int up, bool canDouble)
    {
        var value = hand.Cards.Value;
        var twoCards = hand.Cards.Cards.Count == 2;

        if (value >= 19) return PlayerAction.Stand;
        if (value == 18)
        {
            if (canDouble && twoCards && up is >= 3 and <= 6) return PlayerAction.DoubleDown;
            return up is >= 2 and <= 8 ? PlayerAction.Stand : PlayerAction.Hit;
        }
        // soft 17 and below
        if (canDouble && twoCards && up is >= 4 and <= 6) return PlayerAction.DoubleDown;
        return PlayerAction.Hit;
    }

    private static PlayerAction HardStrategy(PlayerHand hand, int up, bool canDouble)
    {
        var value = hand.Cards.Value;
        var twoCards = hand.Cards.Cards.Count == 2;

        if (value >= 17) return PlayerAction.Stand;
        if (value >= 13) return up is >= 2 and <= 6 ? PlayerAction.Stand : PlayerAction.Hit;
        if (value == 12) return up is >= 4 and <= 6 ? PlayerAction.Stand : PlayerAction.Hit;
        if (value == 11) return canDouble && twoCards ? PlayerAction.DoubleDown : PlayerAction.Hit;
        if (value == 10) return canDouble && twoCards && up is >= 2 and <= 9 ? PlayerAction.DoubleDown : PlayerAction.Hit;
        if (value == 9) return canDouble && twoCards && up is >= 3 and <= 6 ? PlayerAction.DoubleDown : PlayerAction.Hit;
        return PlayerAction.Hit;
    }
}
