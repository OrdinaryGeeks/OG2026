using OrdinaryGeeks.ShuffleUp.Engine;
using OrdinaryGeeks.ShuffleUp.Engine.Hearts;
using Xunit;

namespace OrdinaryGeeks.ShuffleUp.Tests;

public class HeartsTrickTests
{
    private static TrickPlay P(int seat, Rank r, Suit s) => new(seat, new Card(r, s));

    [Fact]
    public void Highest_of_lead_suit_wins_there_is_no_trump()
    {
        var trick = new[]
        {
            P(0, Rank.Five, Suit.Clubs),
            P(1, Rank.Ace, Suit.Spades),  // off-suit, even a high spade can't win
            P(2, Rank.King, Suit.Clubs),
            P(3, Rank.Two, Suit.Hearts),  // off-suit
        };
        Assert.Equal(2, HeartsTable.TrickWinner(trick));
    }

    [Fact]
    public void Penalties_are_one_per_heart_and_thirteen_for_the_queen()
    {
        Assert.Equal(1, HeartsTable.PenaltyOf(new Card(Rank.Two, Suit.Hearts)));
        Assert.Equal(1, HeartsTable.PenaltyOf(new Card(Rank.Ace, Suit.Hearts)));
        Assert.Equal(13, HeartsTable.PenaltyOf(new Card(Rank.Queen, Suit.Spades)));
        Assert.Equal(0, HeartsTable.PenaltyOf(new Card(Rank.Queen, Suit.Clubs)));
        Assert.Equal(0, HeartsTable.PenaltyOf(new Card(Rank.King, Suit.Spades)));
    }
}

public class HeartsScoringTests
{
    [Fact]
    public void Normal_hand_adds_each_players_points()
    {
        var deltas = HeartsScoring.HandDeltas(new[] { 5, 8, 13, 0 });
        Assert.Equal(new[] { 5, 8, 13, 0 }, deltas);
    }

    [Fact]
    public void Shooting_the_moon_gives_everyone_else_twentysix()
    {
        var deltas = HeartsScoring.HandDeltas(new[] { 0, 26, 0, 0 });
        Assert.Equal(new[] { 26, 0, 26, 26 }, deltas);
    }
}

public class HeartsTableTests
{
    [Fact]
    public void Two_of_clubs_must_lead_the_first_trick()
    {
        var t = StartedAndPlaying(seed: 11);
        Assert.Equal(HeartsPhase.Playing, t.Phase);

        var leader = t.CurrentSeat;
        var legal = t.LegalCards(leader.Index);
        Assert.Single(legal);
        Assert.Equal(new Card(Rank.Two, Suit.Clubs), legal[0]);
    }

    [Fact]
    public void No_points_may_be_played_on_the_first_trick_when_avoidable()
    {
        var t = StartedAndPlaying(seed: 11);
        var leader = t.CurrentSeat;
        t.PlayCard(leader.UserId!, new Card(Rank.Two, Suit.Clubs));

        var next = t.CurrentSeat;
        var legal = t.LegalCards(next.Index);
        var hasNonPoint = next.Hand.Any(c => HeartsTable.PenaltyOf(c) == 0);
        if (hasNonPoint)
            Assert.DoesNotContain(legal, c => HeartsTable.PenaltyOf(c) > 0);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(42)]
    [InlineData(2024)]
    public void Full_game_plays_to_completion_and_lowest_score_wins(int seed)
    {
        var t = new HeartsTable("t", "host", targetScore: 50, rng: new Random(seed));
        t.Seat("host", "Host");
        t.FillEmptyWithBots();
        t.StartGame();

        var guard = 0;
        while (t.Phase != HeartsPhase.GameOver && guard++ < 200_000)
        {
            switch (t.Phase)
            {
                case HeartsPhase.Passing:
                    foreach (var seat in t.Seats.Where(s => !s.HasPassed).ToList())
                        t.SelectPass(seat.UserId!, HeartsBot.ChoosePass(seat.Hand));
                    break;
                case HeartsPhase.Playing:
                    t.PlayCard(t.CurrentSeat.UserId!, HeartsBot.ChooseCard(t, t.CurrentSeat.Index));
                    break;
                case HeartsPhase.HandComplete:
                    Assert.Equal(26, t.Seats.Sum(s => s.HandPoints));
                    t.StartNextHand();
                    break;
            }
        }

        Assert.Equal(HeartsPhase.GameOver, t.Phase);
        Assert.NotNull(t.WinningSeat);
        var min = t.Seats.Min(s => s.Score);
        Assert.Equal(min, t.Seats[t.WinningSeat!.Value].Score);
        Assert.True(t.Seats.Max(s => s.Score) >= t.TargetScore);
    }

    private static HeartsTable StartedAndPlaying(int seed)
    {
        var t = new HeartsTable("t", "host", rng: new Random(seed));
        t.Seat("host", "Host");
        t.FillEmptyWithBots();
        t.StartGame();
        if (t.Phase == HeartsPhase.Passing)
            foreach (var seat in t.Seats.Where(s => !s.HasPassed).ToList())
                t.SelectPass(seat.UserId!, HeartsBot.ChoosePass(seat.Hand));
        return t;
    }
}
