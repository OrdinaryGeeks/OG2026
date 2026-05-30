using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.ImportantDocs.Dtos;
using OrdinaryGeeks.ImportantDocs.Persistence;
using OrdinaryGeeks.Shared.Auth;

namespace OrdinaryGeeks.Api.Controllers.ImportantDocs;

/// <summary>
/// Read-only metadata takeout for the signed-in user. Returns every
/// document the user owns, as a single versioned JSON envelope. Used by
/// the mobile "Download from cloud" flow to refresh the local list
/// after a reinstall (encrypted bytes stay in R2 and are fetched
/// on-demand via the existing <c>/{id}/content</c> endpoint).
///
/// Crypto material (KdfSalt, WrappedDek, etc.) is intentionally NOT
/// exposed — the document content endpoint validates the password and
/// decrypts server-side, so the client never sees the keys.
/// </summary>
[ApiController]
[Authorize]
[Route("api/important-docs/backup")]
[Tags("ImportantDocs · Backup")]
public class BackupController : ControllerBase
{
    private readonly ImportantDocsDbContext _db;

    public BackupController(ImportantDocsDbContext db) => _db = db;

    public record ImportantDocsBackupResponse(
        int Version,
        DateTime ExportedAt,
        string UserId,
        IReadOnlyList<DocumentSummary> Documents);

    [HttpGet]
    public async Task<ActionResult<ImportantDocsBackupResponse>> Export(CancellationToken ct)
    {
        var userId = User.GetUserId();
        var rows = await _db.Documents.AsNoTracking()
            .Where(d => d.UserId == userId)
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync(ct);

        var summaries = rows.Select(d => new DocumentSummary(
            d.ImportantDocumentId,
            d.Description,
            d.ContentType,
            d.FileName,
            d.SizeBytes,
            d.HasPassword,
            d.CreatedAt,
            d.UpdatedAt)).ToList();

        return new ImportantDocsBackupResponse(
            Version: 1,
            ExportedAt: DateTime.UtcNow,
            UserId: userId,
            Documents: summaries);
    }
}
