using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Oneko.Windows.Achievements;
using Oneko.Windows.Engine.Input;
using Oneko.Windows.Engine.Simulation;
using Oneko.Windows.Engine.Timing;
using Oneko.Windows.Marketplace;
using Oneko.Windows.Models;
using Oneko.Windows.Services;
using Oneko.Windows.Settings;
using Oneko.Windows.Skins;
using Oneko.Windows.Statistics;
using Oneko.Windows.Updates;
using Oneko.Windows.Views;

namespace Oneko.Windows;

public partial class App : System.Windows.Application
{
    private Mutex? _singleInstanceMutex;
    private SettingsService _settingsService = null!;
    private SkinManager _skinManager = null!;
    private CatStatsService _statsService = null!;
    private AchievementService _achievementService = null!;
    private MarketplaceService _marketplaceService = null!;
    private UpdateService _updateService = null!;
    private TrayIconService _trayService = null!;

    private GlobalMouseTracker _mouseTracker = null!;
    private NekoCat _cat = null!;
    private SimulationLoop _simulationLoop = null!;
    private OverlayWindow _overlayWindow = null!;
    private DispatcherTimer _flushTimer = null!;

    private SettingsWindow? _settingsWindow;
    private MarketplaceWindow? _marketplaceWindow;
    private AboutWindow? _aboutWindow;
    private bool _startupCompleted;
    private bool _fatalErrorShown;

    public App()
    {
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            AppLogger.Info($"Initializing Oneko (Process='{Environment.ProcessPath}', BaseDir='{AppContext.BaseDirectory}', WorkDir='{Environment.CurrentDirectory}', Runtime='{Environment.Version}')");
            System.Windows.Forms.Application.EnableVisualStyles();

            _singleInstanceMutex = new Mutex(true, @"Local\OnekoWindowsDesktopApp", out bool createdNew);
            if (!createdNew)
            {
                AppLogger.Info("Another Oneko instance is already running; exiting.");
                System.Windows.MessageBox.Show(
                    "Oneko is already running in your system tray.",
                    "Oneko",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                Shutdown();
                return;
            }

            _settingsService = new SettingsService();
            var settings = _settingsService.Load();
            AppLogger.Info($"Oneko starting from '{Environment.ProcessPath}' using settings '{_settingsService.SettingsFilePath}'");

            // Sync startup flag with actual Windows registry state.
            settings.StartWithWindows = StartupService.IsEnabled();

            _skinManager = new SkinManager();
            _skinManager.Refresh();
            AppLogger.Info($"Loaded {_skinManager.GetAllSkins().Count} skin(s).");

            _statsService = new CatStatsService();
            _statsService.Load();

            _achievementService = new AchievementService();
            _achievementService.Load();

            _marketplaceService = new MarketplaceService(_skinManager);
            _updateService = new UpdateService();
            _mouseTracker = new GlobalMouseTracker();

            var initialBounds = OverlayWindow.GetTargetBounds(settings.DisplayMode);
            var (cursorX, cursorY) = _mouseTracker.GetCursorPosition();
            _cat = new NekoCat(
                startX: Math.Clamp(cursorX, initialBounds.Left + 32, initialBounds.Right - 32),
                startY: Math.Clamp(cursorY, initialBounds.Top + 32, initialBounds.Bottom - 32));
            _cat.SetBounds(initialBounds.Left, initialBounds.Top, initialBounds.Width, initialBounds.Height);

            _cat.Stepped += pts => _statsService.AddStep(pts);
            _cat.Napped += () => _statsService.RecordNap();
            _cat.Scratched += () => _statsService.RecordScratch();

            _overlayWindow = new OverlayWindow();
            _overlayWindow.DisplayBoundsChanged += RefreshBounds;

            if (settings.IsVisible)
            {
                _overlayWindow.Show();
            }
            ApplySettingsToEngine(settings);

            _trayService = new TrayIconService();
            _trayService.UpdateState(settings);
            _trayService.OpenSettingsRequested += OpenSettingsWindow;
            _trayService.TogglePauseRequested += () => _settingsService.Update(s => s.IsPaused = !s.IsPaused);
            _trayService.ToggleVisibilityRequested += () => _settingsService.Update(s => s.IsVisible = !s.IsVisible);
            _trayService.ToggleStartupRequested += ToggleStartupFromTray;
            _trayService.CheckUpdatesRequested += async () => await CheckForUpdatesFromTrayAsync();
            _trayService.AboutRequested += OpenAboutWindow;
            _trayService.ExitRequested += Shutdown;
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => _trayService.Show()));

