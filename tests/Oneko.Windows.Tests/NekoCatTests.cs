using Oneko.Windows.Engine.Input;
using Oneko.Windows.Engine.Simulation;
using Xunit;

namespace Oneko.Windows.Tests;

public class NekoCatTests
{
    [Fact]
    public void LogicTick_MovesTowardFarCursor()
    {
        var cat = new NekoCat(startX: 100, startY: 100);
        cat.SetBounds(0, 0, 1920, 1080);

        cat.LogicTick(mouseX: 300, mouseY: 100);

        Assert.Equal(CatAnimation.E, cat.CurrentAnimation);
        Assert.True(cat.PosX > 100);
        Assert.Equal(100, cat.PosY, precision: 3);
    }

    [Fact]
    public void LogicTick_IdlesWhenNearCursor_AndAlertsBeforeChasing()
    {
        var cat = new NekoCat(startX: 100, startY: 100, randomNext: _ => 1);
        cat.SetBounds(0, 0, 1920, 1080);

        // Near cursor -> idle
        cat.LogicTick(mouseX: 110, mouseY: 100);
        cat.LogicTick(mouseX: 110, mouseY: 100);
        Assert.Equal(CatAnimation.Idle, cat.CurrentAnimation);

        // Cursor moves far away -> alert first before chasing
        cat.LogicTick(mouseX: 500, mouseY: 500);
        Assert.Equal(CatAnimation.Alert, cat.CurrentAnimation);
    }

    [Fact]
    public void LogicTick_ClampsToMultiMonitorBounds()
    {
        var cat = new NekoCat(startX: -1900, startY: 100);
        cat.SetBounds(-1920, 0, 3840, 1080);

        cat.LogicTick(mouseX: -2500, mouseY: 100);

        Assert.InRange(cat.PosX, -1920 + 16, 1920 - 16);
    }

    [Fact]
    public void Update_DoesNothingWhenPaused()
    {
        var cat = new NekoCat(startX: 100, startY: 100) { IsPaused = true };
        bool ticked = cat.Update(0.5, 500, 500);

        Assert.False(ticked);
        Assert.Equal(100, cat.PosX);
        Assert.Equal(100, cat.PosY);
    }

    [Fact]
    public void Update_At60Hz_FollowsCursorUntilIdleThreshold()
    {
        var cat = new NekoCat(startX: 100, startY: 100, randomNext: _ => 1);
        cat.SetBounds(0, 0, 1920, 1080);

        // Simulate 4 seconds at 60 FPS toward (400, 300) (~360px away at 100px/s)
        for (int i = 0; i < 240; i++)
        {
            cat.Update(1.0 / 60.0, 400, 300);
        }

        double dist = Math.Sqrt(Math.Pow(cat.PosX - 400, 2) + Math.Pow(cat.PosY - 300, 2));
        Assert.True(dist < NekoCat.IdleDistanceThreshold, $"Expected cat within idle threshold, got {dist:F1}px");
        Assert.Equal(CatAnimation.Idle, cat.CurrentAnimation);
    }

    [Fact]
    public void GlobalMouseTracker_ReadsValidCursorAndDpiScale()
    {
        var tracker = new GlobalMouseTracker();
        var (x, y) = tracker.GetCursorPosition();
        double dpi = tracker.GetDpiScaleAt(x, y);

        Assert.True(double.IsFinite(x) && double.IsFinite(y));
        Assert.InRange(dpi, 0.5, 5.0);
    }
}
