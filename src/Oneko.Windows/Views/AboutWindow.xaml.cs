using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Oneko.Windows.Updates;

namespace Oneko.Windows.Views;

/// <summary>
/// Displays application identity, dynamic assembly version, and creator credit.
/// </summary>
public partial class AboutWindow : Window
{
    private const string EmbeddedLogoResourceName = "Oneko.Windows.Resources.icon.png";

    public AboutWindow()
    {
        InitializeComponent();
        VersionText.Text = $"v{UpdateService.CurrentVersion}";
        LoadLogo();
    }

    private void LoadLogo()
    {
        var assembly = Assembly.GetExecutingAssembly();
        using Stream? resourceStream = assembly.GetManifestResourceStream(EmbeddedLogoResourceName);
        if (resourceStream is not null)
        {
            var embeddedBmp = new BitmapImage();
            embeddedBmp.BeginInit();
            embeddedBmp.CacheOption = BitmapCacheOption.OnLoad;
            embeddedBmp.StreamSource = resourceStream;
            embeddedBmp.EndInit();
            embeddedBmp.Freeze();
            LogoImage.Source = embeddedBmp;
            return;
        }

        string iconPath = Path.Combine(AppContext.BaseDirectory, "Resources", "icon.png");
        if (!File.Exists(iconPath))
        {
            return;
        }

        var diskBmp = new BitmapImage();
        diskBmp.BeginInit();
        diskBmp.UriSource = new Uri(iconPath, UriKind.Absolute);
        diskBmp.CacheOption = BitmapCacheOption.OnLoad;
        diskBmp.EndInit();
        diskBmp.Freeze();
        LogoImage.Source = diskBmp;
    }

    private void OnHeaderDrag(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left && e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void OnWindowKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
        }
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
