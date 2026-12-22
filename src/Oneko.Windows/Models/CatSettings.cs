using System.Text.Json.Serialization;

namespace Oneko.Windows.Models;

public sealed class CatSettings
{
    public const int CurrentSettingsVersion = 3;

    public int SettingsVersion { get; set; }

    // Pet settings
    public string SelectedSkinId { get; set; } = "classic";
    public double CatScale { get; set; } = 1.1;              // 0.5x to 3.0x (32px * scale)
    public double SpeedMultiplier { get; set; } = 1.0;       // 0.4 (Lazy), 1.0 (Normal), 2.5 (Hyper) or custom
    public bool AnimationEnabled { get; set; } = true;

    [JsonIgnore]
    public bool IsPaused { get; set; }

    public bool IsVisible { get; set; } = true;

    // Appearance
    public double Opacity { get; set; } = 1.0;               // 0.2 to 1.0
    public string DisplayMode { get; set; } = "All";         // "All" or Screen DeviceName
    public bool AlwaysOnTop { get; set; } = true;
    public bool ClickThrough { get; set; } = true;

    // General
    public bool StartWithWindows { get; set; }
    public bool LaunchMinimizedToTray { get; set; } = true;

    public CatSettings Clone() => new()
    {
        SettingsVersion = SettingsVersion,
        SelectedSkinId = SelectedSkinId,
        CatScale = CatScale,
        SpeedMultiplier = SpeedMultiplier,
        AnimationEnabled = AnimationEnabled,
        IsPaused = IsPaused,
        IsVisible = IsVisible,
        Opacity = Opacity,
        DisplayMode = DisplayMode,
        AlwaysOnTop = AlwaysOnTop,
        ClickThrough = ClickThrough,
        StartWithWindows = StartWithWindows,
        LaunchMinimizedToTray = LaunchMinimizedToTray
    };

    public static CatSettings CreateDefault() => new()
    {
        SettingsVersion = CurrentSettingsVersion
    };
}
