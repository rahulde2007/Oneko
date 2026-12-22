namespace Oneko.Windows.Engine.Input;

/// <summary>
/// Queries the global cursor position and monitor DPI scale across all monitors using Win32 APIs.
/// </summary>
public sealed class GlobalMouseTracker
{
    public (double X, double Y) GetCursorPosition()
    {
        if (NativeMethods.GetCursorPos(out var pt))
        {
            return (pt.X, pt.Y);
        }

        return (0, 0);
    }

    public double GetDpiScaleAt(double x, double y)
    {
        return NativeMethods.GetDpiScaleAtPoint((int)Math.Round(x), (int)Math.Round(y));
    }
}