            _settingsService.SettingsChanged += updated =>
            {
                ApplySettingsToEngine(updated);
                _trayService.UpdateState(updated);
            };

            _skinManager.SkinsChanged += () =>
            {
                _trayService.UpdateState(_settingsService.Current);
            };

            _achievementService.AchievementUnlocked += def =>
            {
                _trayService.ShowBalloon("Achievement Unlocked!", $"{def.Title} — {def.Description}");
            };

            _simulationLoop = new SimulationLoop(targetFps: 60);
            _simulationLoop.Tick += OnSimulationTick;
            _simulationLoop.Start();

            _flushTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
            _flushTimer.Tick += (_, _) =>
            {
                _statsService.Save();
                _achievementService.Evaluate(_statsService, _settingsService.Current);
            };
            _flushTimer.Start();

            _startupCompleted = true;

            bool minimizedArg = e.Args.Any(a => string.Equals(a, "--minimized", StringComparison.OrdinalIgnoreCase));
            if (!settings.LaunchMinimizedToTray && !minimizedArg)
            {
                OpenSettingsWindow();
            }
        }
        catch (Exception ex)
        {
            HandleStartupFailure(ex);
        }
    }

    private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        var ex = e.ExceptionObject as Exception;
        AppLogger.Error($"Unhandled AppDomain exception (IsTerminating={e.IsTerminating})", ex);
        if (!_startupCompleted || e.IsTerminating)
        {
            ShowFatalErrorDialog(ex?.Message ?? "An unexpected fatal error occurred.");
        }
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        AppLogger.Error("Unhandled Dispatcher exception", e.Exception);
        if (!_startupCompleted)
        {
            e.Handled = true;
            HandleStartupFailure(e.Exception);
        }
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        AppLogger.Error("Unobserved task exception", e.Exception);
        e.SetObserved();
    }

    private void HandleStartupFailure(Exception ex)
    {
        AppLogger.Error("Oneko failed to start", ex);
        ShowFatalErrorDialog(ex.Message);
        Shutdown(1);
    }

    private void ShowFatalErrorDialog(string detail)
    {
        if (_fatalErrorShown) return;
        _fatalErrorShown = true;

        try
        {
            System.Windows.MessageBox.Show(
                $"Oneko failed to start.\n\n{detail}\n\nDetails were logged to:\n{AppLogger.LogFilePath}",
                "Oneko Startup Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        catch
        {
            // Ignore UI errors during fatal crash reporting.
        }
    }

    private void OnSimulationTick(double dt)
    {
        var settings = _settingsService.Current;
        if (!settings.IsVisible || settings.IsPaused)
        {
            return;
        }

        _statsService.AddActiveTime(dt);

        var (mouseX, mouseY) = _mouseTracker.GetCursorPosition();
        double dpiScale = _mouseTracker.GetDpiScaleAt(_cat.PosX, _cat.PosY);

        // Scale movement speed by DPI so 1x speed feels uniform on 100% and 200% displays.
        _cat.SpeedMultiplier = settings.SpeedMultiplier * dpiScale;
        _cat.AnimationEnabled = settings.AnimationEnabled;

        if (_cat.Update(dt, mouseX, mouseY))
        {
            _overlayWindow.RenderState(_cat, dpiScale);
            _achievementService.Evaluate(_statsService, settings);
        }
    }

    private void ApplySettingsToEngine(CatSettings settings)
    {
        var bounds = OverlayWindow.GetTargetBounds(settings.DisplayMode);
        _cat.SetBounds(bounds.Left, bounds.Top, bounds.Width, bounds.Height);
        _cat.IsPaused = settings.IsPaused;
        _cat.AnimationEnabled = settings.AnimationEnabled;

        var skin = _skinManager.GetSkin(settings.SelectedSkinId);
        if (skin is null)
        {
            AppLogger.Error($"No skin available for '{settings.SelectedSkinId}'.");
        }
        else if (_overlayWindow.LoadSkin(skin.FilePath))
        {
            _statsService.RecordSkinUsed(skin.Id, skin.IsCustom);
        }
        else
        {
            AppLogger.Error($"Failed to load skin '{skin.Id}' from '{skin.FilePath}'.");
        }

        _overlayWindow.ApplySettings(settings);
        double dpiScale = _mouseTracker.GetDpiScaleAt(_cat.PosX, _cat.PosY);
        _overlayWindow.RenderState(_cat, dpiScale);
    }

    private void RefreshBounds()
    {
        var bounds = OverlayWindow.GetTargetBounds(_settingsService.Current.DisplayMode);
        _cat.SetBounds(bounds.Left, bounds.Top, bounds.Width, bounds.Height);
    }

    private void ToggleStartupFromTray()
    {
        bool next = !_settingsService.Current.StartWithWindows;
        if (StartupService.SetEnabled(next))
        {
            _settingsService.Update(s => s.StartWithWindows = next);
        }
        else
        {
            _trayService.ShowBalloon("Startup", "Could not update Windows startup entry.", System.Windows.Forms.ToolTipIcon.Warning);
        }
    }

    private async Task CheckForUpdatesFromTrayAsync()
    {
        OpenSettingsWindow();
        if (_settingsWindow is not null)
        {
            await _settingsWindow.TriggerUpdateCheckAsync();
        }
    }

    private void OpenSettingsWindow()
    {
        if (_settingsWindow is null)
        {
            _settingsWindow = new SettingsWindow(
                _settingsService,
                _skinManager,
                _updateService,
                OpenMarketplaceWindow);
            _settingsWindow.Closing += (_, args) =>
            {
                args.Cancel = true;
                _settingsWindow.Hide();
            };
        }

        if (!_settingsWindow.IsVisible)
        {
            _settingsWindow.Show();
        }

        if (_settingsWindow.WindowState == WindowState.Minimized)
        {
            _settingsWindow.WindowState = WindowState.Normal;
        }

        _settingsWindow.Activate();
    }

    private void OpenMarketplaceWindow()
    {
        if (_marketplaceWindow is null || !_marketplaceWindow.IsLoaded)
        {
            _marketplaceWindow = new MarketplaceWindow(
                _marketplaceService,
                _skinManager,
                skinId => _settingsService.Update(s => s.SelectedSkinId = skinId));
            _marketplaceWindow.Closed += (_, _) => _marketplaceWindow = null;
        }

        _marketplaceWindow.Show();
        _marketplaceWindow.Activate();
    }

    private void OpenAboutWindow()
    {
        if (_aboutWindow is null || !_aboutWindow.IsLoaded)
        {
            _aboutWindow = new AboutWindow();
            _aboutWindow.Closed += (_, _) => _aboutWindow = null;
        }

        _aboutWindow.Show();
        _aboutWindow.Activate();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _flushTimer?.Stop();
        _simulationLoop?.Dispose();
        _overlayWindow?.Close();
        _settingsWindow?.Close();
        _statsService?.Save();
        _settingsService?.Save();
        _settingsService?.Dispose();
        _trayService?.Dispose();
        _marketplaceService?.Dispose();
        _updateService?.Dispose();

        if (_singleInstanceMutex is not null)
        {
            try
            {
                _singleInstanceMutex.ReleaseMutex();
            }
            catch
            {
                // Ignore if not owned.
            }
            _singleInstanceMutex.Dispose();
        }

        base.OnExit(e);
    }
}
