using OrdinaryGeeks.ShuffleUp.Engine;
using OrdinaryGeeks.ShuffleUp.Engine.Spades;

namespace OrdinaryGeeks.ShuffleUp.Dtos;

public record CreateSpadesTableRequest(
    string Name,
    bool VsComputer = false,
    int TargetScore = 250,
    string? DisplayName = null);

public record SpadesTableSummaryDto(
    Guid Id, string Name, int SeatsTaken, int HumanCount, string Phase, int TargetScore);

public record SpadesSeatDto(
    int Index, bool Occupied, string? UserId, string DisplayName, bool IsBot, int Team,
    int? Bid, int TricksWon, int CardCount, bool IsDealer,
    IReadOnlyList<string>? Hand, IReadOnlyList<string>? LegalCards);

public record TrickPlayDto(int Seat, string Card);

public record TeamHandResultDto(
    int Team, int Bid, int Tricks, int Delta, bool MadeContract, int NilSuccess, int NilFailed);

public record SpadesStateDto(
    Guid Id, string Name, string Phase, int DealerIndex, int CurrentSeatIndex, string? CurrentUserId,
    bool SpadesBroken, string? LeadSuit, int TrickNumber, int TargetScore,
    IReadOnlyList<int> Scores, IReadOnlyList<int> Bags,
    IReadOnlyList<SpadesSeatDto> Seats, IReadOnlyList<TrickPlayDto> CurrentTrick,
    int? WinningTeam, IReadOnlyList<TeamHandResultDto>? LastHand, int? YouSeat);

/// <summary>Builds the view of a Spades table for one recipient — only that
/// player's own hand (and their legal cards on their turn) are revealed; every
/// other hand is reduced to a card count.</summary>
public static class SpadesStateMapper
{
    public static SpadesStateDto ToDto(SpadesTable t, string forUserId)
    {
        var you = t.FindSeat(forUserId);

        var seats = t.Seats.Select(s =>
        {
            var mine = s.UserId is not null && s.UserId == forUserId;
            IReadOnlyList<string>? hand = mine ? s.Hand.Select(c => c.Code).ToList() : null;
            IReadOnlyList<string>? legal =
                mine && t.Phase == SpadesPhase.Playing && t.CurrentSeatIndex == s.Index
                    ? t.LegalCards(s.Index).Select(c => c.Code).ToList()
                    : null;
            return new SpadesSeatDto(
                s.Index, s.Occupied, s.UserId, s.DisplayName, s.IsBot, s.Team,
                s.Bid, s.TricksWon, s.Hand.Count, s.Index == t.DealerIndex, hand, legal);
        }).ToList();

        return new SpadesStateDto(
            t.Id, t.Name, t.Phase.ToString(), t.DealerIndex, t.CurrentSeatIndex,
            t.CurrentSeatIndex >= 0 ? t.Seats[t.CurrentSeatIndex].UserId : null,
            t.SpadesBroken, t.LeadSuit?.ToString(), t.TrickNumber, t.TargetScore,
            t.Scores.ToArray(), t.Bags.ToArray(), seats,
            t.CurrentTrick.Select(p => new TrickPlayDto(p.Seat, p.Card.Code)).ToList(),
            t.WinningTeam,
            t.LastHand?.Teams.Select(r => new TeamHandResultDto(
                r.Team, r.Bid, r.Tricks, r.Delta, r.MadeContract, r.NilSuccess, r.NilFailed)).ToList(),
            you?.Index);
    }

    public static SpadesTableSummaryDto ToSummary(SpadesTable t) => new(
        t.Id, t.Name, t.Seats.Count(s => s.Occupied),
        t.Seats.Count(s => s.Occupied && !s.IsBot), t.Phase.ToString(), t.TargetScore);
}
