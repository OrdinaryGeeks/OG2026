using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.TLife.Persistence;
using OrdinaryGeeks.TLife.Dtos;
using OrdinaryGeeks.TLife.Domain;

namespace OrdinaryGeeks.Api.Controllers.TLife;

/// <summary>
/// Live workout sessions streamed from a wearable (Galaxy Watch Wear OS app).
/// The phone initiates the workout, the watch posts periodic calorie / HR /
/// distance samples, and the phone opens/closes per-exercise segments so each
/// logged <see cref="ExerciseEntry"/> can auto-fill its calorie field.
/// </summary>
[ApiController]
[Authorize]
[Route("api/tlife/live-workouts")]
public class LiveWorkoutsController : ControllerBase
{
    private readonly TLifeDbContext _db;
    public LiveWorkoutsController(TLifeDbContext db) => _db = db;

    private string Uid => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException();

    [HttpGet("active")]
    public async Task<ActionResult<LiveWorkoutSessionDto>> GetActive()
    {
        var row = await _db.LiveWorkoutSessions
            .Include(x => x.Segments)
            .AsNoTracking()
            .Where(x => x.UserId == Uid && x.EndedAt == null)
            .OrderByDescending(x => x.StartedAt)
            .FirstOrDefaultAsync();
        return row == null ? NotFound() : Ok(LiveWorkoutSessionDto.From(row));
    }

    [HttpPost]
    public async Task<ActionResult<LiveWorkoutSessionDto>> Start(
        StartLiveWorkoutRequest req)
    {
        // Auto-close any prior open session for this user. Either the phone
        // is starting a fresh workout (so the old one is stale) or the watch
        // died mid-workout and left a row open.
        var stale = await _db.LiveWorkoutSessions
            .Include(x => x.Segments)
            .Where(x => x.UserId == Uid && x.EndedAt == null)
            .ToListAsync();
        var now = DateTime.UtcNow;
        foreach (var s in stale)
        {
            s.EndedAt = now;
            foreach (var seg in s.Segments.Where(x => x.EndedAt == null))
            {
                seg.EndedAt = now;
                seg.CaloriesAtEnd = s.LastCalories;
                seg.HrSumAtEnd = s.HrSampleSum;
                seg.HrCountAtEnd = s.HrSampleCount;
            }
        }

        var row = new LiveWorkoutSession
        {
            UserId = Uid,
            ExerciseName = req.ExerciseName,
            WorkoutType = string.IsNullOrWhiteSpace(req.WorkoutType)
                ? "strength"
                : req.WorkoutType.ToLowerInvariant(),
            StartedAt = req.StartedAt ?? now,
        };
        _db.LiveWorkoutSessions.Add(row);
        await _db.SaveChangesAsync();
        return Ok(LiveWorkoutSessionDto.From(row));
    }

    [HttpPost("{id:guid}/samples")]
    public async Task<ActionResult<LiveWorkoutSessionDto>> Sample(
        Guid id, LiveWorkoutSampleRequest req)
    {
        var row = await _db.LiveWorkoutSessions
            .Include(x => x.Segments)
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == Uid);
        if (row == null) return NotFound();
        if (row.EndedAt != null) return Conflict("session already ended");

        // Latest-write-wins on the cumulative metrics. We don't enforce
        // monotonic increase because Health Services occasionally re-emits a
        // slightly lower total during an exercise pause.
        row.LastCalories = req.CaloriesSinceStart;
        row.LastSampleAt = req.SampledAt;

        if (req.HeartRate.HasValue)
        {
            var hr = req.HeartRate.Value;
            row.LastHeartRate = hr;
            row.HrSampleSum += hr;
            row.HrSampleCount += 1;
            if (!row.MaxHeartRate.HasValue || hr > row.MaxHeartRate.Value)
                row.MaxHeartRate = hr;

            // Bubble the sample into the currently-open segment too — we want
            // peak HR attributed to the right exercise, not just the workout.
            var openSeg = row.Segments.FirstOrDefault(s => s.EndedAt == null);
            if (openSeg != null &&
                (!openSeg.MaxHeartRate.HasValue || hr > openSeg.MaxHeartRate.Value))
            {
                openSeg.MaxHeartRate = hr;
            }
        }

