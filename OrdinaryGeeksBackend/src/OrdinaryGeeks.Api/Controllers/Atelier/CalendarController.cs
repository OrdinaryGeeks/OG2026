using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Atelier.Domain;
using OrdinaryGeeks.Atelier.Dtos;
using OrdinaryGeeks.Atelier.Persistence;
using OrdinaryGeeks.Atelier.Services;

namespace OrdinaryGeeks.Api.Controllers.Atelier;

/// <summary>
/// iCalendar feed export for the caller's bookings. Returns RFC 5545
/// VCALENDAR text with one VEVENT per relevant booking.
///
/// <para>
/// Two access models live here:
/// <list type="bullet">
///   <item>JWT-bearer endpoints (<c>client.ics</c>, <c>vendor/{id}.ics</c>) —
///   for in-app use where the client can attach the header.</item>
///   <item>Anonymous feed-by-secret (<c>feed/{secret}/client.ics</c>,
///   <c>feed/{secret}/vendor/{id}.ics</c>) — for subscribable URLs that
///   paste into Apple/Google/Outlook Calendar. The secret resolves to a
///   userId; that userId determines what bookings the feed can see.</item>
/// </list>
/// </para>
///
/// <para>
/// Secret minting requires JWT auth, so only an authenticated session can
/// generate a feed URL. Loss/leak is handled by rotation (re-mint revokes
/// the prior secret).
/// </para>
/// </summary>
[ApiController]
[Route("api/atelier/calendar")]
[Tags("Atelier · Calendar")]
public class CalendarController : ControllerBase
{
    private readonly AtelierDbContext _db;
    private readonly CurrentUserAccessor _user;

    public CalendarController(AtelierDbContext db, CurrentUserAccessor user)
    {
        _db = db;
        _user = user;
    }

    // ─── In-app (JWT) feeds ─────────────────────────────────────────────

    /// <summary>Client-facing feed: confirmed bookings only.</summary>
    [HttpGet("client.ics")]
    [Authorize]
    [Produces("text/calendar")]
    public async Task<IActionResult> ClientFeed(CancellationToken ct)
    {
        if (!_user.TryGetUserId(out var userId)) return Unauthorized();
        return await BuildClientFeedAsync(userId, ct);
    }

    /// <summary>Vendor-owner feed for one vendor: confirmed AND pending. Caller
    /// must own the vendor.</summary>
    [HttpGet("vendor/{vendorId:guid}.ics")]
    [Authorize]
    [Produces("text/calendar")]
    public async Task<IActionResult> VendorFeed(Guid vendorId, CancellationToken ct)
    {
        if (!_user.TryGetUserId(out var userId)) return Unauthorized();
        return await BuildVendorFeedAsync(userId, vendorId, ct);
    }

    // ─── Secret-based (anonymous) feeds ─────────────────────────────────

    /// <summary>Mints a fresh calendar secret for the caller, revoking any
    /// prior one. The cleartext value is returned exactly once — the server
    /// only stores its hash, so a lost secret cannot be recovered and must
    /// be rotated.</summary>
    [HttpPost("secret")]
    [Authorize]
    public async Task<ActionResult<CalendarSecretIssued>> MintSecret(CancellationToken ct)
    {
        if (!_user.TryGetUserId(out var userId)) return Unauthorized();

        // Revoke (hard-delete) any prior rows for this user before issuing.
        // Single-secret-per-user is the simpler model; multi-secret would be
        // a follow-up if a user wants separate URLs per device.
        var prior = await _db.CalendarSecrets.Where(s => s.UserId == userId).ToListAsync(ct);
        if (prior.Count > 0) _db.CalendarSecrets.RemoveRange(prior);

        var (cleartext, hash) = GenerateSecret();
        var now = DateTime.UtcNow;
        var row = new CalendarSecret
        {
            UserId = userId,
            TokenHash = hash,
            CreatedAt = now,
        };
        _db.CalendarSecrets.Add(row);
        await _db.SaveChangesAsync(ct);

        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        var clientFeedUrl = $"{baseUrl}/api/atelier/calendar/feed/{cleartext}/client.ics";
        return new CalendarSecretIssued(cleartext, clientFeedUrl, now);
    }

    /// <summary>Revokes the caller's calendar secret(s). Subscribable URLs
    /// stop working immediately. Idempotent — returns 204 even if nothing
    /// was active.</summary>
    [HttpDelete("secret")]
    [Authorize]
    public async Task<IActionResult> RevokeSecret(CancellationToken ct)
    {
        if (!_user.TryGetUserId(out var userId)) return Unauthorized();
        var rows = await _db.CalendarSecrets.Where(s => s.UserId == userId).ToListAsync(ct);
        if (rows.Count > 0)
        {
            _db.CalendarSecrets.RemoveRange(rows);
            await _db.SaveChangesAsync(ct);
        }
        return NoContent();
    }

