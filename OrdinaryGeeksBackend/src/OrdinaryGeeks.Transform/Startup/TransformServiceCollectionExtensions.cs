using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrdinaryGeeks.Shared.Media;
using OrdinaryGeeks.Transform.Persistence;

namespace OrdinaryGeeks.Transform.Startup;

public static class TransformServiceCollectionExtensions
{
    public static IServiceCollection AddTransformModule(this IServiceCollection services, IConfiguration cfg)
    {
        services.AddDbContext<TransformDbContext>(o =>
            o.UseSqlServer(cfg.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_Transform")));

        services.AddR2ObjectStorage(cfg);
        return services;
    }
}
