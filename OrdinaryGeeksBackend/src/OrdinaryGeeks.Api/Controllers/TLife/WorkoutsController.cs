using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.TLife.Persistence;
using OrdinaryGeeks.TLife.Dtos;
using OrdinaryGeeks.TLife.Domain;

namespace OrdinaryGeeks.Api.Controllers.TLife;

/// <summary>
/// Workout sessions + exercises owned by the signed-in user. The Flutter
/// app and the React app both consume this through the same JWT auth.
/// </summary>
[ApiController]
[Authorize]
[Route("api/tlife/workouts")]
public class WorkoutsController : ControllerBase
{
    private readonly TLifeDbContext _db;
    public WorkoutsController(TLifeDbContext db) => _db = db;

    private string Uid => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException();

    [HttpGet("sessions")]
    public async Task<ActionResult<IEnumerable<WorkoutSessionDto>>> GetSessions(
        [FromQuery] string? from = null, [FromQuery] string? to = null)
    {
        var q = _db.WorkoutSessions
            .Include(x => x.Exercises)
            .AsNoTracking()
            .Where(x => x.UserId == Uid);
        if (!string.IsNullOrEmpty(from))
            q = q.Where(x => string.Compare(x.Date, from) >= 0);
        if (!string.IsNullOrEmpty(to))
            q = q.Where(x => string.Compare(x.Date, to) <= 0);
        var rows = await q.OrderByDescending(x => x.Date)
            .ThenByDescending(x => x.CreatedAt)
            .ToListAsync();
        return Ok(rows.Select(WorkoutSessionDto.From));
    }

    [HttpGet("sessions/{id:guid}")]
    public async Task<ActionResult<WorkoutSessionDto>> GetSession(Guid id)
    {
        var row = await _db.WorkoutSessions
            .Include(x => x.Exercises)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == Uid);
        return row == null ? NotFound() : Ok(WorkoutSessionDto.From(row));
    }

    [HttpPost("sessions")]
    public async Task<ActionResult<WorkoutSessionDto>> CreateSession(
        CreateWorkoutSessionRequest req)
    {
        WorkoutSession? existing = null;
        if (!string.IsNullOrEmpty(req.ClientId))
        {
            existing = await _db.WorkoutSessions
                .Include(x => x.Exercises)
                .FirstOrDefaultAsync(x =>
                    x.UserId == Uid && x.ClientId == req.ClientId);
        }
        if (existing != null)
        {
            existing.Name = req.Name;
            existing.Date = req.Date;
            existing.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return Ok(WorkoutSessionDto.From(existing));
        }
        var s = new WorkoutSession
        {
            UserId = Uid,
            ClientId = req.ClientId,
            Name = req.Name,
            Date = req.Date,
        };
        _db.WorkoutSessions.Add(s);
        await _db.SaveChangesAsync();
        return Ok(WorkoutSessionDto.From(s));
    }

    [HttpPut("sessions/{id:guid}")]
    public async Task<ActionResult<WorkoutSessionDto>> UpdateSession(
        Guid id, CreateWorkoutSessionRequest req)
    {
        var s = await _db.WorkoutSessions
            .Include(x => x.Exercises)
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == Uid);
        if (s == null) return NotFound();
        s.Name = req.Name;
        s.Date = req.Date;
        s.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(WorkoutSessionDto.From(s));
    }

    [HttpDelete("sessions/{id:guid}")]
    public async Task<IActionResult> DeleteSession(Guid id)
    {
        var s = await _db.WorkoutSessions
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == Uid);
        if (s == null) return NotFound();
        _db.WorkoutSessions.Remove(s);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // ── Exercises ───────────────────────────────────────────────────────────

    [HttpGet("exercises")]
    public async Task<ActionResult<IEnumerable<ExerciseEntryDto>>> GetExercises(
        [FromQuery] string? from = null,
        [FromQuery] string? to = null,
        [FromQuery] string? name = null)
    {
        var q = _db.Exercises.AsNoTracking().Where(x => x.UserId == Uid);
        if (!string.IsNullOrEmpty(from))
            q = q.Where(x => string.Compare(x.Date, from) >= 0);
        if (!string.IsNullOrEmpty(to))
            q = q.Where(x => string.Compare(x.Date, to) <= 0);
        if (!string.IsNullOrEmpty(name))
            q = q.Where(x => x.Name == name);
        var rows = await q.OrderByDescending(x => x.Date)
            .ThenByDescending(x => x.CreatedAt).ToListAsync();
        return Ok(rows.Select(ExerciseEntryDto.From));
    }

    [HttpPost("exercises")]
    public async Task<ActionResult<ExerciseEntryDto>> CreateExercise(
        CreateExerciseRequest req)
    {
        ExerciseEntry? existing = null;
        if (!string.IsNullOrEmpty(req.ClientId))
        {
            existing = await _db.Exercises.FirstOrDefaultAsync(x =>
                x.UserId == Uid && x.ClientId == req.ClientId);
        }

        if (existing != null)
        {
            ApplyExerciseFields(existing, req);
            existing.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return Ok(ExerciseEntryDto.From(existing));
        }

        var e = new ExerciseEntry { UserId = Uid, ClientId = req.ClientId };
        ApplyExerciseFields(e, req);
        _db.Exercises.Add(e);
        await _db.SaveChangesAsync();
        return Ok(ExerciseEntryDto.From(e));
    }

    [HttpPut("exercises/{id:guid}")]
    public async Task<ActionResult<ExerciseEntryDto>> UpdateExercise(
        Guid id, CreateExerciseRequest req)
    {
        var e = await _db.Exercises.FirstOrDefaultAsync(x =>
            x.Id == id && x.UserId == Uid);
        if (e == null) return NotFound();
        ApplyExerciseFields(e, req);
        e.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(ExerciseEntryDto.From(e));
    }

    [HttpDelete("exercises/{id:guid}")]
    public async Task<IActionResult> DeleteExercise(Guid id)
    {
        var e = await _db.Exercises.FirstOrDefaultAsync(x =>
            x.Id == id && x.UserId == Uid);
        if (e == null) return NotFound();
        _db.Exercises.Remove(e);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private static void ApplyExerciseFields(
        ExerciseEntry e, CreateExerciseRequest req)
    {
        e.WorkoutSessionId = req.WorkoutSessionId;
        e.Date = req.Date;
        e.WorkoutType = req.WorkoutType;
        e.Name = req.Name;
        e.BodyParts = req.BodyParts;
        e.Sets = req.Sets;
        e.Reps = req.Reps;
        e.Weight = req.Weight;
        e.SetData = req.SetData;
        e.Duration = req.Duration;
        e.Distance = req.Distance;
        e.CaloriesBurned = req.CaloriesBurned;
        e.Notes = req.Notes;
        e.PhotoPaths = req.PhotoPaths;
        e.IsOutdoorRun = req.IsOutdoorRun;
        e.GpsRoute = req.GpsRoute;
        e.FormRating = req.FormRating;
        e.DifficultyRating = req.DifficultyRating;
        e.SpeedRating = req.SpeedRating;
        e.AvgHeartRate = req.AvgHeartRate;
        e.MaxHeartRate = req.MaxHeartRate;
        e.FromHealthSync = req.FromHealthSync;
    }
}
