using OrdinaryGeeks.ShuffleUp.Engine;
using Xunit;

namespace OrdinaryGeeks.ShuffleUp.Tests;

public class BlackjackBotTests
{
    private static Card C(Rank r) => new(r, Suit.Spades);

    private static PlayerHand Hand(params Rank[] ranks)
    {
        var h = new PlayerHand();
        foreach (var r in ranks) h.Cards.Add(C(r));
        return h;
    }

    [Fact]
    public void Hard_sixteen_hits_against_a_ten()
        => Assert.Equal(PlayerAction.Hit,
            BlackjackBot.Decide(Hand(Rank.Ten, Rank.Six), C(Rank.Ten), canDouble: true, canSplit: false));

    [Fact]
    public void Hard_thirteen_stands_against_a_six()
        => Assert.Equal(PlayerAction.Stand,
            BlackjackBot.Decide(Hand(Rank.Nine, Rank.Four), C(Rank.Six), canDouble: true, canSplit: false));

    [Fact]
    public void Pair_of_eights_splits_against_a_ten()
        => Assert.Equal(PlayerAction.Split,
            BlackjackBot.Decide(Hand(Rank.Eight, Rank.Eight), C(Rank.Ten), canDouble: true, canSplit: true));

    [Fact]
    public void Pair_of_tens_never_splits_and_stands_on_twenty()
        => Assert.Equal(PlayerAction.Stand,
            BlackjackBot.Decide(Hand(Rank.King, Rank.King), C(Rank.Six), canDouble: true, canSplit: true));

    [Fact]
    public void Eleven_doubles_when_allowed()
        => Assert.Equal(PlayerAction.DoubleDown,
            BlackjackBot.Decide(Hand(Rank.Six, Rank.Five), C(Rank.Six), canDouble: true, canSplit: false));

    [Fact]
    public void Eleven_hits_when_double_not_allowed()
        => Assert.Equal(PlayerAction.Hit,
            BlackjackBot.Decide(Hand(Rank.Six, Rank.Five), C(Rank.Six), canDouble: false, canSplit: false));

    [Fact]
    public void Soft_eighteen_hits_against_a_nine()
        => Assert.Equal(PlayerAction.Hit,
            BlackjackBot.Decide(Hand(Rank.Ace, Rank.Seven), C(Rank.Nine), canDouble: false, canSplit: false));

    [Fact]
    public void Soft_eighteen_doubles_against_a_six_when_allowed()
        => Assert.Equal(PlayerAction.DoubleDown,
            BlackjackBot.Decide(Hand(Rank.Ace, Rank.Seven), C(Rank.Six), canDouble: true, canSplit: false));

    [Fact]
    public void Stiff_seventeen_always_stands()
        => Assert.Equal(PlayerAction.Stand,
            BlackjackBot.Decide(Hand(Rank.Ten, Rank.Seven), C(Rank.Ace), canDouble: true, canSplit: false));
}
