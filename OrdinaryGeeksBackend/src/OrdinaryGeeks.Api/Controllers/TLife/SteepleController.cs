using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.TLife.Domain;
using OrdinaryGeeks.TLife.Dtos;
using OrdinaryGeeks.TLife.Persistence;

namespace OrdinaryGeeks.Api.Controllers.TLife;

/// <summary>
/// The Steeple — read-only catalog of traditions/tracks + the user's
/// own enrollments and private reflections. Lessons are gated by the
/// enrollment's start date (one day unlocks per calendar day); a
/// "completed" lesson is one where the user has acknowledged it
/// through <c>POST /lessons/{id}/complete</c>.
/// </summary>
[ApiController]
[Authorize]
[Route("api/tlife/steeple")]
public class SteepleController : ControllerBase
{
    private readonly TLifeDbContext _db;

    public SteepleController(TLifeDbContext db) => _db = db;

    private string Uid => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException();

    // ── Browse ────────────────────────────────────────────────────────────

    [HttpGet("traditions")]
    public async Task<ActionResult<IEnumerable<SteepleTraditionDto>>> ListTraditions()
    {
        var trads = await _db.SteepleTraditions.AsNoTracking()
            .Where(t => t.IsPublished)
            .OrderBy(t => t.SortOrder).ThenBy(t => t.Name)
            .ToListAsync();

        // Pull track counts in one query keyed by tradition.
        var counts = await _db.SteepleTracks.AsNoTracking()
            .Where(t => t.IsPublished)
            .GroupBy(t => t.TraditionId)
            .Select(g => new { Id = g.Key, Count = g.Count() })
            .ToListAsync();
        var by = counts.ToDictionary(c => c.Id, c => c.Count);

        return Ok(trads.Select(t =>
            SteepleTraditionDto.From(t, by.TryGetValue(t.Id, out var c) ? c : 0)));
    }

    [HttpGet("traditions/{slug}/tracks")]
    public async Task<ActionResult<IEnumerable<SteepleTrackSummaryDto>>> TracksByTradition(string slug)
    {
        var trad = await _db.SteepleTraditions.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Slug == slug && t.IsPublished);
        if (trad is null) return NotFound();

        var tracks = await _db.SteepleTracks.AsNoTracking()
            .Where(t => t.TraditionId == trad.Id && t.IsPublished)
            .OrderBy(t => t.SortOrder).ThenBy(t => t.Name)
            .ToListAsync();

        var trackIds = tracks.Select(t => t.Id).ToList();
        var myEnrollments = await _db.SteepleEnrollments.AsNoTracking()
            .Where(e => e.UserId == Uid && trackIds.Contains(e.TrackId) && e.IsActive)
            .ToListAsync();
        var enrollByTrack = myEnrollments.ToDictionary(e => e.TrackId, e => e);

        var completedCounts = await _db.SteepleLessonProgress.AsNoTracking()
            .Where(p => p.UserId == Uid && trackIds.Contains(p.TrackId) && p.CompletedAt != null)
            .GroupBy(p => p.TrackId)
            .Select(g => new { TrackId = g.Key, Count = g.Count() })
            .ToListAsync();
        var doneByTrack = completedCounts.ToDictionary(c => c.TrackId, c => c.Count);

