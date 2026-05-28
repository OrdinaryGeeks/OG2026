using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.GroupNoteTake.Domain;
using OrdinaryGeeks.GroupNoteTake.Persistence;
using OrdinaryGeeks.GroupNoteTake.Services;
using OrdinaryGeeks.Shared.Auth;

namespace OrdinaryGeeks.Api.Controllers.GroupNoteTake;

[ApiController]
[Authorize]
[Route("api/groupnotetake/groups/{groupId:guid}/questions")]
public class QuestionsController : ControllerBase
{
    private readonly GroupNoteTakeDbContext _db;
    private readonly GroupAccessService _access;

    public QuestionsController(GroupNoteTakeDbContext db, GroupAccessService access)
    {
        _db = db;
        _access = access;
    }

    public record QuestionDto(
        Guid Id, Guid GroupId, string AuthorId, string AuthorDisplayName,
        string? ClassName, string Body, DateTime CreatedAt, int ReplyCount);
    public record ReplyDto(
        Guid Id, Guid QuestionId, string AuthorId, string AuthorDisplayName,
        string Body, DateTime CreatedAt);
    public record CreateQuestionRequest(string? ClassName, string Body);
    public record CreateReplyRequest(string Body);

    [HttpGet]
    public async Task<IActionResult> List(Guid groupId, CancellationToken ct)
    {
        var uid = User.GetUserId();
        if (!await _access.IsMemberAsync(groupId, uid, ct)) return Forbid();

        var rows = await _db.Questions.AsNoTracking()
            .Where(q => q.GroupId == groupId)
            .OrderByDescending(q => q.CreatedAt)
            .ToListAsync(ct);
        var ids = rows.Select(r => r.Id).ToList();
        var counts = await _db.QuestionReplies.AsNoTracking()
            .Where(r => ids.Contains(r.QuestionId))
            .GroupBy(r => r.QuestionId)
            .Select(g => new { QuestionId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.QuestionId, x => x.Count, ct);

        return Ok(rows.Select(q => new QuestionDto(
            q.Id, q.GroupId, q.AuthorId, q.AuthorDisplayName,
            q.ClassName, q.Body, q.CreatedAt, counts.GetValueOrDefault(q.Id, 0))));
    }

    [HttpGet("{questionId:guid}/replies")]
    public async Task<IActionResult> Replies(Guid groupId, Guid questionId, CancellationToken ct)
    {
        var uid = User.GetUserId();
        if (!await _access.IsMemberAsync(groupId, uid, ct)) return Forbid();

        var qExists = await _db.Questions
            .AnyAsync(q => q.Id == questionId && q.GroupId == groupId, ct);
        if (!qExists) return NotFound();

        var replies = await _db.QuestionReplies.AsNoTracking()
            .Where(r => r.QuestionId == questionId)
            .OrderBy(r => r.CreatedAt)
            .Select(r => new ReplyDto(
                r.Id, r.QuestionId, r.AuthorId, r.AuthorDisplayName, r.Body, r.CreatedAt))
            .ToListAsync(ct);

        return Ok(replies);
    }

    [HttpPost]
    public async Task<IActionResult> Ask(
        Guid groupId, [FromBody] CreateQuestionRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Body))
            return BadRequest(new { error = "Body is required." });

        var uid = User.GetUserId();
        var mem = await _access.GetMembershipAsync(groupId, uid, ct);
        if (mem is null) return Forbid();

        var q = new Question
        {
            GroupId = groupId,
            AuthorId = uid,
            AuthorDisplayName = User.Identity?.Name ?? mem.DisplayName,
            ClassName = string.IsNullOrWhiteSpace(req.ClassName) ? null : req.ClassName!.Trim(),
            Body = req.Body.Trim(),
        };
        _db.Questions.Add(q);
        await _db.SaveChangesAsync(ct);

        return Ok(new QuestionDto(
            q.Id, q.GroupId, q.AuthorId, q.AuthorDisplayName,
            q.ClassName, q.Body, q.CreatedAt, 0));
    }

    [HttpPost("{questionId:guid}/replies")]
    public async Task<IActionResult> Reply(
        Guid groupId, Guid questionId, [FromBody] CreateReplyRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Body))
            return BadRequest(new { error = "Body is required." });

        var uid = User.GetUserId();
        var mem = await _access.GetMembershipAsync(groupId, uid, ct);
        if (mem is null) return Forbid();

        var qExists = await _db.Questions
            .AnyAsync(q => q.Id == questionId && q.GroupId == groupId, ct);
        if (!qExists) return NotFound();

        var reply = new QuestionReply
        {
            QuestionId = questionId,
            AuthorId = uid,
            AuthorDisplayName = User.Identity?.Name ?? mem.DisplayName,
            Body = req.Body.Trim(),
        };
        _db.QuestionReplies.Add(reply);
        await _db.SaveChangesAsync(ct);

        return Ok(new ReplyDto(
            reply.Id, reply.QuestionId, reply.AuthorId, reply.AuthorDisplayName,
            reply.Body, reply.CreatedAt));
    }
}
