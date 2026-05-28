namespace OrdinaryGeeks.ShuffleUp.Engine.GinRummy;

/// <summary>
/// Round + match scoring for Gin Rummy.
///
/// <para>Knock: deadwood ≤ <see cref="KnockThreshold"/>. The defender lays off
/// deadwood onto the knocker's melds (not allowed against gin). If the knocker's
/// deadwood is lower, they score the difference. If the defender's deadwood is
/// equal or lower, that's an <b>undercut</b>: the defender scores
/// <see cref="UndercutBonus"/> + the difference. <b>Gin</b> (zero deadwood)
/// scores <see cref="GinBonus"/> + the defender's full deadwood.</para>
/// </summary>
public static class GinRummyScoring
{
    public const int KnockThreshold = 10;
    public const int GinBonus = 25;
    public const int UndercutBonus = 25;
    public const int GameBonus = 100;
    public const int BoxBonus = 25;

    /// <summary>
    /// Scores a knock/gin between the knocker's and defender's 10-card hands.
    /// Returns the summary with per-seat deadwood, melds, and the point delta
    /// (awarded entirely to the winning seat).
    /// </summary>
    public static GinRoundSummary ScoreKnock(
        int knockerSeat, int defenderSeat,
        IReadOnlyList<Card> knockerHand, IReadOnlyList<Card> defenderHand)
    {
        var k = GinRummyMelds.Analyze(knockerHand);
        var d = GinRummyMelds.Analyze(defenderHand);

        var gin = k.DeadwoodValue == 0;

        int defenderDeadwood;
        List<Card> defenderRemaining;
        if (gin)
        {
            defenderDeadwood = d.DeadwoodValue;
            defenderRemaining = d.Deadwood;
        }
        else
        {
            defenderDeadwood = GinRummyMelds.LayOff(d.Deadwood, k.Melds, out defenderRemaining);
        }

        int winner, points;
        var undercut = false;

        if (gin)
        {
            winner = knockerSeat;
            points = GinBonus + defenderDeadwood;
        }
        else if (defenderDeadwood <= k.DeadwoodValue)
        {
            undercut = true;
            winner = defenderSeat;
            points = UndercutBonus + (k.DeadwoodValue - defenderDeadwood);
        }
        else
        {
            winner = knockerSeat;
            points = defenderDeadwood - k.DeadwoodValue;
        }

        var knockerResult = new GinSeatResult
        {
            Seat = knockerSeat,
            Deadwood = k.DeadwoodValue,
            Delta = winner == knockerSeat ? points : 0,
            Melds = k.Melds.Select(m => (IReadOnlyList<string>)m.Select(c => c.Code).ToList()).ToList(),
            DeadwoodCards = k.Deadwood.Select(c => c.Code).ToList(),
        };
        var defenderResult = new GinSeatResult
        {
            Seat = defenderSeat,
            Deadwood = defenderDeadwood,
            Delta = winner == defenderSeat ? points : 0,
            Melds = d.Melds.Select(m => (IReadOnlyList<string>)m.Select(c => c.Code).ToList()).ToList(),
            DeadwoodCards = defenderRemaining.Select(c => c.Code).ToList(),
        };

        var seats = new List<GinSeatResult>();
        seats.Add(knockerSeat < defenderSeat ? knockerResult : defenderResult);
        seats.Add(knockerSeat < defenderSeat ? defenderResult : knockerResult);

        return new GinRoundSummary
        {
            KnockerSeat = knockerSeat,
            WinnerSeat = winner,
            Gin = gin,
            Undercut = undercut,
            Wash = false,
            Points = points,
            Seats = seats,
        };
    }
}
