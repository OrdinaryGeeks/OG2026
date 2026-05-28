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
/// CRUD over the user's single, doubly-encrypted Budget snapshot.
///
/// The client (web or mobile) encrypts the whole app state with AES-GCM using
/// a key derived from the user's password (PBKDF2) before sending. The server
/// adds a second AES-GCM wrapper before storing. Therefore the server alone
/// cannot read the user's budget — it can only see opaque ciphertext.
/// </summary>
[ApiController]
[Authorize]
[Route("api/budget/data")]
public class BudgetDataController : ControllerBase
{
    // Reasonable upper bound on a user's serialized state.
    private const int MaxPayloadBytes = 4 * 1024 * 1024; // 4 MB

    private readonly BudgetDbContext _db;
    private readonly BudgetServerEncryption _serverEnc;

    public BudgetDataController(BudgetDbContext db, BudgetServerEncryption serverEnc)
    {
        _db = db;
        _serverEnc = serverEnc;
    }

    /// <summary>Loads the user's encrypted snapshot. 204 if none exists yet.</summary>
    [HttpGet]
    public async Task<IActionResult> Load(CancellationToken ct)
    {
        var uid = User.GetUserId();
        if (string.IsNullOrWhiteSpace(uid)) return Unauthorized();

        var rec = await _db.Snapshots
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.UserId == uid, ct);

        if (rec == null) return NoContent();

        byte[] inner;
        try { inner = _serverEnc.Decrypt(rec.EncryptedBlob); }
        catch { return StatusCode(500, new { error = "Server-side decryption failed." }); }

        return Ok(new LoadBudgetResponse(
            Convert.ToBase64String(inner),
            rec.SchemaVersion,
            rec.Revision,
            rec.UpdatedAt));
    }

    /// <summary>
    /// Saves (or creates) the user's snapshot. Uses optimistic concurrency via
    /// <see cref="SaveBudgetRequest.ExpectedRevision"/>; returns 409 if the
    /// stored revision moved on.
    /// </summary>
    [HttpPut]
    public async Task<IActionResult> Save([FromBody] SaveBudgetRequest req, CancellationToken ct)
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

        var wrapped = _serverEnc.Encrypt(inner);
        var rec = await _db.Snapshots.FirstOrDefaultAsync(s => s.UserId == uid, ct);

        if (rec == null)
        {
            rec = new BudgetSnapshot
            {
                UserId        = uid,
                EncryptedBlob = wrapped,
                SchemaVersion = req.SchemaVersion,
                UpdatedAt     = DateTime.UtcNow,
                Revision      = 1
            };
            _db.Snapshots.Add(rec);
        }
        else
        {
            if (req.ExpectedRevision.HasValue && req.ExpectedRevision.Value != rec.Revision)
            {
                return Conflict(new
                {
                    error          = "Stored data has been updated since you last loaded it.",
                    serverRevision = rec.Revision
                });
            }

            rec.EncryptedBlob = wrapped;
            rec.SchemaVersion = req.SchemaVersion;
            rec.UpdatedAt     = DateTime.UtcNow;
            rec.Revision++;
        }

        await _db.SaveChangesAsync(ct);
        return Ok(new SaveBudgetResponse(rec.Revision, rec.UpdatedAt));
    }

    /// <summary>
    /// Deletes the user's snapshot. Returns 204 whether or not anything existed
    /// (idempotent). Does NOT touch the capture queue — call /captures separately
    /// to clear queued mobile uploads.
    ///
    /// NOTE on routing: this is a path-level DELETE on a resource (/api/budget/data),
    /// which IIS WebDAV may intercept and return 405 BEFORE ASP.NET sees it. If you
    /// deploy to IIS and hit that, see the workaround in the architecture doc §6:
    /// either disable WebDAV at the site, or add a sub-segment (/data/clear) and
    /// expose it as POST. We keep DELETE here for Kestrel/Linux hosts which is the
    /// happy path.
    /// </summary>
    [HttpDelete]
    public async Task<IActionResult> Delete(CancellationToken ct)
    {
        var uid = User.GetUserId();
        if (string.IsNullOrWhiteSpace(uid)) return Unauthorized();

        await _db.Snapshots
            .Where(s => s.UserId == uid)
            .ExecuteDeleteAsync(ct);

        return NoContent();
    }
}
