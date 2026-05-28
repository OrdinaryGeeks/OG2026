using OrdinaryGeeks.GrillCook.Domain;

namespace OrdinaryGeeks.GrillCook.Seed;

/// <summary>
/// Curated default cooking guidance. Sourced from USDA safe-temperature
/// recommendations and widely-published grilling/roasting references
/// (Weber, ThermoWorks, Cook's Illustrated guidelines).
///
/// Times here are intentionally rough — every grill runs different, every
/// piece of meat is a different thickness. The user is expected to record
/// their own actual cook times in CookSessions and build personalized
/// override entries over time.
///
/// IDs are stable Guids generated once and pinned here so seeding is
/// idempotent — re-running on a populated DB updates without duplicating.
/// </summary>
public static class DefaultKnowledgeSeed
{
    public static IReadOnlyList<KnowledgeEntry> All { get; } = new[]
    {
        // ── Chicken ───────────────────────────────────────────────────
        New("9b1c7f01-1111-4001-8001-000000000001", "Chicken", "Breast, boneless skinless",
            CookingMethod.Grill, tempF: 450, timeMin: 6, timeUnit: "per side",
            internalF: 165,
            notes: "Pound to even thickness for uniform cooking. Rest 3 minutes."),
        New("9b1c7f01-1111-4001-8001-000000000002", "Chicken", "Breast, boneless skinless",
            CookingMethod.Oven, tempF: 425, timeMin: 20, timeUnit: "total",
            internalF: 165,
            notes: "Brush with oil, salt+pepper. Check at 18 min — overcooked chicken dries fast."),
        New("9b1c7f01-1111-4001-8001-000000000003", "Chicken", "Thighs, bone-in skin-on",
            CookingMethod.Grill, tempF: 400, timeMin: 12, timeUnit: "per side",
            internalF: 175,
            notes: "Thighs are forgiving — pull at 175°F for ideal texture."),
        New("9b1c7f01-1111-4001-8001-000000000004", "Chicken", "Whole, ~4 lb",
            CookingMethod.Oven, tempF: 425, timeMin: 75, timeUnit: "total",
            internalF: 165,
            notes: "Spatchcock for even cooking. Internal temp at thickest part of thigh, not touching bone."),
        New("9b1c7f01-1111-4001-8001-000000000005", "Chicken", "Wings",
            CookingMethod.AirFryer, tempF: 400, timeMin: 22, timeUnit: "total",
            internalF: 165,
            notes: "Shake basket halfway. Toss in sauce after, not before."),

        // ── Beef ──────────────────────────────────────────────────────
        New("9b1c7f01-2222-4001-8001-000000000001", "Beef", "Steak, ribeye 1.5\"",
            CookingMethod.Grill, tempF: 500, timeMin: 4, timeUnit: "per side",
            internalF: 130,
            notes: "Medium-rare. Let rest 5 min — internal will rise 5°F off heat."),
        New("9b1c7f01-2222-4001-8001-000000000002", "Beef", "Steak, sirloin 1\"",
            CookingMethod.Stove, tempF: 500, timeMin: 3, timeUnit: "per side",
            internalF: 130,
            notes: "Cast iron, oil right before. Don't flip until it releases cleanly."),
        New("9b1c7f01-2222-4001-8001-000000000003", "Beef", "Burgers, 1/3 lb",
            CookingMethod.Grill, tempF: 450, timeMin: 4, timeUnit: "per side",
            internalF: 160,
            notes: "USDA requires 160°F for ground beef — non-negotiable for safety."),
        New("9b1c7f01-2222-4001-8001-000000000004", "Beef", "Roast, chuck 3 lb",
            CookingMethod.SlowCooker, tempF: 200, timeMin: 480, timeUnit: "total (low)",
            internalF: 195,
            notes: "8 hours on low. Pulls apart cleanly when collagen has rendered."),
        New("9b1c7f01-2222-4001-8001-000000000005", "Beef", "Brisket",
            CookingMethod.Smoker, tempF: 225, timeMin: 60, timeUnit: "per pound",
            internalF: 203,
            notes: "Wrap in butcher paper after the stall (~165°F internal). Rest 1 hour minimum."),

        // ── Pork ──────────────────────────────────────────────────────
        New("9b1c7f01-3333-4001-8001-000000000001", "Pork", "Chops, 1\" bone-in",
            CookingMethod.Grill, tempF: 450, timeMin: 5, timeUnit: "per side",
            internalF: 145,
            notes: "USDA lowered pork to 145°F in 2011. A blush of pink is safe and juicy."),
        New("9b1c7f01-3333-4001-8001-000000000002", "Pork", "Tenderloin",
            CookingMethod.Oven, tempF: 425, timeMin: 22, timeUnit: "total",
            internalF: 145,
            notes: "Sear first if you want a crust. Rest 5 min."),
        New("9b1c7f01-3333-4001-8001-000000000003", "Pork", "Shoulder/butt",
            CookingMethod.Smoker, tempF: 225, timeMin: 90, timeUnit: "per pound",
            internalF: 203,
            notes: "Probe slides in like warm butter at 200-205°F."),
        New("9b1c7f01-3333-4001-8001-000000000004", "Pork", "Bacon",
            CookingMethod.Oven, tempF: 400, timeMin: 18, timeUnit: "total",
            internalF: null,
            notes: "On a wire rack over a sheet pan. Less mess than the stovetop."),

        // ── Seafood ───────────────────────────────────────────────────
        New("9b1c7f01-4444-4001-8001-000000000001", "Salmon", "Filet, skin-on 1\"",
            CookingMethod.Grill, tempF: 400, timeMin: 4, timeUnit: "per side",
            internalF: 125,
            notes: "Start skin-side down on oiled grates. 125°F = medium, flakes just."),
        New("9b1c7f01-4444-4001-8001-000000000002", "Salmon", "Filet",
            CookingMethod.Oven, tempF: 425, timeMin: 12, timeUnit: "total",
            internalF: 125,
            notes: "Roast on parchment. Don't overcook — salmon goes from perfect to dry in 90 seconds."),
        New("9b1c7f01-4444-4001-8001-000000000003", "Shrimp", "Peeled, deveined",
            CookingMethod.Stove, tempF: 450, timeMin: 2, timeUnit: "per side",
            internalF: 120,
            notes: "Cooks fast — they curl into a C when done, an O when overcooked."),

        // ── Vegetables ────────────────────────────────────────────────
        New("9b1c7f01-5555-4001-8001-000000000001", "Asparagus", "Whole spears",
            CookingMethod.Grill, tempF: 400, timeMin: 4, timeUnit: "per side",
            internalF: null,
            notes: "Snap off woody ends. Oil + salt. Char marks = flavor."),
        New("9b1c7f01-5555-4001-8001-000000000002", "Potato", "Russet, whole",
            CookingMethod.Oven, tempF: 425, timeMin: 60, timeUnit: "total",
            internalF: 210,
            notes: "Prick with a fork. Rub with oil + salt for a crispy skin."),
        New("9b1c7f01-5555-4001-8001-000000000003", "Potato", "Cubed, 1\"",
            CookingMethod.AirFryer, tempF: 400, timeMin: 18, timeUnit: "total",
            internalF: null,
            notes: "Toss in oil + salt. Shake basket twice."),
        New("9b1c7f01-5555-4001-8001-000000000004", "Brussels Sprouts", "Halved",
            CookingMethod.Oven, tempF: 425, timeMin: 22, timeUnit: "total",
            internalF: null,
            notes: "Cut-side down on the sheet pan, no crowding. That's how you get the caramelization."),
        New("9b1c7f01-5555-4001-8001-000000000005", "Corn", "On the cob",
            CookingMethod.Grill, tempF: 400, timeMin: 4, timeUnit: "per side",
            internalF: null,
            notes: "Husks off, direct heat, rotate quarter-turn 4 times. ~16 minutes total."),

        // ── Eggs / pantry ─────────────────────────────────────────────
        New("9b1c7f01-6666-4001-8001-000000000001", "Egg", "Hard-boiled",
            CookingMethod.Pot, tempF: 212, timeMin: 12, timeUnit: "total",
            internalF: null,
            notes: "Start in cold water, bring to boil, kill heat, cover 12 min. Ice bath after."),
        New("9b1c7f01-6666-4001-8001-000000000002", "Rice", "Long-grain white",
            CookingMethod.Pot, tempF: 212, timeMin: 18, timeUnit: "total",
            internalF: null,
            notes: "1:1.75 rice:water by volume. Boil, simmer covered 15 min, rest off heat 5."),
        New("9b1c7f01-6666-4001-8001-000000000003", "Pasta", "Dry, long",
            CookingMethod.Pot, tempF: 212, timeMin: 10, timeUnit: "total",
            internalF: null,
            notes: "Heavily salted boiling water. Start tasting 1 min before package time."),
    };

    private static KnowledgeEntry New(
        string idStr, string food, string cut,
        CookingMethod method,
        int? tempF, int? timeMin, string? timeUnit,
        int? internalF, string notes)
    {
        return new KnowledgeEntry
        {
            Id              = Guid.Parse(idStr),
            UserId          = null,                  // null UserId = system entry
            Source          = KnowledgeSource.System,
            Food            = food,
            Cut             = cut,
            Method          = method,
            TempF           = tempF,
            TimeMinutes     = timeMin,
            TimeUnit        = timeUnit,
            InternalTargetF = internalF,
            Notes           = notes,
            CreatedAt       = DateTime.UtcNow,
            UpdatedAt       = DateTime.UtcNow,
        };
    }
}
