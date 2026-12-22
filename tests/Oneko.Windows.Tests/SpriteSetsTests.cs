using Oneko.Windows.Engine.Simulation;
using Xunit;

namespace Oneko.Windows.Tests;

public class SpriteSetsTests
{
    [Fact]
    public void IdleSprite_MapsToExpectedCell()
    {
        var (col, row) = SpriteSets.GetCell(CatAnimation.Idle, 0);
        Assert.Equal((3, 3), (col, row));

        var rect = SpriteSets.GetPixelRect(CatAnimation.Idle, 0);
        Assert.Equal((96, 96, 32, 32), rect);
    }

    [Fact]
    public void DirectionalSprites_WrapFrameIndexCleanly()
    {
        var frame0 = SpriteSets.GetCell(CatAnimation.E, 0);
        var frame1 = SpriteSets.GetCell(CatAnimation.E, 1);
        var frame2 = SpriteSets.GetCell(CatAnimation.E, 2);

        Assert.Equal((3, 0), frame0);
        Assert.Equal((3, 1), frame1);
        Assert.Equal(frame0, frame2);
    }
}
