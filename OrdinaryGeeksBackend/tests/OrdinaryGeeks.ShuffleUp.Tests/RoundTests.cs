using OrdinaryGeeks.ShuffleUp.Engine;
using Xunit;

namespace OrdinaryGeeks.ShuffleUp.Tests;

public class RoundTests
{
    /// <summary>
    /// Plays many complete rounds from deterministic seeds with both seats using
    /// basic strategy, then asserts the round always settles and every hand's
    /// payout (<see cref="PlayerHand.Return"/>) matches its <see cref="HandOutcome"/>.
    /// This exercises hit/stand/double/split, dealer draw, and settlement together.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(42)]
    [InlineData(99)]
    [InlineData(123)]
    [InlineData(2024)]
    public void Round_settles_and_payouts_match_outcomes(int seed)
    {
        var table = new BlackjackTable("t", "u1", maxSeats: 2, rng: new Random(seed));
        table.Seat("u1", "Alice");
        table.Seat("bot", "CPU", isBot: true);
        table.PlaceBet("u1", 10);
        table.PlaceBet("bot", 10);
        table.StartRound();

        var guard = 0;
        while (table.Phase == RoundPhase.PlayerTurns && guard++ < 100)
        {
            var seat = table.CurrentSeat!;
            var hand = seat.ActiveHand!;
            var canDouble = hand.Cards.Cards.Count == 2;
            var canSplit = hand.Cards.IsPair && seat.Hands.Count == 1;
            var action = BlackjackBot.Decide(hand, table.Dealer.Cards[0], canDouble, canSplit);
            table.Act(seat.UserId!, action);
        }

        Assert.Equal(RoundPhase.Settled, table.Phase);
        Assert.False(table.DealerHoleHidden);

        foreach (var seat in table.Seats.Where(s => s.Occupied))
        {
            foreach (var hand in seat.Hands)
            {
                Assert.NotEqual(HandOutcome.Pending, hand.Outcome);
                var expected = hand.Outcome switch
                {
                    HandOutcome.Blackjack => hand.Wager + (hand.Wager * 3) / 2,
                    HandOutcome.Win => hand.Wager * 2,
                    HandOutcome.Push => hand.Wager,
                    HandOutcome.Lose => 0,
                    HandOutcome.Bust => 0,
                    _ => -1,
                };
                Assert.Equal(expected, hand.Return);
            }
        }
    }

    [Fact]
    public void Dealer_draws_to_at_least_seventeen_when_a_live_hand_remains()
    {
        var table = new BlackjackTable("t", "u1", maxSeats: 1, rng: new Random(5));
        table.Seat("u1", "Alice");
        table.PlaceBet("u1", 10);
        table.StartRound();

        // Stand immediately so the player rarely busts; if the player didn't bust,
        // the dealer must have resolved to 17+ (a bust value is also >= 17).
        var guard = 0;
        while (table.Phase == RoundPhase.PlayerTurns && guard++ < 50)
            table.Act("u1", PlayerAction.Stand);

        var playerHand = table.Seats[0].Hands[0];
        if (!playerHand.Cards.IsBust)
            Assert.True(table.Dealer.Value >= 17);
    }

    [Fact]
    public void Deck_deals_a_full_six_deck_shoe_without_running_dry()
    {
        var deck = new Deck(6, new Random(1));
        Assert.Equal(312, deck.Remaining);
        for (var i = 0; i < 1000; i++)
            _ = deck.Draw(); // must not throw even past one shoe (auto-rebuilds)
    }
}
