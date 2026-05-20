using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Shared.Identity;
using OrdinaryGeeks.TLife.Domain;
using OrdinaryGeeks.TLife.Dtos;
using OrdinaryGeeks.TLife.Persistence;

namespace OrdinaryGeeks.Api.Controllers.TLife;

/// <summary>
/// Accountability groups — discovery, creation, membership, join requests.
/// Posts/chat live on their own controllers under <c>/{id}/feed</c> and
/// <c>/{id}/chat</c> to keep this file focused.
/// </summary>
[ApiController]
[Authorize]
[Route("api/tlife/groups")]
public class GroupsController : ControllerBase
{
    private readonly TLifeDbContext _db;
    private readonly UserManager<ApplicationUser> _userMgr;

    public GroupsController(TLifeDbContext db, UserManager<ApplicationUser> userMgr)
    {
        _db = db;
        _userMgr = userMgr;
    }

    private string Uid => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException();

    // ── Discovery ─────────────────────────────────────────────────────────

    [HttpGet]
    public async Task<ActionResult<IEnumerable<GroupSummaryDto>>> Search(
        [FromQuery] string? q = null,
        [FromQuery] string? focus = null,
        [FromQuery] bool mine = false,
        [FromQuery] int take = 50)
    {
        take = Math.Clamp(take, 1, 200);

        // Pull membership info for the caller once so we can annotate
        // each row's MyRole without N+1 lookups.
        var myMemberships = await _db.GroupMemberships.AsNoTracking()
            .Where(m => m.UserId == Uid)
            .Select(m => new { m.GroupId, m.Role })
            .ToListAsync();
        var roleByGroup = myMemberships.ToDictionary(m => m.GroupId, m => m.Role);

        var query = _db.Groups.AsNoTracking().AsQueryable();

        if (mine)
        {
            var myIds = myMemberships.Select(m => m.GroupId).ToHashSet();
            query = query.Where(g => myIds.Contains(g.Id));
        }
        else
        {
            // Non-members can only see open + request groups; secret groups
            // are hidden unless the caller is already a member.
            query = query.Where(g => g.Privacy != "secret"
                || _db.GroupMemberships.Any(m => m.GroupId == g.Id && m.UserId == Uid));
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var like = $"%{q.Trim()}%";
            query = query.Where(g => EF.Functions.Like(g.Name, like)
                || EF.Functions.Like(g.Description, like));
        }

        if (!string.IsNullOrWhiteSpace(focus))
            query = query.Where(g => g.Focus == focus);

        var rows = await query
            .OrderByDescending(g => g.UpdatedAt)
            .Take(take)
            .ToListAsync();

        return Ok(rows.Select(g =>
            GroupSummaryDto.From(g, roleByGroup.TryGetValue(g.Id, out var r) ? r : null)));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GroupDetailDto>> GetById(Guid id)
    {
        var g = await _db.Groups.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);
        if (g is null) return NotFound();

        var myRole = await _db.GroupMemberships.AsNoTracking()
            .Where(m => m.GroupId == id && m.UserId == Uid)
            .Select(m => m.Role)
            .FirstOrDefaultAsync();

        // Secret groups are 404-not-403 to non-members so existence isn't leaked.
        if (g.Privacy == "secret" && myRole is null) return NotFound();

        int? pendingCount = null;
        if (myRole == "owner" || myRole == "moderator")
        {
            pendingCount = await _db.GroupJoinRequests
                .CountAsync(r => r.GroupId == id && r.Status == "pending");
        }

        return Ok(GroupDetailDto.From(g, myRole, pendingCount));
    }

