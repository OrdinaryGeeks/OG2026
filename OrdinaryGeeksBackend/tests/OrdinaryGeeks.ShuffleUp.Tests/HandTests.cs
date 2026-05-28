using OrdinaryGeeks.ShuffleUp.Engine;
using Xunit;

namespace OrdinaryGeeks.ShuffleUp.Tests;

public class HandTests
{
    private static Hand Build(params Card[] cards)
    {
        var h = new Hand();
        foreach (var c in cards) h.Add(c);
        return h;
    }

    private static Card C(Rank r, Suit s = Suit.Spades) => new(r, s);

    [Fact]
    public void Natural_blackjack_is_21_soft_and_flagged()
    {
        var h = Build(C(Rank.Ace), C(Rank.King));
        Assert.Equal(21, h.Value);
        Assert.True(h.IsBlackjack);
        Assert.True(h.IsSoft);
        Assert.False(h.IsBust);
    }

    [Fact]
    public void Ace_demotes_from_eleven_to_one_to_avoid_bust()
    {
        // A + 6 = soft 17; adding a ten forces the ace to 1 -> hard 17.
        var h = Build(C(Rank.Ace), C(Rank.Six));
        Assert.Equal(17, h.Value);
        Assert.True(h.IsSoft);

        h.Add(C(Rank.Ten));
        Assert.Equal(17, h.Value);
        Assert.False(h.IsSoft);
        Assert.False(h.IsBust);
    }

    [Fact]
    public void Two_aces_total_twelve_and_count_as_a_pair()
    {
        var h = Build(C(Rank.Ace, Suit.Hearts), C(Rank.Ace, Suit.Clubs));
        Assert.Equal(12, h.Value);
        Assert.True(h.IsPair);
        Assert.True(h.IsSoft);
        Assert.False(h.IsBlackjack); // a pair of aces is not a natural by value (12)
    }

    [Fact]
    public void Different_ten_value_cards_form_a_splittable_pair()
    {
        var h = Build(C(Rank.King), C(Rank.Queen));
        Assert.Equal(20, h.Value);
        Assert.True(h.IsPair);
        Assert.False(h.IsBlackjack);
    }

    [Fact]
    public void Over_21_busts()
    {
        var h = Build(C(Rank.Ten), C(Rank.Six), C(Rank.Ten));
        Assert.Equal(26, h.Value);
        Assert.True(h.IsBust);
    }
}
