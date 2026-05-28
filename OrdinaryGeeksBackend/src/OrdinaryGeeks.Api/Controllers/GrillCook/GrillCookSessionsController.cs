using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.GrillCook.Domain;
using OrdinaryGeeks.GrillCook.Models;
using OrdinaryGeeks.GrillCook.Persistence;
using OrdinaryGeeks.Shared.Auth;

namespace OrdinaryGeeks.Api.Controllers.GrillCook;

/// <summary>
/// /api/grillcook/sessions — cook session lifecycle.
///
/// Lifecycle:
///   POST   /api/grillcook/sessions                → create live session (EndedAt = null)
///   GET    /api/grillcook/sessions?active=true    → list (default: all my sessions newest first)
///   GET    /api/grillcook/sessions/{id}           → one
///   PATCH  /api/grillcook/sessions/{id}           → live update (any subset of fields)
///   POST   /api/grillcook/sessions/{id}/end       → mark done; path-segmented per IIS WebDAV note
///   DELETE /api/grillcook/sessions/{id}           → remove
///
/// Users can only see/edit/delete their own sessions.
/// </summary>
[ApiController]
[Authorize]
[Route("api/grillcook/sessions")]
public class GrillCookSessionsController : ControllerBase
{
    private readonly GrillCookDbContext _db;

    public GrillCookSessionsController(GrillCookDbContext db) => _db = db;

    // ── POST /api/grillcook/sessions ──
    [HttpPost]
    public async Task<ActionResult<CookSessionDto>> Start(
        [FromBody] StartCookSessionRequest req,
        CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(req.Food))
            return BadRequest(new { error = "food is required." });

        var now = DateTime.UtcNow;
        var session = new CookSession
        {
            Id                = Guid.NewGuid(),
            UserId            = userId,
            KnowledgeEntryId  = req.KnowledgeEntryId,
            Food              = req.Food.Trim(),
            Cut               = string.IsNullOrWhiteSpace(req.Cut) ? null : req.Cut.Trim(),
            Method            = CookingMethodExtensions.FromWire(req.Method),
            TargetTimeMinutes = req.TargetTimeMinutes,
            TargetTempF       = req.TargetTempF,
            TargetInternalF   = req.TargetInternalF,
            Notes             = req.Notes,
            StartedAt         = req.StartedAtUtc ?? now,
            EndedAt           = null,
            CreatedAt         = now,
            UpdatedAt         = now,
        };

