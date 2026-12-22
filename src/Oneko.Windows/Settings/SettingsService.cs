using System.IO;
using System.Text.Json;
using Oneko.Windows.Models;
using Oneko.Windows.Services;

namespace Oneko.Windows.Settings;

/// <summary>
/// Manages loading, validation, debounced persistence, and atomic saving of Oneko settings.
/// </summary>
public sealed class SettingsService : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _settingsFilePath;
    private readonly object _debounceLock = new();
    private readonly object _saveLock = new();
    private CancellationTokenSource? _debounceCts;
    private bool _disposed;

    public CatSettings Current { get; private set; } = CatSettings.CreateDefault();
    public string SettingsFilePath => _settingsFilePath;

    public event Action<CatSettings>? SettingsChanged;

    public SettingsService(string? appDataDirectory = null)
    {
        string baseDir = appDataDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Oneko");
        Directory.CreateDirectory(baseDir);
        _settingsFilePath = Path.Combine(baseDir, "settings.json");
    }

    public CatSettings Load()
    {
        try
        {
            if (File.Exists(_settingsFilePath))
            {
                string json = File.ReadAllText(_settingsFilePath);
                var loaded = JsonSerializer.Deserialize<CatSettings>(json, JsonOptions);
                if (loaded is not null)
                {
                    bool migrated = ApplyMigrations(loaded);
                    Normalize(loaded);
                    Current = loaded;
                    AppLogger.Info($"Loaded settings from '{_settingsFilePath}' (v{Current.SettingsVersion}, migrated={migrated}): CatScale={Current.CatScale:F2}, SpeedMultiplier={Current.SpeedMultiplier:F2}, Opacity={Current.Opacity:F2}");
                    if (migrated)
                    {
                        Save();
                    }
                    return Current;
                }
            }
        }
        catch (Exception ex)
        {
            AppLogger.Error("Failed to load settings.json; using defaults", ex);
        }

        Current = CatSettings.CreateDefault();
        Save();
        return Current;
    }

    private static bool ApplyMigrations(CatSettings settings)
    {
        bool migrated = false;

        if (settings.SettingsVersion < CatSettings.CurrentSettingsVersion)
        {
            settings.CatScale = 1.1;
            settings.SpeedMultiplier = 1.0;
            settings.Opacity = 1.0;
            settings.SettingsVersion = CatSettings.CurrentSettingsVersion;
            migrated = true;
            AppLogger.Info($"Migrated settings.json to version {CatSettings.CurrentSettingsVersion} (CatScale=1.1, SpeedMultiplier=1.0, Opacity=1.0).");
        }

        return migrated;
    }

    public void Update(Action<CatSettings> mutate)
    {
        mutate(Current);
        Normalize(Current);
        Save();
        SettingsChanged?.Invoke(Current);
    }

    /// <summary>
    /// Applies settings immediately in memory and notifies listeners, while debouncing disk writes
    /// to avoid excessive IO during continuous slider drags.
    /// </summary>
    public void UpdateDebounced(Action<CatSettings> mutate, int delayMs = 300)
    {
        mutate(Current);
        Normalize(Current);
        SettingsChanged?.Invoke(Current);

        CancellationToken token;
        lock (_debounceLock)
        {
            if (_disposed) return;
            _debounceCts?.Cancel();
            _debounceCts?.Dispose();
            _debounceCts = new CancellationTokenSource();
            token = _debounceCts.Token;
        }

        _ = Task.Delay(delayMs, token).ContinueWith(t =>
        {
            if (!t.IsCanceled && !_disposed)
            {
                Save();
            }
        }, TaskScheduler.Default);
    }

    public void Reset()
    {
        CancelPendingDebounce();
        Current = CatSettings.CreateDefault();
        Save();
        SettingsChanged?.Invoke(Current);
    }

    public void Save()
    {
        CancelPendingDebounce();
        lock (_saveLock)
        {
            try
            {
                string json = JsonSerializer.Serialize(Current, JsonOptions);
                AtomicFile.WriteAllText(_settingsFilePath, json);
            }
            catch (Exception ex)
            {
                AppLogger.Error("Failed to save settings.json", ex);
            }
        }
    }

    private void CancelPendingDebounce()
    {
        lock (_debounceLock)
        {
            _debounceCts?.Cancel();
            _debounceCts?.Dispose();
            _debounceCts = null;
        }
    }

    private static void Normalize(CatSettings s)
    {
        s.CatScale = double.IsFinite(s.CatScale) ? Math.Clamp(s.CatScale, 0.5, 3.0) : 1.1;
        s.SpeedMultiplier = double.IsFinite(s.SpeedMultiplier) ? Math.Clamp(s.SpeedMultiplier, 0.2, 4.0) : 1.0;
        s.Opacity = double.IsFinite(s.Opacity) ? Math.Clamp(s.Opacity, 0.2, 1.0) : 1.0;

        if (string.IsNullOrWhiteSpace(s.SelectedSkinId) ||
            s.SelectedSkinId.IndexOfAny(new[] { '/', '\\', '.' }) >= 0)
        {
            s.SelectedSkinId = "classic";
        }
        if (string.IsNullOrWhiteSpace(s.DisplayMode))
        {
            s.DisplayMode = "All";
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        CancelPendingDebounce();
    }
}
