using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Wardrobe.Domain;

namespace OrdinaryGeeks.Wardrobe.Persistence;

public class WardrobeDbContext : DbContext
{
    public WardrobeDbContext(DbContextOptions<WardrobeDbContext> options) : base(options) { }

    public DbSet<GarmentPhoto> GarmentPhotos => Set<GarmentPhoto>();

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
    }
}
