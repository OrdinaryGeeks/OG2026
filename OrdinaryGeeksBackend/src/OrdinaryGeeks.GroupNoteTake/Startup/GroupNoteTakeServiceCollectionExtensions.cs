using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrdinaryGeeks.GroupNoteTake.Persistence;
using OrdinaryGeeks.GroupNoteTake.Services;
using OrdinaryGeeks.Shared.Identity;

namespace OrdinaryGeeks.GroupNoteTake.Startup;

public static class GroupNoteTakeServiceCollectionExtensions
{
    /// <summary>
    /// Wires up the GroupNoteTake section module. Call from <c>Program.cs</c>:
    /// <code>
    /// builder.Services.AddGroupNoteTakeModule(builder.Configuration);
    /// </code>
    ///
    /// Required config keys:
    /// <list type="bullet">
    ///   <item><c>ConnectionStrings:Default</c> - shared SQL Server</item>
    /// </list>
    /// Optional config (for prod push):
    /// <list type="bullet">
    ///   <item><c>GroupNoteTake:Push:Mode</c> - "Fcm" or "Logging" (default Logging)</item>
    ///   <item><c>GroupNoteTake:Push:Fcm:ProjectId</c></item>
    ///   <item><c>GroupNoteTake:Push:Fcm:ServiceAccountKeyPath</c></item>
    /// </list>
    /// </summary>
    public static IServiceCollection AddGroupNoteTakeModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Persistence. Own migrations history table per architecture convention.
        services.AddDbContext<GroupNoteTakeDbContext>(opts =>
            opts.UseSqlServer(
                configuration.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_GroupNoteTake")));

        services.AddScoped<GroupAccessService>();

        // Required: register a purger so platform-admin user-delete cleans up our rows.
        services.AddScoped<IUserDataPurger, GroupNoteTakeUserDataPurger>();

        return services;
    }
}
