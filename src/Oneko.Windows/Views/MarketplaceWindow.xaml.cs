using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Oneko.Windows.Engine.Rendering;
using Oneko.Windows.Marketplace;
using Oneko.Windows.Models;
using Oneko.Windows.Skins;

namespace Oneko.Windows.Views;

public partial class MarketplaceWindow : Window
{
    private readonly MarketplaceService _marketplaceService;
    private readonly SkinManager _skinManager;
    private readonly Action<string> _onUseSkin;
    private IReadOnlyList<MarketplaceSkinItem> _catalog = Array.Empty<MarketplaceSkinItem>();

    public MarketplaceWindow(
        MarketplaceService marketplaceService,
        SkinManager skinManager,
        Action<string> onUseSkin)
    {
        _marketplaceService = marketplaceService;
        _skinManager = skinManager;
        _onUseSkin = onUseSkin;
        InitializeComponent();
        Loaded += async (_, _) => await LoadCatalogAsync();
    }

    private async Task LoadCatalogAsync()
    {
        RefreshButton.IsEnabled = false;
        StatusBanner.Text = "Checking marketplace catalog...";

        var (items, isOfflineFallback, error) = await _marketplaceService.FetchCatalogAsync();
        _catalog = items;

        StatusBanner.Text = isOfflineFallback
            ? (error ?? "Offline mode: showing bundled skins.")
            : $"Loaded {items.Count} skins.";

        BindItems();
        RefreshButton.IsEnabled = true;
    }

    private void BindItems()
    {
        var installedById = _skinManager.GetAllSkins().ToDictionary(s => s.Id, StringComparer.OrdinalIgnoreCase);
        var rows = new List<MarketplaceRowViewModel>();

        foreach (var item in _catalog)
        {
            bool installed = installedById.TryGetValue(item.Id, out var localSkin);
            BitmapSource? preview = localSkin is not null ? SpriteSheetRenderer.LoadIdlePreview(localSkin.FilePath) : null;

            rows.Add(new MarketplaceRowViewModel
            {
                Item = item,
                Name = item.Name,
                Subtitle = $"by {item.Author} • {(installed ? (localSkin!.IsBundled ? "Bundled" : "Installed") : "Available to download")}",
                Preview = preview,
                IsInstalled = installed,
                IsCustomInstalled = installed && localSkin!.IsCustom,
                PrimaryActionText = installed ? "Use Skin" : "Install",
                PrimaryButtonBackground = installed ? "#14161A" : "#142419",
                PrimaryButtonForeground = installed ? "#FFFFFF" : "#28D160",
                PrimaryButtonBorder = installed ? "#2C2D33" : "#2E6B42",
                UninstallVisibility = installed && localSkin!.IsCustom ? Visibility.Visible : Visibility.Collapsed
            });
        }

        foreach (var local in installedById.Values.Where(s => s.IsCustom && _catalog.All(c => !string.Equals(c.Id, s.Id, StringComparison.OrdinalIgnoreCase))))
        {
            rows.Add(new MarketplaceRowViewModel
            {
                Item = new MarketplaceSkinItem { Id = local.Id, Name = local.Name, Author = "Local" },
                Name = local.Name,
                Subtitle = "Local custom skin",
                Preview = SpriteSheetRenderer.LoadIdlePreview(local.FilePath),
                IsInstalled = true,
                IsCustomInstalled = true,
                PrimaryActionText = "Use Skin",
                PrimaryButtonBackground = "#14161A",
                PrimaryButtonForeground = "#FFFFFF",
                PrimaryButtonBorder = "#2C2D33",
                UninstallVisibility = Visibility.Visible
            });
        }

        SkinsList.ItemsSource = rows;
    }

    private async void OnRefreshClick(object sender, RoutedEventArgs e) => await LoadCatalogAsync();

    private async void OnPrimaryActionClick(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button { Tag: MarketplaceRowViewModel row }) return;

        if (row.IsInstalled)
        {
            _onUseSkin(row.Item.Id);
            StatusBanner.Text = $"Switched active skin to {row.Name}.";
            return;
        }

        StatusBanner.Text = $"Downloading and validating {row.Name}...";
        var (success, error) = await _marketplaceService.InstallSkinAsync(row.Item);
        if (success)
        {
            _onUseSkin(row.Item.Id);
            StatusBanner.Text = $"Installed and activated {row.Name}.";
            BindItems();
        }
        else
        {
            StatusBanner.Text = error ?? "Failed to install skin.";
        }
    }

    private void OnUninstallClick(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button { Tag: MarketplaceRowViewModel row }) return;
        if (_marketplaceService.UninstallSkin(row.Item.Id))
        {
            StatusBanner.Text = $"Uninstalled {row.Name}.";
            BindItems();
        }
    }

    private void OnHeaderDrag(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left && e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    private sealed class MarketplaceRowViewModel
    {
        public required MarketplaceSkinItem Item { get; init; }
        public required string Name { get; init; }
        public required string Subtitle { get; init; }
        public BitmapSource? Preview { get; init; }
        public bool IsInstalled { get; init; }
        public bool IsCustomInstalled { get; init; }
        public required string PrimaryActionText { get; init; }
        public required string PrimaryButtonBackground { get; init; }
        public required string PrimaryButtonForeground { get; init; }
        public required string PrimaryButtonBorder { get; init; }
        public Visibility UninstallVisibility { get; init; }
    }
}
