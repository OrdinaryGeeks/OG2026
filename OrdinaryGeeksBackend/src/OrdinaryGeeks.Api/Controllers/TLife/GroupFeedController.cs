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
/// Feed: posts + comments + cheers inside one accountability group.
/// All endpoints require the caller to be a member of the group.
/// </summary>
[ApiController]
[Authorize]
[Route("api/tlife/groups/{groupId:guid}")]
public class GroupFeedController : ControllerBase
{
    private readonly TLifeDbContext _db;
    private readonly UserManager<ApplicationUser> _userMgr;

    public GroupFeedController(TLifeDbContext db, UserManager<ApplicationUser> userMgr)
    {
        _db = db;
        _userMgr = userMgr;
    }

    private string Uid => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException();

    // ── Posts ─────────────────────────────────────────────────────────────

    [HttpGet("posts")]
    public async Task<ActionResult<IEnumerable<GroupPostDto>>> ListPosts(Guid groupId,
        [FromQuery] DateTime? before = null,
        [FromQuery] int take = 30)
    {
        if (!await IsMember(groupId, Uid)) return Forbid();
        take = Math.Clamp(take, 1, 100);

        var blockedIds = await BlockedSet(Uid);

        var q = _db.GroupPosts.AsNoTracking()
            .Where(p => p.GroupId == groupId && !p.IsRemoved);
        if (before.HasValue) q = q.Where(p => p.CreatedAt < before.Value);
        if (blockedIds.Count > 0)
            q = q.Where(p => !blockedIds.Contains(p.AuthorId));

        var rows = await q.OrderByDescending(p => p.CreatedAt).Take(take).ToListAsync();
        var postIds = rows.Select(p => p.Id).ToList();
        var myCheers = await _db.GroupPostCheers.AsNoTracking()
            .Where(c => postIds.Contains(c.PostId) && c.UserId == Uid)
            .Select(c => c.PostId)
            .ToListAsync();
        var mine = myCheers.ToHashSet();

        return Ok(rows.Select(p => GroupPostDto.From(p, mine.Contains(p.Id))));
    }

    [HttpGet("posts/{postId:guid}")]
    public async Task<ActionResult<GroupPostDto>> GetPost(Guid groupId, Guid postId)
    {
        if (!await IsMember(groupId, Uid)) return Forbid();
        var p = await _db.GroupPosts.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == postId && x.GroupId == groupId && !x.IsRemoved);
        if (p is null) return NotFound();

