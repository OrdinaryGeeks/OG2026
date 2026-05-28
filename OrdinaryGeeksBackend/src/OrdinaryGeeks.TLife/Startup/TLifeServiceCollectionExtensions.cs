using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrdinaryGeeks.Shared.Identity;
using OrdinaryGeeks.Shared.Media;
using OrdinaryGeeks.Shared.Startup;
using OrdinaryGeeks.TLife.Persistence;
using OrdinaryGeeks.TLife.Services;

namespace OrdinaryGeeks.TLife.Startup;

public static class TLifeServiceCollectionExtensions
{
    public static IServiceCollection AddTLifeModule(this IServiceCollection services, IConfiguration cfg)
    {
        services.AddDbContext<TLifeDbContext>(o =>
            o.UseSqlServer(cfg.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_TLife")));
        services.AddScoped<JwtTokenService>();
        services.AddScoped<UsdaSeederService>();
        // R2 object storage backs progress photos. Other sections already
        // register their own R2 client; AddR2ObjectStorage is idempotent on
        // duplicate registration (Try* semantics inside).
        services.AddR2ObjectStorage(cfg);
        // Section seeders run once on first startup via StartupTasksService.
        // Each is idempotent against its own check table — re-runs are no-ops.
        services.AddTransient<IStartupTask, SteepleSeeder>();
        services.AddTransient<IStartupTask, MindSeeder>();
        services.AddTransient<IStartupTask, CrosswordSeeder>();
        // Lets the platform admin's "delete user" sweep TLife rows + R2
        // progress photos as part of the same transaction.
        services.AddScoped<IUserDataPurger, TLifeUserDataPurger>();
        return services;
    }
}
