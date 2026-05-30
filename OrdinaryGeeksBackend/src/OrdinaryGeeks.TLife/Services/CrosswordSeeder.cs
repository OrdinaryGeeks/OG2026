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

        var specs = new[]
        {
            new PuzzleSpec(
                "Transformation Words — Starter",
                "A first taste of the crossword section: vocabulary from the four pillars — body, community, spirit, mind.",
                "general", 2,
                new[]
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
                }),
            new PuzzleSpec(
                "Strength & Movement",
                "Lifts, drills, and the language of the gym floor.",
                "fitness", 2,
                new[]
                {
                    new WordClue("SQUAT", "Lower-body lift where you sit back and stand up"),
                    new WordClue("LUNGE", "Step forward and drop the back knee"),
                    new WordClue("PLANK", "Hold your body straight on forearms and toes"),
                    new WordClue("BARBELL", "Loaded steel bar you lift with both hands"),
                    new WordClue("DUMBBELL", "Single hand weight"),
                    new WordClue("BURPEE", "Squat, kick back, push-up, and jump — all in one"),
                    new WordClue("SPRINT", "An all-out short run"),
                    new WordClue("STRETCH", "What you do to lengthen a tight muscle"),
                    new WordClue("POSTURE", "How you hold your spine when standing tall"),
                    new WordClue("TEMPO", "The speed you control a rep at"),
                    new WordClue("WARMUP", "Easy movement before the hard work"),
                    new WordClue("CORE", "The midsection muscles a plank trains"),
                }),
            new PuzzleSpec(
                "Whole-Food Kitchen",
                "Real ingredients and the verbs that turn them into meals.",
                "nutrition", 2,
                new[]
                {
                    new WordClue("SPINACH", "Leafy green Popeye swore by"),
                    new WordClue("QUINOA", "Protein-rich seed cooked like a grain"),
                    new WordClue("SALMON", "Pink fish rich in omega-3s"),
                    new WordClue("AVOCADO", "Creamy green fruit for toast and guacamole"),
                    new WordClue("LENTIL", "Tiny legume for hearty soups"),
                    new WordClue("YOGURT", "Cultured dairy, good with berries"),
                    new WordClue("BROCCOLI", "Little green trees on your plate"),
                    new WordClue("ALMOND", "Tree nut, or the milk made from it"),
                    new WordClue("OATMEAL", "Warm breakfast made from oats"),
                    new WordClue("ROAST", "Cook in a hot, dry oven"),
                    new WordClue("SIMMER", "Cook gently just below a boil"),
                    new WordClue("SEASON", "Add salt, pepper, and spice"),
                }),
            new PuzzleSpec(
                "A Quiet Mind",
                "Words for slowing down, paying attention, and being kind to yourself.",
                "mindfulness", 1,
                new[]
                {
                    new WordClue("BREATH", "What meditation teachers point you toward first"),
                    new WordClue("STILL", "Calm and unmoving"),
                    new WordClue("FOCUS", "Where you place your attention"),
                    new WordClue("PRESENT", "Fully here, in this moment"),
                    new WordClue("GRATEFUL", "Thankful for what you have"),
                    new WordClue("PATIENCE", "Calm waiting without complaint"),
                    new WordClue("NOTICE", "To become aware of something"),
                    new WordClue("PAUSE", "A short, deliberate stop"),
                    new WordClue("GENTLE", "Soft and kind, even with yourself"),
                    new WordClue("STEADY", "Firm and unwavering"),
                    new WordClue("CALM", "Free from stress or worry"),
                    new WordClue("REST", "What both muscles and minds need"),
                }),
        };

        var seeded = 0;
        foreach (var spec in specs)
        {
            var layout = CrosswordGenerator.Generate(spec.Pairs, gridSize: 15);
            if (layout.Entries.Count == 0)
            {
                _log.LogWarning("Crossword \"{name}\" produced no placements; skipping.", spec.Name);
                continue;
            }

            var puzzle = new CrosswordPuzzle
            {
                Name = spec.Name,
                Description = spec.Description,
                Category = spec.Category,
                Difficulty = spec.Difficulty,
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
            seeded++;
        }

        if (seeded == 0)
        {
            _log.LogWarning("Crossword seeder placed no puzzles; nothing saved.");
            return;
        }

        await db.SaveChangesAsync(ct);
        _log.LogInformation("Seeded {n} starter crosswords.", seeded);
    }

    private record PuzzleSpec(
        string Name, string Description, string Category, int Difficulty, WordClue[] Pairs);
}
