using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrdinaryGeeks.CanvasVoices.Persistence;
using OrdinaryGeeks.CanvasVoices.Services;
using OrdinaryGeeks.Shared.Identity;

namespace OrdinaryGeeks.CanvasVoices.Startup;

public static class CanvasVoicesServiceCollectionExtensions
{
    public static IServiceCollection AddCanvasVoicesModule(this IServiceCollection services, IConfiguration cfg)
    {
        services.AddDbContext<CanvasVoicesDbContext>(o =>
            o.UseSqlServer(cfg.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_CanvasVoices")));
        services.AddScoped<IUserDataPurger, CanvasVoicesUserDataPurger>();
        return services;
    }
}
