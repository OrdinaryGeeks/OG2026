using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrdinaryGeeks.Shared.Startup;
using OrdinaryGeeks.TLife.Domain;
using OrdinaryGeeks.TLife.Persistence;

namespace OrdinaryGeeks.TLife.Services;

/// <summary>
/// Seeds one starter crossword on first run so the section isn't empty
/// before the admin authors anything. Words are themed to the
/// transformative-app vocabulary (strength, mind, nutrition). Idempotent
/// on the CrosswordPuzzles table.
/// </summary>
public class CrosswordSeeder : IStartupTask
{
    private readonly IServiceProvider _services;
    private readonly ILogger<CrosswordSeeder> _log;

    public CrosswordSeeder(IServiceProvider services, ILogger<CrosswordSeeder> log)
    {
        _services = services;
        _log = log;
    }

    public async Task RunAsync(CancellationToken ct)
    {
        using var scope = _services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TLifeDbContext>();

        if (await db.CrosswordPuzzles.AnyAsync(ct))
        {
            _log.LogInformation("Crossword puzzles already present; seeder skipped.");
            return;
        }

        var pairs = new[]
        {
            new WordClue("STRENGTH", "What weightlifters build over months and years"),
            new WordClue("PROTEIN", "Macronutrient found in chicken, fish, and beans"),
            new WordClue("CARDIO", "Heart-rate training, often involving running or cycling"),
            new WordClue("REST", "What happens between sets — and at night"),
            new WordClue("FORM", "Proper technique on a lift"),
            new WordClue("STEADY", "How a calm breath should be"),
            new WordClue("GENTLE", "Kind to yourself, especially on hard days"),
            new WordClue("BREATH", "The first thing meditation teachers point you toward"),
            new WordClue("HOPE", "A four-letter virtue Saint Paul put alongside faith and love"),
            new WordClue("PATIENT", "Quality you need to see real change in your body"),
            new WordClue("WATER", "Drink eight glasses, give or take"),
            new WordClue("OATS", "Slow-burning breakfast grain"),
        };

        var layout = CrosswordGenerator.Generate(pairs, gridSize: 15);
        if (layout.Entries.Count == 0)
        {
            _log.LogWarning("Crossword seeder produced no placements; skipping.");
            return;
        }

        var puzzle = new CrosswordPuzzle
        {
            Name = "Transformation Words — Starter",
            Description = "A first taste of the crossword section: vocabulary from the four pillars — body, community, spirit, mind.",
            Category = "general",
            Difficulty = 2,
            GridSize = layout.GridSize,
            CreatedByUserId = "system",
            IsPublished = true,
        };
        foreach (var e in layout.Entries)
        {
            puzzle.Entries.Add(new CrosswordEntry
            {
                PuzzleId = puzzle.Id,
                Answer = e.Answer,
                Clue = e.Clue,
                StartRow = e.StartRow,
                StartCol = e.StartCol,
                Direction = e.Direction,
                Number = e.Number,
            });
        }
        db.CrosswordPuzzles.Add(puzzle);
        await db.SaveChangesAsync(ct);

        _log.LogInformation(
            "Seeded starter crossword with {n} entries; {d} words dropped.",
            layout.Entries.Count, layout.Dropped.Count);
    }
}