    /// <summary>Anonymous client feed via an opaque secret. Suitable for
    /// pasting into Apple/Google/Outlook Calendar. 404 for unknown/revoked
    /// secrets — we deliberately don't distinguish from "no calendar for
    /// you" to avoid hinting that a guessed secret was close to valid.</summary>
    [HttpGet("feed/{secret}/client.ics")]
    [AllowAnonymous]
    [Produces("text/calendar")]
    public async Task<IActionResult> FeedByClientSecret(string secret, CancellationToken ct)
    {
        var userId = await ResolveSecretAsync(secret, ct);
        if (userId is null) return NotFound();
        return await BuildClientFeedAsync(userId, ct);
    }

    /// <summary>Anonymous vendor feed via the same secret. Caller must be
    /// the vendor's owner; otherwise we 404 (not 403 — the same don't-leak
    /// rule as above).</summary>
    [HttpGet("feed/{secret}/vendor/{vendorId:guid}.ics")]
    [AllowAnonymous]
    [Produces("text/calendar")]
    public async Task<IActionResult> FeedByVendorSecret(string secret, Guid vendorId, CancellationToken ct)
    {
        var userId = await ResolveSecretAsync(secret, ct);
        if (userId is null) return NotFound();
        return await BuildVendorFeedAsync(userId, vendorId, ct);
    }

    // ─── Helpers ────────────────────────────────────────────────────────

    private async Task<IActionResult> BuildClientFeedAsync(string userId, CancellationToken ct)
    {
        var bookings = await _db.Bookings.AsNoTracking()
            .Include(b => b.Vendor).Include(b => b.Service)
            .Where(b => b.ClientId == userId && b.Status == "confirmed")
            .OrderBy(b => b.StartsAt)
            .ToListAsync(ct);

        var ics = IcsWriter.Build("Atelier — My bookings", bookings, forVendor: false);
        return File(Encoding.UTF8.GetBytes(ics), "text/calendar", "atelier-bookings.ics");
    }

    private async Task<IActionResult> BuildVendorFeedAsync(string userId, Guid vendorId, CancellationToken ct)
    {
        var vendor = await _db.Vendors.AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == vendorId, ct);
        // 404 on missing OR not-owner so the secret can't be used to probe
        // for vendor existence; an attacker shouldn't get a different
        // response shape for "this vendor exists but isn't yours" vs
        // "no such vendor".
        if (vendor is null || vendor.OwnerId != userId) return NotFound();

        var bookings = await _db.Bookings.AsNoTracking()
            .Include(b => b.Vendor).Include(b => b.Service)
            .Where(b => b.VendorId == vendorId
                && (b.Status == "confirmed" || b.Status == "pending"))
            .OrderBy(b => b.StartsAt)
            .ToListAsync(ct);

        var ics = IcsWriter.Build($"Atelier — {vendor.Name}", bookings, forVendor: true);
        return File(Encoding.UTF8.GetBytes(ics), "text/calendar", $"atelier-{vendor.Handle}.ics");
    }

    /// <summary>
    /// Resolves a cleartext secret to its owner's userId. Returns null on
    /// any failure (unknown, revoked, malformed) — callers translate that
    /// into 404. We hash the input and look up the hash so a DB compromise
    /// doesn't expose subscribable URLs.
    /// </summary>
    private async Task<string?> ResolveSecretAsync(string secret, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(secret)) return null;
        var hash = HashSecret(secret);
        var row = await _db.CalendarSecrets.AsNoTracking()
            .Where(s => s.TokenHash == hash && s.RevokedAt == null)
            .Select(s => new { s.UserId })
            .FirstOrDefaultAsync(ct);
        return row?.UserId;
    }

    /// <summary>
    /// Produces a 256-bit URL-safe Base64 token + its lowercase-hex SHA-256.
    /// Token chars are <c>[A-Za-z0-9_-]</c> so the secret fits in a path
    /// segment without URL-encoding overhead.
    /// </summary>
    private static (string cleartext, string hash) GenerateSecret()
    {
        Span<byte> buf = stackalloc byte[32];
        RandomNumberGenerator.Fill(buf);
        // URL-safe Base64 (RFC 4648 §5): replace '+' '/' '=' to keep the
        // token routable as a path segment.
        var cleartext = Convert.ToBase64String(buf)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
        return (cleartext, HashSecret(cleartext));
    }

    private static string HashSecret(string cleartext)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(cleartext));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
