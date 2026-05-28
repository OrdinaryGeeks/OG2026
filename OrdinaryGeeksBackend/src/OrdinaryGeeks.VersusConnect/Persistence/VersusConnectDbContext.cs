using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.VersusConnect.Domain;

namespace OrdinaryGeeks.VersusConnect.Persistence;

public class VersusConnectDbContext : DbContext
{
    public VersusConnectDbContext(DbContextOptions<VersusConnectDbContext> options) : base(options) { }

    public DbSet<PlayerProfile>     PlayerProfiles     => Set<PlayerProfile>();
    public DbSet<Event>             Events             => Set<Event>();
    public DbSet<EventSignup>       Signups            => Set<EventSignup>();
    public DbSet<EventRating>       EventRatings       => Set<EventRating>();
    public DbSet<PlayerRating>      PlayerRatings      => Set<PlayerRating>();
    public DbSet<PlayerReputation>  PlayerReputations  => Set<PlayerReputation>();
    public DbSet<Friendship>        Friendships        => Set<Friendship>();
    public DbSet<PushDevice>        PushDevices        => Set<PushDevice>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.HasDefaultSchema("versusconnect");

        b.Entity<PlayerProfile>(e =>
        {
            e.HasKey(x => x.UserId);
            e.Property(x => x.UserId).HasMaxLength(450);
            e.Property(x => x.DisplayName).HasMaxLength(80).IsRequired();
            e.Property(x => x.Bio).HasMaxLength(500);
            e.Property(x => x.AvatarObjectKey).HasMaxLength(400);
            e.Property(x => x.HomeLatitude).HasPrecision(9, 6);
            e.Property(x => x.HomeLongitude).HasPrecision(9, 6);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.Property(x => x.UpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => x.DisplayName);
        });

        b.Entity<Event>(e =>
        {
            e.HasKey(x => x.EventId);
            e.Property(x => x.HostUserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.Property(x => x.Description).HasMaxLength(2000);
            e.Property(x => x.GameType).HasConversion<byte>();
            e.Property(x => x.GameLabel).HasMaxLength(100);
            e.Property(x => x.Mode).HasConversion<byte>();
            e.Property(x => x.VenueName).HasMaxLength(200);
            e.Property(x => x.Address).HasMaxLength(400);
            e.Property(x => x.Latitude).HasPrecision(9, 6);
            e.Property(x => x.Longitude).HasPrecision(9, 6);
            e.Property(x => x.Status).HasConversion<byte>();
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.Property(x => x.UpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            // The "find events near me" query bbox-filters by lat/lng then
            // narrows by start time. A composite index on (Latitude, Longitude)
            // covers the prefilter; StartsAt has its own for upcoming-events
            // listings that ignore location (e.g. "events I'm hosting").
            e.HasIndex(x => new { x.Latitude, x.Longitude });
            e.HasIndex(x => x.StartsAt);
            e.HasIndex(x => x.HostUserId);
            e.HasIndex(x => x.Status);
        });

        b.Entity<EventSignup>(e =>
        {
            e.HasKey(x => x.EventSignupId);
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Status).HasConversion<byte>();
            e.Property(x => x.Note).HasMaxLength(500);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.Property(x => x.UpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            // One signup per (event, user). Status changes update the row in place.
            e.HasIndex(x => new { x.EventId, x.UserId }).IsUnique();
            e.HasIndex(x => x.UserId);
            e.HasOne(x => x.Event).WithMany(x => x.Signups).HasForeignKey(x => x.EventId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<EventRating>(e =>
        {
            e.HasKey(x => x.EventRatingId);
            e.Property(x => x.RaterUserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Comment).HasMaxLength(1000);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => new { x.EventId, x.RaterUserId }).IsUnique();
            e.HasIndex(x => x.EventId);
        });

        b.Entity<PlayerRating>(e =>
        {
            e.HasKey(x => x.PlayerRatingId);
            e.Property(x => x.RaterUserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.RatedUserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Comment).HasMaxLength(1000);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            // One rating per rater→ratee per event so a single attendee can't
            // pile on. Updating their opinion overwrites the existing row.
            e.HasIndex(x => new { x.EventId, x.RaterUserId, x.RatedUserId }).IsUnique();
            e.HasIndex(x => x.RatedUserId);
        });

        b.Entity<PlayerReputation>(e =>
        {
            e.HasKey(x => x.UserId);
            e.Property(x => x.UserId).HasMaxLength(450);
            e.Property(x => x.LastUpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => x.AvgReliability).IsDescending();
        });

        b.Entity<Friendship>(e =>
        {
            e.HasKey(x => x.FriendshipId);
            e.Property(x => x.RequesterUserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.AddresseeUserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Status).HasConversion<byte>();
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            // Pair uniqueness in the canonical (requester, addressee) direction.
            // The reverse direction is a logically separate row that just
            // shouldn't exist — enforced by the service, not the schema, since
            // we'd otherwise need a check constraint on min/max(uid).
            e.HasIndex(x => new { x.RequesterUserId, x.AddresseeUserId }).IsUnique();
            e.HasIndex(x => x.AddresseeUserId);
        });

        b.Entity<PushDevice>(e =>
        {
            e.HasKey(x => x.PushDeviceId);
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Platform).HasConversion<byte>();
            e.Property(x => x.PushToken).HasMaxLength(500).IsRequired();
            e.Property(x => x.AppVersion).HasMaxLength(50);
            e.Property(x => x.DeviceLabel).HasMaxLength(200);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.Property(x => x.LastSeenAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => x.PushToken).IsUnique();
            e.HasIndex(x => x.UserId);
        });
    }
}
