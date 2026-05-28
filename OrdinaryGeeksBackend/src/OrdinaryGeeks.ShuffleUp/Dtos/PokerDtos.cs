using OrdinaryGeeks.ShuffleUp.Engine.Poker;

namespace OrdinaryGeeks.ShuffleUp.Dtos;

/// <summary>Create-table request. Enums arrive as strings ("Holdem"/"FiveCardDraw",
/// "NoLimit"/"Limit", "WalletBuyIn"/"FixedStack") and are parsed leniently.</summary>
public record CreatePokerTableRequest(
    string? Name = null,
    string Variant = "Holdem",
    string Structure = "NoLimit",
    string ChipModel = "WalletBuyIn",
    bool VsComputer = false,
    int BotCount = 3,
    int MaxSeats = 6,
    int SmallBlind = 5,
    int BigBlind = 10,
    int BuyIn = 400,
    string? DisplayName = null);

public record PokerTableSummaryDto(
    Guid Id, string Name, string Variant, string Structure, string ChipModel,
    int SeatsTaken, int MaxSeats, int HumanCount, string Phase,
    int SmallBlind, int BigBlind, int BuyIn);

public record PokerLegalActionsDto(
    bool CanFold, bool CanCheck, bool CanCall, bool CanBet, bool CanRaise,
    int CallAmount, int MinRaiseTo, int MaxRaiseTo);

public record PokerSeatDto(
    int Index, bool Occupied, string? UserId, string DisplayName, bool IsBot,
    int Stack, int CommittedThisRound, bool Folded, bool AllIn, bool InHand,
    bool IsButton, int CardCount, IReadOnlyList<string>? Cards, string? HandLabel);

public record PokerSeatResultDto(
    int Seat, int NetChips, bool Won, bool ShowedDown, string? HandLabel, IReadOnlyList<string>? RevealedCards);

public record PokerHandSummaryDto(
    IReadOnlyList<string> Board, IReadOnlyList<PokerSeatResultDto> Seats, int Pot);

public record PokerStateDto(
    Guid Id, string Name, string Variant, string Structure, string ChipModel,
    string Phase, string StreetLabel, int ButtonIndex, int CurrentSeatIndex, string? CurrentUserId,
    int SmallBlind, int BigBlind, int BuyIn, int CurrentBet, int Pot,
    IReadOnlyList<string> Board, IReadOnlyList<PokerSeatDto> Seats,
    int ToCall, int DrawDiscardMax, PokerLegalActionsDto? YourActions,
    int? YouSeat, int? WinningSeatIndex, PokerHandSummaryDto? LastHand);

/// <summary>Builds the view of a poker table for one recipient. Only that player's
/// own cards are revealed during play; everyone's live cards are revealed in the
/// <see cref="PokerHandSummaryDto"/> at showdown.</summary>
public static class PokerStateMapper
{
    public static PokerStateDto ToDto(PokerTableBase t, string forUserId)
    {
        var you = t.FindSeat(forUserId);
        var revealed = BuildRevealMap(t);

        var seats = t.Seats.Select(s =>
        {
            var mine = s.UserId is not null && s.UserId == forUserId;
            IReadOnlyList<string>? cards =
                mine ? s.Cards.Select(c => c.Code).ToList()
                : revealed.TryGetValue(s.Index, out var rc) ? rc.Cards
                : null;
            string? label = revealed.TryGetValue(s.Index, out var r2) ? r2.Label : null;
            return new PokerSeatDto(
                s.Index, s.Occupied, s.UserId, s.DisplayName, s.IsBot,
                s.Stack, s.CommittedThisRound, s.Folded, s.AllIn, s.InHand,
                s.Index == t.ButtonIndex, s.Cards.Count, cards, label);
        }).ToList();

        PokerLegalActionsDto? yourActions = null;
        if (you is not null && t.Phase == PokerPhase.Betting && t.CurrentSeatIndex == you.Index)
        {
            var la = t.LegalActions(you.Index);
            yourActions = new PokerLegalActionsDto(
                la.CanFold, la.CanCheck, la.CanCall, la.CanBet, la.CanRaise,
                la.CallAmount, la.MinRaiseTo, la.MaxRaiseTo);
        }

        return new PokerStateDto(
            t.Id, t.Name, t.Variant.ToString(), t.Structure.ToString(), t.ChipModel.ToString(),
            t.Phase.ToString(), t.StreetLabel, t.ButtonIndex, t.CurrentSeatIndex,
            t.CurrentSeatIndex >= 0 ? t.Seats[t.CurrentSeatIndex].UserId : null,
            t.SmallBlind, t.BigBlind, t.BuyIn, t.CurrentBet, t.PotTotal,
            t.Board.Select(c => c.Code).ToList(), seats,
            you is not null ? t.ToCall(you.Index) : 0,
            3, yourActions, you?.Index, t.WinningSeatIndex, MapSummary(t.LastHand));
    }

    public static PokerTableSummaryDto ToSummary(PokerTableBase t) => new(
        t.Id, t.Name, t.Variant.ToString(), t.Structure.ToString(), t.ChipModel.ToString(),
        t.OccupiedCount, t.MaxSeats, t.Seats.Count(s => s.Occupied && !s.IsBot),
        t.Phase.ToString(), t.SmallBlind, t.BigBlind, t.BuyIn);

    private static Dictionary<int, (IReadOnlyList<string> Cards, string? Label)> BuildRevealMap(PokerTableBase t)
    {
        var map = new Dictionary<int, (IReadOnlyList<string>, string?)>();
        if (t.LastHand is null) return map;
        foreach (var r in t.LastHand.Seats)
            if (r.RevealedCards is not null)
                map[r.Seat] = (r.RevealedCards, r.HandLabel);
        return map;
    }

    private static PokerHandSummaryDto? MapSummary(PokerHandSummary? s) =>
        s is null ? null : new PokerHandSummaryDto(
            s.Board,
            s.Seats.Select(r => new PokerSeatResultDto(
                r.Seat, r.NetChips, r.Won, r.ShowedDown, r.HandLabel, r.RevealedCards)).ToList(),
            s.Pot);
}
