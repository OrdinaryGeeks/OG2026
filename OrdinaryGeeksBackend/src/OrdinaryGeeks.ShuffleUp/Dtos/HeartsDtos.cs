using OrdinaryGeeks.ShuffleUp.Engine;
using OrdinaryGeeks.ShuffleUp.Engine.Hearts;

namespace OrdinaryGeeks.ShuffleUp.Dtos;

public record CreateHeartsTableRequest(
    string Name,
    bool VsComputer = false,
    int TargetScore = 100,
    string? DisplayName = null);

public record HeartsTableSummaryDto(
    Guid Id, string Name, int SeatsTaken, int HumanCount, string Phase, int TargetScore);

public record HeartsSeatDto(
    int Index, bool Occupied, string? UserId, string DisplayName, bool IsBot,
    int Score, int HandPoints, int CardCount, bool HasPassed,
    IReadOnlyList<string>? Hand, IReadOnlyList<string>? LegalCards);

public record HeartsSeatResultDto(int Seat, int PointsTaken, int Delta);

public record HeartsHandSummaryDto(IReadOnlyList<HeartsSeatResultDto> Seats, int? MoonSeat);

public record HeartsStateDto(
    Guid Id, string Name, string Phase, string PassDirection, int HandNumber,
    int CurrentSeatIndex, string? CurrentUserId, bool HeartsBroken, string? LeadSuit,
    int TrickNumber, int TargetScore,
    IReadOnlyList<HeartsSeatDto> Seats, IReadOnlyList<TrickPlayDto> CurrentTrick,
    int? WinningSeat, HeartsHandSummaryDto? LastHand, int? YouSeat);

/// <summary>Builds the per-recipient view of a Hearts table — only the
/// recipient's own hand is revealed (and their legal cards on their turn);
/// every other hand is just a card count.</summary>
public static class HeartsStateMapper
{
    public static HeartsStateDto ToDto(HeartsTable t, string forUserId)
    {
        var you = t.FindSeat(forUserId);

        var seats = t.Seats.Select(s =>
        {
            var mine = s.UserId is not null && s.UserId == forUserId;
            IReadOnlyList<string>? hand = mine ? s.Hand.Select(c => c.Code).ToList() : null;
            IReadOnlyList<string>? legal =
                mine && t.Phase == HeartsPhase.Playing && t.CurrentSeatIndex == s.Index
                    ? t.LegalCards(s.Index).Select(c => c.Code).ToList()
                    : null;
            return new HeartsSeatDto(
                s.Index, s.Occupied, s.UserId, s.DisplayName, s.IsBot,
                s.Score, s.HandPoints, s.Hand.Count, s.HasPassed, hand, legal);
        }).ToList();

        return new HeartsStateDto(
            t.Id, t.Name, t.Phase.ToString(), t.PassDirection.ToString(), t.HandNumber,
            t.CurrentSeatIndex, t.CurrentSeatIndex >= 0 ? t.Seats[t.CurrentSeatIndex].UserId : null,
            t.HeartsBroken, t.LeadSuit?.ToString(), t.TrickNumber, t.TargetScore,
            seats,
            t.CurrentTrick.Select(p => new TrickPlayDto(p.Seat, p.Card.Code)).ToList(),
            t.WinningSeat,
            t.LastHand is null
                ? null
                : new HeartsHandSummaryDto(
                    t.LastHand.Seats.Select(r => new HeartsSeatResultDto(r.Seat, r.PointsTaken, r.Delta)).ToList(),
                    t.LastHand.MoonSeat),
            you?.Index);
    }

    public static HeartsTableSummaryDto ToSummary(HeartsTable t) => new(
        t.Id, t.Name, t.Seats.Count(s => s.Occupied),
        t.Seats.Count(s => s.Occupied && !s.IsBot), t.Phase.ToString(), t.TargetScore);
}
