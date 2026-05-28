namespace OrdinaryGeeks.ShuffleUp.Engine.Poker;

/// <summary>
/// Texas Hold'em: each player gets two private hole cards, five community cards
/// are dealt across the flop/turn/river, and the best five-card hand from the
/// seven wins. Betting structure (no-limit or limit) comes from the base.
/// </summary>
public sealed class HoldemTable : PokerTableBase
{
    public HoldemTable(
        string name, string hostUserId, BettingStructure structure, ChipModel chipModel,
        int maxSeats, int smallBlind, int bigBlind, int buyIn, bool isPrivate = false, Random? rng = null)
        : base(name, hostUserId, structure, chipModel, maxSeats, smallBlind, bigBlind, buyIn, isPrivate, rng)
    {
    }

    public override PokerVariant Variant => PokerVariant.Holdem;

    protected override string StreetName(int streetIndex) => streetIndex switch
    {
        0 => "Pre-flop",
        1 => "Flop",
        2 => "Turn",
        _ => "River",
    };

    protected override void DealNewHand()
    {
        var players = Seats.Where(s => s.InHand).ToList();
        for (var round = 0; round < 2; round++)
            foreach (var s in players)
                s.Cards.Add(Draw());
    }

    protected override void OnStreetClosed()
    {
        switch (StreetIndex)
        {
            case 0:
                Board.Add(Draw());
                Board.Add(Draw());
                Board.Add(Draw());
                StreetIndex = 1;
                break;
            case 1:
                Board.Add(Draw());
                StreetIndex = 2;
                break;
            case 2:
                Board.Add(Draw());
                StreetIndex = 3;
                break;
            default:
                GoToShowdown();
                return;
        }

        if (!TryOpenBettingRound()) OnStreetClosed();
    }

    protected override HandRank Evaluate(PokerSeat seat) =>
        PokerHandEval.Best(seat.Cards.Concat(Board).ToList());
}
