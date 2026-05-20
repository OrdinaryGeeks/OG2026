using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.CanvasVoices.Domain;
using OrdinaryGeeks.CanvasVoices.Dtos;
using OrdinaryGeeks.CanvasVoices.Persistence;

namespace OrdinaryGeeks.Api.Controllers.CanvasVoices;

[ApiController]
[Authorize]
[Route("api/canvasvoices/groups")]
[Tags("CanvasVoices · Groups")]
public class GroupsController : ControllerBase
{
    private readonly CanvasVoicesDbContext _db;

    public GroupsController(CanvasVoicesDbContext db) { _db = db; }

    /// <summary>Groups visible to the caller: their memberships plus the
    /// public directory. <c>onlyMine=true</c> drops the public discovery
    /// half — useful when the home screen wants "my groups" alone.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<GroupDto>>> List(
        [FromQuery] bool onlyMine = false,
        CancellationToken ct = default)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        var myMemberships = await _db.GroupMemberships.AsNoTracking()
            .Where(m => m.UserId == userId)
            .ToListAsync(ct);
        var myGroupIds = myMemberships.Select(m => m.GroupId).ToHashSet();

        IQueryable<Group> q = _db.Groups.AsNoTracking();
        q = onlyMine
            ? q.Where(g => myGroupIds.Contains(g.Id))
            : q.Where(g => myGroupIds.Contains(g.Id) || g.Visibility == "public");

        var groups = await q.OrderBy(g => g.Name).ToListAsync(ct);
        var counts = await _db.GroupMemberships.AsNoTracking()
            .Where(m => groups.Select(g => g.Id).Contains(m.GroupId))
            .GroupBy(m => m.GroupId)
            .Select(g => new { GroupId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.GroupId, x => x.Count, ct);

        return groups.Select(g =>
        {
            var role = myMemberships.FirstOrDefault(m => m.GroupId == g.Id)?.Role;
            var includeInvite = role == "admin" || g.OwnerId == userId;
            return g.ToDto(counts.GetValueOrDefault(g.Id), role, includeInvite);
        }).ToList();
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GroupDto>> Get(Guid id, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();
        var g = await _db.Groups.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (g is null) return NotFound();

        var membership = await _db.GroupMemberships.AsNoTracking()
            .FirstOrDefaultAsync(m => m.GroupId == id && m.UserId == userId, ct);
        // Private group bodies aren't readable until membership exists.
        // Public ones are fine to surface so the join-screen can show
        // name+description before the user commits.
        if (membership is null && g.Visibility != "public") return Forbid();
        var count = await _db.GroupMemberships.CountAsync(m => m.GroupId == id, ct);
        var includeInvite = membership?.Role == "admin" || g.OwnerId == userId;
        return g.ToDto(count, membership?.Role, includeInvite);
    }

    [HttpPost]
    public async Task<ActionResult<GroupDto>> Create([FromBody] CreateGroupRequest req, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();
        if (string.IsNullOrWhiteSpace(req.Name))
            return BadRequest(new { message = "Name is required." });
        if (req.Visibility is not ("public" or "private"))
            return BadRequest(new { message = "Visibility must be 'public' or 'private'." });

        var group = new Group
        {
            Name = req.Name.Trim(),
            Description = (req.Description ?? "").Trim(),
            OwnerId = userId,
            Visibility = req.Visibility,
            InviteCode = MintInviteCode(),
            CreatedAt = DateTime.UtcNow,
        };
        _db.Groups.Add(group);
        _db.GroupMemberships.Add(new GroupMembership
        {
            GroupId = group.Id,
            UserId = userId,
            Role = "admin",
            JoinedAt = DateTime.UtcNow,
        });
        await _db.SaveChangesAsync(ct);
        return group.ToDto(1, "admin", includeInvite: true);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<GroupDto>> Update(Guid id, [FromBody] UpdateGroupRequest req, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();
        if (req.Visibility is not ("public" or "private"))
            return BadRequest(new { message = "Visibility must be 'public' or 'private'." });

        var group = await _db.Groups.FirstOrDefaultAsync(g => g.Id == id, ct);
        if (group is null) return NotFound();
        if (!await IsAdmin(id, userId, ct)) return Forbid();

        group.Name = req.Name.Trim();
        group.Description = (req.Description ?? "").Trim();
        group.Visibility = req.Visibility;
        await _db.SaveChangesAsync(ct);
        var count = await _db.GroupMemberships.CountAsync(m => m.GroupId == id, ct);
        return group.ToDto(count, "admin", includeInvite: true);
    }

    /// <summary>Rotates the invite code so any previously-shared link stops
    /// working. Admin-only — losing control of the invite code is a real
    /// vector for a campaign group to get crashed.</summary>
    [HttpPost("{id:guid}/rotate-invite")]
    public async Task<ActionResult<GroupDto>> RotateInvite(Guid id, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();
        var group = await _db.Groups.FirstOrDefaultAsync(g => g.Id == id, ct);
        if (group is null) return NotFound();
        if (!await IsAdmin(id, userId, ct)) return Forbid();
        group.InviteCode = MintInviteCode();
        await _db.SaveChangesAsync(ct);
        var count = await _db.GroupMemberships.CountAsync(m => m.GroupId == id, ct);
        return group.ToDto(count, "admin", includeInvite: true);
    }

    [HttpPost("join")]
    public async Task<ActionResult<GroupDto>> Join([FromBody] JoinGroupRequest req, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();
        if (string.IsNullOrWhiteSpace(req.InviteCode))
            return BadRequest(new { message = "InviteCode is required." });

        var group = await _db.Groups.FirstOrDefaultAsync(g => g.InviteCode == req.InviteCode, ct);
        if (group is null) return NotFound(new { message = "Invite code not recognized." });

        var existing = await _db.GroupMemberships.FirstOrDefaultAsync(
            m => m.GroupId == group.Id && m.UserId == userId, ct);
        if (existing is null)
        {
            _db.GroupMemberships.Add(new GroupMembership
            {
                GroupId = group.Id,
                UserId = userId,
                Role = "member",
                JoinedAt = DateTime.UtcNow,
            });
            await _db.SaveChangesAsync(ct);
        }
        var count = await _db.GroupMemberships.CountAsync(m => m.GroupId == group.Id, ct);
        var role = existing?.Role ?? "member";
        var includeInvite = role == "admin" || group.OwnerId == userId;
        return group.ToDto(count, role, includeInvite);
    }

    /// <summary>Lets a public-group user opt in without needing the invite
    /// code. Private groups still require the code so admins control
    /// membership. Idempotent if already a member.</summary>
    [HttpPost("{id:guid}/join-public")]
    public async Task<ActionResult<GroupDto>> JoinPublic(Guid id, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();
        var group = await _db.Groups.FirstOrDefaultAsync(g => g.Id == id, ct);
        if (group is null) return NotFound();
        if (group.Visibility != "public")
            return BadRequest(new { message = "Group is private. Use invite code." });

        var existing = await _db.GroupMemberships.FirstOrDefaultAsync(
            m => m.GroupId == id && m.UserId == userId, ct);
        if (existing is null)
        {
            _db.GroupMemberships.Add(new GroupMembership
            {
                GroupId = id,
                UserId = userId,
                Role = "member",
                JoinedAt = DateTime.UtcNow,
            });
            await _db.SaveChangesAsync(ct);
        }
        var count = await _db.GroupMemberships.CountAsync(m => m.GroupId == id, ct);
        return group.ToDto(count, existing?.Role ?? "member", includeInvite: false);
    }

    [HttpPost("{id:guid}/leave")]
    public async Task<IActionResult> Leave(Guid id, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();
        var group = await _db.Groups.AsNoTracking().FirstOrDefaultAsync(g => g.Id == id, ct);
        if (group is null) return NotFound();
        // Owner can't leave their own group — they have to transfer or
        // delete it. Stops accidental orphaning of a group's only admin.
        if (group.OwnerId == userId)
            return BadRequest(new { message = "Owner cannot leave their own group. Transfer ownership or delete." });

        var row = await _db.GroupMemberships.FirstOrDefaultAsync(
            m => m.GroupId == id && m.UserId == userId, ct);
        if (row is not null)
        {
            _db.GroupMemberships.Remove(row);
            await _db.SaveChangesAsync(ct);
        }
        return NoContent();
    }

    [HttpGet("{id:guid}/members")]
    public async Task<ActionResult<IEnumerable<MembershipDto>>> Members(Guid id, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();
        var isMember = await _db.GroupMemberships.AnyAsync(
            m => m.GroupId == id && m.UserId == userId, ct);
        if (!isMember) return Forbid();
        var rows = await _db.GroupMemberships.AsNoTracking()
            .Where(m => m.GroupId == id)
            .OrderBy(m => m.Role).ThenBy(m => m.JoinedAt)
            .ToListAsync(ct);
        return rows.Select(r => r.ToDto()).ToList();
    }

    /// <summary>Admin-only role change. Owner-of-group is always admin and
    /// can't be demoted — owner must transfer first if they want out.</summary>
    [HttpPut("{id:guid}/members/{userId}")]
    public async Task<ActionResult<MembershipDto>> UpdateMemberRole(
        Guid id, string userId, [FromBody] string role, CancellationToken ct)
    {
        var callerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(callerId)) return Unauthorized();
        if (role is not ("admin" or "member"))
            return BadRequest(new { message = "Role must be 'admin' or 'member'." });

        var group = await _db.Groups.AsNoTracking().FirstOrDefaultAsync(g => g.Id == id, ct);
        if (group is null) return NotFound();
        if (!await IsAdmin(id, callerId, ct)) return Forbid();
        if (group.OwnerId == userId && role != "admin")
            return BadRequest(new { message = "Owner must remain admin." });

        var row = await _db.GroupMemberships.FirstOrDefaultAsync(
            m => m.GroupId == id && m.UserId == userId, ct);
        if (row is null) return NotFound();
        row.Role = role;
        await _db.SaveChangesAsync(ct);
        return row.ToDto();
    }

    private async Task<bool> IsAdmin(Guid groupId, string userId, CancellationToken ct)
    {
        // Owner is implicitly admin even if the membership row is somehow
        // out of sync — defense-in-depth against a bad seed elsewhere.
        var owner = await _db.Groups.AsNoTracking()
            .Where(g => g.Id == groupId).Select(g => g.OwnerId).FirstOrDefaultAsync(ct);
        if (owner == userId) return true;
        return await _db.GroupMemberships.AsNoTracking()
            .AnyAsync(m => m.GroupId == groupId && m.UserId == userId && m.Role == "admin", ct);
    }

    private static string MintInviteCode()
    {
        // 22-char URL-safe base64 ≈ 128 bits of entropy. Strips padding
        // and `+`/`/` so the code is safe in a URL without escaping.
        var bytes = RandomNumberGenerator.GetBytes(16);
        return Convert.ToBase64String(bytes)
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }
}
