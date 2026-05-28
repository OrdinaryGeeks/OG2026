namespace OrdinaryGeeks.ShuffleUp.Engine.Spades;

/// <summary>
/// Pure partnership-Spades scoring for one hand, one team. Kept separate from
/// <see cref="SpadesTable"/> so the (fiddly) bid/bag/nil math is unit-testable
/// in isolation. A bid of 0 is a nil (±100); the team makes its combined
/// non-nil bid for 10/trick, overtricks are +1 "bags", and every 10 bags is −100.
/// </summary>
public static class SpadesScoring
{
    public static (int delta, int newBags) ScoreTeam(int bidA, int tricksA, int bidB, int tricksB, int currentBags)
    {
        var delta = 0;
        var bags = currentBags;

        foreach (var (bid, tricks) in new[] { (bidA, tricksA), (bidB, tricksB) })
            if (bid == 0)
                delta += tricks == 0 ? 100 : -100;

        var contract = (bidA > 0 ? bidA : 0) + (bidB > 0 ? bidB : 0);
        var teamTricks = tricksA + tricksB;

        if (contract > 0)
        {
            if (teamTricks >= contract)
            {
                delta += 10 * contract;
                var over = teamTricks - contract;
                delta += over;
                bags += over;
            }
            else
            {
                delta -= 10 * contract;
            }
        }
        else
        {
            // No contract (both nil): every trick is a bag.
            delta += teamTricks;
            bags += teamTricks;
        }

        if (bags >= 10)
        {
            var penalties = bags / 10;
            delta -= 100 * penalties;
            bags %= 10;
        }

        return (delta, bags);
    }
}
