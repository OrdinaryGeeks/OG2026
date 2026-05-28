using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Casino.Domain;

namespace OrdinaryGeeks.Casino.Persistence;

/// <summary>
/// Casino section DbContext. Extends <see cref="DbContext"/> (NOT IdentityDbContext)
/// per the architecture convention — Identity is owned by <c>AppDbContext</c> in
/// <c>OrdinaryGeeks.Shared</c>. All Casino tables live in the <c>casino</c> schema
/// and migrations are tracked in <c>__EFMigrationsHistory_Casino</c> (history table
/// name set in <c>CasinoServiceCollectionExtensions</c> where UseSqlServer is called).
/// </summary>
public class CasinoDbContext : DbContext
{
    public CasinoDbContext(DbContextOptions<CasinoDbContext> options) : base(options) { }

    public DbSet<CasinoSession> Sessions => Set<CasinoSession>();
    public DbSet<SessionEvent>  Events   => Set<SessionEvent>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        // Required: own schema.
        mb.HasDefaultSchema("casino");

        mb.Entity<CasinoSession>(b =>
        {
            b.ToTable("Sessions");
            b.HasKey(s => s.Id);
            b.Property(s => s.UserId).IsRequired().HasMaxLength(450); // matches AspNetUsers.Id
            b.Property(s => s.CasinoName).IsRequired().HasMaxLength(120);
            b.Property(s => s.PrimaryGame).HasMaxLength(60);
            b.Property(s => s.BuyIn).HasPrecision(18, 2);
            b.Property(s => s.CashOut).HasPrecision(18, 2);
            b.Property(s => s.Notes).HasMaxLength(1000);
            b.Property(s => s.Status).HasConversion<int>();

            // List + filter: a user's sessions, newest first, optionally by status.
            b.HasIndex(s => new { s.UserId, s.StartedAt });
            b.HasIndex(s => new { s.UserId, s.Status });
        });

        mb.Entity<SessionEvent>(b =>
        {
            b.ToTable("Events");
            b.HasKey(e => e.Id);
            b.Property(e => e.UserId).IsRequired().HasMaxLength(450);
            b.Property(e => e.Game).IsRequired().HasMaxLength(60);
            b.Property(e => e.Amount).HasPrecision(18, 2);
            b.Property(e => e.Note).HasMaxLength(500);

            b.HasOne(e => e.Session)
                .WithMany(s => s.Events)
                .HasForeignKey(e => e.SessionId)
                .OnDelete(DeleteBehavior.Cascade);

            // Per-session timeline and per-user stats aggregation.
            b.HasIndex(e => new { e.SessionId, e.At });
            b.HasIndex(e => new { e.UserId, e.At });
        });
    }
}
