using System.Net.Mime;
using System.Security.Cryptography;
using Amazon.S3;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.ImportantDocs.Crypto;
using OrdinaryGeeks.ImportantDocs.Domain;
using OrdinaryGeeks.ImportantDocs.Dtos;
using OrdinaryGeeks.ImportantDocs.Persistence;
using OrdinaryGeeks.Shared.Auth;
using OrdinaryGeeks.Shared.Media;

namespace OrdinaryGeeks.Api.Controllers.ImportantDocs;

/// <summary>
/// Backend for the Important-Document-Tracker app. Each document is
/// encrypted with a per-document AES-GCM key wrapped by either the user's
/// per-doc password or the server master key. The plaintext bytes only
/// exist transiently in memory during upload (POST) and download (POST
/// /content with the right password).
/// </summary>
[ApiController]
[Authorize]
[Route("api/important-docs")]
[Tags("ImportantDocs · Documents")]
public class DocumentsController : ControllerBase
{
    private const string AppPrefix = "importantdocs";
    // 50 MiB is enough headroom for a multi-page PDF receipt scan but
    // small enough to keep one upload from monopolising server memory.
    private const long MaxBytes = 50L * 1024 * 1024;

    private readonly ImportantDocsDbContext _db;
    private readonly IObjectStorage _storage;
    private readonly DocumentCipher _cipher;

    public DocumentsController(
        ImportantDocsDbContext db,
        IObjectStorage storage,
        DocumentCipher cipher)
    {
        _db = db;
        _storage = storage;
        _cipher = cipher;
    }