        return Ok(tracks.Select(t => SteepleTrackSummaryDto.From(
            t, trad.Slug,
            enrollByTrack.TryGetValue(t.Id, out var e) ? e : null,
            doneByTrack.TryGetValue(t.Id, out var c) ? c : null)));
    }

    [HttpGet("tracks/{trackId:guid}")]
    public async Task<ActionResult<object>> GetTrack(Guid trackId)
    {
        var track = await _db.SteepleTracks.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == trackId && t.IsPublished);
        if (track is null) return NotFound();

        var trad = await _db.SteepleTraditions.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == track.TraditionId);
        if (trad is null) return NotFound();

        var lessons = await _db.SteepleLessons.AsNoTracking()
            .Where(l => l.TrackId == trackId)
            .OrderBy(l => l.DayNumber)
            .ToListAsync();

        var enrollment = await _db.SteepleEnrollments.AsNoTracking()
            .FirstOrDefaultAsync(e => e.UserId == Uid && e.TrackId == trackId && e.IsActive);

        var completed = await _db.SteepleLessonProgress.AsNoTracking()
            .Where(p => p.UserId == Uid && p.TrackId == trackId && p.CompletedAt != null)
            .Select(p => p.LessonId)
            .ToListAsync();
        var completedSet = completed.ToHashSet();

        int unlockedDay = enrollment is null
            ? 0
            : SteepleTrackSummaryDto.CurrentDayFor(enrollment, track.DurationDays);

        var summaries = lessons.Select(l => SteepleLessonSummaryDto.From(
            l,
            unlocked: enrollment != null && l.DayNumber <= unlockedDay,
            completed: completedSet.Contains(l.Id)));

        return Ok(new
        {
            track = SteepleTrackSummaryDto.From(track, trad.Slug, enrollment, completedSet.Count),
            traditionName = trad.Name,
            traditionColor = trad.Color,
            teacherNote = trad.TeacherNote,
            lessons = summaries,
        });
    }

    // ── Enrollment ────────────────────────────────────────────────────────

    [HttpGet("enrollments")]
    public async Task<ActionResult<IEnumerable<SteepleEnrollmentDto>>> MyEnrollments()
    {
        var rows = await _db.SteepleEnrollments.AsNoTracking()
            .Where(e => e.UserId == Uid && e.IsActive)
            .ToListAsync();
        if (rows.Count == 0) return Ok(Array.Empty<SteepleEnrollmentDto>());

        var trackIds = rows.Select(r => r.TrackId).ToList();
        var tracks = await _db.SteepleTracks.AsNoTracking()
            .Where(t => trackIds.Contains(t.Id))
            .ToListAsync();
        var traditions = await _db.SteepleTraditions.AsNoTracking()
            .Where(t => tracks.Select(x => x.TraditionId).Contains(t.Id))
            .ToListAsync();
        var trackById = tracks.ToDictionary(t => t.Id, t => t);
        var tradById = traditions.ToDictionary(t => t.Id, t => t);

        var completed = await _db.SteepleLessonProgress.AsNoTracking()
            .Where(p => p.UserId == Uid && trackIds.Contains(p.TrackId) && p.CompletedAt != null)
            .GroupBy(p => p.TrackId)
            .Select(g => new { TrackId = g.Key, Count = g.Count() })
            .ToListAsync();
        var doneByTrack = completed.ToDictionary(c => c.TrackId, c => c.Count);

        return Ok(rows.Select(e =>
        {
            var t = trackById[e.TrackId];
            var trad = tradById[t.TraditionId];
            return SteepleEnrollmentDto.From(e, t, trad,
                doneByTrack.TryGetValue(e.TrackId, out var c) ? c : 0);
        }));
    }

    [HttpPost("tracks/{trackId:guid}/enroll")]
    public async Task<ActionResult<SteepleEnrollmentDto>> Enroll(Guid trackId)
    {
        var track = await _db.SteepleTracks.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == trackId && t.IsPublished);
        if (track is null) return NotFound();
        var trad = await _db.SteepleTraditions.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == track.TraditionId);
        if (trad is null) return NotFound();

        // If a prior enrollment exists, re-activate it (resets the start
        // date so day 1 is today) rather than piling up rows. Completed
        // reflections from the prior run are preserved.
        var existing = await _db.SteepleEnrollments
            .FirstOrDefaultAsync(e => e.UserId == Uid && e.TrackId == trackId);
        if (existing is null)
        {
            existing = new SteepleEnrollment
            {
                UserId = Uid,
                TrackId = trackId,
                StartedAt = DateTime.UtcNow,
                IsActive = true,
            };
            _db.SteepleEnrollments.Add(existing);
        }
        else
        {
            existing.IsActive = true;
            existing.StartedAt = DateTime.UtcNow;
            existing.CompletedAt = null;
        }
        await _db.SaveChangesAsync();

        var completed = await _db.SteepleLessonProgress.AsNoTracking()
            .CountAsync(p => p.UserId == Uid && p.TrackId == trackId && p.CompletedAt != null);

        return Ok(SteepleEnrollmentDto.From(existing, track, trad, completed));
    }

    [HttpPost("enrollments/{enrollmentId:guid}/leave")]
    public async Task<IActionResult> Leave(Guid enrollmentId)
    {
        var e = await _db.SteepleEnrollments
            .FirstOrDefaultAsync(x => x.Id == enrollmentId && x.UserId == Uid);
        if (e is null) return NotFound();
        e.IsActive = false;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // ── Lessons ───────────────────────────────────────────────────────────

    [HttpGet("lessons/{lessonId:guid}")]
    public async Task<ActionResult<SteepleLessonDetailDto>> GetLesson(Guid lessonId)
    {
        var lesson = await _db.SteepleLessons.AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == lessonId);
        if (lesson is null) return NotFound();

        // Gate: must be enrolled and the lesson day must be <= currentDay.
        var track = await _db.SteepleTracks.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == lesson.TrackId);
        if (track is null) return NotFound();

        var enrollment = await _db.SteepleEnrollments.AsNoTracking()
            .FirstOrDefaultAsync(e => e.UserId == Uid && e.TrackId == lesson.TrackId && e.IsActive);
        if (enrollment is null)
            return BadRequest(new { error = "Enroll in this track to read lessons." });

        var currentDay = SteepleTrackSummaryDto.CurrentDayFor(enrollment, track.DurationDays);
        if (lesson.DayNumber > currentDay)
            return StatusCode(StatusCodes.Status423Locked,
                new { error = $"Day {lesson.DayNumber} unlocks on day {lesson.DayNumber} of your enrollment." });

        var progress = await _db.SteepleLessonProgress.AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == Uid && p.LessonId == lessonId);

        return Ok(SteepleLessonDetailDto.From(lesson, progress));
    }

    [HttpPost("lessons/{lessonId:guid}/complete")]
    public async Task<ActionResult<SteepleLessonDetailDto>> Complete(
        Guid lessonId, [FromBody] CompleteLessonRequest body)
    {
        var lesson = await _db.SteepleLessons.AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == lessonId);
        if (lesson is null) return NotFound();

        var enrollment = await _db.SteepleEnrollments
            .FirstOrDefaultAsync(e => e.UserId == Uid && e.TrackId == lesson.TrackId && e.IsActive);
        if (enrollment is null)
            return BadRequest(new { error = "Not enrolled." });

        var progress = await _db.SteepleLessonProgress
            .FirstOrDefaultAsync(p => p.UserId == Uid && p.LessonId == lessonId);
        if (progress is null)
        {
            progress = new SteepleLessonProgress
            {
                UserId = Uid,
                LessonId = lessonId,
                TrackId = lesson.TrackId,
            };
            _db.SteepleLessonProgress.Add(progress);
        }
        if (body.Reflection != null) progress.Reflection = body.Reflection;
        progress.CompletedAt ??= DateTime.UtcNow;
        progress.UpdatedAt = DateTime.UtcNow;

        // If the user just completed the final day, close the enrollment.
        var track = await _db.SteepleTracks.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == lesson.TrackId);
        if (track != null && lesson.DayNumber >= track.DurationDays)
        {
            var doneCount = await _db.SteepleLessonProgress
                .CountAsync(p => p.UserId == Uid && p.TrackId == lesson.TrackId && p.CompletedAt != null);
            // +1 for the row we're about to save (in-memory but not flushed).
            if (doneCount + (progress.CompletedAt != null ? 0 : 1) >= track.DurationDays)
            {
                enrollment.CompletedAt ??= DateTime.UtcNow;
            }
        }

        await _db.SaveChangesAsync();
        return Ok(SteepleLessonDetailDto.From(lesson, progress));
    }

    [HttpPut("lessons/{lessonId:guid}/reflection")]
    public async Task<ActionResult<SteepleLessonDetailDto>> SaveReflection(
        Guid lessonId, [FromBody] SaveReflectionRequest body)
    {
        var lesson = await _db.SteepleLessons.AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == lessonId);
        if (lesson is null) return NotFound();

        var enrollment = await _db.SteepleEnrollments.AsNoTracking()
            .FirstOrDefaultAsync(e => e.UserId == Uid && e.TrackId == lesson.TrackId && e.IsActive);
        if (enrollment is null)
            return BadRequest(new { error = "Not enrolled." });

        var progress = await _db.SteepleLessonProgress
            .FirstOrDefaultAsync(p => p.UserId == Uid && p.LessonId == lessonId);
        if (progress is null)
        {
            progress = new SteepleLessonProgress
            {
                UserId = Uid,
                LessonId = lessonId,
                TrackId = lesson.TrackId,
                Reflection = body.Reflection,
            };
            _db.SteepleLessonProgress.Add(progress);
        }
        else
        {
            progress.Reflection = body.Reflection;
        }
        progress.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok(SteepleLessonDetailDto.From(lesson, progress));
    }
}
