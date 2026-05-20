using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrdinaryGeeks.TLife.Persistence;
using OrdinaryGeeks.TLife.Services;

namespace OrdinaryGeeks.DbMigrator;

/// <summary>
/// CLI wrapper around <see cref="UsdaSeederService"/>. Reads the curated
/// USDA Branded Foods CSV from disk and upserts each row into the
/// <c>GlobalFoodItems</c> table. Equivalent to hitting the
/// <c>POST /api/tlife/admin/global-foods/seed-usda</c> endpoint, but
/// usable without a running API host.
///
/// <para>
/// Usage: <c>seed-usda [--csv &lt;path&gt;]</c>. Default CSV path is
/// <c>OrdinaryGeeksBackend/data/usda/branded_foods_curated.csv</c>,
/// resolved relative to the current working directory.
/// </para>
/// </summary>
internal sealed class SeedUsdaCommand
{
    private readonly IServiceProvider _services;
    private readonly ILogger _log;

    public SeedUsdaCommand(IServiceProvider services, ILogger log)
    {
        _services = services;
        _log = log;
    }

    public async Task<int> RunAsync(string[] args)
    {
        var csvPath = ResolveCsvPath(args);
        _log.LogInformation("seed-usda: csv={Path}", csvPath);

        await using var scope = _services.CreateAsyncScope();
        var sp = scope.ServiceProvider;

        // We don't construct UsdaSeederService through DI here because the
        // DbMigrator host doesn't pull in TLife's AddTLifeModule extension
        // (that would also try to add hosted seeders). Hand-wiring keeps the
        // dependency surface minimal: a DbContext + a logger.
        var db = sp.GetRequiredService<TLifeDbContext>();
        var seederLogger = sp.GetRequiredService<ILoggerFactory>()
            .CreateLogger<UsdaSeederService>();
        var seeder = new UsdaSeederService(db, seederLogger);

        var result = await seeder.RunAsync(csvPath, curatedByUserId: null);
        _log.LogInformation(
            "seed-usda: complete. created={Created} updated={Updated}",
            result.Created, result.Updated);
        return 0;
    }

    private static string ResolveCsvPath(string[] args)
    {
        for (var i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "--csv") return Path.GetFullPath(args[i + 1]);
        }
        // Default: walk up from CWD looking for the vendored CSV so the
        // command works both from the repo root and from the DbMigrator
        // project directory.
        var probe = new DirectoryInfo(Directory.GetCurrentDirectory());
        for (var depth = 0; depth < 6 && probe != null; depth++)
        {
            var candidate = Path.Combine(
                probe.FullName,
                "OrdinaryGeeksBackend", "data", "usda",
                "branded_foods_curated.csv");
            if (File.Exists(candidate)) return candidate;

            candidate = Path.Combine(
                probe.FullName, "data", "usda", "branded_foods_curated.csv");
            if (File.Exists(candidate)) return candidate;

            probe = probe.Parent;
        }
        // Last-ditch: return the expected location so the seeder's
        // FileNotFoundException message points at the right place.
        return Path.GetFullPath(Path.Combine(
            Directory.GetCurrentDirectory(),
            "OrdinaryGeeksBackend", "data", "usda",
            "branded_foods_curated.csv"));
    }
}