    /// <summary>List the caller's documents, newest first. Returns metadata
    /// only — no content, no crypto material.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<DocumentSummary>>> List(CancellationToken ct)
    {
        var userId = User.GetUserId();
        var rows = await _db.Documents.AsNoTracking()
            .Where(d => d.UserId == userId)
            .OrderByDescending(d => d.CreatedAt)
            .Take(500)
            .ToListAsync(ct);
        return Ok(rows.Select(ToSummary));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<DocumentSummary>> GetOne(long id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var row = await _db.Documents.AsNoTracking()
            .FirstOrDefaultAsync(d => d.ImportantDocumentId == id && d.UserId == userId, ct);
        return row is null ? NotFound() : Ok(ToSummary(row));
    }

    /// <summary>Upload a new document. Multipart fields:
    ///   * <c>file</c> — the bytes
    ///   * <c>description</c> — required, business reason / context
    ///   * <c>password</c> — optional, locks the document
    ///   * <c>fileName</c> — optional override; defaults to the uploaded name</summary>
    [HttpPost]
    [RequestSizeLimit(MaxBytes + (1 << 20))]
    public async Task<ActionResult<DocumentSummary>> Upload(
        [FromForm] IFormFile? file,
        [FromForm] string? description,
        [FromForm] string? password,
        [FromForm] string? fileName,
        CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { message = "file is required." });
        if (file.Length > MaxBytes)
            return BadRequest(new { message = $"File too large. Limit is {MaxBytes / 1024 / 1024} MiB." });
        if (string.IsNullOrWhiteSpace(description))
            return BadRequest(new { message = "description is required." });

        var userId = User.GetUserId();
        var contentType = string.IsNullOrWhiteSpace(file.ContentType)
            ? MediaTypeNames.Application.Octet
            : file.ContentType;
        var effectiveName = (fileName ?? file.FileName ?? "document").Trim();
        if (effectiveName.Length > 250) effectiveName = effectiveName[..250];

        // Pull plaintext into memory. The 50 MiB cap above bounds the cost.
        byte[] plaintext;
        using (var ms = new MemoryStream())
        {
            await file.CopyToAsync(ms, ct);
            plaintext = ms.ToArray();
        }

        var enc = _cipher.Encrypt(plaintext, password);
        // Wipe the plaintext copy as early as possible — we no longer need it.
        Array.Clear(plaintext, 0, plaintext.Length);

        // Object key follows the same convention as the other apps so the R2
        // bucket browser stays organised: <appPrefix>/<userId>/<yyyy>/<mm>/<guid>.bin
        var ext = ExtensionFor(contentType);
        var objectKey = $"{AppPrefix}/{SafeUserId(userId)}/{DateTime.UtcNow:yyyy/MM}/{Guid.NewGuid():N}{ext}";

        await _storage.PutBytesAsync(objectKey, enc.Ciphertext, "application/octet-stream", ct);

        var row = new ImportantDocument
        {
            UserId = userId,
            ObjectKey = objectKey,
            ContentType = contentType,
            FileName = effectiveName,
            SizeBytes = file.Length,
            Description = description.Trim(),
            HasPassword = !string.IsNullOrEmpty(password),
            KdfSalt = enc.KdfSalt,
            KdfIterations = enc.KdfIterations,
            WrappedDek = enc.WrappedDek,
            WrapNonce = enc.WrapNonce,
            ContentNonce = enc.ContentNonce,
            PasswordVerifier = enc.PasswordVerifier,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };
        _db.Documents.Add(row);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetOne), new { id = row.ImportantDocumentId }, ToSummary(row));
    }

    /// <summary>Confirm a password is correct without returning bytes. Useful
    /// for confirming the user's password before showing the download
    /// dialog, or for the web app's per-doc unlock flow.</summary>
    [HttpPost("{id:long}/unlock")]
    public async Task<IActionResult> Unlock(long id, [FromBody] UnlockRequest req, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var row = await _db.Documents.AsNoTracking()
            .FirstOrDefaultAsync(d => d.ImportantDocumentId == id && d.UserId == userId, ct);
        if (row is null) return NotFound();
        if (!row.HasPassword) return Ok(new { ok = true });

        if (string.IsNullOrEmpty(req.Password) || row.KdfSalt is null || row.PasswordVerifier is null)
            return Unauthorized(new { message = "Password required." });

        var ok = _cipher.VerifyPassword(req.Password, row.KdfSalt, row.KdfIterations, row.PasswordVerifier);
        return ok ? Ok(new { ok = true }) : Unauthorized(new { message = "Wrong password." });
    }

    /// <summary>Download the decrypted bytes. Body is the original content
    /// type; the request body carries the password if the doc is locked.</summary>
    [HttpPost("{id:long}/content")]
    public async Task<IActionResult> Download(long id, [FromBody] UnlockRequest? req, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var row = await _db.Documents.AsNoTracking()
            .FirstOrDefaultAsync(d => d.ImportantDocumentId == id && d.UserId == userId, ct);
        if (row is null) return NotFound();

        if (row.HasPassword)
        {
            if (req is null || string.IsNullOrEmpty(req.Password) || row.KdfSalt is null || row.PasswordVerifier is null)
                return Unauthorized(new { message = "Password required." });
            var ok = _cipher.VerifyPassword(req.Password, row.KdfSalt, row.KdfIterations, row.PasswordVerifier);
            if (!ok) return Unauthorized(new { message = "Wrong password." });
        }

        byte[] ciphertext;
        try
        {
            ciphertext = await _storage.GetBytesAsync(row.ObjectKey, ct);
        }
        catch (AmazonS3Exception e) when (e.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return NotFound(new { message = "Document content is missing from object storage." });
        }

        byte[] plaintext;
        try
        {
            plaintext = _cipher.Decrypt(
                ciphertext,
                row.ContentNonce,
                row.WrappedDek,
                row.WrapNonce,
                row.KdfSalt,
                row.KdfIterations,
                row.HasPassword ? req?.Password : null);
        }
        catch (CryptographicException)
        {
            return Unauthorized(new { message = "Unable to decrypt — wrong password or corrupted document." });
        }

        // The original file name is sent back so browsers can offer a sensible
        // Save-As. Quoted RFC 6266 form to allow spaces / punctuation.
        var disposition = new System.Net.Http.Headers.ContentDispositionHeaderValue("attachment")
        {
            FileName = SanitizeForHeader(row.FileName ?? "document")
        };
        Response.Headers.ContentDisposition = disposition.ToString();
        return File(plaintext, row.ContentType);
    }

    [HttpPatch("{id:long}")]
    public async Task<ActionResult<DocumentSummary>> Update(long id, [FromBody] UpdateDocumentRequest req, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var row = await _db.Documents.FirstOrDefaultAsync(d => d.ImportantDocumentId == id && d.UserId == userId, ct);
        if (row is null) return NotFound();
        if (req.Description != null)
        {
            var d = req.Description.Trim();
            if (d.Length == 0) return BadRequest(new { message = "description cannot be empty." });
            row.Description = d.Length > 4000 ? d[..4000] : d;
        }
        row.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return Ok(ToSummary(row));
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var row = await _db.Documents.FirstOrDefaultAsync(d => d.ImportantDocumentId == id && d.UserId == userId, ct);
        if (row is null) return NotFound();
        // Best-effort R2 delete — the DB row is the source of truth for
        // whether a document still exists. If R2 misses, the orphan can be
        // swept later; surfacing the failure here would block the user.
        try { await _storage.DeleteAsync(row.ObjectKey, ct); } catch { /* swallowed intentionally */ }
        _db.Documents.Remove(row);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private static DocumentSummary ToSummary(ImportantDocument d) => new(
        d.ImportantDocumentId,
        d.Description,
        d.ContentType,
        d.FileName,
        d.SizeBytes,
        d.HasPassword,
        d.CreatedAt,
        d.UpdatedAt);

    private static string SafeUserId(string raw)
    {
        var clean = new string(raw.Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_').ToArray());
        return string.IsNullOrEmpty(clean) ? "unknown" : clean;
    }

    private static string ExtensionFor(string contentType) => contentType switch
    {
        "image/jpeg" => ".jpg",
        "image/png" => ".png",
        "image/webp" => ".webp",
        "image/gif" => ".gif",
        "image/heic" => ".heic",
        "application/pdf" => ".pdf",
        _ => ".bin"
    };

    private static string SanitizeForHeader(string name)
    {
        // Strip control chars + characters that confuse Content-Disposition
        // parsers. Keeping it ASCII avoids the filename*=UTF-8'' ceremony.
        var clean = new string(name.Where(c => c >= 32 && c != '"' && c != '\\' && c < 127).ToArray());
        return string.IsNullOrEmpty(clean) ? "document" : clean;
    }
}
