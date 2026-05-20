using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrdinaryGeeks.CanvasVoices.Persistence;

namespace OrdinaryGeeks.CanvasVoices.Startup;

public static class CanvasVoicesServiceCollectionExtensions
{
    public static IServiceCollection AddCanvasVoicesModule(this IServiceCollection services, IConfiguration cfg)
    {
        services.AddDbContext<CanvasVoicesDbContext>(o =>
            o.UseSqlServer(cfg.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_CanvasVoices")));
        return services;
    }
}
