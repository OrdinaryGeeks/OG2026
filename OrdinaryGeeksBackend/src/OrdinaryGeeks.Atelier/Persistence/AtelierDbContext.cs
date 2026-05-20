using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Atelier.Domain;

namespace OrdinaryGeeks.Atelier.Persistence;

public class AtelierDbContext : DbContext
{
    public AtelierDbContext(DbContextOptions<AtelierDbContext> options) : base(options) { }

    public DbSet<Vendor> Vendors => Set<Vendor>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<DeviceRegistration> DeviceRegistrations => Set<DeviceRegistration>();
    public DbSet<VendorScheduleRule> VendorScheduleRules => Set<VendorScheduleRule>();
    public DbSet<VendorTimeOff> VendorTimeOff => Set<VendorTimeOff>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<CalendarSecret> CalendarSecrets => Set<CalendarSecret>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema("atelier");

        b.Entity<Vendor>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasDefaultValueSql("NEWID()");
            e.Property(x => x.OwnerId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Name).HasMaxLength(120).IsRequired();
            e.Property(x => x.Handle).HasMaxLength(60).IsRequired();
            e.Property(x => x.Craft).HasMaxLength(80).IsRequired();
            e.Property(x => x.Location).HasMaxLength(120).IsRequired();
            e.Property(x => x.Bio).HasMaxLength(1000).HasDefaultValue("");
            e.Property(x => x.IconKey).HasMaxLength(40).HasDefaultValue("scissors");
            e.Property(x => x.PaletteBg).HasMaxLength(7).IsFixedLength().HasDefaultValue("#1A1A1A");
            e.Property(x => x.PaletteAccent).HasMaxLength(7).IsFixedLength().HasDefaultValue("#C89968");
            e.Property(x => x.Rating).HasColumnType("decimal(2,1)").HasDefaultValue(0.0m);
            e.Property(x => x.TimeZoneId).HasMaxLength(80).HasDefaultValue("America/New_York");
            e.Property(x => x.BufferMinutes).HasDefaultValue((short)0);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => x.Handle).IsUnique();
            e.HasIndex(x => x.Craft);
            e.HasIndex(x => x.OwnerId);
            e.HasMany(x => x.Services)
             .WithOne(s => s.Vendor!)
             .HasForeignKey(s => s.VendorId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Service>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasDefaultValueSql("NEWID()");
            e.Property(x => x.Name).HasMaxLength(120).IsRequired();
            e.HasIndex(x => x.VendorId);
        });

        b.Entity<Subscription>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasDefaultValueSql("NEWID()");
            e.Property(x => x.ClientId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Status).HasMaxLength(16).HasDefaultValue("pending");
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => new { x.ClientId, x.VendorId }).IsUnique();
            e.HasIndex(x => new { x.VendorId, x.Status });
            e.HasIndex(x => new { x.ClientId, x.Status });
            e.HasOne(x => x.Vendor)
             .WithMany()
             .HasForeignKey(x => x.VendorId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Booking>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasDefaultValueSql("NEWID()");
            e.Property(x => x.ClientId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Status).HasMaxLength(16).HasDefaultValue("pending");
            e.Property(x => x.ClientNote).HasMaxLength(500);
            e.Property(x => x.VendorNote).HasMaxLength(500);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => new { x.VendorId, x.StartsAt });
            e.HasIndex(x => new { x.ClientId, x.StartsAt });
            e.HasIndex(x => x.Status);
            e.HasOne(x => x.Vendor)
             .WithMany()
             .HasForeignKey(x => x.VendorId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Service)
             .WithMany()
             .HasForeignKey(x => x.ServiceId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<RefreshToken>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasDefaultValueSql("NEWID()");
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.TokenHash).HasMaxLength(200).IsRequired();
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => x.UserId);
            e.HasIndex(x => x.TokenHash);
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

        b.Entity<VendorScheduleRule>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasDefaultValueSql("NEWID()");
            e.Property(x => x.SlotMinutes).HasDefaultValue((short)30);
            e.HasIndex(x => new { x.VendorId, x.DayOfWeek });
            e.HasOne(x => x.Vendor)
             .WithMany()
             .HasForeignKey(x => x.VendorId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<VendorTimeOff>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasDefaultValueSql("NEWID()");
            e.Property(x => x.Reason).HasMaxLength(200);
            e.HasIndex(x => new { x.VendorId, x.StartsAt });
            e.HasOne(x => x.Vendor)
             .WithMany()
             .HasForeignKey(x => x.VendorId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Review>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasDefaultValueSql("NEWID()");
            e.Property(x => x.ClientId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Body).HasMaxLength(2000);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => x.BookingId).IsUnique();
            e.HasIndex(x => new { x.VendorId, x.CreatedAt });
            e.HasIndex(x => x.ClientId);
            e.HasOne(x => x.Booking)
             .WithMany()
             .HasForeignKey(x => x.BookingId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Vendor)
             .WithMany()
             .HasForeignKey(x => x.VendorId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<CalendarSecret>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasDefaultValueSql("NEWID()");
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            // 64 chars = SHA-256 hex (lowercase). IsFixedLength gives nchar(64)
            // on SQL Server, slightly faster equality compare than nvarchar.
            e.Property(x => x.TokenHash).HasMaxLength(64).IsFixedLength().IsRequired();
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            // Lookup by hash is the public-feed hot path — must be indexed
            // and unique so two users can't (vanishingly improbable) collide
            // without the second insert failing rather than silently wiring
            // the feed to the wrong user.
            e.HasIndex(x => x.TokenHash).IsUnique();
            e.HasIndex(x => x.UserId);
        });
    }
}
