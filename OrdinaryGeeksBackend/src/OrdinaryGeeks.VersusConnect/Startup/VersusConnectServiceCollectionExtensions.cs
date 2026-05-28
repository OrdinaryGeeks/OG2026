using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrdinaryGeeks.Shared.Identity;
using OrdinaryGeeks.Shared.Media;
using OrdinaryGeeks.VersusConnect.Persistence;
using OrdinaryGeeks.VersusConnect.Services;

namespace OrdinaryGeeks.VersusConnect.Startup;

public static class VersusConnectServiceCollectionExtensions
{
    public static IServiceCollection AddVersusConnectModule(this IServiceCollection services, IConfiguration cfg)
    {
        services.AddDbContext<VersusConnectDbContext>(o =>
            o.UseSqlServer(cfg.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_VersusConnect")));

        // Shared R2 — idempotent; the host may already have registered it
        // for another module. Avatars land under the "versusconnect/" prefix.
        services.AddR2ObjectStorage(cfg);

        services.AddScoped<AvatarUrlResolver>();
        services.AddScoped<PlayerProfileService>();
        services.AddScoped<IReputationService, ReputationService>();
        services.AddScoped<IUserDataPurger, VersusConnectUserDataPurger>();

        // Geocoding proxy. Nominatim's usage policy demands a real User-Agent
        // identifying the application + contact URL — set here once so every
        // outbound request honours it without each call site remembering.
        services.AddHttpClient(NominatimGeocoder.HttpClientName, c =>
        {
            c.BaseAddress = new Uri("https://nominatim.openstreetmap.org/");
            c.DefaultRequestHeaders.UserAgent.ParseAdd(
                "OrdinaryGeeks-VersusConnect/1.0 (+https://www.ordinarygeeks.com)");
            c.DefaultRequestHeaders.Accept.ParseAdd("application/json");
            c.Timeout = TimeSpan.FromSeconds(8);
        });
        services.AddScoped<NominatimGeocoder>();

        return services;
    }
}