        _db.CookSessions.Add(session);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = session.Id }, ToDto(session));
    }

    // ── GET /api/grillcook/sessions ──
    /// <summary>
    /// List my sessions, newest first. Filters:
    ///   - active=true  → only live (EndedAt = null) sessions
    ///   - limit=N      → cap rows (default 50, max 200)
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CookSessionDto>>> List(
        [FromQuery] bool active = false,
        [FromQuery] int  limit  = 50,
        CancellationToken ct = default)
    {
        var userId = User.GetUserId();
        if (limit <= 0)  limit = 50;
        if (limit > 200) limit = 200;

        var q = _db.CookSessions.AsNoTracking()
            .Where(s => s.UserId == userId);

        if (active) q = q.Where(s => s.EndedAt == null);

        var rows = await q
            .OrderByDescending(s => s.StartedAt)
            .Take(limit)
            .ToListAsync(ct);

        return Ok(rows.Select(ToDto).ToList());
    }

    // ── GET /api/grillcook/sessions/{id} ──
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CookSessionDto>> Get(Guid id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var session = await _db.CookSessions.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id, ct);
        if (session is null || session.UserId != userId) return NotFound();
        return Ok(ToDto(session));
    }

    // ── PATCH /api/grillcook/sessions/{id} ──
    [HttpPatch("{id:guid}")]
    public async Task<ActionResult<CookSessionDto>> Patch(
        Guid id,
        [FromBody] UpdateCookSessionRequest req,
        CancellationToken ct)
    {
        var userId = User.GetUserId();
        var session = await _db.CookSessions.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (session is null || session.UserId != userId) return NotFound();

        // Only update fields the caller explicitly sent. Empty strings are
        // treated as explicit clears for the nullable text fields.
        if (req.Food   != null) session.Food   = string.IsNullOrWhiteSpace(req.Food) ? session.Food : req.Food.Trim();
        if (req.Cut    != null) session.Cut    = string.IsNullOrWhiteSpace(req.Cut)  ? null : req.Cut.Trim();
        if (req.Method != null) session.Method = CookingMethodExtensions.FromWire(req.Method);
        if (req.TargetTimeMinutes.HasValue) session.TargetTimeMinutes = req.TargetTimeMinutes;
        if (req.TargetTempF.HasValue)       session.TargetTempF       = req.TargetTempF;
        if (req.TargetInternalF.HasValue)   session.TargetInternalF   = req.TargetInternalF;
        if (req.ActualTimeMinutes.HasValue) session.ActualTimeMinutes = req.ActualTimeMinutes;
        if (req.ActualTempF.HasValue)       session.ActualTempF       = req.ActualTempF;
        if (req.ActualInternalF.HasValue)   session.ActualInternalF   = req.ActualInternalF;
        if (req.Notes != null)              session.Notes             = req.Notes;
        session.UpdatedAt = DateTime.UtcNow;

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new { error = "Session was modified elsewhere. Reload and try again." });
        }
        return Ok(ToDto(session));
    }

    // ── POST /api/grillcook/sessions/{id}/end ──
    // Path-segmented POST (not PATCH) to dodge IIS WebDAV blocking some verbs.
    [HttpPost("{id:guid}/end")]
    public async Task<ActionResult<CookSessionDto>> End(
        Guid id,
        [FromBody] EndCookSessionRequest req,
        CancellationToken ct)
    {
        var userId = User.GetUserId();
        var session = await _db.CookSessions.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (session is null || session.UserId != userId) return NotFound();

        var endedAt = req.EndedAtUtc ?? DateTime.UtcNow;
        if (endedAt < session.StartedAt)
            return BadRequest(new { error = "EndedAt cannot precede StartedAt." });

        session.EndedAt = endedAt;

        // If the client didn't supply ActualTimeMinutes, infer from start/end.
        if (req.ActualTimeMinutes.HasValue)
            session.ActualTimeMinutes = req.ActualTimeMinutes;
        else if (session.ActualTimeMinutes is null)
            session.ActualTimeMinutes = (int)Math.Round((endedAt - session.StartedAt).TotalMinutes);

        if (req.ActualTempF.HasValue)     session.ActualTempF     = req.ActualTempF;
        if (req.ActualInternalF.HasValue) session.ActualInternalF = req.ActualInternalF;
        if (req.Notes != null)            session.Notes           = req.Notes;
        session.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return Ok(ToDto(session));
    }

    // ── DELETE /api/grillcook/sessions/{id} ──
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var session = await _db.CookSessions.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (session is null || session.UserId != userId) return NotFound();
        _db.CookSessions.Remove(session);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private static CookSessionDto ToDto(CookSession s) => new(
        Id:                s.Id,
        KnowledgeEntryId:  s.KnowledgeEntryId,
        Food:              s.Food,
        Cut:               s.Cut,
        Method:            s.Method.ToWire(),
        TargetTimeMinutes: s.TargetTimeMinutes,
        TargetTempF:       s.TargetTempF,
        TargetInternalF:   s.TargetInternalF,
        ActualTimeMinutes: s.ActualTimeMinutes,
        ActualTempF:       s.ActualTempF,
        ActualInternalF:   s.ActualInternalF,
        Notes:             s.Notes,
        StartedAt:         s.StartedAt,
        EndedAt:           s.EndedAt
    );
}
