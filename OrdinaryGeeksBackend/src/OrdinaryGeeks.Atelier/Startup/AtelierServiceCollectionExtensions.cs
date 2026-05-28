using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrdinaryGeeks.Atelier.Persistence;
using OrdinaryGeeks.Atelier.Services;
using OrdinaryGeeks.Shared.Identity;

namespace OrdinaryGeeks.Atelier.Startup;

public static class AtelierServiceCollectionExtensions
{
    public static IServiceCollection AddAtelierModule(this IServiceCollection services, IConfiguration cfg)
    {
        services.AddDbContext<AtelierDbContext>(o =>
            o.UseSqlServer(cfg.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_Atelier")));

        services.AddHttpContextAccessor();
        services.AddScoped<CurrentUserAccessor>();
        services.AddScoped<AvailabilityService>();

        var pushOptions = new PushOptions();
        cfg.GetSection("Push").Bind(pushOptions);
        services.AddSingleton(pushOptions);
        services.AddScoped<PushService>();

        services.AddHttpClient("fcm");

        services.AddScoped<IUserDataPurger, AtelierUserDataPurger>();
        return services;
    }
}
