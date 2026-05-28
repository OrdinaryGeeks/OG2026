using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.GrillCook.Domain;

namespace OrdinaryGeeks.GrillCook.Persistence;

/// <summary>
/// EF Core context for the GrillCook section. Per architecture convention:
///   - Default schema: "grillcook"
///   - Migrations history table: "__EFMigrationsHistory_GrillCook" (set in
///     AddGrillCookModule when the DbContext is registered)
/// </summary>
public class GrillCookDbContext : DbContext
{
    public GrillCookDbContext(DbContextOptions<GrillCookDbContext> options) : base(options) { }

    public DbSet<KnowledgeEntry> KnowledgeEntries => Set<KnowledgeEntry>();
    public DbSet<CookSession>    CookSessions    => Set<CookSession>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema("grillcook");

        // ── KnowledgeEntry ─────────────────────────────────────────────
        b.Entity<KnowledgeEntry>(e =>
        {
            e.ToTable("KnowledgeEntries");
            e.HasKey(x => x.Id);

            e.Property(x => x.UserId).HasMaxLength(64);
            e.Property(x => x.Food).IsRequired().HasMaxLength(120);
            e.Property(x => x.Cut).HasMaxLength(120);
            e.Property(x => x.Notes).HasMaxLength(4000);
            e.Property(x => x.TimeUnit).HasMaxLength(40);

            // Store the enum as its stable string form ("grill", "slow-cooker"...).
            e.Property(x => x.Method)
                .HasConversion(
                    m => m.ToWire(),
                    s => CookingMethodExtensions.FromWire(s))
                .HasMaxLength(40)
                .IsRequired();

            e.Property(x => x.Source)
                .HasConversion<string>()
                .HasMaxLength(16)
                .IsRequired();

            e.Property(x => x.RowVersion).IsRowVersion();

            // Query patterns:
            //   1. "show me everything visible to user X" → (UserId == X || Source == System)
            //   2. "card matching food/method" → (Food + Method)
            //   3. "user's overrides for a system card" → (UserId + Food + Method)
            e.HasIndex(x => new { x.UserId, x.Source });
            e.HasIndex(x => new { x.Food, x.Method });
        });

        // ── CookSession ────────────────────────────────────────────────
        b.Entity<CookSession>(e =>
        {
            e.ToTable("CookSessions");
            e.HasKey(x => x.Id);

            e.Property(x => x.UserId).IsRequired().HasMaxLength(64);
            e.Property(x => x.Food).IsRequired().HasMaxLength(120);
            e.Property(x => x.Cut).HasMaxLength(120);
            e.Property(x => x.Notes).HasMaxLength(4000);

            e.Property(x => x.Method)
                .HasConversion(
                    m => m.ToWire(),
                    s => CookingMethodExtensions.FromWire(s))
                .HasMaxLength(40)
                .IsRequired();

            e.Property(x => x.RowVersion).IsRowVersion();

            // Query patterns:
            //   1. "my sessions, newest first" → (UserId + StartedAt desc)
            //   2. "my currently-running session(s)" → (UserId + EndedAt null) ⊂ above
            //   3. "history for this knowledge card" → (UserId + KnowledgeEntryId)
            e.HasIndex(x => new { x.UserId, x.StartedAt });
            e.HasIndex(x => new { x.UserId, x.KnowledgeEntryId });
        });
    }
}
