using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrdinaryGeeks.Shared.Startup;
using OrdinaryGeeks.TLife.Domain;
using OrdinaryGeeks.TLife.Persistence;

namespace OrdinaryGeeks.TLife.Services;

/// <summary>
/// Seeds curated word-lists and brain-teasers for the Mental Challenges
/// section on first run. Idempotent: on a DB that already has any
/// Mind word-list row, the seeder is a no-op.
/// </summary>
public class MindSeeder : IStartupTask
{
    private readonly IServiceProvider _services;
    private readonly ILogger<MindSeeder> _log;

    public MindSeeder(IServiceProvider services, ILogger<MindSeeder> log)
    {
        _services = services;
        _log = log;
    }

    public async Task RunAsync(CancellationToken ct)
    {
        using var scope = _services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TLifeDbContext>();

        if (await db.MindWordLists.AnyAsync(ct))
        {
            _log.LogInformation("Mind word-lists already present; seeder skipped.");
            return;
        }

        var wordLists = new[]
        {
            // Themed to the transformative-app context — every list links
            // semantically to body, community, spirit, or mind.
            new MindWordList
            {
                Slug = "strength-training",
                Name = "Strength Training",
                Description = "Words from the gym floor — equipment, lifts, and the language of resistance training.",
                Category = "fitness",
                SortOrder = 1,
                Words = "SQUAT,BENCH,DEADLIFT,BARBELL,DUMBBELL,KETTLEBELL,LUNGE,PRESS,CURL,ROW,SET,REP,REST,FORM",
            },
            new MindWordList
            {
                Slug = "cardio-and-running",
                Name = "Cardio & Running",
                Description = "Pace yourself — words about cardio, endurance, and the long road.",
                Category = "fitness",
                SortOrder = 2,
                Words = "RUNNING,SPRINT,JOG,PACE,MILE,STRIDE,CADENCE,BREATH,HEART,STAMINA,ENDURE,TRAIL,FINISH",
            },
            new MindWordList
            {
                Slug = "whole-foods",
                Name = "Whole Foods",
                Description = "Real food from real places — produce, grains, and proteins your grandmother would recognize.",
                Category = "nutrition",
                SortOrder = 3,
                Words = "APPLE,BANANA,SPINACH,QUINOA,SALMON,CHICKEN,BROCCOLI,AVOCADO,LENTIL,WALNUT,YOGURT,OATS,KALE,BEANS",
            },
            new MindWordList
            {
                Slug = "kitchen-actions",
                Name = "In the Kitchen",
                Description = "Verbs that turn ingredients into meals.",
                Category = "nutrition",
                SortOrder = 4,
                Words = "CHOP,SLICE,DICE,SAUTE,ROAST,GRILL,STEAM,SIMMER,BOIL,WHISK,KNEAD,SEASON,PLATE,MARINATE",
            },
            new MindWordList
            {
                Slug = "calm-mind",
                Name = "Words for a Calm Mind",
                Description = "Vocabulary for slowing down and noticing.",
                Category = "mindfulness",
                SortOrder = 5,
                Words = "BREATH,PRESENT,STILL,QUIET,FOCUS,NOTICE,PAUSE,EASE,SETTLE,STEADY,GENTLE,KIND,OPEN,HOPE",
            },
            new MindWordList
            {
                Slug = "encouragement",
                Name = "Words of Encouragement",
                Description = "What you'd write on a card to a friend who's struggling.",
                Category = "community",
                SortOrder = 6,
                Words = "BRAVE,STRONG,GROW,RISE,BEGIN,RETURN,FORGIVE,PATIENT,TRUST,HOPE,PROUD,WORTHY,CARE,LIGHT",
            },
        };

        db.MindWordLists.AddRange(wordLists);

        var teasers = new[]
        {
            new MindBrainTeaser
            {
                Category = "lateral",
                Question = "A man pushes his car to a hotel and tells the owner he's bankrupt. Why?",
                Answer = "They're playing Monopoly — he landed on a property he can't afford.",
                Hint = "It's a game, not real life.",
                Difficulty = 2,
            },
            new MindBrainTeaser
            {
                Category = "riddle",
                Question = "I speak without a mouth and hear without ears. I have no body, but I come alive with the wind. What am I?",
                Answer = "An echo.",
                Hint = "You hear me when you shout into a canyon.",
                Difficulty = 2,
            },
            new MindBrainTeaser
            {
                Category = "logic",
                Question = "If two's company and three's a crowd, what are four and five?",
                Answer = "Nine.",
                Hint = "Read the question literally as an arithmetic problem.",
                Difficulty = 1,
            },
            new MindBrainTeaser
            {
                Category = "riddle",
                Question = "The more you take, the more you leave behind. What are they?",
                Answer = "Footsteps.",
                Hint = "You make them when you walk.",
                Difficulty = 2,
            },
            new MindBrainTeaser
            {
                Category = "lateral",
                Question = "A woman shoots her husband, holds him underwater for five minutes, then hangs him. Five minutes later they go out for dinner. How?",
                Answer = "She's a photographer — she shot a photo, developed it in water (the darkroom), and hung it to dry.",
                Hint = "Think of \"shoot\" and \"develop\" in another profession.",
                Difficulty = 3,
            },
            new MindBrainTeaser
            {
                Category = "math",
                Question = "A bat and a ball cost $1.10. The bat costs $1 more than the ball. How much does the ball cost?",
                Answer = "$0.05. (The bat is $1.05, the ball is $0.05, and the difference is $1.00.)",
                Hint = "Don't trust your first instinct — set up the equation.",
                Difficulty = 2,
            },
            new MindBrainTeaser
            {
                Category = "riddle",
                Question = "What has keys but can't open locks?",
                Answer = "A piano.",
                Hint = "It makes music.",
                Difficulty = 1,
            },
            new MindBrainTeaser
            {
                Category = "logic",
                Question = "You have a 3-litre jug and a 5-litre jug, and unlimited water. How do you measure exactly 4 litres?",
                Answer = "Fill the 5-litre jug, pour from it into the 3-litre jug until the 3-litre is full (2 litres left in the 5-litre). Empty the 3-litre, pour the 2 litres into it. Refill the 5-litre and top up the 3-litre from it — 1 litre will pour out, leaving 4 litres in the 5-litre jug.",
                Hint = "Use both jugs together and pour between them.",
                Difficulty = 3,
            },
            new MindBrainTeaser
            {
                Category = "riddle",
                Question = "I'm tall when I'm young, and short when I'm old. What am I?",
                Answer = "A candle.",
                Hint = "I burn at one end.",
                Difficulty = 1,
            },
            new MindBrainTeaser
            {
                Category = "lateral",
                Question = "A man lives on the 20th floor. Every morning he takes the elevator down. When he comes home, he takes the elevator to the 10th floor and walks the rest, unless it's raining — then he rides it all the way up. Why?",
                Answer = "He's short and can only reach the button for the 10th floor. On rainy days he has an umbrella, which he uses to press the 20th-floor button.",
                Hint = "Think about how he reaches the elevator buttons.",
                Difficulty = 3,
            },
            new MindBrainTeaser
            {
                Category = "math",
                Question = "If a hen and a half lays an egg and a half in a day and a half, how many eggs does one hen lay in one day?",
                Answer = "2/3 of an egg per day. (1.5 hens × 1.5 days = 2.25 hen-days for 1.5 eggs, so 1 egg per 1.5 hen-days, or 2/3 of an egg per hen per day.)",
                Hint = "Reduce everything to one hen and one day.",
                Difficulty = 4,
            },
            new MindBrainTeaser
            {
                Category = "trivia",
                Question = "What is the only mammal capable of true sustained flight?",
                Answer = "The bat. (Flying squirrels glide; they don't fly.)",
                Hint = "It's nocturnal and uses echolocation.",
                Difficulty = 1,
            },
            new MindBrainTeaser
            {
                Category = "logic",
                Question = "You're in a room with three light switches. Each controls one of three bulbs in another room you can't see. You can flip the switches as much as you want, but you can only enter the other room once. How do you tell which switch controls which bulb?",
                Answer = "Turn switch 1 on for several minutes, then turn it off. Turn switch 2 on. Enter the room. The lit bulb is switch 2. The warm bulb is switch 1. The cool dark bulb is switch 3.",
                Hint = "Bulbs do something besides light up.",
                Difficulty = 3,
            },
            new MindBrainTeaser
            {
                Category = "riddle",
                Question = "What gets wetter the more it dries?",
                Answer = "A towel.",
                Hint = "You use it after a shower.",
                Difficulty = 1,
            },
            new MindBrainTeaser
            {
                Category = "lateral",
                Question = "A man pushes a wheelbarrow filled with red bricks past a guard at a factory gate. The guard suspects him of stealing something but searches the bricks every day and finds nothing. What is the man stealing?",
                Answer = "Wheelbarrows.",
                Hint = "Look at the whole picture — what is being checked, and what isn't?",
                Difficulty = 2,
            },
        };

        db.MindBrainTeasers.AddRange(teasers);

        await db.SaveChangesAsync(ct);
        _log.LogInformation("Seeded {n} Mind word-lists and {t} brain-teasers.",
            wordLists.Length, teasers.Length);
    }
}
