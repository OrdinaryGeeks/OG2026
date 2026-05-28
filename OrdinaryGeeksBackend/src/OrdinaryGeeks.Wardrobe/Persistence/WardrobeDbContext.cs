using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Wardrobe.Domain;
// WardrobeBackup is in the same namespace as GarmentPhoto via Domain.

namespace OrdinaryGeeks.Wardrobe.Persistence;

public class WardrobeDbContext : DbContext
{
    public WardrobeDbContext(DbContextOptions<WardrobeDbContext> options) : base(options) { }

    public DbSet<GarmentPhoto> GarmentPhotos => Set<GarmentPhoto>();
    public DbSet<WardrobeBackup> WardrobeBackups => Set<WardrobeBackup>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.HasDefaultSchema("wardrobe");

        b.Entity<GarmentPhoto>(e =>
        {
            e.HasKey(x => x.GarmentPhotoId);
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.ObjectKey).HasMaxLength(500).IsRequired();
            e.Property(x => x.ContentType).HasMaxLength(100);
            e.Property(x => x.Caption).HasMaxLength(500);
            e.Property(x => x.Category).HasMaxLength(50);
            e.Property(x => x.ColorHex).HasMaxLength(9);
            e.HasIndex(x => new { x.UserId, x.CreatedAt }).IsDescending(false, true);
            e.HasIndex(x => x.ObjectKey).IsUnique();
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.Property(x => x.UpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        });

        b.Entity<WardrobeBackup>(e =>
        {
            e.HasKey(x => x.WardrobeBackupId);
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            // Unique per user — re-uploads replace the existing row rather
            // than accumulate.
            e.HasIndex(x => x.UserId).IsUnique();
            // JSON column. nvarchar(max) so the blob can grow with the
            // user's wardrobe without hitting row-size limits.
            e.Property(x => x.Json).HasColumnType("nvarchar(max)").IsRequired();
            e.Property(x => x.UpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        });
    }
}
