namespace Oneko.Windows.Models;

public enum AchievementCategory
{
    Explorer,
    Sleeper,
    Chaos,
    Loyal,
    Play,
    Secret
}

public sealed record AchievementDefinition(
    string Id,
    string Badge,
    string Title,
    string Description,
    AchievementCategory Category,
    bool IsSecret = false);

public static class AchievementCatalog
{
    public static IReadOnlyList<AchievementDefinition> All { get; } = new List<AchievementDefinition>
    {
        // Explorer
        new("first_step",     "STEP",   "First Step",         "Your cat started chasing the cursor",  AchievementCategory.Explorer),
        new("hundred_meters", "100M",   "Night Walker",       "Travelled 100 meters",                 AchievementCategory.Explorer),
        new("one_km",         "1KM",    "Kilometer Club",     "Travelled 1 kilometer",                AchievementCategory.Explorer),
        new("ten_km",         "10KM",   "Marathon Cat",       "Travelled 10 kilometers",              AchievementCategory.Explorer),
        new("hundred_km",     "100KM",  "World Tour",         "Travelled 100 kilometers",             AchievementCategory.Explorer, IsSecret: true),
        new("speed_demon",    "FAST",   "Speed Demon",        "Activated Hyper speed (2.5x+)",        AchievementCategory.Explorer),
        new("slow_life",      "SLOW",   "Slow Life",          "Activated Lazy mode (0.4x)",           AchievementCategory.Explorer),

        // Sleeper
        new("nap_10",         "NAP",    "Nap Champion",       "10 naps taken",                        AchievementCategory.Sleeper),
        new("nap_100",        "ZZZ",    "Sleepyhead",         "100 naps taken",                       AchievementCategory.Sleeper),
        new("nap_1000",       "DEEP",   "Comatose",           "1,000 naps taken",                     AchievementCategory.Sleeper, IsSecret: true),

        // Chaos
        new("scratch_10",     "CLAW",   "Scratcher",          "10 scratches",                         AchievementCategory.Chaos),
        new("scratch_100",    "SCR",    "Wall Destroyer",     "100 scratches",                        AchievementCategory.Chaos),
        new("scratch_1000",   "DEMO",   "Demolition Expert",  "1,000 scratches",                      AchievementCategory.Chaos, IsSecret: true),
        new("giant_cat",      "3X",     "Kaiju Cat",          "Set cat size to 3.0x",                 AchievementCategory.Chaos),
        new("tiny_cat",       "0.5X",   "Quantum Cat",        "Set cat size to 0.5x",                 AchievementCategory.Chaos, IsSecret: true),

        // Loyal
        new("streak_7",       "7D",     "Loyal",              "7-day daily streak",                   AchievementCategory.Loyal),
        new("streak_30",      "30D",    "Devoted",            "30-day daily streak",                  AchievementCategory.Loyal),
        new("streak_100",     "100D",   "Inseparable",        "100-day daily streak",                 AchievementCategory.Loyal, IsSecret: true),
        new("two_weeks",      "14D",    "Two Weeks In",       "14 days since adoption",               AchievementCategory.Loyal),
        new("birthday",       "365D",   "Happy Birthday!",    "1 year since adoption",                AchievementCategory.Loyal, IsSecret: true),

        // Play & Discovery
        new("all_skins",      "SKIN",   "Fashionista",        "Tried every bundled skin",             AchievementCategory.Play),
        new("level_5",        "LV5",    "Leveling Up",        "Reached level 5",                      AchievementCategory.Play),
        new("level_10",       "LV10",   "Veteran",            "Reached level 10",                     AchievementCategory.Play),
        new("custom_skin",    "MOD",    "Customizer",         "Installed a custom or marketplace skin", AchievementCategory.Play),

        // Secret
        new("early_bird",     "AM",     "Early Bird",         "Active before 7:00 AM",                AchievementCategory.Secret, IsSecret: true),
        new("night_owl",      "OWL",    "Night Owl",          "Active between 2:00 and 4:00 AM",      AchievementCategory.Secret, IsSecret: true),
        new("level_20",       "LV20",   "Legend",             "Reached level 20",                     AchievementCategory.Secret, IsSecret: true),
    };
}
