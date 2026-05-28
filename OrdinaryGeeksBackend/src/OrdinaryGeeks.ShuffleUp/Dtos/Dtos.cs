using OrdinaryGeeks.ShuffleUp.Engine;

namespace OrdinaryGeeks.ShuffleUp.Dtos;

/// <summary>Options for creating a table. <c>VsComputer</c> seats the creator
/// alone with <c>BotCount</c> computer opponents and marks the table private so
/// it stays out of the public lobby.</summary>
public record CreateTableOptions(
    string Name,
    bool VsComputer = false,
    int BotCount = 1,
    int MaxSeats = 5,
    int MinBet = 10,
    int MaxBet = 500);

/// <summary>Body for <c>POST /api/shuffleup/tables</c>. Carries the caller's
/// display name (not a JWT claim) alongside the table options.</summary>
public record CreateTableRequest(
    string Name,
    bool VsComputer = false,
    int BotCount = 1,
    int MaxSeats = 5,
    int MinBet = 10,
    int MaxBet = 500,
    string? DisplayName = null);

/// <summary>Lobby listing for an open, joinable public table.</summary>
public record TableSummaryDto(
    Guid Id, string Name, int SeatsTaken, int MaxSeats, string Phase, int MinBet, int MaxBet);

public record HandDto(
    IReadOnlyList<string> Cards, int Value, bool IsSoft, bool IsBust, bool IsBlackjack,
    bool IsResolved, int Wager, string Outcome, bool IsDoubled, bool FromSplit);

public record SeatDto(
    int Index, bool Occupied, string? UserId, string DisplayName, bool IsBot,
    int PendingBet, IReadOnlyList<HandDto> Hands, bool IsActive, int ActiveHandIndex);

public record DealerDto(IReadOnlyList<string> Cards, int Value, bool HoleHidden);

/// <summary>Which actions are legal for the seat currently on turn. Clients only
/// act on these when <see cref="TableStateDto.CurrentUserId"/> is their own id.</summary>
public record LegalActions(bool CanHit, bool CanStand, bool CanDouble, bool CanSplit);

public record TableStateDto(
    Guid Id, string Name, string Phase, Guid RoundId, int CurrentSeatIndex, string? CurrentUserId,
    int MinBet, int MaxBet, DealerDto Dealer, IReadOnlyList<SeatDto> Seats, LegalActions? Actions);

public record HandResultDto(
    long Id, Guid TableId, string Outcome, int Wagered, int NetChips, DateTime PlayedAt);

public record LeaderboardEntryDto(string UserId, int Chips);

/// <summary>Maps the authoritative <see cref="BlackjackTable"/> into the wire DTO,
/// redacting the dealer's hole card while it is face down.</summary>
public static class StateMapper
{
    public static TableStateDto ToDto(BlackjackTable t)
    {
        var seats = t.Seats.Select(ToSeatDto).ToList();
        return new TableStateDto(
            t.Id, t.Name, t.Phase.ToString(), t.RoundId, t.CurrentSeatIndex,
            t.CurrentSeat?.UserId, t.MinBet, t.MaxBet,
            ToDealerDto(t), seats, ToLegalActions(t));
    }

    public static TableSummaryDto ToSummary(BlackjackTable t) =>
        new(t.Id, t.Name, t.Seats.Count(s => s.Occupied), t.MaxSeats, t.Phase.ToString(), t.MinBet, t.MaxBet);

    private static SeatDto ToSeatDto(Seat s) => new(
        s.Index, s.Occupied, s.UserId, s.DisplayName, s.IsBot, s.PendingBet,
        s.Hands.Select(ToHandDto).ToList(), false, s.ActiveHandIndex);

    private static HandDto ToHandDto(PlayerHand h) => new(
        h.Cards.Cards.Select(c => c.Code).ToList(),
        h.Cards.Value, h.Cards.IsSoft, h.Cards.IsBust, h.Cards.IsBlackjack,
        h.IsResolved, h.Wager, h.Outcome.ToString(), h.IsDoubled, h.FromSplit);

    private static DealerDto ToDealerDto(BlackjackTable t)
    {
        if (t.DealerHoleHidden && t.Dealer.Cards.Count > 0)
        {
            var up = t.Dealer.Cards[0];
            return new DealerDto(new[] { up.Code, "??" }, up.BlackjackValue, true);
        }
        return new DealerDto(t.Dealer.Cards.Select(c => c.Code).ToList(), t.Dealer.Value, false);
    }

    private static LegalActions? ToLegalActions(BlackjackTable t)
    {
        if (t.Phase != RoundPhase.PlayerTurns) return null;
        var seat = t.CurrentSeat;
        var hand = seat?.ActiveHand;
        if (hand is null) return null;
        var twoCards = hand.Cards.Cards.Count == 2;
        return new LegalActions(
            CanHit: true,
            CanStand: true,
            CanDouble: twoCards,
            CanSplit: hand.Cards.IsPair && seat!.Hands.Count == 1);
    }
}
