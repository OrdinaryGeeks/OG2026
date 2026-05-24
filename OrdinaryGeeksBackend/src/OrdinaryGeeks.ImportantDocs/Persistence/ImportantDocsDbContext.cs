using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.ImportantDocs.Domain;
using OrdinaryGeeks.Shared.Persistence;

namespace OrdinaryGeeks.ImportantDocs.Persistence;

public class ImportantDocsDbContext : DbContext
{
    public ImportantDocsDbContext(DbContextOptions<ImportantDocsDbContext> options) : base(options) { }

    public DbSet<ImportantDocument> Documents => Set<ImportantDocument>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.HasDefaultSchema(SchemaConstants.ImportantDocs);

        b.Entity<ImportantDocument>(e =>
        {
            e.HasKey(x => x.ImportantDocumentId);
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.ObjectKey).HasMaxLength(400).IsRequired();
            e.Property(x => x.ContentType).HasMaxLength(120).IsRequired();
            e.Property(x => x.FileName).HasMaxLength(260);
            e.Property(x => x.Description).HasMaxLength(4000).IsRequired();
            e.Property(x => x.SizeBytes).IsRequired();
            e.Property(x => x.HasPassword).IsRequired();
            e.Property(x => x.KdfSalt).HasMaxLength(64);
            e.Property(x => x.KdfIterations).IsRequired();
            e.Property(x => x.WrappedDek).HasMaxLength(128).IsRequired();
            e.Property(x => x.WrapNonce).HasMaxLength(32).IsRequired();
            e.Property(x => x.ContentNonce).HasMaxLength(32).IsRequired();
            e.Property(x => x.PasswordVerifier).HasMaxLength(64);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.Property(x => x.UpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            // Listing is always scoped to UserId ordered by CreatedAt desc —
            // composite index lets that query be a direct seek + ordered scan.
            e.HasIndex(x => new { x.UserId, x.CreatedAt });
            e.HasIndex(x => x.ObjectKey).IsUnique();
        });
    }
}
