using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrdinaryGeeks.Arcade.Auth;
using OrdinaryGeeks.Arcade.Events;
using OrdinaryGeeks.Arcade.Options;
using OrdinaryGeeks.Arcade.Persistence;
using OrdinaryGeeks.Arcade.Services;
using OrdinaryGeeks.Arcade.Services.Validation;

// TelemetryRateLimiter lives in OrdinaryGeeks.Arcade.Services; the using
// above already covers it.

namespace OrdinaryGeeks.Arcade.Startup;

public static class ArcadeServiceCollectionExtensions
{
    public static IServiceCollection AddArcadeModule(this IServiceCollection services, IConfiguration cfg)
    {
        services.AddDbContext<ArcadeDbContext>(o =>
            o.UseSqlServer(cfg.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_Arcade")));

        services.Configure<ArcadeAuthOptions>(cfg.GetSection(ArcadeAuthOptions.SectionName));
        services.Configure<GameServerOptions>(cfg.GetSection("Arcade:GameServer"));
        services.Configure<MatchmakingOptions>(cfg.GetSection("Arcade:Matchmaking"));

        services.AddSingleton<ITokenIssuer, TokenIssuer>();
        services.AddSingleton<IEnvelopeValidator>(_ => new EnvelopeValidator(
            Path.Combine(AppContext.BaseDirectory, "contracts")));
        services.AddSingleton<TelemetryRateLimiter>();
        services.AddScoped<SocialEventDispatcher>();

        services.AddSingleton<IGameEventBus, InProcessEventBus>();
        services.AddHostedService<EventBusDrainService>();
        services.AddHostedService<QuestProgressEvaluator>();
        services.AddHostedService<CampaignTriggerEvaluator>();
        services.AddHostedService<MatchmakingWorker>();
        services.AddHostedService<EloWritebackWorker>();

        services.AddSignalR();
        return services;
    }
}
