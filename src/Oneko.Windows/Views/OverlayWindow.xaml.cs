using System.Drawing;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Interop;
using Microsoft.Win32;
using Oneko.Windows.Engine.Input;
using Oneko.Windows.Engine.Rendering;
using Oneko.Windows.Engine.Simulation;
using Oneko.Windows.Models;

namespace Oneko.Windows.Views;

public partial class OverlayWindow : Window
{
    private readonly SpriteSheetRenderer _renderer = new();
    private IntPtr _hwnd;
    private bool _clickThrough = true;
    private bool _alwaysOnTop = true;
    private double _catScale = 1.1;
    private int _lastPhysicalSize = -1;
    private bool? _lastAlwaysOnTop;

    public OverlayWindow()
    {
        InitializeComponent();
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
    }

    public event Action? DisplayBoundsChanged;

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _hwnd = new WindowInteropHelper(this).Handle;
        ApplyWindowStyles();
    }

    protected override void OnClosed(EventArgs e)
    {
        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        base.OnClosed(e);
    }

    public bool LoadSkin(string filePath)
    {
        return _renderer.LoadSpriteSheet(filePath);
    }

    public void ApplySettings(CatSettings settings)
    {
        _catScale = Math.Clamp(settings.CatScale, 0.5, 3.0);
        _clickThrough = settings.ClickThrough;
        _alwaysOnTop = settings.AlwaysOnTop;

        double dipSize = SpriteSets.CellSize * _catScale;
        Width = dipSize;
        Height = dipSize;
        Opacity = Math.Clamp(settings.Opacity, 0.2, 1.0);
        Topmost = _alwaysOnTop;

        ApplyWindowStyles();

        if (settings.IsVisible && !IsVisible)
        {
            Show();
        }
        else if (!settings.IsVisible && IsVisible)
        {
            Hide();
        }
    }

    public void RenderState(NekoCat cat, double dpiScale)
    {
        if (!_renderer.HasLoadedSheet)
        {
            return;
        }

        var frame = _renderer.GetFrame(cat.CurrentAnimation, cat.CurrentSpriteFrame);
        if (frame is not null && !ReferenceEquals(CatImage.Source, frame))
        {
            CatImage.Source = frame;
        }

        if (_hwnd == IntPtr.Zero)
        {
            return;
        }

        int physicalSize = Math.Max(16, (int)Math.Round(SpriteSets.CellSize * _catScale * dpiScale));
        int left = (int)Math.Round(cat.PosX - physicalSize / 2.0);
        int top = (int)Math.Round(cat.PosY - physicalSize / 2.0);

        bool sizeChanged = physicalSize != _lastPhysicalSize;
        bool zOrderChanged = _lastAlwaysOnTop != _alwaysOnTop;

        uint flags = NativeMethods.SWP_NOACTIVATE;
        if (!sizeChanged) flags |= NativeMethods.SWP_NOSIZE;
        if (!zOrderChanged) flags |= NativeMethods.SWP_NOZORDER;

        IntPtr insertAfter = _alwaysOnTop ? NativeMethods.HWND_TOPMOST : NativeMethods.HWND_NOTOPMOST;
        if (NativeMethods.SetWindowPos(_hwnd, insertAfter, left, top, physicalSize, physicalSize, flags))
        {
            _lastPhysicalSize = physicalSize;
            _lastAlwaysOnTop = _alwaysOnTop;
        }
        else
        {
            Services.AppLogger.Error($"SetWindowPos failed (error {System.Runtime.InteropServices.Marshal.GetLastWin32Error()})");
        }
    }

    public static Rectangle GetTargetBounds(string displayMode)
    {
        var screens = Screen.AllScreens;
        if (screens.Length == 0)
        {
            return new Rectangle(0, 0, 1920, 1080);
        }

        if (!string.Equals(displayMode, "All", StringComparison.OrdinalIgnoreCase))
        {
            var match = screens.FirstOrDefault(s =>
                string.Equals(s.DeviceName, displayMode, StringComparison.OrdinalIgnoreCase));
            if (match is not null)
            {
                return match.Bounds;
            }
        }

        int minX = screens.Min(s => s.Bounds.Left);
        int minY = screens.Min(s => s.Bounds.Top);
        int maxX = screens.Max(s => s.Bounds.Right);
        int maxY = screens.Max(s => s.Bounds.Bottom);
        return new Rectangle(minX, minY, maxX - minX, maxY - minY);
    }

    private void ApplyWindowStyles()
    {
        if (_hwnd == IntPtr.Zero) return;

        long exStyle = NativeMethods.GetWindowLongPtr(_hwnd, NativeMethods.GWL_EXSTYLE).ToInt64();
        exStyle |= NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE;

        if (_clickThrough)
        {
            exStyle |= NativeMethods.WS_EX_TRANSPARENT;
        }
        else
        {
            exStyle &= ~NativeMethods.WS_EX_TRANSPARENT;
        }

        NativeMethods.SetWindowLongPtr(_hwnd, NativeMethods.GWL_EXSTYLE, new IntPtr(exStyle));
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e)
    {
        Dispatcher.BeginInvoke(() => DisplayBoundsChanged?.Invoke());
    }
}
