using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrdinaryGeeks.GrillCook.Persistence;
using OrdinaryGeeks.GrillCook.Services;
using OrdinaryGeeks.Shared.Identity;

namespace OrdinaryGeeks.GrillCook.Startup;

/// <summary>
/// Section module registration. The host's Program.cs should do exactly:
///
///   builder.Services.AddGrillCookModule(builder.Configuration);
///
/// This wires up:
///   - GrillCookDbContext using the configured connection string
///     (reads ConnectionStrings:Default — the shared platform connection)
///   - Its own migrations history table __EFMigrationsHistory_GrillCook
///   - GrillCookUserDataPurger registered as an IUserDataPurger
///   - KnowledgeSeederHostedService to upsert curated cards at startup
///
/// Does NOT register MVC controllers — those live in OrdinaryGeeks.Api and
/// the host's AddControllers().AddApplicationPart(...) call should include them.
/// </summary>
public static class GrillCookServiceCollectionExtensions
{
    public const string ConnectionStringName = "Default";

    public static IServiceCollection AddGrillCookModule(this IServiceCollection services, IConfiguration config)
    {
        var connStr = config.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException(
                $"Connection string '{ConnectionStringName}' is required for the GrillCook module.");

        services.AddDbContext<GrillCookDbContext>(opts =>
        {
            opts.UseSqlServer(connStr, sql =>
            {
                sql.MigrationsHistoryTable("__EFMigrationsHistory_GrillCook", "grillcook");
                sql.MigrationsAssembly(typeof(GrillCookDbContext).Assembly.FullName);
            });
        });

        services.AddScoped<IUserDataPurger, GrillCookUserDataPurger>();
        services.AddHostedService<KnowledgeSeederHostedService>();

        return services;
    }
}
