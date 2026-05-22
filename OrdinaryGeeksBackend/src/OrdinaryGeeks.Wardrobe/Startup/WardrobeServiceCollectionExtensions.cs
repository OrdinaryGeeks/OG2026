using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrdinaryGeeks.Shared.Media;
using OrdinaryGeeks.Wardrobe.Persistence;

namespace OrdinaryGeeks.Wardrobe.Startup;

public static class WardrobeServiceCollectionExtensions
{
    public static IServiceCollection AddWardrobeModule(this IServiceCollection services, IConfiguration cfg)
    {
        services.AddDbContext<WardrobeDbContext>(o =>
            o.UseSqlServer(cfg.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_Wardrobe")));

        services.AddR2ObjectStorage(cfg);
        return services;
    }
}
