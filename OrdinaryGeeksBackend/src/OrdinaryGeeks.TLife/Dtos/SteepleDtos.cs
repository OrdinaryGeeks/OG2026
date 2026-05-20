using System.ComponentModel.DataAnnotations;
using OrdinaryGeeks.TLife.Domain;

namespace OrdinaryGeeks.TLife.Dtos;

public record SteepleTraditionDto(
    string Slug,
    string Name,
    string Description,
    string Color,
    string TeacherNote,
    int TrackCount)
{
    public static SteepleTraditionDto From(SteepleTradition t, int trackCount) =>
        new(t.Slug, t.Name, t.Description, t.Color, t.TeacherNote, trackCount);
}

public record SteepleTrackSummaryDto(
    Guid Id,
    string TraditionSlug,
    string Slug,
    string Name,
    string Description,
    string Level,
    int DurationDays,
    string SourceAttribution,
    bool Enrolled,
    int? CurrentDay,
    int? CompletedLessons)
{
    public static SteepleTrackSummaryDto From(
        SteepleTrack track, string traditionSlug,
        SteepleEnrollment? enrollment, int? completedLessons) =>
        new(track.Id, traditionSlug, track.Slug, track.Name, track.Description,
            track.Level, track.DurationDays, track.SourceAttribution,
            enrollment != null && enrollment.IsActive,
            enrollment != null ? CurrentDayFor(enrollment, track.DurationDays) : null,
            completedLessons);

    public static int CurrentDayFor(SteepleEnrollment e, int durationDays)
    {
        // Day 1 the day they enrolled, advance one per calendar day,
        // clamp at the track length so the UI doesn't ask for day 31
        // of a 30-day track.
        var elapsed = (DateTime.UtcNow.Date - e.StartedAt.Date).Days + 1;
        return Math.Max(1, Math.Min(elapsed, durationDays));
    }
}

public record SteepleLessonSummaryDto(
    Guid Id,
    int DayNumber,
    string Title,
    string SourceReference,
    bool Unlocked,
    bool Completed)
{
    public static SteepleLessonSummaryDto From(
        SteepleLesson l, bool unlocked, bool completed) =>
        new(l.Id, l.DayNumber, l.Title, l.SourceReference, unlocked, completed);
}

public record SteepleLessonDetailDto(
    Guid Id,
    Guid TrackId,
    int DayNumber,
    string Title,
    string SourceReference,
    string SourceText,
    string Context,
    string ReflectionPrompt,
    string? Practice,
    string? Reflection,
    DateTime? CompletedAt)
{
    public static SteepleLessonDetailDto From(
        SteepleLesson l, SteepleLessonProgress? p) =>
        new(l.Id, l.TrackId, l.DayNumber, l.Title, l.SourceReference,
            l.SourceText, l.Context, l.ReflectionPrompt, l.Practice,
            p?.Reflection, p?.CompletedAt);
}

public record SteepleEnrollmentDto(
    Guid Id,
    Guid TrackId,
    string TrackName,
    string TraditionSlug,
    string TraditionName,
    DateTime StartedAt,
    DateTime? CompletedAt,
    int DurationDays,
    int CurrentDay,
    int CompletedLessons)
{
    public static SteepleEnrollmentDto From(
        SteepleEnrollment e, SteepleTrack t, SteepleTradition tradition, int completedLessons) =>
        new(e.Id, e.TrackId, t.Name, tradition.Slug, tradition.Name,
            e.StartedAt, e.CompletedAt, t.DurationDays,
            SteepleTrackSummaryDto.CurrentDayFor(e, t.DurationDays),
            completedLessons);
}

public class SaveReflectionRequest
{
    [MaxLength(8000)]
    public string? Reflection { get; set; }
}

public class CompleteLessonRequest
{
    [MaxLength(8000)]
    public string? Reflection { get; set; }
}
