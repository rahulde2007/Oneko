using System.IO;
using System.Text.Json;
using Oneko.Windows.Models;
using Oneko.Windows.Services;
using Oneko.Windows.Skins;
using Oneko.Windows.Statistics;

namespace Oneko.Windows.Achievements;

public sealed class AchievementService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _filePath;
    private readonly Dictionary<string, DateTime> _unlocked = new(StringComparer.OrdinalIgnoreCase);

    public event Action<AchievementDefinition>? AchievementUnlocked;

    public AchievementService(string? appDataDirectory = null)
    {
        string baseDir = appDataDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Oneko");
        Directory.CreateDirectory(baseDir);
        _filePath = Path.Combine(baseDir, "achievements.json");
    }

    public IReadOnlyDictionary<string, DateTime> Unlocked => _unlocked;

    public bool IsUnlocked(string id) => _unlocked.ContainsKey(id);

    public void Load()
    {
        _unlocked.Clear();
        try
        {
            if (File.Exists(_filePath))
            {
                var loaded = JsonSerializer.Deserialize<Dictionary<string, DateTime>>(File.ReadAllText(_filePath), JsonOptions);
                if (loaded is not null)
                {
                    foreach (var kv in loaded)
                    {
                        _unlocked[kv.Key] = kv.Value;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            AppLogger.Error("Failed to load achievements.json", ex);
        }
    }

    public void Evaluate(CatStatsService statsService, CatSettings settings, DateTime? localNow = null)
    {
        var snap = statsService.Snapshot;
        double meters = statsService.DistanceMeters;
        int level = statsService.Level;
        int daysTogether = statsService.DaysTogether;
        int hour = (localNow ?? DateTime.Now).Hour;

        // Explorer
        UnlockIf("first_step", meters > 0);
        UnlockIf("hundred_meters", meters >= 100);
        UnlockIf("one_km", meters >= 1_000);
        UnlockIf("ten_km", meters >= 10_000);
        UnlockIf("hundred_km", meters >= 100_000);
        UnlockIf("speed_demon", settings.SpeedMultiplier >= 2.4);
        UnlockIf("slow_life", settings.SpeedMultiplier <= 0.45);

        // Sleeper
        UnlockIf("nap_10", snap.Naps >= 10);
        UnlockIf("nap_100", snap.Naps >= 100);
        UnlockIf("nap_1000", snap.Naps >= 1_000);

        // Chaos
        UnlockIf("scratch_10", snap.Scratches >= 10);
        UnlockIf("scratch_100", snap.Scratches >= 100);
        UnlockIf("scratch_1000", snap.Scratches >= 1_000);
        UnlockIf("giant_cat", settings.CatScale >= 2.95);
        UnlockIf("tiny_cat", settings.CatScale <= 0.55);

        // Loyal
        UnlockIf("streak_7", snap.Streak >= 7);
        UnlockIf("streak_30", snap.Streak >= 30);
        UnlockIf("streak_100", snap.Streak >= 100);
        UnlockIf("two_weeks", daysTogether >= 14);
        UnlockIf("birthday", daysTogether >= 365);

        // Play & Discovery
        UnlockIf("all_skins", SkinManager.BundledSkinOrder.All(id => snap.UsedSkinIds.Contains(id)));
        UnlockIf("level_5", level >= 5);
        UnlockIf("level_10", level >= 10);
        UnlockIf("custom_skin", snap.UsedCustomOrMarketplaceSkin);

        // Secret
        UnlockIf("early_bird", hour < 7);
        UnlockIf("night_owl", hour is >= 2 and < 4);
        UnlockIf("level_20", level >= 20);
    }

    public void Reset()
    {
        _unlocked.Clear();
        Save();
    }

    private void UnlockIf(string id, bool condition)
    {
        if (!condition || _unlocked.ContainsKey(id))
        {
            return;
        }

        _unlocked[id] = DateTime.UtcNow;
        Save();

        var def = AchievementCatalog.All.FirstOrDefault(a => a.Id == id);
        if (def is not null)
        {
            AchievementUnlocked?.Invoke(def);
        }
    }

    private void Save()
    {
        try
        {
            AtomicFile.WriteAllText(_filePath, JsonSerializer.Serialize(_unlocked, JsonOptions));
        }
        catch (Exception ex)
        {
            AppLogger.Error("Failed to save achievements.json", ex);
        }
    }
}
