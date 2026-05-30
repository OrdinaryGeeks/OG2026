using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Goals.Domain;
using OrdinaryGeeks.Goals.Dtos;
using OrdinaryGeeks.Goals.Persistence;
using OrdinaryGeeks.Shared.Auth;
using OrdinaryGeeks.Shared.Persistence;

namespace OrdinaryGeeks.Api.Controllers.Goals;

/// <summary>
/// The friend graph that powers group-goal invites and the feed. A request is
/// one directed row; accepting flips it to "accepted" (a mutual friendship).
/// Declining or removing deletes the row so the pair can re-request later.
/// </summary>
[ApiController]
[Authorize]
[Route("api/goals/friends")]
[Tags("Goals · Friends")]
public class FriendsController : ControllerBase
{
    private readonly GoalsDbContext _db;
    private readonly AppDbContext _app;

    public FriendsController(GoalsDbContext db, AppDbContext app) { _db = db; _app = app; }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<FriendDto>>> List(CancellationToken ct)
    {
        var userId = User.GetUserId();
        var rows = await _db.Friendships.AsNoTracking()
            .Where(f => f.Status == "accepted" && (f.RequesterId == userId || f.AddresseeId == userId))
            .ToListAsync(ct);

        var friendIds = rows.Select(f => f.RequesterId == userId ? f.AddresseeId : f.RequesterId).ToList();
        var users = await GoalsAccess.LookupUsersAsync(_app, friendIds, ct);
        return rows.Select(f =>
        {
            var other = f.RequesterId == userId ? f.AddresseeId : f.RequesterId;
            var u = users.GetValueOrDefault(other);
            return new FriendDto(other, u?.DisplayName, u?.Email, f.RespondedAt ?? f.CreatedAt);
        }).OrderBy(f => f.DisplayName ?? f.Email).ToList();
    }

    [HttpGet("requests")]
    public async Task<ActionResult<IEnumerable<FriendRequestDto>>> Requests(CancellationToken ct)
    {
        var userId = User.GetUserId();
        var rows = await _db.Friendships.AsNoTracking()
            .Where(f => f.Status == "pending" && (f.RequesterId == userId || f.AddresseeId == userId))
            .ToListAsync(ct);

        var otherIds = rows.Select(f => f.RequesterId == userId ? f.AddresseeId : f.RequesterId);
        var users = await GoalsAccess.LookupUsersAsync(_app, otherIds, ct);
        return rows.Select(f =>
        {
            var incoming = f.AddresseeId == userId;
            var other = incoming ? f.RequesterId : f.AddresseeId;
            var u = users.GetValueOrDefault(other);
            return new FriendRequestDto(
                f.Id, incoming ? "incoming" : "outgoing", other, u?.DisplayName, u?.Email, f.CreatedAt);
        }).OrderByDescending(f => f.CreatedAt).ToList();
    }

    [HttpGet("search")]
    public async Task<ActionResult<IEnumerable<UserSearchResultDto>>> Search(
        [FromQuery] string q, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(q) || q.Trim().Length < 2)
            return new List<UserSearchResultDto>();
        var term = q.Trim();

        var matches = await _app.Users.AsNoTracking()
            .Where(u => u.Id != userId &&
                ((u.DisplayName != null && EF.Functions.Like(u.DisplayName, $"%{term}%"))
                 || (u.Email != null && EF.Functions.Like(u.Email, $"%{term}%"))))
            .OrderBy(u => u.DisplayName)
            .Take(25)
            .ToListAsync(ct);

        var ids = matches.Select(m => m.Id).ToList();
        var rels = await _db.Friendships.AsNoTracking()
            .Where(f => (f.RequesterId == userId && ids.Contains(f.AddresseeId))
                     || (f.AddresseeId == userId && ids.Contains(f.RequesterId)))
            .ToListAsync(ct);

        return matches.Select(m =>
        {
            var rel = rels.FirstOrDefault(f =>
                (f.RequesterId == userId && f.AddresseeId == m.Id)
                || (f.AddresseeId == userId && f.RequesterId == m.Id));
            var status = rel switch
            {
                null => "none",
                { Status: "accepted" } => "friends",
                { RequesterId: var r } when r == userId => "request_sent",
                _ => "request_received",
            };
            return new UserSearchResultDto(m.Id, m.DisplayName, m.Email, status);
        }).ToList();
    }

    [HttpPost("request")]
    public async Task<IActionResult> SendRequest([FromBody] SendFriendRequest req, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(req.AddresseeId))
            return BadRequest(new { message = "AddresseeId is required." });
        if (req.AddresseeId == userId)
            return BadRequest(new { message = "You can't friend yourself." });
        if (!await _app.Users.AsNoTracking().AnyAsync(u => u.Id == req.AddresseeId, ct))
            return NotFound(new { message = "User not found." });

        var existing = await _db.Friendships.FirstOrDefaultAsync(f =>
            (f.RequesterId == userId && f.AddresseeId == req.AddresseeId)
            || (f.RequesterId == req.AddresseeId && f.AddresseeId == userId), ct);

        if (existing is not null)
        {
            if (existing.Status == "accepted") return NoContent();
            // They already asked me — treat my request as an accept.
            if (existing.AddresseeId == userId)
            {
                existing.Status = "accepted";
                existing.RespondedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync(ct);
            }
            return NoContent(); // my own pending request already exists
        }

        _db.Friendships.Add(new Friendship
        {
            RequesterId = userId,
            AddresseeId = req.AddresseeId,
            Status = "pending",
            CreatedAt = DateTime.UtcNow,
        });
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPost("requests/{id:guid}/accept")]
    public async Task<IActionResult> Accept(Guid id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var row = await _db.Friendships.FirstOrDefaultAsync(
            f => f.Id == id && f.AddresseeId == userId && f.Status == "pending", ct);
        if (row is null) return NotFound();
        row.Status = "accepted";
        row.RespondedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPost("requests/{id:guid}/decline")]
    public async Task<IActionResult> Decline(Guid id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        // Either party can drop a pending request (decline incoming / cancel outgoing).
        var row = await _db.Friendships.FirstOrDefaultAsync(
            f => f.Id == id && f.Status == "pending"
                 && (f.AddresseeId == userId || f.RequesterId == userId), ct);
        if (row is null) return NotFound();
        _db.Friendships.Remove(row);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPost("{friendUserId}/remove")]
    public async Task<IActionResult> Remove(string friendUserId, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var row = await _db.Friendships.FirstOrDefaultAsync(f =>
            (f.RequesterId == userId && f.AddresseeId == friendUserId)
            || (f.RequesterId == friendUserId && f.AddresseeId == userId), ct);
        if (row is not null)
        {
            _db.Friendships.Remove(row);
            await _db.SaveChangesAsync(ct);
        }
        return NoContent();
    }
}
