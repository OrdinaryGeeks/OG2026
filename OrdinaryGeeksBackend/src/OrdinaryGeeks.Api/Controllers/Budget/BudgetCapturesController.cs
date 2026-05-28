using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Budget.Domain;
using OrdinaryGeeks.Budget.Models;
using OrdinaryGeeks.Budget.Persistence;
using OrdinaryGeeks.Budget.Services;
using OrdinaryGeeks.Shared.Auth;

namespace OrdinaryGeeks.Api.Controllers.Budget;

/// <summary>
/// Mobile "Upload to Web" queue endpoints. The phone drains its on-disk
/// capture queue (one <c>&lt;id&gt;.json</c> file per capture) oldest-first
/// via POST, stopping on the first network-class failure.
///
/// Each capture is the entire encrypted Budget snapshot at capture time.
/// Last-write-wins semantics: when the web client decides to apply a capture,
/// it calls POST /apply and the capture's blob is copied into the user's
/// <see cref="BudgetSnapshot"/> (advancing its revision).
/// </summary>
[ApiController]
[Authorize]
[Route("api/budget/captures")]
public class BudgetCapturesController : ControllerBase
{
    private const int MaxPayloadBytes = 4 * 1024 * 1024;
    private const int MaxQueuedCapturesPerUser = 200;

    private readonly BudgetDbContext _db;
    private readonly BudgetServerEncryption _serverEnc;

    public BudgetCapturesController(BudgetDbContext db, BudgetServerEncryption serverEnc)
    {
        _db = db;
        _serverEnc = serverEnc;
    }

    /// <summary>
    /// Phone POSTs one capture from its queue. Server wraps the (already
    /// client-encrypted) payload and stores it as a <see cref="BudgetCapture"/>
    /// row to be applied later by the web client.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Submit([FromBody] SubmitCaptureRequest req, CancellationToken ct)
    {
        var uid = User.GetUserId();
        if (string.IsNullOrWhiteSpace(uid)) return Unauthorized();

        if (string.IsNullOrEmpty(req.Payload))
            return BadRequest(new { error = "Payload is required." });

        byte[] inner;
        try { inner = Convert.FromBase64String(req.Payload); }
        catch { return BadRequest(new { error = "Payload must be base64." }); }

        if (inner.Length == 0 || inner.Length > MaxPayloadBytes)
            return BadRequest(new { error = $"Payload size must be 1..{MaxPayloadBytes} bytes." });

        // Soft cap so a runaway client can't fill the queue forever.
        var existing = await _db.Captures
            .CountAsync(c => c.UserId == uid && !c.Applied, ct);
        if (existing >= MaxQueuedCapturesPerUser)
        {
            return StatusCode(StatusCodes.Status429TooManyRequests, new
            {
                error = "Capture queue is full. Apply or delete older captures before uploading more."
            });
        }

        var cap = new BudgetCapture
        {
            Id            = Guid.NewGuid(),
            UserId        = uid,
            EncryptedBlob = _serverEnc.Encrypt(inner),
            SchemaVersion = req.SchemaVersion,
            CapturedAt    = req.CapturedAt == default ? DateTime.UtcNow : req.CapturedAt.ToUniversalTime(),
            ReceivedAt    = DateTime.UtcNow,
            Source        = req.Source
        };
        _db.Captures.Add(cap);
        await _db.SaveChangesAsync(ct);

        return Ok(new SubmitCaptureResponse(cap.Id, cap.ReceivedAt));
    }

