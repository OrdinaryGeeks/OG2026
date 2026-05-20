using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Atelier.Domain;
using OrdinaryGeeks.Atelier.Dtos;
using OrdinaryGeeks.Atelier.Persistence;
using OrdinaryGeeks.Atelier.Services;

namespace OrdinaryGeeks.Api.Controllers.Atelier;

/// <summary>
/// Vendor-owner-only management of weekly schedule rules + time-off.
/// Public consumers should call <c>AvailabilityController</c> instead — it
/// composes these rules with bookings + buffers into bookable slots.
///
/// <para>
/// Authorization: every write checks the caller owns the parent vendor.
/// Reads are vendor-owner-only too because raw rules aren't useful for
/// clients (they'd just get cooked slots from availability).
/// </para>
/// </summary>
[ApiController]
[Authorize]
[Route("api/atelier/vendors/{vendorId:guid}/schedule")]
[Tags("Atelier · Vendor schedule")]
public class VendorScheduleController : ControllerBase
{
    private readonly AtelierDbContext _db;
    private readonly CurrentUserAccessor _user;

    public VendorScheduleController(AtelierDbContext db, CurrentUserAccessor user)
    {
        _db = db;
        _user = user;
    }

    // ─── Weekly schedule rules ──────────────────────────────────────────

    [HttpGet("rules")]
    public async Task<ActionResult<IEnumerable<ScheduleRuleDto>>> ListRules(
        Guid vendorId, CancellationToken ct)
    {
        var ownerCheck = await RequireOwnerAsync(vendorId, ct);
        if (ownerCheck is not null) return ownerCheck;

        var rules = await _db.VendorScheduleRules.AsNoTracking()
            .Where(r => r.VendorId == vendorId)
            .OrderBy(r => r.DayOfWeek).ThenBy(r => r.StartMinute)
            .ToListAsync(ct);
        return rules.Select(r => new ScheduleRuleDto(
            r.Id, r.DayOfWeek, r.StartMinute, r.EndMinute, r.SlotMinutes)).ToList();
    }

    [HttpPost("rules")]
    public async Task<ActionResult<ScheduleRuleDto>> CreateRule(
        Guid vendorId,
        [FromBody] UpsertScheduleRuleRequest req,
        CancellationToken ct)
    {
        var ownerCheck = await RequireOwnerAsync(vendorId, ct);
        if (ownerCheck is not null) return ownerCheck;
        var validationError = ValidateRule(req);
        if (validationError is not null) return validationError;

        var rule = new VendorScheduleRule
        {
            VendorId = vendorId,
            DayOfWeek = (byte)req.DayOfWeek,
            StartMinute = (short)req.StartMinute,
            EndMinute = (short)req.EndMinute,
            SlotMinutes = (short)req.SlotMinutes,
        };
        _db.VendorScheduleRules.Add(rule);
        await _db.SaveChangesAsync(ct);
        return new ScheduleRuleDto(rule.Id, rule.DayOfWeek, rule.StartMinute, rule.EndMinute, rule.SlotMinutes);
    }

    [HttpPut("rules/{ruleId:guid}")]
    public async Task<ActionResult<ScheduleRuleDto>> UpdateRule(
        Guid vendorId,
        Guid ruleId,
        [FromBody] UpsertScheduleRuleRequest req,
        CancellationToken ct)
    {
        var ownerCheck = await RequireOwnerAsync(vendorId, ct);
        if (ownerCheck is not null) return ownerCheck;
        var validationError = ValidateRule(req);
        if (validationError is not null) return validationError;

        var rule = await _db.VendorScheduleRules
            .FirstOrDefaultAsync(r => r.Id == ruleId && r.VendorId == vendorId, ct);
        if (rule is null) return NotFound();

        rule.DayOfWeek = (byte)req.DayOfWeek;
        rule.StartMinute = (short)req.StartMinute;
        rule.EndMinute = (short)req.EndMinute;
        rule.SlotMinutes = (short)req.SlotMinutes;
        await _db.SaveChangesAsync(ct);
        return new ScheduleRuleDto(rule.Id, rule.DayOfWeek, rule.StartMinute, rule.EndMinute, rule.SlotMinutes);
    }

