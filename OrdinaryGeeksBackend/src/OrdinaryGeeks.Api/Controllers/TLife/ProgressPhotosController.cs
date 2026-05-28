using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Shared.Auth;
using OrdinaryGeeks.Shared.Media;
using OrdinaryGeeks.TLife.Domain;
using OrdinaryGeeks.TLife.Dtos;
using OrdinaryGeeks.TLife.Persistence;

namespace OrdinaryGeeks.Api.Controllers.TLife;

/// <summary>
/// Transformative Life progress photos. Private to the user; served via
/// short-lived signed GET URLs. Upload uses presigned PUTs.
/// </summary>
[ApiController]
[Authorize]
[Route("api/tlife/photos")]
public class ProgressPhotosController : ControllerBase
{
    private const string AppPrefix = "tlife";

    private readonly TLifeDbContext _db;
    private readonly IObjectStorage _storage;

    public ProgressPhotosController(TLifeDbContext db, IObjectStorage storage)
    {
        _db = db;
        _storage = storage;
    }

    [HttpPost("upload-url")]
    public async Task<ActionResult<CreateUploadUrlResponse>> CreateUploadUrl([FromBody] CreateUploadUrlRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.ContentType) || !req.ContentType.StartsWith("image/"))
            return BadRequest(new { message = "ContentType must be an image/* MIME type." });

        var userId = User.GetUserId();
        var presign = _storage.CreateUploadUrl(AppPrefix, userId, req.ContentType, req.Extension);

        var row = new ProgressPhoto
        {
            UserId = userId,
            ObjectKey = presign.Key,
            ContentType = req.ContentType,
            UploadConfirmed = false
        };
        _db.ProgressPhotos.Add(row);
        await _db.SaveChangesAsync();

        return Ok(new CreateUploadUrlResponse(
            row.ProgressPhotoId,
            presign.Key,
            presign.Url,
            presign.Method,
            presign.ExpiresAt));
    }

    [HttpPost("{id:long}/confirm")]
    public async Task<ActionResult<ProgressPhotoResponse>> Confirm(long id, [FromBody] ConfirmUploadRequest req, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var row = await _db.ProgressPhotos.FirstOrDefaultAsync(x => x.ProgressPhotoId == id && x.UserId == userId, ct);
        if (row == null) return NotFound();

        var head = await _storage.HeadAsync(row.ObjectKey, ct);
        if (head == null) return Conflict(new { message = "Upload not visible in storage yet." });

        row.SizeBytes = req.SizeBytes ?? head.SizeBytes;
        row.Width = req.Width;
        row.Height = req.Height;
        row.Pose = Trim(req.Pose, 20);
        row.BodyweightLbs = req.BodyweightLbs;
        row.Notes = Trim(req.Notes, 1000);
        row.CapturedAt = req.CapturedAt;
        row.UploadConfirmed = true;
        row.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return Ok(ToResponse(row, _storage));
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProgressPhotoResponse>>> ListMine(
        [FromQuery] int take = 100,
        [FromQuery] string? pose = null,
        CancellationToken ct = default)
    {
        take = Math.Clamp(take, 1, 500);
        var userId = User.GetUserId();
        var q = _db.ProgressPhotos.Where(x => x.UserId == userId && x.UploadConfirmed);
        if (!string.IsNullOrWhiteSpace(pose))
            q = q.Where(x => x.Pose == pose);

        var rows = await q
            .OrderByDescending(x => x.CapturedAt ?? x.CreatedAt)
            .Take(take)
            .ToListAsync(ct);
        return Ok(rows.Select(r => ToResponse(r, _storage)));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<ProgressPhotoResponse>> GetOne(long id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var row = await _db.ProgressPhotos.FirstOrDefaultAsync(x => x.ProgressPhotoId == id && x.UserId == userId, ct);
        return row == null ? NotFound() : Ok(ToResponse(row, _storage));
    }

    [HttpPatch("{id:long}")]
    public async Task<ActionResult<ProgressPhotoResponse>> Update(long id, [FromBody] UpdateProgressPhotoRequest req, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var row = await _db.ProgressPhotos.FirstOrDefaultAsync(x => x.ProgressPhotoId == id && x.UserId == userId, ct);
        if (row == null) return NotFound();
        if (req.Pose != null) row.Pose = Trim(req.Pose, 20);
        if (req.BodyweightLbs.HasValue) row.BodyweightLbs = req.BodyweightLbs;
        if (req.Notes != null) row.Notes = Trim(req.Notes, 1000);
        if (req.CapturedAt.HasValue) row.CapturedAt = req.CapturedAt;
        row.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return Ok(ToResponse(row, _storage));
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var row = await _db.ProgressPhotos.FirstOrDefaultAsync(x => x.ProgressPhotoId == id && x.UserId == userId, ct);
        if (row == null) return NotFound();
        try { await _storage.DeleteAsync(row.ObjectKey, ct); } catch { /* swallowed intentionally */ }
        _db.ProgressPhotos.Remove(row);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>Shared with <see cref="DiaryController"/> so a diary entry can render its photos with the same signed-URL shape.</summary>
    internal static ProgressPhotoResponse ToResponse(ProgressPhoto p, IObjectStorage storage)
    {
        var ttl = TimeSpan.FromMinutes(15);
        var url = storage.CreateDownloadUrl(p.ObjectKey, ttl);
        var expires = DateTimeOffset.UtcNow.Add(ttl);
        return new ProgressPhotoResponse(
            p.ProgressPhotoId, p.ObjectKey, p.Pose, p.BodyweightLbs, p.Notes,
            p.Width, p.Height, p.SizeBytes, p.ContentType, p.CapturedAt, p.CreatedAt,
            url, expires);
    }

    private static string? Trim(string? s, int max)
    {
        if (s == null) return null;
        s = s.Trim();
        if (s.Length == 0) return null;
        return s.Length > max ? s[..max] : s;
    }
}
