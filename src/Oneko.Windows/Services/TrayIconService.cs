using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Oneko.Windows.Models;

namespace Oneko.Windows.Services;

public sealed class TrayIconService : IDisposable
{
    private const string EmbeddedIconResourceName = "Oneko.Windows.Resources.icon.png";

    private readonly NotifyIcon _notifyIcon;
    private readonly ContextMenuStrip _menu;
    private readonly ToolStripMenuItem _pauseItem;
    private readonly ToolStripMenuItem _visibilityItem;
    private readonly ToolStripMenuItem _startupItem;
    private readonly Font _menuFont;
    private readonly DarkMenuRenderer _menuRenderer;
    private Icon? _customIcon;
    private bool _disposed;

    public event Action? OpenSettingsRequested;
    public event Action? TogglePauseRequested;
    public event Action? ToggleVisibilityRequested;
    public event Action? ToggleStartupRequested;
    public event Action? CheckUpdatesRequested;
    public event Action? AboutRequested;
    public event Action? ExitRequested;

    public bool IsVisible => !_disposed && _notifyIcon.Visible;

    public TrayIconService()
    {
        _menuFont = new Font("Segoe UI", 9.5f, FontStyle.Regular);
        _menuRenderer = new DarkMenuRenderer();

        _menu = new ContextMenuStrip();
        ApplyDarkMenuStyle(_menu);

        var aboutItem = CreateMenuItem("About Oneko");
        aboutItem.Click += (_, _) => AboutRequested?.Invoke();

        var openSettings = CreateMenuItem("Open Settings");
        openSettings.Click += (_, _) => OpenSettingsRequested?.Invoke();

        _pauseItem = CreateMenuItem("Pause Cat");
        _pauseItem.Click += (_, _) => TogglePauseRequested?.Invoke();

        _visibilityItem = CreateMenuItem("Hide Cat");
        _visibilityItem.Click += (_, _) => ToggleVisibilityRequested?.Invoke();

        _startupItem = CreateMenuItem("Start with Windows");
        _startupItem.CheckOnClick = false;
        _startupItem.Click += (_, _) => ToggleStartupRequested?.Invoke();

        var updatesItem = CreateMenuItem("Check for Updates");
        updatesItem.Click += (_, _) => CheckUpdatesRequested?.Invoke();

        var exitItem = CreateMenuItem("Exit");
        exitItem.Click += (_, _) => ExitRequested?.Invoke();

        _menu.Items.Add(aboutItem);
        _menu.Items.Add(openSettings);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(_pauseItem);
        _menu.Items.Add(_visibilityItem);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(_startupItem);
        _menu.Items.Add(updatesItem);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(exitItem);

        _notifyIcon = new NotifyIcon
        {
            Text = "Oneko — Desktop Companion",
            Icon = LoadTrayIcon(),
            ContextMenuStrip = _menu,
            Visible = false
        };

        _notifyIcon.DoubleClick += (_, _) => OpenSettingsRequested?.Invoke();
    }

    public void Show()
    {
        if (_disposed || _notifyIcon.Visible)
        {
            return;
        }

        try
        {
            _notifyIcon.Visible = true;
            AppLogger.Info("System tray icon registered and visible.");
        }
        catch (Exception ex)
        {
            AppLogger.Error("Failed to show system tray icon", ex);
        }
    }

    public void UpdateState(CatSettings settings)
    {
        if (_disposed) return;

        _pauseItem.Text = settings.IsPaused ? "Resume Cat" : "Pause Cat";
        _visibilityItem.Text = settings.IsVisible ? "Hide Cat" : "Show Cat";
        _startupItem.Checked = settings.StartWithWindows;
    }

    public void ShowBalloon(string title, string message, ToolTipIcon icon = ToolTipIcon.Info)
    {
        if (_disposed || !_notifyIcon.Visible) return;
        _notifyIcon.ShowBalloonTip(3000, title, message, icon);
    }

