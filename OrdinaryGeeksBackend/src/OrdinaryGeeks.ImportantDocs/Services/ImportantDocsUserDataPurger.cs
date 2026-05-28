using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.ImportantDocs.Persistence;
using OrdinaryGeeks.Shared.Identity;
using OrdinaryGeeks.Shared.Media;

namespace OrdinaryGeeks.ImportantDocs.Services;

/// <summary>
/// Wipes a user's important-documents footprint when a platform admin
/// deletes the account. Deletes the encrypted bytes from R2 first, then
/// removes the metadata rows. Failures on R2 leave warnings but don't
/// block the DB deletion — orphaned encrypted blobs in R2 are
/// undecryptable anyway (the DEK lives on the row), so leaving them is
/// a sweep-job problem, not a leak.
/// </summary>
public class ImportantDocsUserDataPurger : IUserDataPurger
{
    private readonly ImportantDocsDbContext _db;
    private readonly IObjectStorage _storage;

    public ImportantDocsUserDataPurger(
        ImportantDocsDbContext db, IObjectStorage storage)
    {
        _db = db;
        _storage = storage;
    }

    public string SectionName => "ImportantDocs";

    public async Task<UserDataPurgeReport> PurgeAsync(
        string userId, CancellationToken ct)
    {
        var report = new UserDataPurgeReport { SectionName = SectionName };

        var keys = await _db.Documents.AsNoTracking()
            .Where(x => x.UserId == userId)
            .Select(x => x.ObjectKey)
            .ToListAsync(ct);
        foreach (var key in keys)
        {
            try
            {
                await _storage.DeleteAsync(key, ct);
                report.ObjectsDeleted++;
            }
            catch (Exception ex)
            {
                report.Warnings.Add($"R2 delete failed for {key}: {ex.Message}");
            }
        }

        try
        {
            var n = await _db.Documents
                .Where(x => x.UserId == userId).ExecuteDeleteAsync(ct);
            if (n > 0) report.ByTable["Documents"] = n;
            report.RowsDeleted += n;
        }
        catch (Exception ex)
        {
            report.Warnings.Add($"Documents: {ex.Message}");
        }

        return report;
    }
}