    [HttpPost]
    public async Task<ActionResult<GroupDetailDto>> Create(
        [FromBody] CreateGroupRequest body)
    {
        if (!IsValidPrivacy(body.Privacy))
            return BadRequest(new { error = "privacy must be 'open' | 'request' | 'secret'" });

        var displayName = await ResolveDisplayName(Uid);
        var g = new AccountabilityGroup
        {
            Name = body.Name.Trim(),
            Description = (body.Description ?? "").Trim(),
            Privacy = body.Privacy,
            Focus = (body.Focus ?? "").Trim(),
            OwnerId = Uid,
            MemberCount = 1,
        };
        _db.Groups.Add(g);
        _db.GroupMemberships.Add(new GroupMembership
        {
            GroupId = g.Id,
            UserId = Uid,
            Role = "owner",
            DisplayName = displayName,
        });
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = g.Id },
            GroupDetailDto.From(g, "owner", 0));
    }

    [HttpPatch("{id:guid}")]
    public async Task<ActionResult<GroupDetailDto>> Update(Guid id,
        [FromBody] UpdateGroupRequest body)
    {
        var g = await _db.Groups.FirstOrDefaultAsync(x => x.Id == id);
        if (g is null) return NotFound();
        if (g.OwnerId != Uid) return Forbid();

        if (!string.IsNullOrWhiteSpace(body.Name)) g.Name = body.Name.Trim();
        if (body.Description != null) g.Description = body.Description.Trim();
        if (!string.IsNullOrWhiteSpace(body.Privacy))
        {
            if (!IsValidPrivacy(body.Privacy)) return BadRequest();
            g.Privacy = body.Privacy;
        }
        if (body.Focus != null) g.Focus = body.Focus.Trim();
        g.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok(GroupDetailDto.From(g, "owner", null));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var g = await _db.Groups.FirstOrDefaultAsync(x => x.Id == id);
        if (g is null) return NotFound();
        if (g.OwnerId != Uid) return Forbid();

        _db.Groups.Remove(g);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // ── Memberships ───────────────────────────────────────────────────────

    [HttpGet("{id:guid}/members")]
    public async Task<ActionResult<IEnumerable<GroupMemberDto>>> Members(Guid id)
    {
        var isMember = await _db.GroupMemberships.AsNoTracking()
            .AnyAsync(m => m.GroupId == id && m.UserId == Uid);
        if (!isMember) return Forbid();

        var rows = await _db.GroupMemberships.AsNoTracking()
            .Where(m => m.GroupId == id)
            .OrderBy(m => m.Role == "owner" ? 0 : m.Role == "moderator" ? 1 : 2)
            .ThenBy(m => m.JoinedAt)
            .ToListAsync();
        return Ok(rows.Select(GroupMemberDto.From));
    }

    /// <summary>
    /// Join an open group, or open a join request on a request-only group.
    /// Returns the membership row (open) or the join-request row (request).
    /// Secret groups can't be joined this way — owners send invites via a
    /// future endpoint.
    /// </summary>
    [HttpPost("{id:guid}/join")]
    public async Task<IActionResult> Join(Guid id, [FromBody] JoinGroupRequest? body)
    {
        var g = await _db.Groups.FirstOrDefaultAsync(x => x.Id == id);
        if (g is null) return NotFound();

        var existing = await _db.GroupMemberships
            .FirstOrDefaultAsync(m => m.GroupId == id && m.UserId == Uid);
        if (existing != null)
            return Ok(GroupMemberDto.From(existing));

        var displayName = await ResolveDisplayName(Uid);

        if (g.Privacy == "open")
        {
            var m = new GroupMembership
            {
                GroupId = id,
                UserId = Uid,
                Role = "member",
                DisplayName = displayName,
            };
            _db.GroupMemberships.Add(m);
            g.MemberCount += 1;
            g.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            // The client calls hub.invoke("JoinGroup", groupId) after this
            // returns so the SignalR-side membership matches; we can't
            // subscribe from the controller because the connection id
            // isn't known here.
            return Ok(GroupMemberDto.From(m));
        }

        if (g.Privacy == "request")
        {
            // Don't allow two pending requests for the same user.
            var pending = await _db.GroupJoinRequests
                .FirstOrDefaultAsync(r => r.GroupId == id && r.UserId == Uid && r.Status == "pending");
            if (pending != null) return Ok(GroupJoinRequestDto.From(pending));

            var r = new GroupJoinRequest
            {
                GroupId = id,
                UserId = Uid,
                Message = body?.Message,
            };
            _db.GroupJoinRequests.Add(r);
            await _db.SaveChangesAsync();
            return Accepted(GroupJoinRequestDto.From(r));
        }

        // Secret group — pretend the group doesn't exist.
        return NotFound();
    }

    [HttpPost("{id:guid}/leave")]
    public async Task<IActionResult> Leave(Guid id)
    {
        var m = await _db.GroupMemberships
            .FirstOrDefaultAsync(x => x.GroupId == id && x.UserId == Uid);
        if (m is null) return NotFound();
        if (m.Role == "owner")
            return BadRequest(new { error = "Owner must transfer ownership or delete the group instead of leaving." });

        _db.GroupMemberships.Remove(m);
        var g = await _db.Groups.FirstOrDefaultAsync(x => x.Id == id);
        if (g != null && g.MemberCount > 0) g.MemberCount -= 1;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:guid}/members/{userId}")]
    public async Task<IActionResult> RemoveMember(Guid id, string userId)
    {
        var g = await _db.Groups.FirstOrDefaultAsync(x => x.Id == id);
        if (g is null) return NotFound();
        if (g.OwnerId != Uid) return Forbid();
        if (userId == g.OwnerId)
            return BadRequest(new { error = "Cannot remove the owner." });

        var m = await _db.GroupMemberships
            .FirstOrDefaultAsync(x => x.GroupId == id && x.UserId == userId);
        if (m is null) return NotFound();

        _db.GroupMemberships.Remove(m);
        if (g.MemberCount > 0) g.MemberCount -= 1;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // ── Join requests (owner-only review) ─────────────────────────────────

    [HttpGet("{id:guid}/requests")]
    public async Task<ActionResult<IEnumerable<GroupJoinRequestDto>>> ListRequests(Guid id)
    {
        var g = await _db.Groups.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (g is null) return NotFound();
        if (g.OwnerId != Uid) return Forbid();

        var rows = await _db.GroupJoinRequests.AsNoTracking()
            .Where(r => r.GroupId == id && r.Status == "pending")
            .OrderBy(r => r.RequestedAt)
            .ToListAsync();
        return Ok(rows.Select(GroupJoinRequestDto.From));
    }

    [HttpPost("{id:guid}/requests/{requestId:guid}/decision")]
    public async Task<IActionResult> Decide(Guid id, Guid requestId,
        [FromBody] DecideJoinRequest body)
    {
        var g = await _db.Groups.FirstOrDefaultAsync(x => x.Id == id);
        if (g is null) return NotFound();
        if (g.OwnerId != Uid) return Forbid();

        var r = await _db.GroupJoinRequests
            .FirstOrDefaultAsync(x => x.Id == requestId && x.GroupId == id);
        if (r is null) return NotFound();
        if (r.Status != "pending")
            return BadRequest(new { error = "Already decided." });

        if (body.Decision == "approve")
        {
            r.Status = "approved";
            var displayName = await ResolveDisplayName(r.UserId);
            _db.GroupMemberships.Add(new GroupMembership
            {
                GroupId = id,
                UserId = r.UserId,
                Role = "member",
                DisplayName = displayName,
            });
            g.MemberCount += 1;
        }
        else if (body.Decision == "deny")
        {
            r.Status = "denied";
        }
        else
        {
            return BadRequest(new { error = "Decision must be 'approve' or 'deny'." });
        }

        r.DecidedAt = DateTime.UtcNow;
        r.DecidedByUserId = Uid;
        g.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return NoContent();
    }

    // ── Helpers ───────────────────────────────────────────────────────────

    private async Task<string?> ResolveDisplayName(string userId)
    {
        var u = await _userMgr.FindByIdAsync(userId);
        return u?.DisplayName ?? u?.UserName;
    }

    private static bool IsValidPrivacy(string p) =>
        p == "open" || p == "request" || p == "secret";
}