    /// <summary>
    /// Converts a PNG stream into a managed 32x32 ICO-backed System.Drawing.Icon with full alpha.
    /// </summary>
    public static Icon CreateIconFromPngStream(Stream pngStream)
    {
        using var sourceBitmap = new Bitmap(pngStream);
        using var resized = new Bitmap(32, 32, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(resized))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Color.Transparent);
            g.DrawImage(sourceBitmap, 0, 0, 32, 32);
        }

        using var pngBuffer = new MemoryStream();
        resized.Save(pngBuffer, ImageFormat.Png);
        byte[] pngBytes = pngBuffer.ToArray();

        using var icoStream = new MemoryStream();
        using (var writer = new BinaryWriter(icoStream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            // ICONDIR header (6 bytes)
            writer.Write((short)0); // Reserved
            writer.Write((short)1); // Type: 1 = ICO
            writer.Write((short)1); // Image count: 1

            // ICONDIRENTRY (16 bytes)
            writer.Write((byte)32); // Width
            writer.Write((byte)32); // Height
            writer.Write((byte)0);  // Color palette
            writer.Write((byte)0);  // Reserved
            writer.Write((short)1); // Color planes
            writer.Write((short)32);// Bits per pixel
            writer.Write(pngBytes.Length);
            writer.Write(22);       // Offset to image data (6 + 16)

            writer.Write(pngBytes);
        }

        icoStream.Position = 0;
        return new Icon(icoStream);
    }

    private Icon LoadTrayIcon()
    {
        // 1. Prefer embedded resource so single-file Release builds work anywhere.
        try
        {
            var assembly = Assembly.GetExecutingAssembly();
            using var resourceStream = assembly.GetManifestResourceStream(EmbeddedIconResourceName);
            if (resourceStream is not null)
            {
                _customIcon = CreateIconFromPngStream(resourceStream);
                AppLogger.Info("Loaded tray icon from embedded resource.");
                return _customIcon;
            }
        }
        catch (Exception ex)
        {
            AppLogger.Error("Failed to load embedded tray icon resource", ex);
        }

        // 2. Fallback to Resources/icon.png on disk.
        try
        {
            string iconPath = Path.Combine(AppContext.BaseDirectory, "Resources", "icon.png");
            if (File.Exists(iconPath))
            {
                using var fileStream = File.OpenRead(iconPath);
                _customIcon = CreateIconFromPngStream(fileStream);
                AppLogger.Info($"Loaded tray icon from disk: {iconPath}");
                return _customIcon;
            }

            AppLogger.Error($"Tray icon file not found at: {iconPath}");
        }
        catch (Exception ex)
        {
            AppLogger.Error("Failed to load tray icon from disk", ex);
        }

        // 3. Final fallback to system application icon.
        AppLogger.Info("Falling back to SystemIcons.Application for tray icon.");
        return SystemIcons.Application;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _menu.Dispose();
            _menuFont.Dispose();
            _customIcon?.Dispose();
        }
        catch (Exception ex)
        {
            AppLogger.Error("Error disposing tray icon service", ex);
        }
    }

    private ToolStripMenuItem CreateMenuItem(string text)
    {
        return new ToolStripMenuItem(text)
        {
            Font = _menuFont,
            ForeColor = DarkMenuColors.TextPrimary,
            BackColor = DarkMenuColors.Background,
            Padding = new Padding(8, 5, 14, 5)
        };
    }

    private void ApplyDarkMenuStyle(ToolStripDropDown menu)
    {
        menu.Renderer = _menuRenderer;
        menu.BackColor = DarkMenuColors.Background;
        menu.ForeColor = DarkMenuColors.TextPrimary;
        menu.Font = _menuFont;
        menu.Padding = new Padding(4, 6, 4, 6);
        menu.DropShadowEnabled = false;

        if (menu is ToolStripDropDownMenu dropDownMenu)
        {
            dropDownMenu.ShowImageMargin = false;
            dropDownMenu.ShowCheckMargin = true;
        }

        menu.Opening += (_, _) => EnableRoundedCorners(menu.Handle);
        menu.HandleCreated += (_, _) => EnableRoundedCorners(menu.Handle);
    }

    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwcpRound = 2;

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    private static void EnableRoundedCorners(IntPtr handle)
    {
        if (handle == IntPtr.Zero) return;
        try
        {
            int preference = DwmwcpRound;
            _ = DwmSetWindowAttribute(handle, DwmwaWindowCornerPreference, ref preference, sizeof(int));
        }
        catch
        {
            // Older Windows versions without DWM corner preference fall back to crisp square border.
        }
    }

    private static class DarkMenuColors
    {
        public static readonly Color Background = Color.FromArgb(0x09, 0x0A, 0x0C);
        public static readonly Color Border = Color.FromArgb(0x2C, 0x2D, 0x33);
        public static readonly Color ItemHover = Color.FromArgb(0x17, 0x17, 0x17);
        public static readonly Color TextPrimary = Color.FromArgb(0xFF, 0xFF, 0xFF);
        public static readonly Color TextSecondary = Color.FromArgb(0x8B, 0x90, 0x9A);
        public static readonly Color Accent = Color.FromArgb(0x28, 0xD1, 0x60);
        public static readonly Color Separator = Color.FromArgb(0x28, 0x28, 0x2C);
    }

    private sealed class DarkMenuColorTable : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => DarkMenuColors.Background;
        public override Color MenuBorder => DarkMenuColors.Border;
        public override Color MenuItemBorder => Color.Transparent;
        public override Color MenuItemSelected => DarkMenuColors.ItemHover;
        public override Color MenuItemSelectedGradientBegin => DarkMenuColors.ItemHover;
        public override Color MenuItemSelectedGradientEnd => DarkMenuColors.ItemHover;
        public override Color MenuItemPressedGradientBegin => DarkMenuColors.ItemHover;
        public override Color MenuItemPressedGradientEnd => DarkMenuColors.ItemHover;
        public override Color ImageMarginGradientBegin => DarkMenuColors.Background;
        public override Color ImageMarginGradientMiddle => DarkMenuColors.Background;
        public override Color ImageMarginGradientEnd => DarkMenuColors.Background;
        public override Color SeparatorDark => DarkMenuColors.Separator;
        public override Color SeparatorLight => Color.Transparent;
    }

    private sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        public DarkMenuRenderer() : base(new DarkMenuColorTable())
        {
            RoundedEdges = false;
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using var brush = new SolidBrush(DarkMenuColors.Background);
            e.Graphics.FillRectangle(brush, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            var bounds = new Rectangle(0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
            using var pen = new Pen(DarkMenuColors.Border, 1f);
            e.Graphics.DrawRectangle(pen, bounds);
        }

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
        {
            using var brush = new SolidBrush(DarkMenuColors.Background);
            e.Graphics.FillRectangle(brush, e.AffectedBounds);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected || !e.Item.Enabled)
            {
                return;
            }

            var g = e.Graphics;
            var prevMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var rect = new Rectangle(2, 1, e.Item.Width - 5, e.Item.Height - 3);
            using var path = CreateRoundedRect(rect, 6);
            using var brush = new SolidBrush(DarkMenuColors.ItemHover);
            g.FillPath(brush, path);

            g.SmoothingMode = prevMode;
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? DarkMenuColors.TextPrimary : DarkMenuColors.TextSecondary;
            e.TextFormat |= TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.Height / 2;
            int left = 10;
            int right = e.Item.Width - 10;
            if (right <= left) return;

            using var pen = new Pen(DarkMenuColors.Separator, 1f);
            e.Graphics.DrawLine(pen, left, y, right, y);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            var g = e.Graphics;
            var prevMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var rect = e.ImageRectangle;
            int cx = rect.Left + (rect.Width / 2);
            int cy = rect.Top + (rect.Height / 2);

            using var pen = new Pen(DarkMenuColors.Accent, 1.8f)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round
            };
            g.DrawLines(pen, new[]
            {
                new Point(cx - 4, cy),
                new Point(cx - 1, cy + 3),
                new Point(cx + 5, cy - 3)
            });

            g.SmoothingMode = prevMode;
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            var g = e.Graphics;
            var prevMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var rect = e.ArrowRectangle;
            int cx = rect.Left + (rect.Width / 2);
            int cy = rect.Top + (rect.Height / 2);
            Color arrowColor = e.Item?.Selected == true
                ? DarkMenuColors.TextPrimary
                : DarkMenuColors.TextSecondary;

            using var pen = new Pen(arrowColor, 1.5f)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round
            };
            g.DrawLines(pen, new[]
            {
                new Point(cx - 2, cy - 4),
                new Point(cx + 2, cy),
                new Point(cx - 2, cy + 4)
            });

            g.SmoothingMode = prevMode;
        }

        private static GraphicsPath CreateRoundedRect(Rectangle bounds, int radius)
        {
            int d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
