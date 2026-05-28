using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Shared.Media;
using OrdinaryGeeks.TLife.Domain;
using OrdinaryGeeks.TLife.Dtos;
using OrdinaryGeeks.TLife.Persistence;

namespace OrdinaryGeeks.Api.Controllers.TLife;

/// <summary>
/// Diary entries: curated snapshots of a user's stats illustrated with
/// their progress photos. Each entry is private by default; setting
/// <c>SharedToGroupId</c> opens it to members of that accountability group.
/// </summary>
[ApiController]
[Authorize]
[Route("api/tlife/diary")]
public class DiaryController : ControllerBase
{
    private readonly TLifeDbContext _db;
    private readonly IObjectStorage _storage;

    public DiaryController(TLifeDbContext db, IObjectStorage storage)
    {
        _db = db;
        _storage = storage;
    }

    private string Uid => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException();

    [HttpGet]
    public async Task<ActionResult<IEnumerable<DiaryEntryResponse>>> ListMine(
        [FromQuery] int take = 100, CancellationToken ct = default)
    {
        take = Math.Clamp(take, 1, 500);
        var rows = await _db.DiaryEntries.AsNoTracking()
            .Where(x => x.UserId == Uid)
            .OrderByDescending(x => x.EntryDate)
            .Take(take)
            .ToListAsync(ct);
        return Ok(await HydrateAsync(rows, ct));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<DiaryEntryResponse>> GetOne(long id, CancellationToken ct)
    {
        var row = await _db.DiaryEntries.AsNoTracking()
            .FirstOrDefaultAsync(x => x.DiaryEntryId == id, ct);
        if (row == null) return NotFound();
        if (row.UserId != Uid && !await CanReadShared(row, Uid, ct)) return Forbid();
        return Ok((await HydrateAsync(new[] { row }, ct))[0]);
    }

    [HttpGet("/api/tlife/groups/{groupId:guid}/diary")]
    public async Task<ActionResult<IEnumerable<DiaryEntryResponse>>> ListForGroup(
        Guid groupId, [FromQuery] int take = 100, CancellationToken ct = default)
    {
        var member = await _db.GroupMemberships.AsNoTracking()
            .AnyAsync(m => m.GroupId == groupId && m.UserId == Uid, ct);
        if (!member) return Forbid();
        take = Math.Clamp(take, 1, 500);

        var rows = await _db.DiaryEntries.AsNoTracking()
            .Where(x => x.SharedToGroupId == groupId)
            .OrderByDescending(x => x.EntryDate)
            .Take(take)
            .ToListAsync(ct);
        return Ok(await HydrateAsync(rows, ct));
    }

    [HttpPost]
    public async Task<ActionResult<DiaryEntryResponse>> Create([FromBody] CreateDiaryEntryRequest req, CancellationToken ct)
    {
        if (req.SharedToGroupId.HasValue && !await CanShareToGroup(req.SharedToGroupId.Value, Uid, ct))
            return BadRequest(new { message = "Not a member of the target group." });

        var photoIds = (req.ProgressPhotoIds ?? Array.Empty<long>()).Distinct().ToArray();
        if (photoIds.Length > 0 && !await PhotosOwnedByUser(photoIds, Uid, ct))
            return BadRequest(new { message = "One or more progress photo ids are not yours." });

        var row = new DiaryEntry
        {
            UserId = Uid,
            EntryDate = req.EntryDate,
            Title = Trim(req.Title, 160),
            Body = Trim(req.Body, 4000),
            BodyweightLbs = req.BodyweightLbs,
            BodyFatPct = req.BodyFatPct,
            CaloriesIn = req.CaloriesIn,
            CaloriesOut = req.CaloriesOut,
            WorkoutsCompleted = req.WorkoutsCompleted,
            ProgressPhotoIdsJson = photoIds.Length == 0 ? null : JsonSerializer.Serialize(photoIds),
            SharedToGroupId = req.SharedToGroupId,
        };
        _db.DiaryEntries.Add(row);
        await _db.SaveChangesAsync(ct);
        return Ok((await HydrateAsync(new[] { row }, ct))[0]);
    }

    [HttpPatch("{id:long}")]
    public async Task<ActionResult<DiaryEntryResponse>> Update(long id, [FromBody] UpdateDiaryEntryRequest req, CancellationToken ct)
    {
        var row = await _db.DiaryEntries.FirstOrDefaultAsync(x => x.DiaryEntryId == id, ct);
        if (row == null) return NotFound();
        if (row.UserId != Uid) return Forbid();

        if (req.EntryDate.HasValue) row.EntryDate = req.EntryDate.Value;
        if (req.Title != null) row.Title = Trim(req.Title, 160);
        if (req.Body != null) row.Body = Trim(req.Body, 4000);
        if (req.BodyweightLbs.HasValue) row.BodyweightLbs = req.BodyweightLbs;
        if (req.BodyFatPct.HasValue) row.BodyFatPct = req.BodyFatPct;
        if (req.CaloriesIn.HasValue) row.CaloriesIn = req.CaloriesIn;
        if (req.CaloriesOut.HasValue) row.CaloriesOut = req.CaloriesOut;
        if (req.WorkoutsCompleted.HasValue) row.WorkoutsCompleted = req.WorkoutsCompleted;
        if (req.ProgressPhotoIds != null)
        {
            var photoIds = req.ProgressPhotoIds.Distinct().ToArray();
            if (photoIds.Length > 0 && !await PhotosOwnedByUser(photoIds, Uid, ct))
                return BadRequest(new { message = "One or more progress photo ids are not yours." });
            row.ProgressPhotoIdsJson = photoIds.Length == 0 ? null : JsonSerializer.Serialize(photoIds);
        }
        if (req.Unshare == true)
        {
            row.SharedToGroupId = null;
        }
        else if (req.SharedToGroupId.HasValue)
        {
            if (!await CanShareToGroup(req.SharedToGroupId.Value, Uid, ct))
                return BadRequest(new { message = "Not a member of the target group." });
            row.SharedToGroupId = req.SharedToGroupId;
        }
        row.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return Ok((await HydrateAsync(new[] { row }, ct))[0]);
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        var row = await _db.DiaryEntries.FirstOrDefaultAsync(x => x.DiaryEntryId == id, ct);
        if (row == null) return NotFound();
        if (row.UserId != Uid) return Forbid();
        _db.DiaryEntries.Remove(row);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private async Task<bool> CanShareToGroup(Guid groupId, string userId, CancellationToken ct) =>
        await _db.GroupMemberships.AsNoTracking()
            .AnyAsync(m => m.GroupId == groupId && m.UserId == userId, ct);

    private async Task<bool> CanReadShared(DiaryEntry entry, string userId, CancellationToken ct)
    {
        if (!entry.SharedToGroupId.HasValue) return false;
        return await _db.GroupMemberships.AsNoTracking()
            .AnyAsync(m => m.GroupId == entry.SharedToGroupId.Value && m.UserId == userId, ct);
    }

    private async Task<bool> PhotosOwnedByUser(long[] ids, string userId, CancellationToken ct)
    {
        var ownedCount = await _db.ProgressPhotos.AsNoTracking()
            .CountAsync(p => ids.Contains(p.ProgressPhotoId) && p.UserId == userId, ct);
        return ownedCount == ids.Length;
    }

    private async Task<List<DiaryEntryResponse>> HydrateAsync(IReadOnlyCollection<DiaryEntry> rows, CancellationToken ct)
    {
        if (rows.Count == 0) return new List<DiaryEntryResponse>();

        var photoIds = new HashSet<long>();
        foreach (var r in rows)
        {
            foreach (var id in DecodePhotoIds(r.ProgressPhotoIdsJson)) photoIds.Add(id);
        }
        Dictionary<long, ProgressPhoto> photoMap = new();
        if (photoIds.Count > 0)
        {
            var photos = await _db.ProgressPhotos.AsNoTracking()
                .Where(p => photoIds.Contains(p.ProgressPhotoId))
                .ToListAsync(ct);
            photoMap = photos.ToDictionary(p => p.ProgressPhotoId);
        }

        // Resolve author display names in one pass for group views.
        var authorIds = rows.Select(r => r.UserId).Distinct().ToArray();
        var displayNames = await _db.GroupMemberships.AsNoTracking()
            .Where(m => authorIds.Contains(m.UserId) && m.DisplayName != null)
            .Select(m => new { m.UserId, m.DisplayName })
            .ToListAsync(ct);
        var nameMap = displayNames
            .GroupBy(x => x.UserId)
            .ToDictionary(g => g.Key, g => g.First().DisplayName);

        var list = new List<DiaryEntryResponse>(rows.Count);
        foreach (var r in rows)
        {
            var ids = DecodePhotoIds(r.ProgressPhotoIdsJson);
            var photos = ids
                .Where(photoMap.ContainsKey)
                .Select(id => ProgressPhotosController.ToResponse(photoMap[id], _storage))
                .ToList();
            nameMap.TryGetValue(r.UserId, out var displayName);
            list.Add(new DiaryEntryResponse(
                r.DiaryEntryId,
                r.UserId,
                displayName,
                r.EntryDate,
                r.Title,
                r.Body,
                r.BodyweightLbs,
                r.BodyFatPct,
                r.CaloriesIn,
                r.CaloriesOut,
                r.WorkoutsCompleted,
                photos,
                r.SharedToGroupId,
                r.CreatedAt,
                r.UpdatedAt));
        }
        return list;
    }

    private static IEnumerable<long> DecodePhotoIds(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) yield break;
        long[]? arr;
        try { arr = JsonSerializer.Deserialize<long[]>(json); }
        catch { yield break; }
        if (arr == null) yield break;
        foreach (var id in arr) yield return id;
    }

    private static string? Trim(string? s, int max)
    {
        if (s == null) return null;
        s = s.Trim();
        if (s.Length == 0) return null;
        return s.Length > max ? s[..max] : s;
    }
}
