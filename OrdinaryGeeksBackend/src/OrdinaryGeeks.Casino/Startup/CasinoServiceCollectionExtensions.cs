using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrdinaryGeeks.Casino.Persistence;
using OrdinaryGeeks.Casino.Services;
using OrdinaryGeeks.Shared.Identity;

namespace OrdinaryGeeks.Casino.Startup;

public static class CasinoServiceCollectionExtensions
{
    /// <summary>
    /// Wires up the Casino section module. Call from <c>Program.cs</c>:
    /// <code>
    /// builder.Services.AddCasinoModule(builder.Configuration);
    /// </code>
    ///
    /// Required config keys:
    /// <list type="bullet">
    ///   <item><c>ConnectionStrings:Default</c> — shared SQL Server</item>
    /// </list>
    /// </summary>
    public static IServiceCollection AddCasinoModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Persistence. Own migrations history table per architecture convention.
        services.AddDbContext<CasinoDbContext>(opts =>
            opts.UseSqlServer(
                configuration.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_Casino")));

        // Required: register a purger so platform-admin user-delete cleans up our rows.
        services.AddScoped<IUserDataPurger, CasinoUserDataPurger>();

        return services;
    }
}
