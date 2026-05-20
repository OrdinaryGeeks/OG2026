using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Shared.Identity;
using OrdinaryGeeks.TLife.Domain;
using OrdinaryGeeks.TLife.Dtos;
using OrdinaryGeeks.TLife.Hubs;
using OrdinaryGeeks.TLife.Persistence;

namespace OrdinaryGeeks.Api.Controllers.TLife;

/// <summary>
/// REST endpoints for the group chat room: message history (used on
/// scroll-back) and a "send" endpoint that lets non-SignalR clients
/// (e.g. mid-reconnect) still send a message. Live delivery goes through
/// <see cref="GroupChatHub"/>; this controller mirrors the persistence
/// path so both produce identical rows.
/// </summary>
[ApiController]
[Authorize]
[Route("api/tlife/groups/{groupId:guid}/chat")]
public class GroupChatController : ControllerBase
{
    private readonly TLifeDbContext _db;
    private readonly UserManager<ApplicationUser> _userMgr;
    private readonly IHubContext<GroupChatHub> _hub;

    public GroupChatController(
        TLifeDbContext db,
        UserManager<ApplicationUser> userMgr,
        IHubContext<GroupChatHub> hub)
    {
        _db = db;
        _userMgr = userMgr;
        _hub = hub;
    }

    private string Uid => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException();

    [HttpGet]
    public async Task<ActionResult<IEnumerable<GroupChatMessageDto>>> History(
        Guid groupId,
        [FromQuery] DateTime? before = null,
        [FromQuery] int take = 50)
    {
        if (!await IsMember(groupId, Uid)) return Forbid();
        take = Math.Clamp(take, 1, 200);

        var blocked = await BlockedSet(Uid);

        var q = _db.GroupChatMessages.AsNoTracking()
            .Where(m => m.GroupId == groupId && !m.IsRemoved);
        if (before.HasValue) q = q.Where(m => m.SentAt < before.Value);
        if (blocked.Count > 0) q = q.Where(m => !blocked.Contains(m.AuthorId));

        var rows = await q
            .OrderByDescending(m => m.SentAt)
            .Take(take)
            .ToListAsync();

        // Return oldest-first so the client can append without reversing.
        rows.Reverse();
        return Ok(rows.Select(GroupChatMessageDto.From));
    }

    [HttpPost]
    public async Task<ActionResult<GroupChatMessageDto>> Send(
        Guid groupId, [FromBody] SendChatRequest body)
    {
        if (!await IsMember(groupId, Uid)) return Forbid();

        var trimmed = (body.Body ?? "").Trim();
        if (trimmed.Length == 0) return BadRequest(new { error = "Empty body." });

        var user = await _userMgr.FindByIdAsync(Uid);
        var msg = new GroupChatMessage
        {
            GroupId = groupId,
            AuthorId = Uid,
            AuthorDisplayName = user?.DisplayName ?? user?.UserName,
            Body = trimmed,
        };
        _db.GroupChatMessages.Add(msg);
        await _db.SaveChangesAsync();

        // Fan out to live subscribers. Best-effort — the persisted row is
        // the source of truth for clients that reconnect afterwards.
        await _hub.Clients.Group(GroupChatHub.GroupChannel(groupId))
            .SendAsync("OnMessage", GroupChatMessageDto.From(msg));

        return Ok(GroupChatMessageDto.From(msg));
    }

    [HttpDelete("{messageId:guid}")]
    public async Task<IActionResult> Delete(Guid groupId, Guid messageId)
    {
        var m = await _db.GroupChatMessages
            .FirstOrDefaultAsync(x => x.Id == messageId && x.GroupId == groupId);
        if (m is null) return NotFound();

        var g = await _db.Groups.AsNoTracking().FirstOrDefaultAsync(x => x.Id == groupId);
        if (g is null) return NotFound();
        if (m.AuthorId != Uid && g.OwnerId != Uid) return Forbid();

        m.IsRemoved = true;
        m.Body = string.Empty;
        await _db.SaveChangesAsync();

        await _hub.Clients.Group(GroupChatHub.GroupChannel(groupId))
            .SendAsync("OnMessageDeleted", new { messageId, groupId });
        return NoContent();
    }

    // ── Helpers ───────────────────────────────────────────────────────────

    private Task<bool> IsMember(Guid groupId, string userId) =>
        _db.GroupMemberships.AsNoTracking()
            .AnyAsync(m => m.GroupId == groupId && m.UserId == userId);

    private async Task<HashSet<string>> BlockedSet(string userId)
    {
        var pairs = await _db.UserBlocks.AsNoTracking()
            .Where(b => b.BlockerId == userId || b.BlockedId == userId)
            .Select(b => new { b.BlockerId, b.BlockedId })
            .ToListAsync();
        var set = new HashSet<string>();
        foreach (var p in pairs)
            set.Add(p.BlockerId == userId ? p.BlockedId : p.BlockerId);
        return set;
    }
}
