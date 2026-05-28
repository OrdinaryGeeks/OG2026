using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.GrillCook.Domain;
using OrdinaryGeeks.GrillCook.Models;
using OrdinaryGeeks.GrillCook.Persistence;
using OrdinaryGeeks.Shared.Auth;

namespace OrdinaryGeeks.Api.Controllers.GrillCook;

/// <summary>
/// /api/grillcook/knowledge — browse + edit cooking-knowledge cards.
///
/// Visibility rules (per the "Both" knowledge model):
///   - System cards (UserId = null, Source = System) are visible to everyone.
///   - User cards (UserId = X, Source = User) are visible only to user X.
///
/// Mutation rules:
///   - Users can create their own cards (always Source = User, UserId = themselves).
///   - Users can update / delete only their own cards.
///   - System cards are never user-mutable. Edits to system cards go through
///     the seed file + a redeploy.
/// </summary>
[ApiController]
[Authorize]
[Route("api/grillcook/knowledge")]
public class GrillCookKnowledgeController : ControllerBase
{
    private readonly GrillCookDbContext _db;

    public GrillCookKnowledgeController(GrillCookDbContext db) => _db = db;

    // ── GET /api/grillcook/knowledge ──
    /// <summary>
    /// List all cards visible to the current user — system + own. Optional
    /// filters: food (case-insensitive contains), method (wire form),
    /// source ("system" | "user"). Returns at most 500 rows.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<KnowledgeEntryDto>>> List(
        [FromQuery] string? food,
        [FromQuery] string? method,
        [FromQuery] string? source,
        CancellationToken ct)
    {
        var userId = User.GetUserId();

        var q = _db.KnowledgeEntries.AsNoTracking()
            .Where(e => e.Source == KnowledgeSource.System || e.UserId == userId);

        if (!string.IsNullOrWhiteSpace(food))
        {
            var needle = food.Trim();
            q = q.Where(e => EF.Functions.Like(e.Food, $"%{needle}%"));
        }

        if (!string.IsNullOrWhiteSpace(method))
        {
            var parsed = CookingMethodExtensions.FromWire(method.Trim().ToLowerInvariant());
            q = q.Where(e => e.Method == parsed);
        }

        if (!string.IsNullOrWhiteSpace(source))
        {
            if (source.Equals("system", StringComparison.OrdinalIgnoreCase))
                q = q.Where(e => e.Source == KnowledgeSource.System);
            else if (source.Equals("user", StringComparison.OrdinalIgnoreCase))
                q = q.Where(e => e.Source == KnowledgeSource.User);
        }

        var rows = await q
            .OrderBy(e => e.Food)
            .ThenBy(e => e.Method)
            .ThenBy(e => e.Cut)
            .Take(500)
            .ToListAsync(ct);

        return Ok(rows.Select(ToDto).ToList());
    }

    // ── GET /api/grillcook/knowledge/{id} ──
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<KnowledgeEntryDto>> Get(Guid id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var entry = await _db.KnowledgeEntries.AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id, ct);

        if (entry is null)
            return NotFound();

        if (entry.Source == KnowledgeSource.User && entry.UserId != userId)
            return NotFound(); // hide existence to other users

        return Ok(ToDto(entry));
    }

    // ── POST /api/grillcook/knowledge ──
    [HttpPost]
    public async Task<ActionResult<KnowledgeEntryDto>> Create(
        [FromBody] CreateKnowledgeRequest req,
        CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(req.Food))
            return BadRequest(new { error = "food is required." });

        var now = DateTime.UtcNow;
        var entry = new KnowledgeEntry
        {
            Id              = Guid.NewGuid(),
            UserId          = userId,
            Source          = KnowledgeSource.User,
            Food            = req.Food.Trim(),
            Cut             = string.IsNullOrWhiteSpace(req.Cut) ? null : req.Cut.Trim(),
            Method          = CookingMethodExtensions.FromWire(req.Method),
            TempF           = req.TempF,
            TimeMinutes     = req.TimeMinutes,
            TimeUnit        = string.IsNullOrWhiteSpace(req.TimeUnit) ? null : req.TimeUnit.Trim(),
            InternalTargetF = req.InternalTargetF,
            Notes           = req.Notes,
            CreatedAt       = now,
            UpdatedAt       = now,
        };

        _db.KnowledgeEntries.Add(entry);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = entry.Id }, ToDto(entry));
    }

    // ── PUT /api/grillcook/knowledge/{id} ──
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<KnowledgeEntryDto>> Update(
        Guid id,
        [FromBody] UpdateKnowledgeRequest req,
        CancellationToken ct)
    {
        var userId = User.GetUserId();
        var entry = await _db.KnowledgeEntries.FirstOrDefaultAsync(e => e.Id == id, ct);
        if (entry is null)
            return NotFound();

        if (entry.Source == KnowledgeSource.System || entry.UserId != userId)
            return Forbid();

        if (string.IsNullOrWhiteSpace(req.Food))
            return BadRequest(new { error = "food is required." });

        entry.Food            = req.Food.Trim();
        entry.Cut             = string.IsNullOrWhiteSpace(req.Cut) ? null : req.Cut.Trim();
        entry.Method          = CookingMethodExtensions.FromWire(req.Method);
        entry.TempF           = req.TempF;
        entry.TimeMinutes     = req.TimeMinutes;
        entry.TimeUnit        = string.IsNullOrWhiteSpace(req.TimeUnit) ? null : req.TimeUnit.Trim();
        entry.InternalTargetF = req.InternalTargetF;
        entry.Notes           = req.Notes;
        entry.UpdatedAt       = DateTime.UtcNow;

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new { error = "This card was modified elsewhere. Reload and try again." });
        }
        return Ok(ToDto(entry));
    }

    // ── DELETE /api/grillcook/knowledge/{id} ──
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var entry = await _db.KnowledgeEntries.FirstOrDefaultAsync(e => e.Id == id, ct);
        if (entry is null) return NotFound();
        if (entry.Source == KnowledgeSource.System || entry.UserId != userId) return Forbid();

        _db.KnowledgeEntries.Remove(entry);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private static KnowledgeEntryDto ToDto(KnowledgeEntry e) => new(
        Id:              e.Id,
        Food:            e.Food,
        Cut:             e.Cut,
        Method:          e.Method.ToWire(),
        TempF:           e.TempF,
        TimeMinutes:     e.TimeMinutes,
        TimeUnit:        e.TimeUnit,
        InternalTargetF: e.InternalTargetF,
        Notes:           e.Notes,
        Source:          e.Source.ToString().ToLowerInvariant(),
        CreatedAt:       e.CreatedAt,
        UpdatedAt:       e.UpdatedAt
    );
}
