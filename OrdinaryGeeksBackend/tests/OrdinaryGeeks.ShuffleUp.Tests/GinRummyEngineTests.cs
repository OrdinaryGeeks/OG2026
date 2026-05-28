using OrdinaryGeeks.ShuffleUp.Engine;
using OrdinaryGeeks.ShuffleUp.Engine.GinRummy;
using Xunit;

namespace OrdinaryGeeks.ShuffleUp.Tests;

public class GinRummyEngineTests
{
    private static List<Card> Hand(params string[] codes) => codes.Select(Card.Parse).ToList();

    [Fact]
    public void Deadwood_of_a_known_hand_is_exact()
    {
        // Run A-2-3♠ (6) + set 7♥7♦7♣ (21) melded; K♠ 9♦ 4♣ J♥ deadwood.
        var hand = Hand("AS", "2S", "3S", "7H", "7D", "7C", "KS", "9D", "4C", "JH");
        Assert.Equal(10 + 9 + 4 + 10, GinRummyMelds.Deadwood(hand)); // 33
    }

    [Fact]
    public void A_fully_melded_hand_is_gin()
    {
        var hand = Hand("AS", "2S", "3S", "4S", "7H", "8H", "9H", "KC", "KD", "KH");
        Assert.Equal(0, GinRummyMelds.Deadwood(hand));
    }

    [Fact]
    public void Knocker_with_lower_deadwood_scores_the_difference()
    {
        var knocker = Hand("3C", "4C", "5C", "9H", "10H", "JH", "KD", "KS", "KC", "2D"); // dw 2
        var defender = Hand("4D", "4H", "4S", "6S", "7S", "8S", "9S", "QD", "QS", "2H"); // dw 22

        var s = GinRummyScoring.ScoreKnock(0, 1, knocker, defender);

        Assert.False(s.Gin);
        Assert.False(s.Undercut);
        Assert.Equal(0, s.WinnerSeat);
        Assert.Equal(20, s.Points); // 22 - 2
    }

    [Fact]
    public void Gin_scores_bonus_plus_opponent_deadwood()
    {
        var knocker = Hand("AS", "2S", "3S", "4S", "5H", "6H", "7H", "9C", "9D", "9H"); // gin
        var defender = Hand("KD", "QD", "JD", "2C", "3C", "4C", "8H", "8S", "8D", "AC");

        var s = GinRummyScoring.ScoreKnock(0, 1, knocker, defender);

        Assert.True(s.Gin);
        Assert.Equal(0, s.WinnerSeat);
        Assert.Equal(GinRummyScoring.GinBonus + GinRummyMelds.Deadwood(defender), s.Points);
    }

    [Fact]
    public void Undercut_defender_wins_with_bonus()
    {
        var knocker = Hand("5C", "5D", "5H", "8S", "9S", "10S", "AC", "2D", "3H", "4S"); // dw 10
        var defender = Hand("7C", "7D", "7H", "7S", "JD", "QD", "KD", "AD", "2H", "2C"); // dw 5

        var s = GinRummyScoring.ScoreKnock(0, 1, knocker, defender);

        Assert.True(s.Undercut);
        Assert.Equal(1, s.WinnerSeat);
        Assert.Equal(GinRummyScoring.UndercutBonus + (10 - 5), s.Points); // 30
    }

    [Fact]
    public void Layoff_reduces_defender_deadwood()
    {
        // Knocker melds the 5♣6♣7♣ run; the defender's 8♣ deadwood lays off onto it.
        var knockerMelds = new List<List<Card>> { Hand("5C", "6C", "7C") };
        var defenderDeadwood = Hand("8C", "KD"); // 8♣ lays off; K♦ (10) remains
        var remainingValue = GinRummyMelds.LayOff(defenderDeadwood, knockerMelds, out var remaining);

        Assert.Equal(10, remainingValue);
        Assert.Single(remaining);
        Assert.Equal("KD", remaining[0].Code);
    }

    [Fact]
    public void Bot_vs_bot_single_hand_completes_with_a_winner()
    {
        var t = new GinRummyTable("t", "host", GinScoringMode.SingleHand,
            isPrivate: true, targetScore: 100, rng: new Random(12345));
        t.Seat("b0", "B0", isBot: true);
        t.Seat("b1", "B1", isBot: true);
        t.StartGame();

        for (var i = 0; i < 2000 && t.Phase != GinPhase.GameOver; i++)
        {
            if (t.Phase is GinPhase.UpcardDecision or GinPhase.Playing)
                GinRummyBot.Act(t, t.CurrentSeatIndex);
            else if (t.Phase == GinPhase.RoundComplete)
                t.StartNextRound(); // a wash redeals
        }

        Assert.Equal(GinPhase.GameOver, t.Phase);
        Assert.NotNull(t.WinningSeat);
        Assert.NotNull(t.LastRound);
    }

    [Fact]
    public void Bot_vs_bot_match_reaches_the_target()
    {
        var t = new GinRummyTable("t", "host", GinScoringMode.Match,
            isPrivate: true, targetScore: 100, rng: new Random(999));
        t.Seat("b0", "B0", isBot: true);
        t.Seat("b1", "B1", isBot: true);
        t.StartGame();

        for (var i = 0; i < 20000 && t.Phase != GinPhase.GameOver; i++)
        {
            if (t.Phase is GinPhase.UpcardDecision or GinPhase.Playing)
                GinRummyBot.Act(t, t.CurrentSeatIndex);
            else if (t.Phase == GinPhase.RoundComplete)
                t.StartNextRound();
        }

        Assert.Equal(GinPhase.GameOver, t.Phase);
        Assert.NotNull(t.WinningSeat);
        Assert.True(t.Seats[t.WinningSeat!.Value].Score >= 100);
    }
}
