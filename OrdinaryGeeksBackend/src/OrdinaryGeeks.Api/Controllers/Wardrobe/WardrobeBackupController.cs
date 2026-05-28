using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Shared.Auth;
using OrdinaryGeeks.Wardrobe.Domain;
using OrdinaryGeeks.Wardrobe.Persistence;

namespace OrdinaryGeeks.Api.Controllers.Wardrobe;

/// <summary>
/// Whole-wardrobe blob storage. The phone POSTs its entire local SQLite
/// (clothing + outfits + tags + custom types) serialised as JSON; the web
/// GETs the latest blob and hydrates its Zustand store from it.
///
/// One row per user — re-uploads overwrite the previous blob. We keep this
/// deliberately schemaless so the phone can add fields to the export
/// without a server migration.
///
/// <para>POST (not PUT) on purpose: WinHost's shared IIS leaves WebDAV in
/// the global handler chain, which intercepts PUTs to resource-level
/// paths and returns 405 before ASP.NET Core can match the route. Every
/// other PUT endpoint in this codebase has a path segment after the
/// resource (e.g. <c>/{id:guid}</c>) which slips past WebDAV's matcher.
/// Using POST here avoids the whole hazard.</para>
///
/// Endpoints:
///   GET  /api/wardrobe/backup   Latest blob for the signed-in user (or 204).
///   POST /api/wardrobe/backup   Replace this user's blob.
///   DELETE /api/wardrobe/backup/clear   Drop the blob (for testing/reset).
/// </summary>
[ApiController]
[Authorize]
[Route("api/wardrobe/backup")]
public class WardrobeBackupController : ControllerBase
{
    private readonly WardrobeDbContext _db;

    public WardrobeBackupController(WardrobeDbContext db)
    {
        _db = db;
    }

    public record UploadWardrobeBackupRequest(int Version, string Json);
    public record WardrobeBackupResponse(int Version, string Json, DateTime UpdatedAt);

    [HttpGet]
    public async Task<ActionResult<WardrobeBackupResponse>> Get(CancellationToken ct)
    {
        var userId = User.GetUserId();
        var row = await _db.WardrobeBackups
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == userId, ct);
        if (row == null) return NoContent();
        return Ok(new WardrobeBackupResponse(row.Version, row.Json, row.UpdatedAt));
    }

    [HttpPost]
    public async Task<ActionResult<WardrobeBackupResponse>> Upload(
        [FromBody] UploadWardrobeBackupRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Json))
            return BadRequest(new { message = "Json is required." });

        var userId = User.GetUserId();
        var row = await _db.WardrobeBackups
            .FirstOrDefaultAsync(x => x.UserId == userId, ct);

        if (row == null)
        {
            row = new WardrobeBackup
            {
                UserId = userId,
                Json = req.Json,
                Version = req.Version,
                UpdatedAt = DateTime.UtcNow,
            };
            _db.WardrobeBackups.Add(row);
        }
        else
        {
            row.Json = req.Json;
            row.Version = req.Version;
            row.UpdatedAt = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync(ct);
        return Ok(new WardrobeBackupResponse(row.Version, row.Json, row.UpdatedAt));
    }

    /// <summary>
    /// Drops the user's saved blob. Path-segment'd so DELETE also slips
    /// past WebDAV — bare DELETE on the resource path is the other verb
    /// IIS shared hosts commonly intercept.
    /// </summary>
    [HttpDelete("clear")]
    public async Task<IActionResult> Clear(CancellationToken ct)
    {
        var userId = User.GetUserId();
        var row = await _db.WardrobeBackups
            .FirstOrDefaultAsync(x => x.UserId == userId, ct);
        if (row == null) return NoContent();
        _db.WardrobeBackups.Remove(row);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}
