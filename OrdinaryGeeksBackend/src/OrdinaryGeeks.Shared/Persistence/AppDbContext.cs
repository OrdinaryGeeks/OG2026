using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Shared.Identity;

namespace OrdinaryGeeks.Shared.Persistence;

public partial class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Section assemblies register their configurations by calling
        // builder.ApplyConfigurationsFromAssembly(typeof(...).Assembly)
        // via partial method ConfigureSections below. Each section project
        // adds a partial class file that fills in its registrations.
        ConfigureSections(builder);
    }

    partial void ConfigureSections(ModelBuilder builder);
}
