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
/// Comments on a goal update. Anyone who can view the update's goal can read
/// and add comments; an author or the goal owner can remove a comment.
/// </summary>
[ApiController]
[Authorize]
[Route("api/goals/updates/{updateId:guid}/comments")]
[Tags("Goals · Comments")]
public class GoalCommentsController : ControllerBase
{
    private readonly GoalsDbContext _db;
    private readonly AppDbContext _app;

    public GoalCommentsController(GoalsDbContext db, AppDbContext app) { _db = db; _app = app; }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CommentDto>>> List(Guid updateId, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (await ResolveViewableGoalAsync(updateId, userId, ct) is null) return Forbid();

        var rows = await _db.Comments.AsNoTracking()
            .Where(c => c.UpdateId == updateId)
            .OrderBy(c => c.CreatedAt)
            .ToListAsync(ct);
        var users = await GoalsAccess.LookupUsersAsync(_app, rows.Select(r => r.AuthorId), ct);
        return rows.Select(r => r.ToDto(users.GetValueOrDefault(r.AuthorId)?.DisplayName)).ToList();
    }

    [HttpPost]
    public async Task<ActionResult<CommentDto>> Create(
        Guid updateId, [FromBody] CreateCommentRequest req, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (await ResolveViewableGoalAsync(updateId, userId, ct) is null) return Forbid();
        if (string.IsNullOrWhiteSpace(req.Body))
            return BadRequest(new { message = "Body is required." });

        var comment = new GoalComment
        {
            UpdateId = updateId,
            AuthorId = userId,
            Body = req.Body.Trim(),
            CreatedAt = DateTime.UtcNow,
        };
        _db.Comments.Add(comment);
        await _db.SaveChangesAsync(ct);
        var me = await GoalsAccess.LookupUsersAsync(_app, new[] { userId }, ct);
        return comment.ToDto(me.GetValueOrDefault(userId)?.DisplayName);
    }

    [HttpPost("{commentId:guid}/delete")]
    public async Task<IActionResult> Delete(Guid updateId, Guid commentId, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var comment = await _db.Comments.FirstOrDefaultAsync(
            c => c.Id == commentId && c.UpdateId == updateId, ct);
        if (comment is null) return NotFound();

        var ownerId = await _db.Updates.AsNoTracking()
            .Where(u => u.Id == updateId)
            .Join(_db.Goals, u => u.GoalId, g => g.Id, (u, g) => g.OwnerId)
            .FirstOrDefaultAsync(ct);
        if (comment.AuthorId != userId && ownerId != userId) return Forbid();

        _db.Comments.Remove(comment);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>Returns the update's goal if the caller may view it, else null.</summary>
    private async Task<Goal?> ResolveViewableGoalAsync(Guid updateId, string userId, CancellationToken ct)
    {
        var goalId = await _db.Updates.AsNoTracking()
            .Where(u => u.Id == updateId).Select(u => (Guid?)u.GoalId).FirstOrDefaultAsync(ct);
        if (goalId is null) return null;
        var goal = await _db.Goals.AsNoTracking().FirstOrDefaultAsync(g => g.Id == goalId, ct);
        if (goal is null) return null;
        return await GoalsAccess.CanViewGoalAsync(_db, goal, userId, ct) ? goal : null;
    }
}
