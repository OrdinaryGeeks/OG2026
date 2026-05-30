using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrdinaryGeeks.Goals.Persistence;
using OrdinaryGeeks.Goals.Services;
using OrdinaryGeeks.Shared.Identity;
using OrdinaryGeeks.Shared.Media;

namespace OrdinaryGeeks.Goals.Startup;

public static class GoalsServiceCollectionExtensions
{
    public static IServiceCollection AddGoalsModule(this IServiceCollection services, IConfiguration cfg)
    {
        services.AddDbContext<GoalsDbContext>(o =>
            o.UseSqlServer(cfg.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_Goals")));

        services.AddR2ObjectStorage(cfg);
        services.AddScoped<IUserDataPurger, GoalsUserDataPurger>();
        return services;
    }
}
