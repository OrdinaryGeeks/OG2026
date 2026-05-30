using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Goals.Dtos;
using OrdinaryGeeks.Goals.Persistence;
using OrdinaryGeeks.Shared.Auth;
using OrdinaryGeeks.Shared.Media;
using OrdinaryGeeks.Shared.Persistence;

namespace OrdinaryGeeks.Api.Controllers.Goals;

/// <summary>
/// The caller's feed: posts on goals they participate in, plus posts authored
/// by their accepted friends on non-private goals. Newest first, cursor-paged
/// by <c>before</c> (a UTC timestamp).
/// </summary>
[ApiController]
[Authorize]
[Route("api/goals/feed")]
[Tags("Goals · Feed")]
public class FeedController : ControllerBase
{
    private readonly GoalsDbContext _db;
    private readonly AppDbContext _app;
    private readonly IObjectStorage _storage;

    public FeedController(GoalsDbContext db, AppDbContext app, IObjectStorage storage)
    {
        _db = db; _app = app; _storage = storage;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<GoalUpdateDto>>> Get(
        [FromQuery] int take = 30, [FromQuery] DateTime? before = null, CancellationToken ct = default)
    {
        take = Math.Clamp(take, 1, 100);
        var userId = User.GetUserId();

        var myGoalIds = await _db.Participants.AsNoTracking()
            .Where(p => p.UserId == userId).Select(p => p.GoalId).ToListAsync(ct);

        var friendIds = await _db.Friendships.AsNoTracking()
            .Where(f => f.Status == "accepted" && (f.RequesterId == userId || f.AddresseeId == userId))
            .Select(f => f.RequesterId == userId ? f.AddresseeId : f.RequesterId)
            .ToListAsync(ct);

        var q = from u in _db.Updates.AsNoTracking()
                join g in _db.Goals.AsNoTracking() on u.GoalId equals g.Id
                where myGoalIds.Contains(u.GoalId)
                      || (friendIds.Contains(u.AuthorId) && g.Visibility != "private")
                select u;

        if (before is not null) q = q.Where(u => u.CreatedAt < before);

        var updates = await q.OrderByDescending(u => u.CreatedAt).Take(take).ToListAsync(ct);
        return await GoalUpdateProjection.BuildAsync(_db, _app, _storage, updates, ct);
    }
}
