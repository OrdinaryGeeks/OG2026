using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrdinaryGeeks.Shared.Identity;
using OrdinaryGeeks.ShuffleUp.Persistence;
using OrdinaryGeeks.ShuffleUp.Services;

namespace OrdinaryGeeks.ShuffleUp.Startup;

public static class ShuffleUpServiceCollectionExtensions
{
    /// <summary>
    /// Wires the ShuffleUp section module. Call from <c>Program.cs</c>:
    /// <code>builder.Services.AddShuffleUpModule(builder.Configuration);</code>
    /// SignalR is registered once globally by the Arcade module — do NOT call
    /// <c>AddSignalR()</c> here.
    /// </summary>
    public static IServiceCollection AddShuffleUpModule(this IServiceCollection services, IConfiguration cfg)
    {
        services.AddDbContext<ShuffleUpDbContext>(o =>
            o.UseSqlServer(cfg.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_ShuffleUp")));

        services.AddScoped<WalletService>();
        services.AddScoped<IUserDataPurger, ShuffleUpUserDataPurger>();

        // Live table state lives in these process-local singletons (one per game).
        services.AddSingleton<BlackjackTableRegistry>();
        services.AddSingleton<SpadesTableRegistry>();
        services.AddSingleton<HeartsTableRegistry>();
        services.AddSingleton<GinRummyTableRegistry>();
        services.AddSingleton<PokerTableRegistry>();

        return services;
    }
}
