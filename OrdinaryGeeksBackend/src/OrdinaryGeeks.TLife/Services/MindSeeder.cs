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
            new MindWordList
            {
                Slug = "rest-and-recovery",
                Name = "Rest & Recovery",
                Description = "The other half of training — sleep, repair, and the days you take it easy.",
                Category = "fitness",
                SortOrder = 7,
                Words = "SLEEP,DREAM,REST,RECOVER,STRETCH,RELAX,UNWIND,NAP,CALM,REPAIR,RENEW,SETTLE,MOBILITY",
            },
            new MindWordList
            {
                Slug = "hydration",
                Name = "Stay Hydrated",
                Description = "Water, tea, and everything you sip through the day.",
                Category = "nutrition",
                SortOrder = 8,
                Words = "WATER,HYDRATE,GREEN,HERBAL,BROTH,INFUSE,SIP,REFILL,FLASK,THIRST,LEMON,GINGER",
            },
            new MindWordList
            {
                Slug = "yoga-and-stretching",
                Name = "Yoga & Stretching",
                Description = "Poses and shapes from the mat — breath, balance, and the long stretch.",
                Category = "mindfulness",
                SortOrder = 9,
                Words = "YOGA,POSE,FLOW,WARRIOR,COBRA,PLANK,BRIDGE,CHILD,TWIST,FOLD,BALANCE,BREATHE",
            },
            new MindWordList
            {
                Slug = "gratitude",
                Name = "Words of Gratitude",
                Description = "Vocabulary for noticing and naming what's already good.",
                Category = "mindfulness",
                SortOrder = 10,
                Words = "THANKS,GRATEFUL,BLESSING,PRESENT,ENOUGH,SAVOR,NOTICE,GIVE,SHARE,WARMTH,GRACE,JOY",
            },
            new MindWordList
            {
                Slug = "herbs-and-spices",
                Name = "Herbs & Spices",
                Description = "What turns a plain plate into a real meal.",
                Category = "nutrition",
                SortOrder = 11,
                Words = "BASIL,THYME,GINGER,GARLIC,PEPPER,CUMIN,PAPRIKA,OREGANO,MINT,SAGE,CHILI,TURMERIC",
            },
            new MindWordList
            {
                Slug = "setting-goals",
                Name = "Setting Goals",
                Description = "The language of getting somewhere — plan, commit, and keep the streak alive.",
                Category = "community",
                SortOrder = 12,
                Words = "GOAL,PLAN,FOCUS,HABIT,STREAK,COMMIT,REVIEW,ADJUST,TRACK,REWARD,STEADY,FINISH",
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
            new MindBrainTeaser
            {
                Category = "riddle",
                Question = "What has to be broken before you can use it?",
                Answer = "An egg.",
                Hint = "You'll find it at breakfast.",
                Difficulty = 1,
            },
            new MindBrainTeaser
            {
                Category = "riddle",
                Question = "What has a head and a tail but no body?",
                Answer = "A coin.",
                Hint = "You might flip it to decide something.",
                Difficulty = 1,
            },
            new MindBrainTeaser
            {
                Category = "riddle",
                Question = "What has hands but cannot clap?",
                Answer = "A clock.",
                Hint = "It also has a face.",
                Difficulty = 1,
            },
            new MindBrainTeaser
            {
                Category = "riddle",
                Question = "What can travel all around the world while staying in one corner?",
                Answer = "A postage stamp.",
                Hint = "It rides in the corner of an envelope.",
                Difficulty = 2,
            },
            new MindBrainTeaser
            {
                Category = "riddle",
                Question = "What has a neck but no head?",
                Answer = "A bottle.",
                Hint = "You might drink from it.",
                Difficulty = 1,
            },
            new MindBrainTeaser
            {
                Category = "logic",
                Question = "How many months of the year have 28 days?",
                Answer = "All twelve — every month has at least 28 days.",
                Hint = "Don't stop at February.",
                Difficulty = 1,
            },
            new MindBrainTeaser
            {
                Category = "logic",
                Question = "A farmer has 17 sheep. All but 9 run away. How many sheep does he have left?",
                Answer = "Nine.",
                Hint = "Read \"all but nine\" carefully.",
                Difficulty = 1,
            },
            new MindBrainTeaser
            {
                Category = "math",
                Question = "I am an odd number. Remove one letter and I become even. What number am I?",
                Answer = "Seven — remove the \"s\" and you get \"even.\"",
                Hint = "Think about the spelling, not the value.",
                Difficulty = 2,
            },
            new MindBrainTeaser
            {
                Category = "math",
                Question = "Using only addition, can you add eight 8s to make exactly 1,000?",
                Answer = "Yes: 888 + 88 + 8 + 8 + 8 = 1,000.",
                Hint = "Group some of the 8s into larger numbers.",
                Difficulty = 3,
            },
            new MindBrainTeaser
            {
                Category = "math",
                Question = "A clock takes 6 seconds to strike 6 o'clock. How long does it take to strike 12 o'clock?",
                Answer = "13.2 seconds. Six strikes have 5 gaps between them (6 seconds = 1.2 seconds per gap); twelve strikes have 11 gaps, so 11 × 1.2 = 13.2 seconds.",
                Hint = "Count the gaps between the strikes, not the strikes themselves.",
                Difficulty = 4,
            },
            new MindBrainTeaser
            {
                Category = "lateral",
                Question = "Two fathers and two sons go fishing. Each catches one fish, but they bring home only three fish. None was lost or eaten. How?",
                Answer = "There were only three people: a grandfather, his son, and his grandson — two fathers and two sons.",
                Hint = "One person is counted twice.",
                Difficulty = 2,
            },
            new MindBrainTeaser
            {
                Category = "lateral",
                Question = "Forward I'm heavy, but backward I'm not. What am I?",
                Answer = "The word \"ton\" — spelled backward it reads \"not.\"",
                Hint = "It's a word, and you should read it in reverse.",
                Difficulty = 3,
            },
            new MindBrainTeaser
            {
                Category = "logic",
                Question = "A man builds a rectangular house with all four walls facing south. A bear wanders past. What color is the bear?",
                Answer = "White — the only place all four walls can face south is the North Pole, so it's a polar bear.",
                Hint = "Where on Earth can every wall face the same direction?",
                Difficulty = 3,
            },
            new MindBrainTeaser
            {
                Category = "trivia",
                Question = "What is the largest organ of the human body?",
                Answer = "The skin.",
                Hint = "You can see all of it.",
                Difficulty = 1,
            },
            new MindBrainTeaser
            {
                Category = "trivia",
                Question = "What is the only food that, stored properly, never spoils?",
                Answer = "Honey — sealed jars have been found still edible after thousands of years.",
                Hint = "Bees make it.",
                Difficulty = 2,
            },
        };

        db.MindBrainTeasers.AddRange(teasers);

        await db.SaveChangesAsync(ct);
        _log.LogInformation("Seeded {n} Mind word-lists and {t} brain-teasers.",
            wordLists.Length, teasers.Length);
    }
}
