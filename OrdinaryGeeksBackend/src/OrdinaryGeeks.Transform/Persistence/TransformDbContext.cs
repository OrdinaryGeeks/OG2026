using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Transform.Domain;

namespace OrdinaryGeeks.Transform.Persistence;

public class TransformDbContext : DbContext
{
    public TransformDbContext(DbContextOptions<TransformDbContext> options) : base(options) { }

    public DbSet<ProgressPhoto> ProgressPhotos => Set<ProgressPhoto>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.HasDefaultSchema("transform");

        b.Entity<ProgressPhoto>(e =>
        {
            e.HasKey(x => x.ProgressPhotoId);
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.ObjectKey).HasMaxLength(500).IsRequired();
            e.Property(x => x.ContentType).HasMaxLength(100);
            e.Property(x => x.Pose).HasMaxLength(20);
            e.Property(x => x.BodyweightLbs).HasPrecision(6, 2);
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.HasIndex(x => new { x.UserId, x.CapturedAt }).IsDescending(false, true);
            e.HasIndex(x => x.ObjectKey).IsUnique();
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.Property(x => x.UpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        });
    }
}
