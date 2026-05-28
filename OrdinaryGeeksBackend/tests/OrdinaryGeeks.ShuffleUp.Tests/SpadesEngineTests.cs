using OrdinaryGeeks.ShuffleUp.Engine;
using OrdinaryGeeks.ShuffleUp.Engine.Spades;
using Xunit;

namespace OrdinaryGeeks.ShuffleUp.Tests;

public class SpadesTrickTests
{
    private static TrickPlay P(int seat, Rank r, Suit s) => new(seat, new Card(r, s));

    [Fact]
    public void Highest_of_lead_suit_wins_when_no_spades()
    {
        var trick = new[]
        {
            P(0, Rank.Five, Suit.Hearts),
            P(1, Rank.King, Suit.Hearts),
            P(2, Rank.Two, Suit.Clubs),   // off-suit, can't win
            P(3, Rank.Nine, Suit.Hearts),
        };
        Assert.Equal(1, SpadesTable.TrickWinner(trick));
    }

    [Fact]
    public void A_spade_beats_any_non_spade()
    {
        var trick = new[]
        {
            P(0, Rank.Ace, Suit.Hearts),  // high lead card
            P(1, Rank.Two, Suit.Spades),  // low trump still wins
            P(2, Rank.King, Suit.Hearts),
            P(3, Rank.Queen, Suit.Hearts),
        };
        Assert.Equal(1, SpadesTable.TrickWinner(trick));
    }

    [Fact]
    public void Highest_spade_wins_when_multiple_trumped()
    {
        var trick = new[]
        {
            P(0, Rank.Ace, Suit.Diamonds),
            P(1, Rank.Five, Suit.Spades),
            P(2, Rank.Jack, Suit.Spades),
            P(3, Rank.Eight, Suit.Spades),
        };
        Assert.Equal(2, SpadesTable.TrickWinner(trick));
    }
}

public class SpadesScoringTests
{
    [Fact]
    public void Made_contract_exactly_scores_ten_per_trick()
    {
        var (delta, bags) = SpadesScoring.ScoreTeam(3, 2, 1, 2, 0); // bid 4, took 4
        Assert.Equal(40, delta);
        Assert.Equal(0, bags);
    }

    [Fact]
    public void Overtricks_add_bags()
    {
        var (delta, bags) = SpadesScoring.ScoreTeam(2, 3, 1, 2, 0); // bid 3, took 5
        Assert.Equal(32, delta); // 30 + 2 bags
        Assert.Equal(2, bags);
    }

    [Fact]
    public void Missed_contract_loses_ten_per_bid_trick()
    {
        var (delta, bags) = SpadesScoring.ScoreTeam(3, 1, 1, 1, 0); // bid 4, took 2
        Assert.Equal(-40, delta);
        Assert.Equal(0, bags);
    }

    [Fact]
    public void Bag_penalty_applies_when_crossing_ten()
    {
        // Team bid 2 (1+1), took 4 -> 2 overtricks; starting at 9 bags -> 11 -> penalty.
        var (delta, bags) = SpadesScoring.ScoreTeam(1, 2, 1, 2, 9);
        Assert.Equal(20 + 2 - 100, delta);
        Assert.Equal(1, bags);
    }

    [Fact]
    public void Successful_nil_scores_plus_hundred_on_top_of_partner_contract()
    {
        var (delta, bags) = SpadesScoring.ScoreTeam(0, 0, 3, 3, 0); // nil makes it, partner makes 3
        Assert.Equal(100 + 30, delta);
        Assert.Equal(0, bags);
    }

    [Fact]
    public void Failed_nil_loses_hundred_and_its_tricks_become_bags()
    {
        var (delta, bags) = SpadesScoring.ScoreTeam(0, 2, 3, 2, 0); // nil took 2; team took 4 vs bid 3
        Assert.Equal(-100 + 30 + 1, delta);
        Assert.Equal(1, bags);
    }

    [Fact]
    public void Double_nil_success_scores_two_hundred()
    {
        var (delta, bags) = SpadesScoring.ScoreTeam(0, 0, 0, 0, 0);
        Assert.Equal(200, delta);
        Assert.Equal(0, bags);
    }
}

public class SpadesTableTests
{
    [Fact]
    public void Spades_cannot_be_led_until_broken()
    {
        var t = NewStartedTable(seed: 3);
        // Drive bidding (all seats) so we reach the playing phase.
        while (t.Phase == SpadesPhase.Bidding)
            t.PlaceBid(t.CurrentSeat.UserId!, SpadesBot.ChooseBid(t.CurrentSeat.Hand));

        Assert.Equal(SpadesPhase.Playing, t.Phase);
        var leader = t.CurrentSeat;
        var hasSpade = leader.Hand.Any(c => c.Suit == Suit.Spades);
        var hasNonSpade = leader.Hand.Any(c => c.Suit != Suit.Spades);

        if (hasSpade && hasNonSpade)
        {
            var legal = t.LegalCards(leader.Index);
            Assert.DoesNotContain(legal, c => c.Suit == Suit.Spades);
            var aSpade = leader.Hand.First(c => c.Suit == Suit.Spades);
            Assert.Throws<SpadesRuleException>(() => t.PlayCard(leader.UserId!, aSpade));
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(42)]
    [InlineData(2024)]
    public void Full_game_plays_to_completion_with_thirteen_tricks_each_hand(int seed)
    {
        var t = new SpadesTable("t", "host", targetScore: 200, rng: new Random(seed));
        t.Seat("host", "Host");
        t.FillEmptyWithBots();
        t.StartGame();

        var guard = 0;
        while (t.Phase != SpadesPhase.GameOver && guard++ < 100_000)
        {
            switch (t.Phase)
            {
                case SpadesPhase.Bidding:
                    t.PlaceBid(t.CurrentSeat.UserId!, SpadesBot.ChooseBid(t.CurrentSeat.Hand));
                    break;
                case SpadesPhase.Playing:
                    t.PlayCard(t.CurrentSeat.UserId!, SpadesBot.ChooseCard(t, t.CurrentSeat.Index));
                    break;
                case SpadesPhase.HandComplete:
                    Assert.Equal(13, t.Seats.Sum(s => s.TricksWon));
                    t.StartNextHand();
                    break;
            }
        }

        Assert.Equal(SpadesPhase.GameOver, t.Phase);
        Assert.NotNull(t.WinningTeam);
        Assert.True(t.Scores[t.WinningTeam!.Value] >= t.TargetScore);
    }

    private static SpadesTable NewStartedTable(int seed)
    {
        var t = new SpadesTable("t", "host", rng: new Random(seed));
        t.Seat("host", "Host");
        t.FillEmptyWithBots();
        t.StartGame();
        return t;
    }
}
