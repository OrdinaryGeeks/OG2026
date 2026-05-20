using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Atelier.Domain;
using OrdinaryGeeks.Atelier.Dtos;
using OrdinaryGeeks.Atelier.Persistence;
using OrdinaryGeeks.Atelier.Services;

namespace OrdinaryGeeks.Api.Controllers.Atelier;

/// <summary>
/// Client → vendor "follow" requests. A client creates a Subscription against
/// a vendor; if the vendor's <see cref="Vendor.RequiresApproval"/> is true the
/// row sits at <c>status="pending"</c> until the vendor decides; otherwise it's
/// auto-approved on insert.
///
/// <para>
/// Visibility rules: clients see only their own subscriptions; vendor owners
/// see subscriptions targeting any vendor they own.
/// </para>
/// </summary>
[ApiController]
[Authorize]
[Route("api/atelier/subscriptions")]
[Tags("Atelier · Subscriptions")]
public class SubscriptionsController : ControllerBase
{
    private readonly AtelierDbContext _db;
    private readonly CurrentUserAccessor _user;

    public SubscriptionsController(AtelierDbContext db, CurrentUserAccessor user)
    {
        _db = db;
        _user = user;
    }

    /// <summary>Lists subscriptions visible to the caller. role=client filters to
    /// rows owned by the caller; role=vendor filters to rows targeting any of
    /// the caller's vendors.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<SubscriptionDto>>> List(
        [FromQuery] string role = "client",
        [FromQuery] string? status = null,
        CancellationToken ct = default)
    {
        if (!_user.TryGetUserId(out var userId)) return Unauthorized();

        IQueryable<Subscription> q = _db.Subscriptions.AsNoTracking();

        if (role == "vendor")
        {
            var ownedVendorIds = await _db.Vendors.AsNoTracking()
                .Where(v => v.OwnerId == userId)
                .Select(v => v.Id)
                .ToListAsync(ct);
            q = q.Where(s => ownedVendorIds.Contains(s.VendorId));
        }
        else
        {
            // Default to the caller's own subscriptions to avoid accidental
            // data exposure if the role param is omitted or unknown.
            q = q.Where(s => s.ClientId == userId);
        }

        if (!string.IsNullOrEmpty(status)) q = q.Where(s => s.Status == status);

        var rows = await q.OrderByDescending(s => s.CreatedAt).ToListAsync(ct);
        return rows.Select(s => s.ToDto()).ToList();
    }

    /// <summary>Creates a pending or approved subscription depending on the
    /// vendor's <c>RequiresApproval</c> flag. Idempotent on duplicate via the
    /// unique index <c>(ClientId, VendorId)</c> — re-posting returns the
    /// existing row rather than 409.</summary>
    [HttpPost]
    public async Task<ActionResult<SubscriptionDto>> Create(
        [FromBody] CreateSubscriptionRequest req,
        CancellationToken ct)
    {
        if (!_user.TryGetUserId(out var userId)) return Unauthorized();

        var vendor = await _db.Vendors.AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == req.VendorId, ct);
        if (vendor is null) return NotFound(new { message = "Vendor not found." });

        // Idempotent: surface the existing row instead of erroring on the
        // (ClientId, VendorId) unique index. Avoids forcing the client to
        // implement a "check then create" dance.
        var existing = await _db.Subscriptions
            .FirstOrDefaultAsync(s => s.ClientId == userId && s.VendorId == req.VendorId, ct);
        if (existing is not null) return existing.ToDto();

        var sub = new Subscription
        {
            ClientId = userId,
            VendorId = req.VendorId,
            Status = vendor.RequiresApproval ? "pending" : "approved",
            CreatedAt = DateTime.UtcNow,
            DecidedAt = vendor.RequiresApproval ? null : DateTime.UtcNow,
        };
        _db.Subscriptions.Add(sub);
        await _db.SaveChangesAsync(ct);
        return sub.ToDto();
    }

    /// <summary>Vendor decides on a pending subscription. Only the vendor owner
    /// can call this; clients trying to self-approve get 403.</summary>
    [HttpPost("{id:guid}/decide")]
    public async Task<ActionResult<SubscriptionDto>> Decide(
        Guid id,
        [FromBody] DecideSubscriptionRequest req,
        CancellationToken ct)
    {
        if (!_user.TryGetUserId(out var userId)) return Unauthorized();
        if (req.Decision is not ("approve" or "decline"))
            return BadRequest(new { message = "Decision must be 'approve' or 'decline'." });

        var sub = await _db.Subscriptions
            .Include(s => s.Vendor)
            .FirstOrDefaultAsync(s => s.Id == id, ct);
        if (sub is null) return NotFound();
        if (sub.Vendor!.OwnerId != userId) return Forbid();
        if (sub.Status != "pending")
            return Conflict(new { message = $"Subscription already {sub.Status}." });

        sub.Status = req.Decision == "approve" ? "approved" : "declined";
        sub.DecidedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return sub.ToDto();
    }

    /// <summary>Client cancels their own subscription. Vendor owners cannot
    /// delete subscriptions through this endpoint (use Decide=decline).</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        if (!_user.TryGetUserId(out var userId)) return Unauthorized();
        var sub = await _db.Subscriptions.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (sub is null) return NotFound();
        if (sub.ClientId != userId) return Forbid();

        _db.Subscriptions.Remove(sub);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}