        if (req.DistanceMeters.HasValue)
            row.DistanceMeters = req.DistanceMeters.Value;

        await _db.SaveChangesAsync();
        return Ok(LiveWorkoutSessionDto.From(row));
    }

    [HttpPost("{id:guid}/end")]
    public async Task<ActionResult<LiveWorkoutSessionDto>> End(
        Guid id, EndLiveWorkoutRequest req)
    {
        var row = await _db.LiveWorkoutSessions
            .Include(x => x.Segments)
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == Uid);
        if (row == null) return NotFound();
        if (row.EndedAt != null)
            return Ok(LiveWorkoutSessionDto.From(row));

        row.LastCalories = req.CaloriesSinceStart;
        row.LastSampleAt = req.EndedAt;
        row.EndedAt = req.EndedAt;

        // Close any segment the user forgot to end on the phone side.
        foreach (var seg in row.Segments.Where(x => x.EndedAt == null))
        {
            seg.EndedAt = req.EndedAt;
            seg.CaloriesAtEnd = req.CaloriesSinceStart;
            seg.HrSumAtEnd = row.HrSampleSum;
            seg.HrCountAtEnd = row.HrSampleCount;
        }

        await _db.SaveChangesAsync();
        return Ok(LiveWorkoutSessionDto.From(row));
    }

    // ── Per-exercise segments ──────────────────────────────────────────────

    [HttpPost("{id:guid}/segments")]
    public async Task<ActionResult<LiveExerciseSegmentDto>> StartSegment(
        Guid id, StartExerciseSegmentRequest req)
    {
        var session = await _db.LiveWorkoutSessions
            .Include(x => x.Segments)
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == Uid);
        if (session == null) return NotFound();
        if (session.EndedAt != null) return Conflict("session already ended");

        // Close any other open segment first — only one exercise is "current"
        // at a time. Mirrors the phone UI: completing one exercise card before
        // starting the next.
        foreach (var open in session.Segments.Where(s => s.EndedAt == null))
        {
            open.EndedAt = DateTime.UtcNow;
            open.CaloriesAtEnd = session.LastCalories;
            open.HrSumAtEnd = session.HrSampleSum;
            open.HrCountAtEnd = session.HrSampleCount;
        }

        var seg = new LiveExerciseSegment
        {
            LiveWorkoutSessionId = session.Id,
            ExerciseName = req.ExerciseName,
            StartedAt = DateTime.UtcNow,
            CaloriesAtStart = session.LastCalories,
            HrSumAtStart = session.HrSampleSum,
            HrCountAtStart = session.HrSampleCount,
        };
        _db.LiveExerciseSegments.Add(seg);
        await _db.SaveChangesAsync();
        return Ok(LiveExerciseSegmentDto.From(seg));
    }

    [HttpPost("{id:guid}/segments/{segmentId:guid}/end")]
    public async Task<ActionResult<LiveExerciseSegmentDto>> EndSegment(
        Guid id, Guid segmentId, EndExerciseSegmentRequest req)
    {
        var session = await _db.LiveWorkoutSessions
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == Uid);
        if (session == null) return NotFound();

        var seg = await _db.LiveExerciseSegments
            .FirstOrDefaultAsync(x =>
                x.Id == segmentId && x.LiveWorkoutSessionId == session.Id);
        if (seg == null) return NotFound();

        if (seg.EndedAt == null)
        {
            seg.EndedAt = DateTime.UtcNow;
            seg.CaloriesAtEnd = req.CaloriesAtEnd ?? session.LastCalories;
            seg.HrSumAtEnd = session.HrSampleSum;
            seg.HrCountAtEnd = session.HrSampleCount;
            await _db.SaveChangesAsync();
        }
        return Ok(LiveExerciseSegmentDto.From(seg));
    }
}