        var mine = await _db.GroupPostCheers.AsNoTracking()
            .AnyAsync(c => c.PostId == postId && c.UserId == Uid);
        return Ok(GroupPostDto.From(p, mine));
    }

    [HttpPost("posts")]
    public async Task<ActionResult<GroupPostDto>> CreatePost(Guid groupId,
        [FromBody] CreatePostRequest body)
    {
        if (!await IsMember(groupId, Uid)) return Forbid();
        var name = await ResolveDisplayName(Uid);

        var p = new GroupPost
        {
            GroupId = groupId,
            AuthorId = Uid,
            AuthorDisplayName = name,
            Body = body.Body.Trim(),
            WeightLbs = body.WeightLbs,
            Mood = NormalizeMood(body.Mood),
            EatingTag = NormalizeEating(body.EatingTag),
        };
        _db.GroupPosts.Add(p);

        // Bump group activity so it sorts higher in the discovery list.
        var g = await _db.Groups.FirstOrDefaultAsync(x => x.Id == groupId);
        if (g != null) g.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok(GroupPostDto.From(p, false));
    }

    [HttpDelete("posts/{postId:guid}")]
    public async Task<IActionResult> DeletePost(Guid groupId, Guid postId)
    {
        var p = await _db.GroupPosts.FirstOrDefaultAsync(
            x => x.Id == postId && x.GroupId == groupId);
        if (p is null) return NotFound();

        // Author may delete their own; owner may delete any (moderation).
        var g = await _db.Groups.AsNoTracking().FirstOrDefaultAsync(x => x.Id == groupId);
        if (g is null) return NotFound();
        if (p.AuthorId != Uid && g.OwnerId != Uid) return Forbid();

        // Soft-delete so comment threads survive without dangling.
        p.IsRemoved = true;
        p.Body = string.Empty;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // ── Comments ──────────────────────────────────────────────────────────

    [HttpGet("posts/{postId:guid}/comments")]
    public async Task<ActionResult<IEnumerable<GroupCommentDto>>> ListComments(
        Guid groupId, Guid postId)
    {
        if (!await IsMember(groupId, Uid)) return Forbid();
        var blockedIds = await BlockedSet(Uid);

        var rows = await _db.GroupPostComments.AsNoTracking()
            .Where(c => c.PostId == postId && c.GroupId == groupId && !c.IsRemoved)
            .OrderBy(c => c.CreatedAt)
            .ToListAsync();
        if (blockedIds.Count > 0)
            rows = rows.Where(c => !blockedIds.Contains(c.AuthorId)).ToList();
        return Ok(rows.Select(GroupCommentDto.From));
    }

    [HttpPost("posts/{postId:guid}/comments")]
    public async Task<ActionResult<GroupCommentDto>> AddComment(
        Guid groupId, Guid postId, [FromBody] CreateCommentRequest body)
    {
        if (!await IsMember(groupId, Uid)) return Forbid();
        var post = await _db.GroupPosts
            .FirstOrDefaultAsync(p => p.Id == postId && p.GroupId == groupId && !p.IsRemoved);
        if (post is null) return NotFound();

        var name = await ResolveDisplayName(Uid);
        var c = new GroupPostComment
        {
            PostId = postId,
            GroupId = groupId,
            AuthorId = Uid,
            AuthorDisplayName = name,
            Body = body.Body.Trim(),
        };
        _db.GroupPostComments.Add(c);
        post.CommentCount += 1;

        await _db.SaveChangesAsync();
        return Ok(GroupCommentDto.From(c));
    }

    [HttpDelete("posts/{postId:guid}/comments/{commentId:guid}")]
    public async Task<IActionResult> DeleteComment(Guid groupId, Guid postId, Guid commentId)
    {
        var c = await _db.GroupPostComments
            .FirstOrDefaultAsync(x => x.Id == commentId && x.PostId == postId && x.GroupId == groupId);
        if (c is null) return NotFound();

        var g = await _db.Groups.AsNoTracking().FirstOrDefaultAsync(x => x.Id == groupId);
        if (g is null) return NotFound();
        if (c.AuthorId != Uid && g.OwnerId != Uid) return Forbid();

        c.IsRemoved = true;
        c.Body = string.Empty;

        var post = await _db.GroupPosts.FirstOrDefaultAsync(p => p.Id == postId);
        if (post != null && post.CommentCount > 0) post.CommentCount -= 1;

        await _db.SaveChangesAsync();
        return NoContent();
    }

    // ── Cheers (reactions) ────────────────────────────────────────────────

    [HttpPost("posts/{postId:guid}/cheer")]
    public async Task<IActionResult> Cheer(Guid groupId, Guid postId)
    {
        if (!await IsMember(groupId, Uid)) return Forbid();
        var post = await _db.GroupPosts
            .FirstOrDefaultAsync(p => p.Id == postId && p.GroupId == groupId);
        if (post is null) return NotFound();

        var existing = await _db.GroupPostCheers
            .FirstOrDefaultAsync(c => c.PostId == postId && c.UserId == Uid);
        if (existing != null) return NoContent();

        _db.GroupPostCheers.Add(new GroupPostCheer
        {
            PostId = postId,
            GroupId = groupId,
            UserId = Uid,
        });
        post.CheerCount += 1;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("posts/{postId:guid}/cheer")]
    public async Task<IActionResult> Uncheer(Guid groupId, Guid postId)
    {
        if (!await IsMember(groupId, Uid)) return Forbid();
        var existing = await _db.GroupPostCheers
            .FirstOrDefaultAsync(c => c.PostId == postId && c.UserId == Uid);
        if (existing is null) return NoContent();
        _db.GroupPostCheers.Remove(existing);
        var post = await _db.GroupPosts.FirstOrDefaultAsync(p => p.Id == postId);
        if (post != null && post.CheerCount > 0) post.CheerCount -= 1;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // ── Helpers ───────────────────────────────────────────────────────────

    private Task<bool> IsMember(Guid groupId, string userId) =>
        _db.GroupMemberships.AsNoTracking()
            .AnyAsync(m => m.GroupId == groupId && m.UserId == userId);

    private async Task<HashSet<string>> BlockedSet(string userId)
    {
        // A user shouldn't see authors who blocked them either, so we
        // fetch the union of both directions in one round-trip.
        var pairs = await _db.UserBlocks.AsNoTracking()
            .Where(b => b.BlockerId == userId || b.BlockedId == userId)
            .Select(b => new { b.BlockerId, b.BlockedId })
            .ToListAsync();
        var set = new HashSet<string>();
        foreach (var p in pairs)
        {
            set.Add(p.BlockerId == userId ? p.BlockedId : p.BlockerId);
        }
        return set;
    }

    private async Task<string?> ResolveDisplayName(string userId)
    {
        var u = await _userMgr.FindByIdAsync(userId);
        return u?.DisplayName ?? u?.UserName;
    }

    private static string? NormalizeMood(string? mood)
    {
        if (string.IsNullOrWhiteSpace(mood)) return null;
        mood = mood.Trim().ToLowerInvariant();
        return mood switch
        {
            "great" or "good" or "ok" or "low" or "struggling" => mood,
            _ => null,
        };
    }

    private static string? NormalizeEating(string? tag)
    {
        if (string.IsNullOrWhiteSpace(tag)) return null;
        tag = tag.Trim().ToLowerInvariant();
        return tag switch
        {
            "on-plan" or "off-plan" or "binged" or "fasting" or "macros-hit" => tag,
            _ => null,
        };
    }
}
