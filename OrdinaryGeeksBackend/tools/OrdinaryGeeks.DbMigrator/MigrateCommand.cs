using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrdinaryGeeks.Arcade.Persistence;
using OrdinaryGeeks.Atelier.Persistence;
using OrdinaryGeeks.CanvasVoices.Persistence;
using OrdinaryGeeks.ImportantDocs.Persistence;
using OrdinaryGeeks.PriceProof.Persistence;
using OrdinaryGeeks.Shared.Persistence;
using OrdinaryGeeks.TLife.Persistence;

namespace OrdinaryGeeks.DbMigrator;

/// <summary>
/// Applies pending EF migrations to each of the six contexts in dependency
/// order: AppDbContext first (Identity tables live in <c>dbo</c> and are
/// referenced by FK-by-string from section schemas), then the five section
/// contexts in any order (their schemas are isolated).
///
/// <para>
/// Re-runnable: <c>Database.Migrate()</c> is idempotent. If a context has
/// no pending migrations the call is a no-op (one round-trip to read
/// <c>__EFMigrationsHistory</c>).
/// </para>
/// </summary>
internal sealed class MigrateCommand
{
    private readonly IServiceProvider _services;
    private readonly ILogger _log;

    public MigrateCommand(IServiceProvider services, ILogger log)
    {
        _services = services;
        _log = log;
    }

    public async Task<int> RunAsync(string[] _)
    {
        await using var scope = _services.CreateAsyncScope();
        var sp = scope.ServiceProvider;

        // Order matters: Identity first because section FKs reference it.
        await MigrateOneAsync<AppDbContext>(sp, "AppDbContext (Identity)");
        await MigrateOneAsync<ArcadeDbContext>(sp, "ArcadeDbContext");
        await MigrateOneAsync<AtelierDbContext>(sp, "AtelierDbContext");
        await MigrateOneAsync<TLifeDbContext>(sp, "TLifeDbContext");
        await MigrateOneAsync<PriceProofDbContext>(sp, "PriceProofDbContext");
        await MigrateOneAsync<CanvasVoicesDbContext>(sp, "CanvasVoicesDbContext");
        await MigrateOneAsync<ImportantDocsDbContext>(sp, "ImportantDocsDbContext");

        _log.LogInformation("All migrations applied.");
        return 0;
    }

    private async Task MigrateOneAsync<TContext>(IServiceProvider sp, string label)
        where TContext : DbContext
    {
        var ctx = sp.GetRequiredService<TContext>();
        var pending = (await ctx.Database.GetPendingMigrationsAsync()).ToList();
        if (pending.Count == 0)
        {
            _log.LogInformation("{Label}: already up to date.", label);
            return;
        }
        _log.LogInformation("{Label}: applying {Count} pending migration(s): {Names}",
            label, pending.Count, string.Join(", ", pending));
        await ctx.Database.MigrateAsync();
        _log.LogInformation("{Label}: done.", label);
    }
}
