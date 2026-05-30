using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Goals.Domain;
using OrdinaryGeeks.Goals.Dtos;
using OrdinaryGeeks.Goals.Persistence;
using OrdinaryGeeks.Shared.Auth;
using OrdinaryGeeks.Shared.Media;
using OrdinaryGeeks.Shared.Persistence;

namespace OrdinaryGeeks.Api.Controllers.Goals;

/// <summary>
/// Posts ("updates") on a goal, with optional photos. Photo flow mirrors
/// Wardrobe: POST upload-url issues a presigned PUT and a pending row, the
/// client PUTs bytes to R2, then POST confirm flips the row to visible. All
/// writes are POST to dodge IIS WebDAV.
/// </summary>
[ApiController]
[Authorize]
[Route("api/goals")]
[Tags("Goals · Updates")]
public class GoalUpdatesController : ControllerBase
{
    private const string AppPrefix = "goals";

    private readonly GoalsDbContext _db;
    private readonly AppDbContext _app;
    private readonly IObjectStorage _storage;

    public GoalUpdatesController(GoalsDbContext db, AppDbContext app, IObjectStorage storage)
    {
        _db = db; _app = app; _storage = storage;
    }

    [HttpGet("{goalId:guid}/updates")]
    public async Task<ActionResult<IEnumerable<GoalUpdateDto>>> List(
        Guid goalId, [FromQuery] int take = 50, CancellationToken ct = default)
    {
        take = Math.Clamp(take, 1, 200);
        var userId = User.GetUserId();
        var goal = await _db.Goals.AsNoTracking().FirstOrDefaultAsync(g => g.Id == goalId, ct);
        if (goal is null) return NotFound();
        if (!await GoalsAccess.CanViewGoalAsync(_db, goal, userId, ct)) return Forbid();

        var updates = await _db.Updates.AsNoTracking()
            .Where(u => u.GoalId == goalId)
            .OrderByDescending(u => u.CreatedAt).Take(take)
            .ToListAsync(ct);
        return await GoalUpdateProjection.BuildAsync(_db, _app, _storage, updates, ct);
    }

    [HttpPost("{goalId:guid}/updates")]
    public async Task<ActionResult<GoalUpdateDto>> Create(
        Guid goalId, [FromBody] CreateUpdateRequest req, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var goal = await _db.Goals.AsNoTracking().FirstOrDefaultAsync(g => g.Id == goalId, ct);
        if (goal is null) return NotFound();
        // Only participants post; viewers (friends) read + comment.
        if (!await GoalsAccess.IsParticipantAsync(_db, goalId, userId, ct)) return Forbid();
        if (string.IsNullOrWhiteSpace(req.Body))
            return BadRequest(new { message = "Body is required." });

        var update = new GoalUpdate
        {
            GoalId = goalId,
            AuthorId = userId,
            Body = req.Body.Trim(),
            CreatedAt = DateTime.UtcNow,
        };
        _db.Updates.Add(update);
        await _db.SaveChangesAsync(ct);
        return (await GoalUpdateProjection.BuildAsync(_db, _app, _storage, new[] { update }, ct)).Single();
    }

    [HttpGet("updates/{updateId:guid}")]
    public async Task<ActionResult<GoalUpdateDto>> Get(Guid updateId, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var update = await _db.Updates.AsNoTracking().FirstOrDefaultAsync(u => u.Id == updateId, ct);
        if (update is null) return NotFound();
        var goal = await _db.Goals.AsNoTracking().FirstOrDefaultAsync(g => g.Id == update.GoalId, ct);
        if (goal is null) return NotFound();
        if (!await GoalsAccess.CanViewGoalAsync(_db, goal, userId, ct)) return Forbid();
        return (await GoalUpdateProjection.BuildAsync(_db, _app, _storage, new[] { update }, ct)).Single();
    }

    [HttpPost("updates/{updateId:guid}/delete")]
    public async Task<IActionResult> Delete(Guid updateId, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var update = await _db.Updates.FirstOrDefaultAsync(u => u.Id == updateId, ct);
        if (update is null) return NotFound();
        var ownerId = await _db.Goals.AsNoTracking()
            .Where(g => g.Id == update.GoalId).Select(g => g.OwnerId).FirstOrDefaultAsync(ct);
        // The author can remove their own post; the goal owner can moderate.
        if (update.AuthorId != userId && ownerId != userId) return Forbid();

        var keys = await _db.UpdatePhotos.AsNoTracking()
            .Where(p => p.UpdateId == updateId).Select(p => p.ObjectKey).ToListAsync(ct);
        foreach (var k in keys)
            try { await _storage.DeleteAsync(k, ct); } catch { /* best effort */ }

        _db.Updates.Remove(update); // cascade clears photos + comments
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPost("updates/{updateId:guid}/photos/upload-url")]
    public async Task<ActionResult<CreateUploadUrlResponse>> CreateUploadUrl(
        Guid updateId, [FromBody] CreateUploadUrlRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.ContentType) || !req.ContentType.StartsWith("image/"))
            return BadRequest(new { message = "ContentType must be an image/* MIME type." });

        var userId = User.GetUserId();
        var update = await _db.Updates.AsNoTracking().FirstOrDefaultAsync(u => u.Id == updateId, ct);
        if (update is null) return NotFound();
        if (update.AuthorId != userId) return Forbid();

        var presign = _storage.CreateUploadUrl(AppPrefix, userId, req.ContentType, req.Extension);
        var row = new GoalUpdatePhoto
        {
            UpdateId = updateId,
            UserId = userId,
            ObjectKey = presign.Key,
            ContentType = req.ContentType,
            UploadConfirmed = false,
            CreatedAt = DateTime.UtcNow,
        };
        _db.UpdatePhotos.Add(row);
        await _db.SaveChangesAsync(ct);

        return Ok(new CreateUploadUrlResponse(
            row.Id, presign.Key, presign.Url, presign.Method, presign.ExpiresAt));
    }

    [HttpPost("photos/{photoId:guid}/confirm")]
    public async Task<ActionResult<PhotoDto>> Confirm(
        Guid photoId, [FromBody] ConfirmUploadRequest req, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var row = await _db.UpdatePhotos.FirstOrDefaultAsync(p => p.Id == photoId && p.UserId == userId, ct);
        if (row is null) return NotFound();

        var head = await _storage.HeadAsync(row.ObjectKey, ct);
        if (head is null) return Conflict(new { message = "Upload not visible in storage yet." });

        row.SizeBytes = req.SizeBytes ?? head.SizeBytes;
        row.Width = req.Width;
        row.Height = req.Height;
        row.UploadConfirmed = true;
        await _db.SaveChangesAsync(ct);
        return Ok(GoalUpdateProjection.ToPhotoDto(_storage, row));
    }

    [HttpPost("photos/{photoId:guid}/delete")]
    public async Task<IActionResult> DeletePhoto(Guid photoId, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var row = await _db.UpdatePhotos.FirstOrDefaultAsync(p => p.Id == photoId && p.UserId == userId, ct);
        if (row is null) return NotFound();
        try { await _storage.DeleteAsync(row.ObjectKey, ct); } catch { /* best effort */ }
        _db.UpdatePhotos.Remove(row);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}
