namespace OrdinaryGeeks.ShuffleUp.Engine.GinRummy;

/// <summary>
/// A reasonable Gin Rummy opponent. It takes the upcard / discard pile only
/// when doing so lowers its deadwood, always discards the card that leaves the
/// least deadwood (never throwing back the card it just took), and knocks as
/// soon as it legally can (deadwood ≤ 10, gin at 0). Drives the table by
/// calling its public action methods, one full turn (or pass) per <see cref="Act"/>.
/// </summary>
public static class GinRummyBot
{
    public static void Act(GinRummyTable t, int seatIndex)
    {
        var seat = t.Seats[seatIndex];
        var uid = seat.UserId!;

        if (t.Phase == GinPhase.UpcardDecision && t.CurrentSeatIndex == seatIndex)
        {
            if (t.DiscardTop is { } top && Improves(seat.Hand, top))
            {
                t.TakeUpcard(uid);
                DiscardBest(t, seatIndex);
            }
            else
            {
                t.PassUpcard(uid);
                // If both passed, the non-dealer (possibly this bot) auto-drew from stock.
                if (t.Phase == GinPhase.Playing && t.CurrentSeatIndex == seatIndex && seat.HasDrawn)
                    DiscardBest(t, seatIndex);
            }
            return;
        }

        if (t.Phase == GinPhase.Playing && t.CurrentSeatIndex == seatIndex)
        {
            if (!seat.HasDrawn)
            {
                if (t.DiscardTop is { } top && Improves(seat.Hand, top))
                    t.DrawDiscard(uid);
                else
                    t.DrawStock(uid);
                if (t.Phase != GinPhase.Playing) return; // stock ran out → wash
            }
            DiscardBest(t, seatIndex);
        }
    }

    /// <summary>True if taking <paramref name="card"/> and discarding optimally
    /// lowers the hand's deadwood.</summary>
    private static bool Improves(IReadOnlyList<Card> hand, Card card)
        => BestDeadwoodAfterTaking(hand, card) < GinRummyMelds.Deadwood(hand);

    private static int BestDeadwoodAfterTaking(IReadOnlyList<Card> hand, Card taken)
    {
        var plus = hand.Concat(new[] { taken }).ToList();
        var best = int.MaxValue;
        foreach (var d in plus)
        {
            if (d == taken) continue; // a card taken from the discard can't go straight back
            var rest = new List<Card>(plus);
            rest.Remove(d);
            best = Math.Min(best, GinRummyMelds.Deadwood(rest));
        }
        return best;
    }

    private static void DiscardBest(GinRummyTable t, int seatIndex)
    {
        var seat = t.Seats[seatIndex];
        var uid = seat.UserId!;
        var forbidden = t.DrawnFromDiscard;

        Card bestCard = seat.Hand[0];
        var bestDead = int.MaxValue;
        foreach (var d in seat.Hand)
        {
            if (forbidden is { } f && d == f) continue;
            var rest = new List<Card>(seat.Hand);
            rest.Remove(d);
            var dead = GinRummyMelds.Deadwood(rest);
            if (dead < bestDead) { bestDead = dead; bestCard = d; }
        }

        var knock = bestDead <= GinRummyScoring.KnockThreshold;
        t.Discard(uid, bestCard, knock);
    }
}
