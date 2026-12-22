using System.IO;
using Oneko.Windows.Achievements;
using Oneko.Windows.Models;
using Oneko.Windows.Settings;
using Oneko.Windows.Skins;
using Oneko.Windows.Statistics;
using Oneko.Windows.Updates;
using Xunit;

namespace Oneko.Windows.Tests;

public class ServicesTests : IDisposable
{
    private readonly string _tempDir;

    public ServicesTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"OnekoTests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, recursive: true);
        }
        catch
        {
            // Ignore cleanup errors.
        }
    }

    [Fact]
    public void SettingsService_PersistsAndNormalizesValues()
    {
        var svc = new SettingsService(_tempDir);
        svc.Load();
        svc.Update(s =>
        {
            s.SelectedSkinId = "tora";
            s.CatScale = 10.0; // Should clamp to 3.0
            s.Opacity = 0.05;  // Should clamp to 0.2
        });

        var reloaded = new SettingsService(_tempDir).Load();
        Assert.Equal("tora", reloaded.SelectedSkinId);
        Assert.Equal(3.0, reloaded.CatScale);
        Assert.Equal(0.2, reloaded.Opacity);
    }

    [Fact]
    public void SettingsService_MigratesLegacyFileOnce_AndPreservesSubsequentChanges()
    {
        string legacyJson = """
        {
          "SelectedSkinId": "maia",
          "CatScale": 0.5,
          "SpeedMultiplier": 0.2,
          "Opacity": 0.2,
          "StartWithWindows": true
        }
        """;
        File.WriteAllText(Path.Combine(_tempDir, "settings.json"), legacyJson);

        // First load migrates once and persists version 2
        var migrated = new SettingsService(_tempDir).Load();
        Assert.Equal(CatSettings.CurrentSettingsVersion, migrated.SettingsVersion);
        Assert.Equal(1.1, migrated.CatScale);
        Assert.Equal(1.0, migrated.SpeedMultiplier);
        Assert.Equal(1.0, migrated.Opacity);
        Assert.Equal("maia", migrated.SelectedSkinId);
        Assert.True(migrated.StartWithWindows);

        // Subsequent user changes must be preserved across restarts
        var svc = new SettingsService(_tempDir);
        svc.Load();
        svc.Update(s =>
        {
            s.CatScale = 1.8;
            s.SpeedMultiplier = 2.5;
            s.Opacity = 0.7;
        });

        var reloaded = new SettingsService(_tempDir).Load();
        Assert.Equal(1.8, reloaded.CatScale);
        Assert.Equal(2.5, reloaded.SpeedMultiplier);
        Assert.Equal(0.7, reloaded.Opacity);
    }

    [Fact]
    public void CatStatsService_ComputesLevelAndPersists()
    {
        var stats = new CatStatsService(_tempDir);
        stats.Load();
        stats.AddStep(10000); // 10000 * 0.00027 = 2.7m -> Level 2
        stats.RecordNap();
        stats.Save();

        var reloaded = new CatStatsService(_tempDir);
        reloaded.Load();
        Assert.Equal(2, reloaded.Level);
        Assert.Equal(1, reloaded.Snapshot.Naps);
    }

    [Fact]
    public void AchievementService_UnlocksExplorerAndSpeedAchievements()
    {
        var settings = new SettingsService(_tempDir).Load();
        settings.SpeedMultiplier = 2.5;

        var stats = new CatStatsService(_tempDir);
        stats.Load();
        stats.AddStep(100);

        var achievements = new AchievementService(_tempDir);
        achievements.Load();
        achievements.Evaluate(stats, settings, new DateTime(2026, 1, 1, 12, 0, 0));

        Assert.True(achievements.IsUnlocked("first_step"));
        Assert.True(achievements.IsUnlocked("speed_demon"));
    }

    [Fact]
    public void SkinManager_ValidatesBundledClassicGif()
    {
        string repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        string classicGif = Path.Combine(repoRoot, "src", "Oneko.Web", "assets", "oneko.gif");
        if (!File.Exists(classicGif))
        {
            return;
        }

        bool valid = SkinManager.ValidateSpriteSheet(classicGif, out string error);
        Assert.True(valid, error);
    }

    [Fact]
    public void UpdateService_ComparesVersionsCorrectly()
    {
        Assert.True(UpdateService.IsNewerVersion("1.2.0", "1.0.0"));
        Assert.False(UpdateService.IsNewerVersion("1.0.0", "1.0.0"));
        Assert.False(UpdateService.IsNewerVersion("0.9.9", "1.0.0"));
    }

    [Fact]
    public void TrayIcon_EmbeddedResourceExistsAndProducesValidIcon()
    {
        var assembly = typeof(Oneko.Windows.Services.TrayIconService).Assembly;
        using var stream = assembly.GetManifestResourceStream("Oneko.Windows.Resources.icon.png");
        Assert.NotNull(stream);

        using var icon = Oneko.Windows.Services.TrayIconService.CreateIconFromPngStream(stream!);
        Assert.Equal(32, icon.Width);
        Assert.Equal(32, icon.Height);
    }

    [Fact]
    public void SettingsService_AlwaysStartsUnpausedEvenIfLegacyJsonHadIsPausedTrue()
    {
        File.WriteAllText(Path.Combine(_tempDir, "settings.json"), "{\"IsPaused\": true, \"SelectedSkinId\": \"classic\"}");
        var loaded = new SettingsService(_tempDir).Load();
        Assert.False(loaded.IsPaused);
    }

    [Fact]
    public void SettingsService_RecoversFromCorruptedJson()
    {
        File.WriteAllText(Path.Combine(_tempDir, "settings.json"), "{ this is not valid json");
        var loaded = new SettingsService(_tempDir).Load();
        Assert.Equal("classic", loaded.SelectedSkinId);
        Assert.Equal(1.1, loaded.CatScale);
        Assert.Equal(1.0, loaded.SpeedMultiplier);
        Assert.Equal(1.0, loaded.Opacity);
    }

    [Fact]
    public void SettingsService_DefaultsAndReset_UseExpectedWindowsValues()
    {
        using var svc = new SettingsService(_tempDir);
        var fresh = svc.Load();
        Assert.Equal(1.1, fresh.CatScale);
        Assert.Equal(1.0, fresh.SpeedMultiplier);
        Assert.Equal(1.0, fresh.Opacity);

        svc.Update(s =>
        {
            s.CatScale = 2.5;
            s.SpeedMultiplier = 2.0;
            s.Opacity = 0.5;
        });

        svc.Reset();
        var reloaded = new SettingsService(_tempDir).Load();
        Assert.Equal(1.1, reloaded.CatScale);
        Assert.Equal(1.0, reloaded.SpeedMultiplier);
        Assert.Equal(1.0, reloaded.Opacity);
    }

    [Fact]
    public void SkinManager_NormalizesIdsAndProtectsPathTraversal()
    {
        Assert.Equal("custom_cat", SkinManager.NormalizeId("oneko-custom_cat.gif"));
        Assert.Equal("evil", SkinManager.NormalizeId("../../evil.gif"));

        string repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        string classicGif = Path.Combine(repoRoot, "src", "Oneko.Web", "assets", "oneko.gif");
        if (!File.Exists(classicGif)) return;

        string bundledDir = Path.Combine(_tempDir, "bundled");
        string customDir = Path.Combine(_tempDir, "custom");
        Directory.CreateDirectory(bundledDir);
        Directory.CreateDirectory(customDir);
        File.Copy(classicGif, Path.Combine(bundledDir, "oneko-classic.gif"));

        var mgr = new SkinManager(bundledDir, customDir);
        mgr.Refresh();

        // Cannot overwrite bundled skin ID
        Assert.False(mgr.TryInstallCustomSkin(classicGif, "classic", out _, out _));

        // Can install & uninstall custom skin
        Assert.True(mgr.TryInstallCustomSkin(classicGif, "my-cat", out string installedId, out string? err), err);
        Assert.Equal("my-cat", installedId);
        Assert.True(mgr.IsInstalled("my-cat"));
        Assert.True(mgr.UninstallCustomSkin("my-cat"));
        Assert.False(mgr.IsInstalled("my-cat"));

        // Filenames with spaces and special characters
        Assert.True(mgr.TryInstallCustomSkin(classicGif, "My Cute Cat (v2)!.gif", out string specialId, out string? specialErr), specialErr);
        Assert.Equal("mycutecatv2", specialId);
        Assert.True(mgr.IsInstalled(specialId));
        Assert.True(mgr.UninstallCustomSkin(specialId));
    }

    [Fact]
    public void SettingsService_DebouncedUpdate_FlushesImmediatelyOnSave()
    {
        using var svc = new SettingsService(_tempDir);
        svc.Load();
        svc.UpdateDebounced(s => s.CatScale = 2.4, delayMs: 5000);

        // Save() (called on shutdown) must flush pending debounced state immediately
        svc.Save();

        var reloaded = new SettingsService(_tempDir).Load();
        Assert.Equal(2.4, reloaded.CatScale);
    }

    [Fact]
    public void AtomicFile_ReplacesExistingFileWithoutLeavingTempFiles()
    {
        string target = Path.Combine(_tempDir, "atomic.json");
        Oneko.Windows.Services.AtomicFile.WriteAllText(target, "{\"v\":1}");
        Oneko.Windows.Services.AtomicFile.WriteAllText(target, "{\"v\":2}");

        Assert.Equal("{\"v\":2}", File.ReadAllText(target));
        Assert.Empty(Directory.GetFiles(_tempDir, "*.tmp"));
    }

    [Fact]
    public async Task SettingsService_ConcurrentDebouncedUpdatesAndSave_DoNotThrow()
    {
        using var svc = new SettingsService(_tempDir);
        svc.Load();

        var tasks = Enumerable.Range(0, 20).Select(i => Task.Run(() =>
        {
            svc.UpdateDebounced(s => s.CatScale = 1.0 + (i % 10) * 0.1, delayMs: 20);
            if (i % 5 == 0) svc.Save();
        }));

        await Task.WhenAll(tasks);
        svc.Save();

        var reloaded = new SettingsService(_tempDir).Load();
        Assert.InRange(reloaded.CatScale, 0.5, 3.0);
    }

    [Fact]
    public void SettingsWindow_Construction_DoesNotOverwriteLoadedDefaults()
    {
        Exception? threadEx = null;
        double scaleAfter = 0, speedAfter = 0, opacityAfter = 0;

        var thread = new System.Threading.Thread(() =>
        {
            try
            {
                using var settings = new SettingsService(_tempDir);
                settings.Load();
                var skins = new SkinManager(_tempDir, _tempDir);
                using var updates = new UpdateService();

                var window = new Oneko.Windows.Views.SettingsWindow(
                    settings, skins, updates, () => { });

                scaleAfter = settings.Current.CatScale;
                speedAfter = settings.Current.SpeedMultiplier;
                opacityAfter = settings.Current.Opacity;
                window.Close();
            }
            catch (Exception ex)
            {
                threadEx = ex;
            }
        });

        thread.SetApartmentState(System.Threading.ApartmentState.STA);
        thread.Start();
        thread.Join();

        Assert.Null(threadEx);
        Assert.Equal(1.1, scaleAfter);
        Assert.Equal(1.0, speedAfter);
        Assert.Equal(1.0, opacityAfter);
    }

    [Fact]
    public void SkinManager_LoadsAllBundledSkinsFromEmbeddedResources()
    {
        var skins = new SkinManager(bundledSpritesDir: null, customSpritesDir: _tempDir);
        skins.Refresh();

        var all = skins.GetAllSkins();
        foreach (string expectedId in SkinManager.BundledSkinOrder)
        {
            var skin = all.FirstOrDefault(s => s.Id == expectedId);
            Assert.NotNull(skin);
            Assert.True(skin!.IsBundled);

            var renderer = new Oneko.Windows.Engine.Rendering.SpriteSheetRenderer();
            Assert.True(renderer.LoadSpriteSheet(skin.FilePath), $"Failed to load sprite sheet for {expectedId}");
            Assert.NotNull(Oneko.Windows.Engine.Rendering.SpriteSheetRenderer.LoadIdlePreview(skin.FilePath));
        }
    }

    [Fact]
    public void AppLogger_UsesLocalAppDataLogsDirectory()
    {
        string expectedDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Oneko",
            "Logs");
        Assert.Equal(expectedDir, Oneko.Windows.Services.AppLogger.LogDirectory);
        Assert.StartsWith(expectedDir, Oneko.Windows.Services.AppLogger.LogFilePath);
    }
}
