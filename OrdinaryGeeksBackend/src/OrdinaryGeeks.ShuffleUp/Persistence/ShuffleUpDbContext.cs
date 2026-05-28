using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.ShuffleUp.Domain;

namespace OrdinaryGeeks.ShuffleUp.Persistence;

public class ShuffleUpDbContext : DbContext
{
    public ShuffleUpDbContext(DbContextOptions<ShuffleUpDbContext> options) : base(options) { }

    public DbSet<PlayerWallet> Wallets => Set<PlayerWallet>();
    public DbSet<HandResult> HandResults => Set<HandResult>();
    public DbSet<SpadesGameResult> SpadesGameResults => Set<SpadesGameResult>();
    public DbSet<HeartsGameResult> HeartsGameResults => Set<HeartsGameResult>();
    public DbSet<GinRummyGameResult> GinRummyGameResults => Set<GinRummyGameResult>();
    public DbSet<PokerGameResult> PokerGameResults => Set<PokerGameResult>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.HasDefaultSchema("shuffleup");

        b.Entity<PlayerWallet>(e =>
        {
            e.HasKey(x => x.UserId);
            e.Property(x => x.UserId).HasMaxLength(450);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.Property(x => x.UpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            // Leaderboard reads top balances.
            e.HasIndex(x => x.Chips).IsDescending();
        });

        b.Entity<HandResult>(e =>
        {
            e.HasKey(x => x.HandResultId);
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Outcome).HasMaxLength(20).IsRequired();
            e.Property(x => x.PlayedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            // "my recent hands" lists newest-first per user.
            e.HasIndex(x => new { x.UserId, x.PlayedAt });
        });

        b.Entity<SpadesGameResult>(e =>
        {
            e.HasKey(x => x.SpadesGameResultId);
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.PlayedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => new { x.UserId, x.PlayedAt });
        });

        b.Entity<HeartsGameResult>(e =>
        {
            e.HasKey(x => x.HeartsGameResultId);
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.PlayedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => new { x.UserId, x.PlayedAt });
        });

        b.Entity<GinRummyGameResult>(e =>
        {
            e.HasKey(x => x.GinRummyGameResultId);
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.PlayedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => new { x.UserId, x.PlayedAt });
        });

        b.Entity<PokerGameResult>(e =>
        {
            e.HasKey(x => x.PokerGameResultId);
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Variant).HasMaxLength(20).IsRequired();
            e.Property(x => x.PlayedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => new { x.UserId, x.PlayedAt });
        });
    }
}
