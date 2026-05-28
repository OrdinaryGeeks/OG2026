namespace OrdinaryGeeks.ShuffleUp.Engine.Poker;

/// <summary>
/// Five-Card Draw: each player is dealt five private cards, there is a betting
/// round, then a single draw where players replace up to three cards, then a
/// final betting round and a showdown of the best five-card hand. Blinds (rather
/// than antes) drive the pot, to share the base betting machine.
/// </summary>
public sealed class DrawTable : PokerTableBase
{
    public DrawTable(
        string name, string hostUserId, BettingStructure structure, ChipModel chipModel,
        int maxSeats, int smallBlind, int bigBlind, int buyIn, bool isPrivate = false, Random? rng = null)
        : base(name, hostUserId, structure, chipModel, maxSeats, smallBlind, bigBlind, buyIn, isPrivate, rng)
    {
    }

    public override PokerVariant Variant => PokerVariant.FiveCardDraw;

    protected override string StreetName(int streetIndex) => streetIndex == 0 ? "Pre-draw" : "Post-draw";

    protected override void DealNewHand()
    {
        var players = Seats.Where(s => s.InHand).ToList();
        for (var round = 0; round < 5; round++)
            foreach (var s in players)
                s.Cards.Add(Draw());
    }

    protected override void OnStreetClosed()
    {
        if (StreetIndex == 0)
            EnterDrawPhase();
        else
            GoToShowdown();
    }

    protected override HandRank Evaluate(PokerSeat seat) =>
        PokerHandEval.Best(seat.Cards.ToList());
}
