using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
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
        // Section seeders run once on first startup via StartupTasksService.
        // Each is idempotent against its own check table — re-runs are no-ops.
        services.AddTransient<IStartupTask, SteepleSeeder>();
        services.AddTransient<IStartupTask, MindSeeder>();
        services.AddTransient<IStartupTask, CrosswordSeeder>();
        return services;
    }
}
