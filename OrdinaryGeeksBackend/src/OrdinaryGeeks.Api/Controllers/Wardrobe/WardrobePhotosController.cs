using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Shared.Auth;
using OrdinaryGeeks.Shared.Media;
using OrdinaryGeeks.Wardrobe.Domain;
using OrdinaryGeeks.Wardrobe.Dtos;
using OrdinaryGeeks.Wardrobe.Persistence;

namespace OrdinaryGeeks.Api.Controllers.Wardrobe;

/// <summary>
/// Wardrobe photos are private to the uploading user. Flow:
///   1. POST /upload-url            → server issues presigned PUT (and creates a pending row)
///   2. PUT  &lt;uploadUrl&gt;     → client uploads bytes directly to R2
///   3. POST /{id}/confirm          → client tells server the upload completed; server may HEAD the object
///   4. GET  /                      → list with short-lived signed view URLs
/// </summary>
[ApiController]
[Authorize]
[Route("api/wardrobe/photos")]
public class WardrobePhotosController : ControllerBase
{
    private const string AppPrefix = "wardrobe";

    private readonly WardrobeDbContext _db;
    private readonly IObjectStorage _storage;

    public WardrobePhotosController(WardrobeDbContext db, IObjectStorage storage)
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

        // Insert pending row immediately. If client never confirms, the row sits
        // with UploadConfirmed=false and is excluded from list responses.
        var row = new GarmentPhoto
        {
            UserId = userId,
            ObjectKey = presign.Key,
            ContentType = req.ContentType,
            UploadConfirmed = false
        };
        _db.GarmentPhotos.Add(row);
        await _db.SaveChangesAsync();

        return Ok(new CreateUploadUrlResponse(
            row.GarmentPhotoId,
            presign.Key,
            presign.Url,
            presign.Method,
            presign.ExpiresAt));
    }

    [HttpPost("{id:long}/confirm")]
    public async Task<ActionResult<GarmentPhotoResponse>> Confirm(long id, [FromBody] ConfirmUploadRequest req, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var row = await _db.GarmentPhotos.FirstOrDefaultAsync(x => x.GarmentPhotoId == id && x.UserId == userId, ct);
        if (row == null) return NotFound();

        // Sanity check the object actually exists in R2 — refuse to mark
        // confirmed if the client lied. Tolerant of HEAD failures (network
        // hiccup) by treating null as "not yet visible" → 409.
        var head = await _storage.HeadAsync(row.ObjectKey, ct);
        if (head == null) return Conflict(new { message = "Upload not visible in storage yet." });

        row.SizeBytes = req.SizeBytes ?? head.SizeBytes;
        row.Width = req.Width;
        row.Height = req.Height;
        row.Caption = Trim(req.Caption, 500);
        row.Category = Trim(req.Category, 50);
        row.ColorHex = Trim(req.ColorHex, 9);
        row.UploadConfirmed = true;
        row.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return Ok(ToResponse(row));
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<GarmentPhotoResponse>>> ListMine(
        [FromQuery] int take = 100,
        [FromQuery] string? category = null,
        CancellationToken ct = default)
    {
        take = Math.Clamp(take, 1, 500);
        var userId = User.GetUserId();
        var q = _db.GarmentPhotos
            .Where(x => x.UserId == userId && x.UploadConfirmed);
        if (!string.IsNullOrWhiteSpace(category))
            q = q.Where(x => x.Category == category);

        var rows = await q.OrderByDescending(x => x.CreatedAt).Take(take).ToListAsync(ct);
        return Ok(rows.Select(ToResponse));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<GarmentPhotoResponse>> GetOne(long id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var row = await _db.GarmentPhotos.FirstOrDefaultAsync(x => x.GarmentPhotoId == id && x.UserId == userId, ct);
        return row == null ? NotFound() : Ok(ToResponse(row));
    }

    [HttpPatch("{id:long}")]
    public async Task<ActionResult<GarmentPhotoResponse>> Update(long id, [FromBody] UpdateGarmentRequest req, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var row = await _db.GarmentPhotos.FirstOrDefaultAsync(x => x.GarmentPhotoId == id && x.UserId == userId, ct);
        if (row == null) return NotFound();
        if (req.Caption != null) row.Caption = Trim(req.Caption, 500);
        if (req.Category != null) row.Category = Trim(req.Category, 50);
        if (req.ColorHex != null) row.ColorHex = Trim(req.ColorHex, 9);
        row.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return Ok(ToResponse(row));
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var row = await _db.GarmentPhotos.FirstOrDefaultAsync(x => x.GarmentPhotoId == id && x.UserId == userId, ct);
        if (row == null) return NotFound();

        // Best-effort delete from R2 — if it fails we still drop the DB row so
        // the user sees the item gone. Orphan cleanup can sweep stragglers later.
        try { await _storage.DeleteAsync(row.ObjectKey, ct); } catch { /* swallowed intentionally */ }
        _db.GarmentPhotos.Remove(row);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private GarmentPhotoResponse ToResponse(GarmentPhoto p)
    {
        var ttl = TimeSpan.FromMinutes(15);
        var url = _storage.CreateDownloadUrl(p.ObjectKey, ttl);
        var expires = DateTimeOffset.UtcNow.Add(ttl);
        return new GarmentPhotoResponse(
            p.GarmentPhotoId, p.ObjectKey, p.Caption, p.Category, p.ColorHex,
            p.Width, p.Height, p.SizeBytes, p.ContentType, p.CreatedAt,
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
