using System.IO;
using System.Text.Json;
using Oneko.Windows.Services;

namespace Oneko.Windows.Statistics;

public sealed class CatStatsData
{
    public double DistancePoints { get; set; }
    public double ActiveSeconds { get; set; }
    public int Naps { get; set; }
    public int Scratches { get; set; }
    public int Streak { get; set; } = 1;
    public DateTime FirstLaunchUtc { get; set; } = DateTime.UtcNow;
    public DateTime LastActiveDateLocal { get; set; } = DateTime.Today;
    public HashSet<string> UsedSkinIds { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public bool UsedCustomOrMarketplaceSkin { get; set; }
}

public sealed class CatStatsService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _statsFilePath;
    private readonly object _lock = new();
    private CatStatsData _data = new();

    public event Action? StatsUpdated;

    public CatStatsService(string? appDataDirectory = null)
    {
        string baseDir = appDataDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Oneko");
        Directory.CreateDirectory(baseDir);
        _statsFilePath = Path.Combine(baseDir, "stats.json");
    }

    public CatStatsData Snapshot
    {
        get
        {
            lock (_lock)
            {
                return new CatStatsData
                {
                    DistancePoints = _data.DistancePoints,
                    ActiveSeconds = _data.ActiveSeconds,
                    Naps = _data.Naps,
                    Scratches = _data.Scratches,
                    Streak = _data.Streak,
                    FirstLaunchUtc = _data.FirstLaunchUtc,
                    LastActiveDateLocal = _data.LastActiveDateLocal,
                    UsedSkinIds = new HashSet<string>(_data.UsedSkinIds, StringComparer.OrdinalIgnoreCase),
                    UsedCustomOrMarketplaceSkin = _data.UsedCustomOrMarketplaceSkin
                };
            }
        }
    }

    public void Load()
    {
        lock (_lock)
        {
            try
            {
                if (File.Exists(_statsFilePath))
                {
                    var loaded = JsonSerializer.Deserialize<CatStatsData>(File.ReadAllText(_statsFilePath), JsonOptions);
                    if (loaded is not null)
                    {
                        loaded.DistancePoints = double.IsFinite(loaded.DistancePoints) ? Math.Max(0, loaded.DistancePoints) : 0;
                        loaded.ActiveSeconds = double.IsFinite(loaded.ActiveSeconds) ? Math.Max(0, loaded.ActiveSeconds) : 0;
                        loaded.Naps = Math.Max(0, loaded.Naps);
                        loaded.Scratches = Math.Max(0, loaded.Scratches);
                        loaded.Streak = Math.Max(1, loaded.Streak);
                        loaded.UsedSkinIds ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        _data = loaded;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.Error("Failed to load stats.json; resetting stats", ex);
                _data = new CatStatsData();
            }

            UpdateStreakInternal(DateTime.Today);
        }

        Save();
    }

    public void AddStep(double points)
    {
        if (!double.IsFinite(points) || points <= 0) return;
        lock (_lock)
        {
            _data.DistancePoints += points;
        }
    }

    public void AddActiveTime(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds <= 0) return;
        lock (_lock)
        {
            _data.ActiveSeconds += seconds;
        }
    }

    public void RecordNap()
    {
        lock (_lock)
        {
            _data.Naps++;
        }
        Save();
        StatsUpdated?.Invoke();
    }

    public void RecordScratch()
    {
        lock (_lock)
        {
            _data.Scratches++;
        }
        Save();
        StatsUpdated?.Invoke();
    }

    public void RecordSkinUsed(string skinId, bool isCustom)
    {
        if (string.IsNullOrWhiteSpace(skinId)) return;
        bool changed;
        lock (_lock)
        {
            changed = _data.UsedSkinIds.Add(skinId);
            if (isCustom && !_data.UsedCustomOrMarketplaceSkin)
            {
                _data.UsedCustomOrMarketplaceSkin = true;
                changed = true;
            }
        }

        if (changed)
        {
            Save();
            StatsUpdated?.Invoke();
        }
    }

    public void Save()
    {
        lock (_lock)
        {
            try
            {
                AtomicFile.WriteAllText(_statsFilePath, JsonSerializer.Serialize(_data, JsonOptions));
            }
            catch (Exception ex)
            {
                AppLogger.Error("Failed to save stats.json", ex);
            }
        }
    }

    public void Reset()
    {
        lock (_lock)
        {
            _data = new CatStatsData
            {
                FirstLaunchUtc = DateTime.UtcNow,
                LastActiveDateLocal = DateTime.Today,
                Streak = 1
            };
        }
        Save();
        StatsUpdated?.Invoke();
    }

    public double DistanceMeters
    {
        get
        {
            lock (_lock)
            {
                return _data.DistancePoints * 0.00027;
            }
        }
    }

    public int Level => (int)Math.Floor(Math.Sqrt(DistanceMeters / 2.5)) + 1;

    public double XpProgress
    {
        get
        {
            int lvl = Level;
            double prev = Math.Pow(lvl - 1, 2) * 2.5;
            double next = Math.Pow(lvl, 2) * 2.5;
            if (next <= prev) return 1.0;
            return Math.Clamp((DistanceMeters - prev) / (next - prev), 0.0, 1.0);
        }
    }

    public string XpLabel
    {
        get
        {
            int lvl = Level;
            int nextMeters = (int)(Math.Pow(lvl, 2) * 2.5);
            return $"{(int)DistanceMeters}m / {nextMeters}m";
        }
    }

    public int DaysTogether
    {
        get
        {
            lock (_lock)
            {
                return Math.Max(0, (int)(DateTime.UtcNow - _data.FirstLaunchUtc).TotalDays);
            }
        }
    }

    private void UpdateStreakInternal(DateTime today)
    {
        int diff = (today.Date - _data.LastActiveDateLocal.Date).Days;
        if (diff == 1)
        {
            _data.Streak = Math.Max(1, _data.Streak) + 1;
        }
        else if (diff > 1 || diff < 0)
        {
            _data.Streak = 1;
        }
        else
        {
            _data.Streak = Math.Max(1, _data.Streak);
        }

        _data.LastActiveDateLocal = today.Date;
    }
}
