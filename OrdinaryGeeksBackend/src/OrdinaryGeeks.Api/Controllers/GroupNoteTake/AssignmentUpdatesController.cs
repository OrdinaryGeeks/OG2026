using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.GroupNoteTake.Domain;
using OrdinaryGeeks.GroupNoteTake.Persistence;
using OrdinaryGeeks.GroupNoteTake.Services;
using OrdinaryGeeks.Shared.Auth;

namespace OrdinaryGeeks.Api.Controllers.GroupNoteTake;

/// <summary>
/// "Heads-up: assignment X changed" feed. Captures due-date moves, scope
/// changes, and free-form "other" updates so absent members catch up.
/// </summary>
[ApiController]
[Authorize]
[Route("api/groupnotetake/groups/{groupId:guid}/assignment-updates")]
public class AssignmentUpdatesController : ControllerBase
{
    private static readonly HashSet<string> AllowedChangeTypes =
        new(StringComparer.OrdinalIgnoreCase) { "due_date", "scope", "other" };

    private readonly GroupNoteTakeDbContext _db;
    private readonly GroupAccessService _access;

    public AssignmentUpdatesController(GroupNoteTakeDbContext db, GroupAccessService access)
    {
        _db = db;
        _access = access;
    }

    public record AssignmentUpdateDto(
        Guid Id, Guid GroupId, string AuthorId, string AuthorDisplayName,
        string ClassName, string AssignmentName, string ChangeType,
        string Description, DateTime? NewDueDate, DateTime CreatedAt);
    public record CreateAssignmentUpdateRequest(
        string ClassName, string AssignmentName, string ChangeType,
        string Description, DateTime? NewDueDate);

    [HttpGet]
    public async Task<IActionResult> List(Guid groupId, CancellationToken ct)
    {
        var uid = User.GetUserId();
        if (!await _access.IsMemberAsync(groupId, uid, ct)) return Forbid();

        var rows = await _db.AssignmentUpdates.AsNoTracking()
            .Where(u => u.GroupId == groupId)
            .OrderByDescending(u => u.CreatedAt)
            .Select(u => new AssignmentUpdateDto(
                u.Id, u.GroupId, u.AuthorId, u.AuthorDisplayName,
                u.ClassName, u.AssignmentName, u.ChangeType,
                u.Description, u.NewDueDate, u.CreatedAt))
            .ToListAsync(ct);

        return Ok(rows);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        Guid groupId, [FromBody] CreateAssignmentUpdateRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.ClassName))
            return BadRequest(new { error = "ClassName is required." });
        if (string.IsNullOrWhiteSpace(req.AssignmentName))
            return BadRequest(new { error = "AssignmentName is required." });

        var changeType = string.IsNullOrWhiteSpace(req.ChangeType) ? "other" : req.ChangeType.ToLowerInvariant();
        if (!AllowedChangeTypes.Contains(changeType))
            return BadRequest(new { error = "ChangeType must be one of: due_date, scope, other." });

        var uid = User.GetUserId();
        var mem = await _access.GetMembershipAsync(groupId, uid, ct);
        if (mem is null) return Forbid();

        var u = new AssignmentUpdate
        {
            GroupId = groupId,
            AuthorId = uid,
            AuthorDisplayName = User.Identity?.Name ?? mem.DisplayName,
            ClassName = req.ClassName.Trim(),
            AssignmentName = req.AssignmentName.Trim(),
            ChangeType = changeType,
            Description = req.Description ?? string.Empty,
            NewDueDate = req.NewDueDate,
        };
        _db.AssignmentUpdates.Add(u);
        await _db.SaveChangesAsync(ct);

        return Ok(new AssignmentUpdateDto(
            u.Id, u.GroupId, u.AuthorId, u.AuthorDisplayName,
            u.ClassName, u.AssignmentName, u.ChangeType,
            u.Description, u.NewDueDate, u.CreatedAt));
    }
}
