using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Goals.Domain;
using OrdinaryGeeks.Goals.Dtos;
using OrdinaryGeeks.Goals.Persistence;
using OrdinaryGeeks.Shared.Media;
using OrdinaryGeeks.Shared.Persistence;

namespace OrdinaryGeeks.Api.Controllers.Goals;

/// <summary>
/// Turns <see cref="GoalUpdate"/> rows into <see cref="GoalUpdateDto"/>s,
/// batch-loading their confirmed photos (with short-lived signed URLs),
/// comment counts, goal titles, and author display names. Shared by the
/// updates list/detail endpoints and the feed.
/// </summary>
internal static class GoalUpdateProjection
{
    private static readonly TimeSpan ViewTtl = TimeSpan.FromMinutes(15);

    public static async Task<List<GoalUpdateDto>> BuildAsync(
        GoalsDbContext db, AppDbContext app, IObjectStorage storage,
        IReadOnlyCollection<GoalUpdate> updates, CancellationToken ct)
    {
        if (updates.Count == 0) return new();
        var updateIds = updates.Select(u => u.Id).ToList();
        var goalIds = updates.Select(u => u.GoalId).Distinct().ToList();

        var photos = await db.UpdatePhotos.AsNoTracking()
            .Where(p => updateIds.Contains(p.UpdateId) && p.UploadConfirmed)
            .ToListAsync(ct);
        var commentCounts = await db.Comments.AsNoTracking()
            .Where(c => updateIds.Contains(c.UpdateId))
            .GroupBy(c => c.UpdateId)
            .Select(x => new { x.Key, C = x.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.C, ct);
        var titles = await db.Goals.AsNoTracking()
            .Where(g => goalIds.Contains(g.Id))
            .ToDictionaryAsync(g => g.Id, g => g.Title, ct);
        var authors = await GoalsAccess.LookupUsersAsync(app, updates.Select(u => u.AuthorId), ct);

        return updates.Select(u => new GoalUpdateDto(
            u.Id, u.GoalId, titles.GetValueOrDefault(u.GoalId),
            u.AuthorId, authors.GetValueOrDefault(u.AuthorId)?.DisplayName,
            u.Body, u.CreatedAt,
            photos.Where(p => p.UpdateId == u.Id)
                  .OrderBy(p => p.CreatedAt)
                  .Select(p => ToPhotoDto(storage, p)).ToList(),
            commentCounts.GetValueOrDefault(u.Id))).ToList();
    }

    public static PhotoDto ToPhotoDto(IObjectStorage storage, GoalUpdatePhoto p)
    {
        var url = storage.CreateDownloadUrl(p.ObjectKey, ViewTtl);
        return new PhotoDto(p.Id, p.UpdateId, p.ObjectKey, p.ContentType,
            p.Width, p.Height, p.SizeBytes, p.CreatedAt, url,
            DateTimeOffset.UtcNow.Add(ViewTtl));
    }
}
