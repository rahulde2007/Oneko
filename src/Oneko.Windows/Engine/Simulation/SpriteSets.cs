namespace Oneko.Windows.Engine.Simulation;

/// <summary>
/// Grid coordinates (column, row) in the standard 8x4 Oneko sprite sheet (256x128 px, 32x32 px cells).
/// Ported 1:1 from oneko.js spriteSets.
/// </summary>
public static class SpriteSets
{
    public const int Columns = 8;
    public const int Rows = 4;
    public const int CellSize = 32;
    public const int ExpectedWidth = Columns * CellSize;   // 256
    public const int ExpectedHeight = Rows * CellSize;     // 128

    private static readonly IReadOnlyDictionary<CatAnimation, (int Col, int Row)[]> Frames =
        new Dictionary<CatAnimation, (int Col, int Row)[]>
        {
            [CatAnimation.Idle] = new[] { (3, 3) },
            [CatAnimation.Alert] = new[] { (7, 3) },
            [CatAnimation.ScratchSelf] = new[] { (5, 0), (6, 0), (7, 0) },
            [CatAnimation.ScratchWallN] = new[] { (0, 0), (0, 1) },
            [CatAnimation.ScratchWallS] = new[] { (7, 1), (6, 2) },
            [CatAnimation.ScratchWallE] = new[] { (2, 2), (2, 3) },
            [CatAnimation.ScratchWallW] = new[] { (4, 0), (4, 1) },
            [CatAnimation.Tired] = new[] { (3, 2) },
            [CatAnimation.Sleeping] = new[] { (2, 0), (2, 1) },
            [CatAnimation.N] = new[] { (1, 2), (1, 3) },
            [CatAnimation.NE] = new[] { (0, 2), (0, 3) },
            [CatAnimation.E] = new[] { (3, 0), (3, 1) },
            [CatAnimation.SE] = new[] { (5, 1), (5, 2) },
            [CatAnimation.S] = new[] { (6, 3), (7, 2) },
            [CatAnimation.SW] = new[] { (5, 3), (6, 1) },
            [CatAnimation.W] = new[] { (4, 2), (4, 3) },
            [CatAnimation.NW] = new[] { (1, 0), (1, 1) },
        };

    public static (int Col, int Row) GetCell(CatAnimation animation, int frame)
    {
        if (!Frames.TryGetValue(animation, out var set) || set.Length == 0)
        {
            return (3, 3);
        }

        int index = ((frame % set.Length) + set.Length) % set.Length;
        return set[index];
    }

    public static (int X, int Y, int Width, int Height) GetPixelRect(CatAnimation animation, int frame)
    {
        var (col, row) = GetCell(animation, frame);
        return (col * CellSize, row * CellSize, CellSize, CellSize);
    }
}
