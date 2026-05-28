using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.GroupNoteTake.Domain;
using OrdinaryGeeks.GroupNoteTake.Persistence;
using OrdinaryGeeks.GroupNoteTake.Services;
using OrdinaryGeeks.Shared.Auth;

namespace OrdinaryGeeks.Api.Controllers.GroupNoteTake;

/// <summary>
/// "Surprise quiz tomorrow" heads-up feed per group. Posting an alert is
/// the trigger point where a real push fan-out would happen in prod.
/// </summary>
[ApiController]
[Authorize]
[Route("api/groupnotetake/groups/{groupId:guid}/quiz-alerts")]
public class QuizAlertsController : ControllerBase
{
    private readonly GroupNoteTakeDbContext _db;
    private readonly GroupAccessService _access;

    public QuizAlertsController(GroupNoteTakeDbContext db, GroupAccessService access)
    {
        _db = db;
        _access = access;
    }

    public record QuizAlertDto(
        Guid Id, Guid GroupId, string AuthorId, string AuthorDisplayName,
        string ClassName, string Description, DateTime? ExpectedAt, DateTime CreatedAt);
    public record CreateQuizAlertRequest(string ClassName, string Description, DateTime? ExpectedAt);

    [HttpGet]
    public async Task<IActionResult> List(Guid groupId, CancellationToken ct)
    {
        var uid = User.GetUserId();
        if (!await _access.IsMemberAsync(groupId, uid, ct)) return Forbid();

        var rows = await _db.QuizAlerts.AsNoTracking()
            .Where(a => a.GroupId == groupId)
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new QuizAlertDto(
                a.Id, a.GroupId, a.AuthorId, a.AuthorDisplayName,
                a.ClassName, a.Description, a.ExpectedAt, a.CreatedAt))
            .ToListAsync(ct);

        return Ok(rows);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        Guid groupId, [FromBody] CreateQuizAlertRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.ClassName))
            return BadRequest(new { error = "ClassName is required." });

        var uid = User.GetUserId();
        var mem = await _access.GetMembershipAsync(groupId, uid, ct);
        if (mem is null) return Forbid();

        var alert = new QuizAlert
        {
            GroupId = groupId,
            AuthorId = uid,
            AuthorDisplayName = User.Identity?.Name ?? mem.DisplayName,
            ClassName = req.ClassName.Trim(),
            Description = req.Description ?? string.Empty,
            ExpectedAt = req.ExpectedAt,
        };
        _db.QuizAlerts.Add(alert);
        await _db.SaveChangesAsync(ct);

        // Push fan-out hook: in prod, look up every member's DeviceRegistration
        // rows and call IPushSender per token. Skipped in the MVP - clients
        // poll the feed instead. The pattern to add is documented in
        // architecture doc §3 (IPushSender / FcmPushSender vs LoggingPushSender).

        return Ok(new QuizAlertDto(
            alert.Id, alert.GroupId, alert.AuthorId, alert.AuthorDisplayName,
            alert.ClassName, alert.Description, alert.ExpectedAt, alert.CreatedAt));
    }
}
