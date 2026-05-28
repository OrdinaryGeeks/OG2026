using OrdinaryGeeks.ShuffleUp.Engine;
using OrdinaryGeeks.ShuffleUp.Engine.GinRummy;

namespace OrdinaryGeeks.ShuffleUp.Dtos;

public record CreateGinRummyTableRequest(
    string Name,
    bool VsComputer = false,
    string ScoringMode = "Match",
    int TargetScore = 100,
    string? DisplayName = null);

public record GinRummyTableSummaryDto(
    Guid Id, string Name, int SeatsTaken, int HumanCount, string Phase, string ScoringMode, int TargetScore);

public record GinSeatDto(
    int Index, bool Occupied, string? UserId, string DisplayName, bool IsBot,
    int Score, int RoundsWon, int CardCount, bool HasDrawn, IReadOnlyList<string>? Hand);

public record GinSeatResultDto(
    int Seat, int Deadwood, int Delta,
    IReadOnlyList<IReadOnlyList<string>> Melds, IReadOnlyList<string> DeadwoodCards);

public record GinRoundSummaryDto(
    int? KnockerSeat, int? WinnerSeat, bool Gin, bool Undercut, bool Wash, int Points,
    IReadOnlyList<GinSeatResultDto> Seats);

public record GinStateDto(
    Guid Id, string Name, string Phase, string ScoringMode, int RoundNumber,
    int DealerIndex, int CurrentSeatIndex, string? CurrentUserId,
    int StockCount, string? DiscardTop, int TargetScore,
    IReadOnlyList<GinSeatDto> Seats, int? WinningSeat, GinRoundSummaryDto? LastRound,
    int? YouSeat,
    IReadOnlyList<IReadOnlyList<string>>? YourMelds, IReadOnlyList<string>? YourDeadwood,
    int? YourDeadwoodValue, bool CanKnock);

/// <summary>Builds the per-recipient view of a Gin Rummy table — only the
/// recipient's own hand is revealed (with its meld grouping + a knock hint);
/// every other hand is just a card count. The post-round summary reveals both
/// hands.</summary>
public static class GinRummyStateMapper
{
    public static GinStateDto ToDto(GinRummyTable t, string forUserId)
    {
        var you = t.FindSeat(forUserId);

        var seats = t.Seats.Select(s =>
        {
            var mine = s.UserId is not null && s.UserId == forUserId;
            IReadOnlyList<string>? hand = mine ? s.Hand.Select(c => c.Code).ToList() : null;
            return new GinSeatDto(
                s.Index, s.Occupied, s.UserId, s.DisplayName, s.IsBot,
                s.Score, s.RoundsWon, s.Hand.Count, s.HasDrawn, hand);
        }).ToList();

        IReadOnlyList<IReadOnlyList<string>>? yourMelds = null;
        IReadOnlyList<string>? yourDeadwood = null;
        int? yourDeadwoodValue = null;
        var canKnock = false;

        if (you is not null)
        {
            var analysis = GinRummyMelds.Analyze(you.Hand);
            yourMelds = analysis.Melds.Select(m => (IReadOnlyList<string>)m.Select(c => c.Code).ToList()).ToList();
            yourDeadwood = analysis.Deadwood.Select(c => c.Code).ToList();
            yourDeadwoodValue = analysis.DeadwoodValue;

            if (t.Phase == GinPhase.Playing && t.CurrentSeatIndex == you.Index && you.HasDrawn)
            {
                var forbidden = t.DrawnFromDiscard;
                foreach (var d in you.Hand)
                {
                    if (forbidden is { } f && d == f) continue;
                    var rest = new List<Card>(you.Hand);
                    rest.Remove(d);
                    if (GinRummyMelds.Deadwood(rest) <= GinRummyScoring.KnockThreshold) { canKnock = true; break; }
                }
            }
        }

        return new GinStateDto(
            t.Id, t.Name, t.Phase.ToString(), t.ScoringMode.ToString(), t.RoundNumber,
            t.DealerIndex, t.CurrentSeatIndex,
            t.CurrentSeatIndex >= 0 ? t.Seats[t.CurrentSeatIndex].UserId : null,
            t.StockCount, t.DiscardTop?.Code, t.TargetScore,
            seats, t.WinningSeat,
            t.LastRound is null ? null : ToSummaryDto(t.LastRound),
            you?.Index, yourMelds, yourDeadwood, yourDeadwoodValue, canKnock);
    }

    private static GinRoundSummaryDto ToSummaryDto(GinRoundSummary s) => new(
        s.KnockerSeat, s.WinnerSeat, s.Gin, s.Undercut, s.Wash, s.Points,
        s.Seats.Select(r => new GinSeatResultDto(r.Seat, r.Deadwood, r.Delta, r.Melds, r.DeadwoodCards)).ToList());

    public static GinRummyTableSummaryDto ToSummary(GinRummyTable t) => new(
        t.Id, t.Name, t.Seats.Count(s => s.Occupied),
        t.Seats.Count(s => s.Occupied && !s.IsBot), t.Phase.ToString(), t.ScoringMode.ToString(), t.TargetScore);
}
