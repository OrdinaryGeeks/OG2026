using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OrdinaryGeeks.Arcade.Persistence;
using OrdinaryGeeks.Atelier.Persistence;
using OrdinaryGeeks.CanvasVoices.Persistence;
using OrdinaryGeeks.ImportantDocs.Persistence;
using OrdinaryGeeks.PriceProof.Persistence;
using OrdinaryGeeks.Shared.Identity;
using OrdinaryGeeks.Shared.Persistence;
using OrdinaryGeeks.TLife.Persistence;

namespace OrdinaryGeeks.DbMigrator;

/// <summary>
/// Operational runner for one-off database tasks. Use cases:
///
/// <list type="bullet">
///   <item><c>migrate</c> — applies pending EF migrations to all six
///   DbContexts (Shared/Identity + Arcade/Atelier/TLife/PriceProof/CanvasVoices)
///   against <c>ConnectionStrings:Default</c>. Idempotent — re-running on
///   an up-to-date DB is a no-op.</item>
///   <item><c>import-atelier-users</c> — copies rows from the legacy
///   <c>atelier.Users</c> table into <c>AspNetUsers</c>. Required before
///   cutover from the pre-Identity stack.</item>
/// </list>
///
/// <para>
/// Reads configuration from <c>appsettings.json</c> (in the same folder as
/// the binary), <c>appsettings.{ASPNETCORE_ENVIRONMENT}.json</c>, and
/// environment variables. Connection string keys match the web host so
/// the same secrets work for both.
/// </para>
///
/// <para>Usage: <c>dotnet run --project tools/OrdinaryGeeks.DbMigrator -- &lt;command&gt; [flags]</c></para>
/// </summary>
internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        var (command, rest) = ParseCommand(args);

        // Resolve the command before touching configuration — help and
        // unknown-command paths work on a fresh checkout without any
        // ConnectionStrings:Default in place. Only `migrate` and
        // `import-atelier-users` actually need a database.
        switch (command)
        {
            case null:
            case "help":
            case "--help":
            case "-h":
                return PrintHelp();
            case "migrate":
            case "import-atelier-users":
            case "seed-usda":
                break;
            case "prepare-usda":
                // Pure file-to-file pipeline — never touches the DB, so we
                // run it before any of the EF/Identity wiring below.
                return await new PrepareUsdaCommand(
                    LoggerFactory.Create(b => b.AddSimpleConsole())
                        .CreateLogger("PrepareUsda"))
                    .RunAsync(rest);
            default:
                Console.Error.WriteLine($"Unknown command '{command}'.");
                PrintHelp();
                return 64; // EX_USAGE
        }

        var builder = Host.CreateApplicationBuilder(args);

        // Mirror the web host's connection-string + EF setup. SqlServer is the
        // only supported provider today; if we ever target other providers
        // we'd switch on a config flag here.
        var cs = builder.Configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException(
                "ConnectionStrings:Default is required. Set it in appsettings.json or via env var ConnectionStrings__Default.");

        builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlServer(cs));
        builder.Services.AddDbContext<ArcadeDbContext>(o => o.UseSqlServer(cs));
        builder.Services.AddDbContext<AtelierDbContext>(o => o.UseSqlServer(cs));
        builder.Services.AddDbContext<TLifeDbContext>(o => o.UseSqlServer(cs));
        builder.Services.AddDbContext<PriceProofDbContext>(o => o.UseSqlServer(cs));
        builder.Services.AddDbContext<CanvasVoicesDbContext>(o => o.UseSqlServer(cs));
        builder.Services.AddDbContext<ImportantDocsDbContext>(o => o.UseSqlServer(cs));

        // Identity bits so the importer can use UserManager<ApplicationUser>
        // to create users with the same password-hash format as the web host.
        // No token providers — the migrator never generates email-confirmation
        // or password-reset tokens; imported users go through the API for that.
        builder.Services.AddIdentityCore<ApplicationUser>()
            .AddEntityFrameworkStores<AppDbContext>();

        var host = builder.Build();
        var logger = host.Services.GetRequiredService<ILoggerFactory>()
            .CreateLogger("DbMigrator");

        try
        {
            return command switch
            {
                "migrate" => await new MigrateCommand(host.Services, logger).RunAsync(rest),
                "import-atelier-users" => await new AtelierUserImportCommand(host.Services, logger).RunAsync(rest),
                "seed-usda" => await new SeedUsdaCommand(host.Services, logger).RunAsync(rest),
                _ => throw new InvalidOperationException($"Unreachable: command '{command}' should have been filtered above."),
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "DbMigrator command {Command} failed.", command);
            return 1;
        }
    }

    private static (string? command, string[] rest) ParseCommand(string[] args)
    {
        if (args.Length == 0) return (null, Array.Empty<string>());
        return (args[0], args[1..]);
    }

    private static int PrintHelp()
    {
        Console.WriteLine("""
            OrdinaryGeeks.DbMigrator — operational DB runner.

            Usage:
              migrate                          Apply pending EF migrations for all 6 contexts.
              import-atelier-users [--dry-run] Import legacy atelier.Users into AspNetUsers.
                                               --dry-run reads + plans without writing.
              prepare-usda --input <dir>       Convert a raw USDA Branded Foods CSV bundle
                            [--output <path>]  (unzipped from fdc.nal.usda.gov) into the
                            [--max N]          curated CSV vendored under data/usda/.
                                               Default --max 20000.
              seed-usda    [--csv <path>]      Upsert the vendored curated CSV into the
                                               TLife GlobalFoodItems table.
              help                             Show this message.

            Configuration:
              ConnectionStrings:Default        SQL Server connection (required for migrate /
                                               import-atelier-users / seed-usda).
              AtelierUserImport:ConnectionString
                                               Optional separate source DB. If unset, the
                                               importer queries the same DB as Default.
              AtelierUserImport:Schema         Source schema name. Default 'atelier_legacy'.
              AtelierUserImport:Table          Source table name. Default 'Users'.
            """);
        return 0;
    }
}
