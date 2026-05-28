using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Budget.Domain;

namespace OrdinaryGeeks.Budget.Persistence;

/// <summary>
/// Budget section DbContext. Extends <see cref="DbContext"/> (NOT IdentityDbContext)
/// per the architecture convention — Identity is owned by <c>AppDbContext</c> in
/// <c>OrdinaryGeeks.Shared</c>. All Budget tables live in the <c>budget</c> schema
/// and migrations are tracked in <c>__EFMigrationsHistory_Budget</c>.
/// </summary>
public class BudgetDbContext : DbContext
{
    public BudgetDbContext(DbContextOptions<BudgetDbContext> options) : base(options) { }

    public DbSet<BudgetSnapshot> Snapshots => Set<BudgetSnapshot>();
    public DbSet<BudgetCapture>  Captures  => Set<BudgetCapture>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        // Required: own schema. The migrations history table name is set in
        // BudgetServiceCollectionExtensions where UseSqlServer is called.
        mb.HasDefaultSchema("budget");

        mb.Entity<BudgetSnapshot>(b =>
        {
            b.ToTable("Snapshots");
            b.HasKey(s => s.UserId);
            b.Property(s => s.UserId).IsRequired().HasMaxLength(450); // matches AspNetUsers.Id
            b.Property(s => s.EncryptedBlob).IsRequired();
            b.Property(s => s.SchemaVersion).HasDefaultValue(1);
            b.Property(s => s.Revision).HasDefaultValue(0);
            b.Property(s => s.UpdatedAt);
        });

        mb.Entity<BudgetCapture>(b =>
        {
            b.ToTable("Captures");
            b.HasKey(c => c.Id);
            b.Property(c => c.UserId).IsRequired().HasMaxLength(450);
            b.Property(c => c.EncryptedBlob).IsRequired();
            b.Property(c => c.SchemaVersion).HasDefaultValue(1);
            b.Property(c => c.Source).HasMaxLength(64);

            // Drain oldest-first per user — index by (UserId, Applied, CapturedAt).
            b.HasIndex(c => new { c.UserId, c.Applied, c.CapturedAt });
        });
    }
}
