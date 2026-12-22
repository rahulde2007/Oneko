using System.Diagnostics;
using System.Windows.Threading;

namespace Oneko.Windows.Engine.Timing;

/// <summary>
/// Lightweight 60 Hz UI-thread simulation loop using DispatcherTimer + Stopwatch delta time.
/// Avoids busy-waiting so CPU usage remains near zero when idle.
/// </summary>
public sealed class SimulationLoop : IDisposable
{
    private readonly DispatcherTimer _timer;
    private readonly Stopwatch _stopwatch = new();
    private double _lastSeconds;
    private bool _disposed;

    public event Action<double>? Tick;

    public SimulationLoop(int targetFps = 60)
    {
        double intervalMs = Math.Max(8.0, 1000.0 / targetFps);
        _timer = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(intervalMs)
        };
        _timer.Tick += OnTimerTick;
    }

    public void Start()
    {
        if (_disposed) return;
        _stopwatch.Restart();
        _lastSeconds = 0;
        _timer.Start();
    }

    public void Stop()
    {
        _timer.Stop();
        _stopwatch.Stop();
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        double now = _stopwatch.Elapsed.TotalSeconds;
        double dt = Math.Clamp(now - _lastSeconds, 0.0, 0.25);
        _lastSeconds = now;
        Tick?.Invoke(dt);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _timer.Tick -= OnTimerTick;
        Stop();
    }
}
