using OrdinaryGeeks.ShuffleUp.Engine;
using OrdinaryGeeks.ShuffleUp.Engine.Poker;
using Xunit;

namespace OrdinaryGeeks.ShuffleUp.Tests;

public class PokerHandEvalTests
{
    private static List<Card> Cards(params string[] codes) => codes.Select(Card.Parse).ToList();
    private static HandRank Rank(params string[] codes) => PokerHandEval.Best(Cards(codes));

    [Fact]
    public void Recognises_the_nine_categories()
    {
        Assert.Equal(HandCategory.StraightFlush, Rank("AS", "KS", "QS", "JS", "10S").Category);
        Assert.Equal(HandCategory.FourOfAKind, Rank("9S", "9D", "9C", "9H", "2S").Category);
        Assert.Equal(HandCategory.FullHouse, Rank("9S", "9D", "9C", "2H", "2S").Category);
        Assert.Equal(HandCategory.Flush, Rank("AS", "JS", "8S", "5S", "2S").Category);
        Assert.Equal(HandCategory.Straight, Rank("9S", "8D", "7C", "6H", "5S").Category);
        Assert.Equal(HandCategory.ThreeOfAKind, Rank("9S", "9D", "9C", "5H", "2S").Category);
        Assert.Equal(HandCategory.TwoPair, Rank("9S", "9D", "5C", "5H", "2S").Category);
        Assert.Equal(HandCategory.Pair, Rank("9S", "9D", "7C", "5H", "2S").Category);
        Assert.Equal(HandCategory.HighCard, Rank("AS", "JD", "8C", "5H", "2S").Category);
    }

    [Fact]
    public void Category_ordering_is_strict()
    {
        Assert.True(Rank("AS", "KS", "QS", "JS", "10S").CompareTo(Rank("9S", "9D", "9C", "9H", "2S")) > 0); // SF > quads
        Assert.True(Rank("9S", "9D", "9C", "2H", "2S").CompareTo(Rank("AS", "JS", "8S", "5S", "2S")) > 0);  // FH > flush
        Assert.True(Rank("AS", "JS", "8S", "5S", "2S").CompareTo(Rank("9S", "8D", "7C", "6H", "5S")) > 0);  // flush > straight
    }

    [Fact]
    public void Wheel_is_a_five_high_straight_and_loses_to_six_high()
    {
        var wheel = Rank("AS", "2D", "3C", "4H", "5S");
        Assert.Equal(HandCategory.Straight, wheel.Category);
        Assert.Equal(5, wheel.Tiebreaks[0]);
        Assert.True(Rank("6S", "5D", "4C", "3H", "2S").CompareTo(wheel) > 0);
    }

    [Fact]
    public void Kicker_breaks_a_tie_between_equal_two_pairs()
    {
        var withAceKicker = Rank("AS", "AD", "KS", "KD", "QC");
        var withJackKicker = Rank("AH", "AC", "KH", "KC", "JC");
        Assert.True(withAceKicker.CompareTo(withJackKicker) > 0);
    }

    [Fact]
    public void Best_of_seven_finds_the_flush()
    {
        var rank = PokerHandEval.Best(Cards("AS", "KS", "9S", "4S", "2S", "9D", "9C"));
        Assert.Equal(HandCategory.Flush, rank.Category);
    }
}

public class PokerTableTests
{
    [Theory]
    [InlineData(PokerVariant.Holdem, BettingStructure.NoLimit, 1)]
    [InlineData(PokerVariant.Holdem, BettingStructure.NoLimit, 7)]
    [InlineData(PokerVariant.Holdem, BettingStructure.NoLimit, 99)]
    [InlineData(PokerVariant.Holdem, BettingStructure.Limit, 7)]
    [InlineData(PokerVariant.FiveCardDraw, BettingStructure.NoLimit, 7)]
    [InlineData(PokerVariant.FiveCardDraw, BettingStructure.Limit, 13)]
    public void All_bot_game_runs_to_completion_and_conserves_chips(
        PokerVariant variant, BettingStructure structure, int seed)
    {
        const int seats = 6;
        const int stack = 120;
        var total = seats * stack;

        PokerTableBase t = variant == PokerVariant.FiveCardDraw
            ? new DrawTable("t", "host", structure, ChipModel.FixedStack, seats, 5, 10, stack, rng: new Random(seed))
            : new HoldemTable("t", "host", structure, ChipModel.FixedStack, seats, 5, 10, stack, rng: new Random(seed));

        t.FillEmptyWithBots(stack);
        t.StartGame();

        var guard = 0;
        while (t.Phase != PokerPhase.GameOver && guard++ < 500_000)
        {
            switch (t.Phase)
            {
                case PokerPhase.Betting:
                    var seat = t.CurrentSeat!;
                    var (type, amount) = PokerBot.Decide(t, seat.Index);
                    try { t.Act(seat.UserId!, type, amount); }
                    catch (PokerRuleException)
                    {
                        t.Act(seat.UserId!, t.ToCall(seat.Index) == 0 ? PokerActionType.Check : PokerActionType.Fold);
                    }
                    break;
                case PokerPhase.Drawing:
                    var d = t.CurrentSeat!;
                    t.Discard(d.UserId!, PokerBot.ChooseDiscards(d));
                    break;
                case PokerPhase.HandComplete:
                    Assert.Equal(total, t.Seats.Sum(s => s.Stack));
                    t.StartNextHand();
                    break;
            }
        }

        Assert.Equal(PokerPhase.GameOver, t.Phase);
        Assert.Equal(total, t.Seats.Sum(s => s.Stack));
        Assert.NotNull(t.WinningSeatIndex);
        Assert.Equal(total, t.Seats[t.WinningSeatIndex!.Value].Stack);
    }

    [Fact]
    public void Folding_to_one_player_awards_the_pot_without_showdown()
    {
        var t = new HoldemTable("t", "host", BettingStructure.NoLimit, ChipModel.FixedStack, 3, 5, 10, 200, rng: new Random(5));
        t.FillEmptyWithBots(200);
        t.StartGame();

        // Pre-flop: everyone folds to the big blind.
        var folds = 0;
        while (t.Phase == PokerPhase.Betting && folds++ < 10)
        {
            var seat = t.CurrentSeat!;
            if (t.ToCall(seat.Index) > 0) t.Act(seat.UserId!, PokerActionType.Fold);
            else t.Act(seat.UserId!, PokerActionType.Check);
        }

        Assert.True(t.Phase is PokerPhase.HandComplete or PokerPhase.GameOver);
        Assert.Equal(600, t.Seats.Sum(s => s.Stack));
    }
}
