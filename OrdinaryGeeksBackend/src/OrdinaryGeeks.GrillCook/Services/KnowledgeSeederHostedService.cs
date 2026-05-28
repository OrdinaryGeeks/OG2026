using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OrdinaryGeeks.GrillCook.Domain;
using OrdinaryGeeks.GrillCook.Persistence;
using OrdinaryGeeks.GrillCook.Seed;

namespace OrdinaryGeeks.GrillCook.Services;

/// <summary>
/// Hosted service that ensures system seed entries exist on app start.
///
/// Idempotency: looks up by stable Guid. New entries are inserted, existing
/// entries are updated (so we can correct seed data in a future release
/// without losing the row). User-authored entries are never touched.
///
/// Failure of this service does NOT kill the app — cooking still works
/// without the curated catalog. Logged at error and moves on.
/// </summary>
public class KnowledgeSeederHostedService : IHostedService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<KnowledgeSeederHostedService> _log;

    public KnowledgeSeederHostedService(IServiceProvider services, ILogger<KnowledgeSeederHostedService> log)
    {
        _services = services;
        _log = log;
    }

    public async Task StartAsync(CancellationToken ct)
    {
        try
        {
            using var scope = _services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<GrillCookDbContext>();

            var seedIds = DefaultKnowledgeSeed.All.Select(e => e.Id).ToHashSet();

            var existing = await db.KnowledgeEntries
                .Where(e => e.Source == KnowledgeSource.System && seedIds.Contains(e.Id))
                .ToDictionaryAsync(e => e.Id, ct);

            var inserted = 0;
            var updated  = 0;

            foreach (var seed in DefaultKnowledgeSeed.All)
            {
                if (existing.TryGetValue(seed.Id, out var current))
                {
                    // Update field-by-field; preserve CreatedAt and RowVersion.
                    current.Food            = seed.Food;
                    current.Cut             = seed.Cut;
                    current.Method          = seed.Method;
                    current.TempF           = seed.TempF;
                    current.TimeMinutes     = seed.TimeMinutes;
                    current.TimeUnit        = seed.TimeUnit;
                    current.InternalTargetF = seed.InternalTargetF;
                    current.Notes           = seed.Notes;
                    current.UpdatedAt       = DateTime.UtcNow;
                    updated++;
                }
                else
                {
                    db.KnowledgeEntries.Add(seed);
                    inserted++;
                }
            }

            if (inserted + updated > 0)
            {
                await db.SaveChangesAsync(ct);
                _log.LogInformation(
                    "GrillCook seed complete: inserted {Inserted}, updated {Updated}, total {Total}.",
                    inserted, updated, DefaultKnowledgeSeed.All.Count);
            }
        }
        catch (Exception ex)
        {
            // Don't crash the app over a seed failure — cooking still works without it.
            _log.LogError(ex, "GrillCook seeding failed. Curated knowledge cards may be missing.");
        }
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
}
