using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Shared.Identity;

namespace OrdinaryGeeks.Shared.Persistence;

public partial class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<UserSection> UserSections => Set<UserSection>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<UserSection>(b =>
        {
            b.ToTable("UserSections");
            b.HasKey(x => new { x.UserId, x.Section });
            b.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            b.Property(x => x.Section).HasMaxLength(32).IsRequired();
            b.Property(x => x.EnabledAt).HasDefaultValueSql("SYSUTCDATETIME()");
            b.HasIndex(x => x.UserId);
        });

        // Section assemblies register their configurations by calling
        // builder.ApplyConfigurationsFromAssembly(typeof(...).Assembly)
        // via partial method ConfigureSections below. Each section project
        // adds a partial class file that fills in its registrations.
        ConfigureSections(builder);
    }

    partial void ConfigureSections(ModelBuilder builder);
}
