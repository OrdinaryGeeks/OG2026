using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrdinaryGeeks.Budget.Persistence;
using OrdinaryGeeks.Budget.Services;
using OrdinaryGeeks.Shared.Identity;

namespace OrdinaryGeeks.Budget.Startup;

public static class BudgetServiceCollectionExtensions
{
    /// <summary>
    /// Wires up the Budget section module. Call from <c>Program.cs</c>:
    /// <code>
    /// builder.Services.AddBudgetModule(builder.Configuration);
    /// </code>
    ///
    /// Required config keys:
    /// <list type="bullet">
    ///   <item><c>ConnectionStrings:Default</c> — shared SQL Server</item>
    ///   <item><c>Budget:ServerEncryption:Base64Key</c> — 32-byte base64-encoded AES-256 key</item>
    /// </list>
    /// </summary>
    public static IServiceCollection AddBudgetModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Persistence. Own migrations history table per architecture convention.
        services.AddDbContext<BudgetDbContext>(opts =>
            opts.UseSqlServer(
                configuration.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_Budget")));

        // Server-side encryption.
        services.Configure<BudgetServerEncryptionOptions>(
            configuration.GetSection("Budget:ServerEncryption"));
        services.AddSingleton<BudgetServerEncryption>();

        // Required: register a purger so platform-admin user-delete cleans up our rows.
        services.AddScoped<IUserDataPurger, BudgetUserDataPurger>();

        return services;
    }
}
