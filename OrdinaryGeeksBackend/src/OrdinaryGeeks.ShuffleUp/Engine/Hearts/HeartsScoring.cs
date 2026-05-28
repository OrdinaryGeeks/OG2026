namespace OrdinaryGeeks.ShuffleUp.Engine.Hearts;

/// <summary>Pure end-of-hand scoring for Hearts, including shooting the moon.
/// Input is the penalty points each seat collected this hand (which always sum
/// to 26: thirteen hearts + the Queen of Spades). If one seat took all 26 they
/// "shot the moon": they score 0 and everyone else takes 26.</summary>
public static class HeartsScoring
{
    public const int MoonPoints = 26;

    public static int[] HandDeltas(IReadOnlyList<int> points)
    {
        var deltas = new int[points.Count];
        var moon = -1;
        for (var i = 0; i < points.Count; i++)
            if (points[i] == MoonPoints) moon = i;

        if (moon >= 0)
        {
            for (var i = 0; i < points.Count; i++)
                deltas[i] = i == moon ? 0 : MoonPoints;
        }
        else
        {
            for (var i = 0; i < points.Count; i++)
                deltas[i] = points[i];
        }
        return deltas;
    }
}