    /// <summary>
    /// Lists the user's captures, newest first. Used by the web client to show
    /// "your phone uploaded N changes — review and apply".
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] bool onlyUnapplied = true,
        [FromQuery] int limit = 50,
        CancellationToken ct = default)
    {
        var uid = User.GetUserId();
        if (string.IsNullOrWhiteSpace(uid)) return Unauthorized();

        limit = Math.Clamp(limit, 1, 200);

        var q = _db.Captures.AsNoTracking().Where(c => c.UserId == uid);
        if (onlyUnapplied) q = q.Where(c => !c.Applied);

        var rows = await q
            .OrderByDescending(c => c.CapturedAt)
            .Take(limit)
            .Select(c => new CaptureSummary(
                c.Id, c.CapturedAt, c.ReceivedAt, c.Source, c.SchemaVersion, c.Applied))
            .ToListAsync(ct);

        return Ok(rows);
    }

    /// <summary>Returns one capture's decrypted (server-layer) payload for the web client to decrypt locally.</summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetOne(Guid id, CancellationToken ct)
    {
        var uid = User.GetUserId();
        if (string.IsNullOrWhiteSpace(uid)) return Unauthorized();

        var cap = await _db.Captures.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id && c.UserId == uid, ct);
        if (cap == null) return NotFound();

        byte[] inner;
        try { inner = _serverEnc.Decrypt(cap.EncryptedBlob); }
        catch { return StatusCode(500, new { error = "Server-side decryption failed." }); }

        return Ok(new CapturePayloadResponse(
            cap.Id,
            Convert.ToBase64String(inner),
            cap.SchemaVersion,
            cap.CapturedAt,
            cap.ReceivedAt,
            cap.Source,
            cap.Applied));
    }

    /// <summary>
    /// Promotes a capture into the user's snapshot. Atomic: the snapshot's
    /// blob is replaced by the capture's blob (already server-encrypted),
    /// revision bumped, and the capture marked Applied.
    ///
    /// Routed as a path-segmented POST rather than PUT on the parent resource
    /// to avoid IIS WebDAV interception (architecture doc §6).
    /// </summary>
    [HttpPost("{id:guid}/apply")]
    public async Task<IActionResult> Apply(Guid id, CancellationToken ct)
    {
        var uid = User.GetUserId();
        if (string.IsNullOrWhiteSpace(uid)) return Unauthorized();

        var cap = await _db.Captures.FirstOrDefaultAsync(c => c.Id == id && c.UserId == uid, ct);
        if (cap == null) return NotFound();
        if (cap.Applied) return Ok(new { message = "Capture was already applied." });

        var snap = await _db.Snapshots.FirstOrDefaultAsync(s => s.UserId == uid, ct);
        if (snap == null)
        {
            snap = new BudgetSnapshot
            {
                UserId        = uid,
                EncryptedBlob = cap.EncryptedBlob,
                SchemaVersion = cap.SchemaVersion,
                UpdatedAt     = DateTime.UtcNow,
                Revision      = 1
            };
            _db.Snapshots.Add(snap);
        }
        else
        {
            snap.EncryptedBlob = cap.EncryptedBlob;
            snap.SchemaVersion = cap.SchemaVersion;
            snap.UpdatedAt     = DateTime.UtcNow;
            snap.Revision++;
        }

        cap.Applied   = true;
        cap.AppliedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return Ok(new SaveBudgetResponse(snap.Revision, snap.UpdatedAt));
    }

    /// <summary>
    /// Deletes a capture without applying it. Path-segmented to avoid IIS WebDAV
    /// (architecture doc §6) — DELETE on the collection /captures would be at
    /// risk, but DELETE on /captures/{id} has a sub-segment so IIS lets it pass.
    /// </summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Discard(Guid id, CancellationToken ct)
    {
        var uid = User.GetUserId();
        if (string.IsNullOrWhiteSpace(uid)) return Unauthorized();

        await _db.Captures
            .Where(c => c.Id == id && c.UserId == uid)
            .ExecuteDeleteAsync(ct);

        return NoContent();
    }

    /// <summary>
    /// Clears the user's entire capture queue (applied or not). Path-segmented
    /// POST per the WebDAV note above.
    /// </summary>
    [HttpPost("clear")]
    public async Task<IActionResult> ClearAll(CancellationToken ct)
    {
        var uid = User.GetUserId();
        if (string.IsNullOrWhiteSpace(uid)) return Unauthorized();

        var deleted = await _db.Captures
            .Where(c => c.UserId == uid)
            .ExecuteDeleteAsync(ct);

        return Ok(new { deleted });
    }
}