    [HttpDelete("rules/{ruleId:guid}")]
    public async Task<IActionResult> DeleteRule(Guid vendorId, Guid ruleId, CancellationToken ct)
    {
        var ownerCheck = await RequireOwnerAsync(vendorId, ct);
        if (ownerCheck is not null) return ownerCheck;

        var rule = await _db.VendorScheduleRules
            .FirstOrDefaultAsync(r => r.Id == ruleId && r.VendorId == vendorId, ct);
        if (rule is null) return NotFound();
        _db.VendorScheduleRules.Remove(rule);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    // ─── Time off ───────────────────────────────────────────────────────

    [HttpGet("timeoff")]
    public async Task<ActionResult<IEnumerable<TimeOffDto>>> ListTimeOff(
        Guid vendorId,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        CancellationToken ct = default)
    {
        var ownerCheck = await RequireOwnerAsync(vendorId, ct);
        if (ownerCheck is not null) return ownerCheck;

        IQueryable<VendorTimeOff> q = _db.VendorTimeOff.AsNoTracking()
            .Where(t => t.VendorId == vendorId);
        if (from is { } f) q = q.Where(t => t.EndsAt > f);
        if (to is { } u) q = q.Where(t => t.StartsAt < u);

        var rows = await q.OrderBy(t => t.StartsAt).ToListAsync(ct);
        return rows.Select(t => new TimeOffDto(t.Id, t.StartsAt, t.EndsAt, t.Reason)).ToList();
    }

    [HttpPost("timeoff")]
    public async Task<ActionResult<TimeOffDto>> CreateTimeOff(
        Guid vendorId,
        [FromBody] CreateTimeOffRequest req,
        CancellationToken ct)
    {
        var ownerCheck = await RequireOwnerAsync(vendorId, ct);
        if (ownerCheck is not null) return ownerCheck;
        if (req.EndsAt <= req.StartsAt)
            return BadRequest(new { message = "EndsAt must be after StartsAt." });

        var t = new VendorTimeOff
        {
            VendorId = vendorId,
            StartsAt = DateTime.SpecifyKind(req.StartsAt, DateTimeKind.Utc),
            EndsAt = DateTime.SpecifyKind(req.EndsAt, DateTimeKind.Utc),
            Reason = req.Reason,
        };
        _db.VendorTimeOff.Add(t);
        await _db.SaveChangesAsync(ct);
        return new TimeOffDto(t.Id, t.StartsAt, t.EndsAt, t.Reason);
    }

    [HttpDelete("timeoff/{timeOffId:guid}")]
    public async Task<IActionResult> DeleteTimeOff(
        Guid vendorId, Guid timeOffId, CancellationToken ct)
    {
        var ownerCheck = await RequireOwnerAsync(vendorId, ct);
        if (ownerCheck is not null) return ownerCheck;

        var t = await _db.VendorTimeOff
            .FirstOrDefaultAsync(x => x.Id == timeOffId && x.VendorId == vendorId, ct);
        if (t is null) return NotFound();
        _db.VendorTimeOff.Remove(t);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    // ─── Helpers ────────────────────────────────────────────────────────

    /// <summary>
    /// Verifies the caller is authenticated AND owns the parent vendor.
    /// Returns null on success; an <see cref="ActionResult"/> describing the
    /// failure otherwise. Pattern: <c>var err = await RequireOwnerAsync(...);
    /// if (err is not null) return err;</c>
    /// </summary>
    private async Task<ActionResult?> RequireOwnerAsync(Guid vendorId, CancellationToken ct)
    {
        if (!_user.TryGetUserId(out var userId)) return Unauthorized();
        var ownerId = await _db.Vendors.AsNoTracking()
            .Where(v => v.Id == vendorId)
            .Select(v => v.OwnerId)
            .FirstOrDefaultAsync(ct);
        if (ownerId is null) return NotFound(new { message = "Vendor not found." });
        if (ownerId != userId) return Forbid();
        return null;
    }

    private ActionResult? ValidateRule(UpsertScheduleRuleRequest req)
    {
        if (req.DayOfWeek is < 0 or > 6)
            return BadRequest(new { message = "DayOfWeek must be 0-6 (Sun-Sat)." });
        if (req.StartMinute < 0 || req.EndMinute > 24 * 60)
            return BadRequest(new { message = "Start/end minutes must be 0..1440." });
        if (req.EndMinute <= req.StartMinute)
            return BadRequest(new { message = "EndMinute must be after StartMinute." });
        if (req.SlotMinutes <= 0 || req.SlotMinutes > 24 * 60)
            return BadRequest(new { message = "SlotMinutes must be positive and ≤ 1440." });
        return null;
    }
}
