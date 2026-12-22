using System.IO;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Oneko.Windows.Engine.Rendering;
using Oneko.Windows.Engine.Simulation;
using Oneko.Windows.Models;
using Oneko.Windows.Services;
using Oneko.Windows.Settings;
using Oneko.Windows.Skins;
using Oneko.Windows.Updates;

namespace Oneko.Windows.Views;

public partial class SettingsWindow : Window
{
    private readonly SettingsService _settingsService;
    private readonly SkinManager _skinManager;
    private readonly UpdateService _updateService;
    private readonly Action _openMarketplace;

    private bool _isBinding;
    private UpdateCheckResult? _lastUpdateResult;

    public SettingsWindow(
        SettingsService settingsService,
        SkinManager skinManager,
        UpdateService updateService,
        Action openMarketplace)
    {
        _settingsService = settingsService;
        _skinManager = skinManager;
        _updateService = updateService;
        _openMarketplace = openMarketplace;

        // Guard against ValueChanged/Checked events fired during InitializeComponent().
        _isBinding = true;
        try
        {
            InitializeComponent();
        }
        finally
        {
            _isBinding = false;
        }

        LoadHeaderIcon();

        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible)
            {
                BindFromSettings();
            }
        };

        _skinManager.SkinsChanged += OnSkinsChanged;
        _settingsService.SettingsChanged += OnSettingsChanged;
        Closed += (_, _) =>
        {
            _skinManager.SkinsChanged -= OnSkinsChanged;
            _settingsService.SettingsChanged -= OnSettingsChanged;
        };
    }

    private void OnSkinsChanged()
    {
        if (!Dispatcher.HasShutdownStarted && !Dispatcher.HasShutdownFinished)
        {
            Dispatcher.BeginInvoke(RefreshSkinsGrid);
        }
    }

    private void OnSettingsChanged(CatSettings _)
    {
        if (!Dispatcher.HasShutdownStarted && !Dispatcher.HasShutdownFinished)
        {
            Dispatcher.BeginInvoke(BindFromSettings);
        }
    }

    public async Task TriggerUpdateCheckAsync()
    {
        await RunUpdateCheckAsync();
    }

    private void LoadHeaderIcon()
    {
        try
        {
            var assembly = System.Reflection.Assembly.GetExecutingAssembly();
            using Stream? resourceStream = assembly.GetManifestResourceStream("Oneko.Windows.Resources.icon.png");
            if (resourceStream is not null)
            {
                var embeddedBmp = new BitmapImage();
                embeddedBmp.BeginInit();
                embeddedBmp.CacheOption = BitmapCacheOption.OnLoad;
                embeddedBmp.StreamSource = resourceStream;
                embeddedBmp.EndInit();
                embeddedBmp.Freeze();
                HeaderIcon.Source = embeddedBmp;
                return;
            }

            string iconPath = Path.Combine(AppContext.BaseDirectory, "Resources", "icon.png");
            if (!File.Exists(iconPath)) return;

            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.UriSource = new Uri(iconPath, UriKind.Absolute);
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.EndInit();
            bmp.Freeze();
            HeaderIcon.Source = bmp;
        }
        catch (Exception ex)
        {
            AppLogger.Error("Failed to load SettingsWindow header icon", ex);
        }
    }

    private void BindFromSettings()
    {
        _isBinding = true;
        try
        {
            var s = _settingsService.Current;
            AppLogger.Info($"SettingsWindow binding from '{_settingsService.SettingsFilePath}': CatScale={s.CatScale:F2}, SpeedMultiplier={s.SpeedMultiplier:F2}, Opacity={s.Opacity:F2}");

            SizeSlider.Value = s.CatScale;
            SizeValueText.Text = $"{s.CatScale:F1}x ({Math.Round(SpriteSets.CellSize * s.CatScale)} px)";

            SpeedSlider.Value = s.SpeedMultiplier;
            SpeedValueText.Text = $"{s.SpeedMultiplier:F1}x";

            OpacitySlider.Value = s.Opacity;
            OpacityValueText.Text = $"{Math.Round(s.Opacity * 100)}%";

            AnimationCheckBox.IsChecked = s.AnimationEnabled;
            AlwaysOnTopCheckBox.IsChecked = s.AlwaysOnTop;
            ClickThroughCheckBox.IsChecked = s.ClickThrough;
            VisibleCheckBox.IsChecked = s.IsVisible;
            StartWithWindowsCheckBox.IsChecked = s.StartWithWindows;
            LaunchMinimizedCheckBox.IsChecked = s.LaunchMinimizedToTray;
            PauseButton.Content = s.IsPaused ? "Resume Cat" : "Pause Cat";

            PopulateDisplays(s.DisplayMode);
            RefreshSkinsGrid();
        }
        finally
        {
            _isBinding = false;
        }
    }

    private void PopulateDisplays(string currentMode)
    {
        var items = new List<DisplayOption> { new("All", "All Monitors (Virtual Desktop)") };
        var screens = Screen.AllScreens;
        for (int i = 0; i < screens.Length; i++)
        {
            var sc = screens[i];
            string primaryTag = sc.Primary ? " [Primary]" : string.Empty;
            items.Add(new DisplayOption(
                sc.DeviceName,
                $"Display {i + 1}: {sc.Bounds.Width}x{sc.Bounds.Height}{primaryTag}"));
        }

        DisplayComboBox.ItemsSource = items;
        DisplayComboBox.DisplayMemberPath = nameof(DisplayOption.Label);
        DisplayComboBox.SelectedValuePath = nameof(DisplayOption.Id);
        DisplayComboBox.SelectedValue = items.Any(d => string.Equals(d.Id, currentMode, StringComparison.OrdinalIgnoreCase))
            ? currentMode
            : "All";
    }

    private void RefreshSkinsGrid()
    {
        string activeId = _settingsService.Current.SelectedSkinId;
        var allSkins = _skinManager.GetAllSkins();
        var activeSkin = allSkins.FirstOrDefault(s => string.Equals(s.Id, activeId, StringComparison.OrdinalIgnoreCase))
                         ?? allSkins.FirstOrDefault();

        if (activeSkin is not null)
        {
            ActiveSkinNameText.Text = activeSkin.Name;
            ActiveSkinPreview.Source = SpriteSheetRenderer.LoadIdlePreview(activeSkin.FilePath);
        }

        var cards = allSkins.Select(skin =>
        {
            bool selected = string.Equals(skin.Id, activeId, StringComparison.OrdinalIgnoreCase);
            return new SkinCardViewModel
            {
                Id = skin.Id,
                Name = skin.Name,
                Preview = SpriteSheetRenderer.LoadIdlePreview(skin.FilePath),
                CardBackground = selected ? "#14161A" : "#0A0B0D",
                CardBorder = selected ? "#28D160" : "#28282C"
            };
        }).ToList();

        SkinsGrid.ItemsSource = cards;
    }

    private void OnSelectSkinClick(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button { Tag: string skinId })
        {
            _settingsService.Update(s => s.SelectedSkinId = skinId);
        }
    }

    private void OnAddCustomSkinClick(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Select Oneko GIF Sprite Sheet (256x128)",
            Filter = "GIF Sprite Sheets (*.gif)|*.gif"
        };

        if (dlg.ShowDialog() != true) return;

        if (_skinManager.TryInstallCustomSkin(dlg.FileName, null, out string installedId, out string? error))
        {
            _settingsService.Update(s => s.SelectedSkinId = installedId);
        }
        else
        {
            System.Windows.MessageBox.Show(
                error ?? "Invalid sprite sheet.",
                "Invalid Skin",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private void OnSizeSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isBinding || !IsLoaded) return;
        double val = Math.Round(e.NewValue, 1);
        _settingsService.UpdateDebounced(s => s.CatScale = val);
    }

    private void OnSpeedSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isBinding || !IsLoaded) return;
        double val = Math.Round(e.NewValue, 1);
        _settingsService.UpdateDebounced(s => s.SpeedMultiplier = val);
    }

    private void OnSpeedPresetClick(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button { Tag: string tag } &&
            double.TryParse(tag, System.Globalization.CultureInfo.InvariantCulture, out double speed))
        {
            _settingsService.Update(s => s.SpeedMultiplier = speed);
        }
    }

    private void OnOpacitySliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isBinding || !IsLoaded) return;
        double val = Math.Round(e.NewValue, 2);
        _settingsService.UpdateDebounced(s => s.Opacity = val);
    }

    private void OnDisplaySelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (_isBinding || !IsLoaded) return;
        if (DisplayComboBox.SelectedValue is string id)
        {
            _settingsService.Update(s => s.DisplayMode = id);
        }
    }

    private void OnAppearanceOrBehaviorChanged(object sender, RoutedEventArgs e)
    {
        if (_isBinding || !IsLoaded) return;
        _settingsService.Update(s =>
        {
            s.AnimationEnabled = AnimationCheckBox.IsChecked ?? true;
            s.AlwaysOnTop = AlwaysOnTopCheckBox.IsChecked ?? true;
            s.ClickThrough = ClickThroughCheckBox.IsChecked ?? true;
            s.IsVisible = VisibleCheckBox.IsChecked ?? true;
            s.LaunchMinimizedToTray = LaunchMinimizedCheckBox.IsChecked ?? true;
        });
    }

    private void OnStartupCheckChanged(object sender, RoutedEventArgs e)
    {
        if (_isBinding || !IsLoaded) return;
        bool enable = StartWithWindowsCheckBox.IsChecked ?? false;
        if (!StartupService.SetEnabled(enable))
        {
            System.Windows.MessageBox.Show(
                "Could not update the Windows startup registry entry.",
                "Startup Setting",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            BindFromSettings();
            return;
        }

        _settingsService.Update(s => s.StartWithWindows = enable);
    }

    private void OnPauseToggleClick(object sender, RoutedEventArgs e)
    {
        _settingsService.Update(s => s.IsPaused = !s.IsPaused);
    }

    private void OnResetConfigClick(object sender, RoutedEventArgs e)
    {
        var result = System.Windows.MessageBox.Show(
            "Reset all Oneko settings back to their defaults?",
            "Reset Configuration",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result == MessageBoxResult.Yes)
        {
            StartupService.SetEnabled(false);
            _settingsService.Reset();
        }
    }

    private async void OnCheckUpdatesClick(object sender, RoutedEventArgs e) => await RunUpdateCheckAsync();

    private async Task RunUpdateCheckAsync()
    {
        CheckUpdatesButton.IsEnabled = false;
        OpenReleasePageButton.Visibility = Visibility.Collapsed;
        DownloadUpdateButton.Visibility = Visibility.Collapsed;
        UpdateStatusText.Text = "Checking GitHub Releases...";

        _lastUpdateResult = await _updateService.CheckForUpdatesAsync();
        if (!string.IsNullOrWhiteSpace(_lastUpdateResult.ErrorMessage))
        {
            UpdateStatusText.Text = $"Update check failed: {_lastUpdateResult.ErrorMessage}";
            OpenReleasePageButton.Visibility = Visibility.Visible;
        }
        else if (_lastUpdateResult.UpdateAvailable)
        {
            UpdateStatusText.Text = $"Update available: v{_lastUpdateResult.LatestVersion} (current v{_lastUpdateResult.CurrentVersion}).";
            OpenReleasePageButton.Visibility = Visibility.Visible;
            if (!string.IsNullOrWhiteSpace(_lastUpdateResult.DownloadAssetUrl))
            {
                DownloadUpdateButton.Visibility = Visibility.Visible;
            }
        }
        else
        {
            UpdateStatusText.Text = $"Oneko v{_lastUpdateResult.CurrentVersion} is up to date.";
        }

        CheckUpdatesButton.IsEnabled = true;
    }

    private void OnOpenReleasePageClick(object sender, RoutedEventArgs e)
    {
        if (_lastUpdateResult is not null)
        {
            UpdateService.OpenReleasePage(_lastUpdateResult.ReleasePageUrl);
        }
    }

    private async void OnDownloadUpdateClick(object sender, RoutedEventArgs e)
    {
        if (_lastUpdateResult?.DownloadAssetUrl is null || _lastUpdateResult.DownloadAssetName is null) return;
        DownloadUpdateButton.IsEnabled = false;
        UpdateStatusText.Text = "Downloading release package...";

        var (success, savedPath, sha256, error) = await _updateService.DownloadReleaseAssetAsync(
            _lastUpdateResult.DownloadAssetUrl,
            _lastUpdateResult.DownloadAssetName);

        UpdateStatusText.Text = success
            ? $"Downloaded to {savedPath}\nSHA-256: {sha256}"
            : $"Download failed: {error}";
        DownloadUpdateButton.IsEnabled = true;
    }

    private void OnOpenMarketplaceClick(object sender, RoutedEventArgs e) => _openMarketplace();

    private void OnHeaderDrag(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left && e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void OnMinimizeClick(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnHideClick(object sender, RoutedEventArgs e) => Hide();

    private sealed record DisplayOption(string Id, string Label);

    private sealed class SkinCardViewModel
    {
        public required string Id { get; init; }
        public required string Name { get; init; }
        public BitmapSource? Preview { get; init; }
        public required string CardBackground { get; init; }
        public required string CardBorder { get; init; }
    }
}
