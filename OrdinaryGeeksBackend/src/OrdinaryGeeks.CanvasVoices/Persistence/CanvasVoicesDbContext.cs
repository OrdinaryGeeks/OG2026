using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.CanvasVoices.Domain;
using OrdinaryGeeks.Shared.Persistence;

namespace OrdinaryGeeks.CanvasVoices.Persistence;

public class CanvasVoicesDbContext : DbContext
{
    public CanvasVoicesDbContext(DbContextOptions<CanvasVoicesDbContext> options) : base(options) { }

    public DbSet<Group> Groups => Set<Group>();
    public DbSet<GroupMembership> GroupMemberships => Set<GroupMembership>();
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<CanvasEvent> Events => Set<CanvasEvent>();
    public DbSet<CheckIn> CheckIns => Set<CheckIn>();
    public DbSet<DeviceRegistration> DeviceRegistrations => Set<DeviceRegistration>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.HasDefaultSchema(SchemaConstants.CanvasVoices);

        b.Entity<Group>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasDefaultValueSql("NEWID()");
            e.Property(x => x.Name).HasMaxLength(150).IsRequired();
            e.Property(x => x.Description).HasMaxLength(2000).IsRequired();
            e.Property(x => x.OwnerId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Visibility).HasMaxLength(16).IsRequired();
            e.Property(x => x.InviteCode).HasMaxLength(40).IsRequired();
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            // Invite code is the join lookup key; uniqueness lets us
            // rotate by deleting+regenerating without a stale collision.
            e.HasIndex(x => x.InviteCode).IsUnique();
            e.HasIndex(x => x.OwnerId);
            e.HasIndex(x => x.Visibility);
        });

        b.Entity<GroupMembership>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasDefaultValueSql("NEWID()");
            e.Property(x => x.GroupId).IsRequired();
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Role).HasMaxLength(16).IsRequired();
            e.Property(x => x.JoinedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            // One row per (group, user). The unique index prevents
            // accidental double-add when a user re-accepts an invite.
            e.HasIndex(x => new { x.GroupId, x.UserId }).IsUnique();
            e.HasIndex(x => x.UserId);
            e.HasOne(x => x.Group)
             .WithMany()
             .HasForeignKey(x => x.GroupId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Location>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasDefaultValueSql("NEWID()");
            e.Property(x => x.GroupId).IsRequired();
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.Address).HasMaxLength(400).IsRequired();
            e.Property(x => x.Latitude).IsRequired();
            e.Property(x => x.Longitude).IsRequired();
            e.Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(2000).IsRequired();
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => x.GroupId);
            e.HasOne(x => x.Group)
             .WithMany()
             .HasForeignKey(x => x.GroupId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<CanvasEvent>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasDefaultValueSql("NEWID()");
            e.Property(x => x.GroupId).IsRequired();
            e.Property(x => x.LocationId).IsRequired();
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.Property(x => x.Description).HasMaxLength(4000).IsRequired();
            e.Property(x => x.OccurredAt).IsRequired();
            e.Property(x => x.Status).HasMaxLength(16).IsRequired();
            e.Property(x => x.ProposedByUserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.DecidedByUserId).HasMaxLength(450);
            e.Property(x => x.DecisionNote).HasMaxLength(2000);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            // (GroupId, Status) is the dominant access pattern — the
            // admin dashboard filters "pending in my group" and the
            // member feed filters "approved in my group". Single
            // composite index covers both.
            e.HasIndex(x => new { x.GroupId, x.Status });
            e.HasIndex(x => x.LocationId);
            e.HasOne(x => x.Group)
             .WithMany()
             .HasForeignKey(x => x.GroupId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Location)
             .WithMany()
             .HasForeignKey(x => x.LocationId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<CheckIn>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasDefaultValueSql("NEWID()");
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Latitude).IsRequired();
            e.Property(x => x.Longitude).IsRequired();
            e.Property(x => x.CapturedAt).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(1000).IsRequired();
            e.HasIndex(x => x.UserId);
            e.HasIndex(x => new { x.UserId, x.CapturedAt });
            e.HasIndex(x => x.GroupId);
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
