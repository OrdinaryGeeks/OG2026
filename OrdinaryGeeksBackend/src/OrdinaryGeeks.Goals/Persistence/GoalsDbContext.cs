using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Goals.Domain;
using OrdinaryGeeks.Shared.Persistence;

namespace OrdinaryGeeks.Goals.Persistence;

public class GoalsDbContext : DbContext
{
    public GoalsDbContext(DbContextOptions<GoalsDbContext> options) : base(options) { }

    public DbSet<Goal> Goals => Set<Goal>();
    public DbSet<GoalParticipant> Participants => Set<GoalParticipant>();
    public DbSet<GoalUpdate> Updates => Set<GoalUpdate>();
    public DbSet<GoalUpdatePhoto> UpdatePhotos => Set<GoalUpdatePhoto>();
    public DbSet<GoalComment> Comments => Set<GoalComment>();
    public DbSet<Friendship> Friendships => Set<Friendship>();
    public DbSet<DeviceRegistration> DeviceRegistrations => Set<DeviceRegistration>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.HasDefaultSchema(SchemaConstants.Goals);

        b.Entity<Goal>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasDefaultValueSql("NEWID()");
            e.Property(x => x.OwnerId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.Property(x => x.Description).HasMaxLength(4000).IsRequired();
            e.Property(x => x.Category).HasMaxLength(50).IsRequired();
            e.Property(x => x.Status).HasMaxLength(16).IsRequired();
            e.Property(x => x.Visibility).HasMaxLength(16).IsRequired();
            e.Property(x => x.InviteCode).HasMaxLength(40);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => x.OwnerId);
            e.HasIndex(x => x.Status);
            // Group goals are joined by invite code; uniqueness lets us rotate
            // by regenerating without a stale collision. Filtered so the many
            // null codes on personal goals don't collide.
            e.HasIndex(x => x.InviteCode).IsUnique().HasFilter("[InviteCode] IS NOT NULL");
        });

        b.Entity<GoalParticipant>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasDefaultValueSql("NEWID()");
            e.Property(x => x.GoalId).IsRequired();
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Role).HasMaxLength(16).IsRequired();
            e.Property(x => x.JoinedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => new { x.GoalId, x.UserId }).IsUnique();
            e.HasIndex(x => x.UserId);
            e.HasOne(x => x.Goal)
             .WithMany()
             .HasForeignKey(x => x.GoalId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<GoalUpdate>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasDefaultValueSql("NEWID()");
            e.Property(x => x.GoalId).IsRequired();
            e.Property(x => x.AuthorId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Body).HasMaxLength(4000).IsRequired();
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => new { x.GoalId, x.CreatedAt });
            e.HasIndex(x => x.AuthorId);
            e.HasOne(x => x.Goal)
             .WithMany()
             .HasForeignKey(x => x.GoalId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<GoalUpdatePhoto>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasDefaultValueSql("NEWID()");
            e.Property(x => x.UpdateId).IsRequired();
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.ObjectKey).HasMaxLength(512).IsRequired();
            e.Property(x => x.ContentType).HasMaxLength(128);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => x.UpdateId);
            e.HasIndex(x => x.UserId);
            e.HasOne(x => x.Update)
             .WithMany()
             .HasForeignKey(x => x.UpdateId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<GoalComment>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasDefaultValueSql("NEWID()");
            e.Property(x => x.UpdateId).IsRequired();
            e.Property(x => x.AuthorId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Body).HasMaxLength(2000).IsRequired();
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => new { x.UpdateId, x.CreatedAt });
            e.HasIndex(x => x.AuthorId);
            e.HasOne(x => x.Update)
             .WithMany()
             .HasForeignKey(x => x.UpdateId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Friendship>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasDefaultValueSql("NEWID()");
            e.Property(x => x.RequesterId).HasMaxLength(450).IsRequired();
            e.Property(x => x.AddresseeId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Status).HasMaxLength(16).IsRequired();
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => new { x.RequesterId, x.AddresseeId }).IsUnique();
            e.HasIndex(x => x.RequesterId);
            e.HasIndex(x => x.AddresseeId);
        });

        b.Entity<DeviceRegistration>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasDefaultValueSql("NEWID()");
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.FcmToken).HasMaxLength(400).IsRequired();
            e.Property(x => x.Platform).HasMaxLength(16).IsRequired();
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.Property(x => x.LastSeenAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => x.FcmToken).IsUnique();
            e.HasIndex(x => x.UserId);
        });
    }
}
