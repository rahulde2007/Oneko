using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media.Imaging;
using Oneko.Windows.Engine.Simulation;

namespace Oneko.Windows.Engine.Rendering;

/// <summary>
/// Loads an 8x4 Oneko GIF sprite sheet and slices 32x32 frames cleanly with nearest-neighbor crispness.
/// </summary>
public sealed class SpriteSheetRenderer
{
    public const string EmbeddedUriPrefix = "embedded://";

    private BitmapSource? _sheet;
    private readonly Dictionary<(CatAnimation, int), CroppedBitmap> _frameCache = new();
    private string? _loadedPath;

    public bool HasLoadedSheet => _sheet is not null;

    /// <summary>
    /// Opens a readable stream from either a local file path or an embedded resource URI (<c>embedded://...</c>).
    /// </summary>
    public static Stream? OpenSpriteStream(string pathOrResource)
    {
        if (string.IsNullOrWhiteSpace(pathOrResource))
        {
            return null;
        }

        if (pathOrResource.StartsWith(EmbeddedUriPrefix, StringComparison.OrdinalIgnoreCase))
        {
            string resourceName = pathOrResource[EmbeddedUriPrefix.Length..];
            return Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName);
        }

        return File.Exists(pathOrResource)
            ? new FileStream(pathOrResource, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)
            : null;
    }

    public bool LoadSpriteSheet(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return false;
        }

        if (string.Equals(_loadedPath, filePath, StringComparison.OrdinalIgnoreCase) && _sheet is not null)
        {
            return true;
        }

        try
        {
            using var stream = OpenSpriteStream(filePath);
            if (stream is null)
            {
                return false;
            }

            var decoder = new GifBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            if (decoder.Frames.Count == 0)
            {
                return false;
            }

            BitmapSource frame = decoder.Frames[0];
            if (frame.PixelWidth < SpriteSets.ExpectedWidth || frame.PixelHeight < SpriteSets.ExpectedHeight)
            {
                return false;
            }

            if (frame.CanFreeze)
            {
                frame.Freeze();
            }

            _sheet = frame;
            _loadedPath = filePath;
            _frameCache.Clear();
            return true;
        }
        catch
        {
            return false;
        }
    }

    public BitmapSource? GetFrame(CatAnimation animation, int frameIndex)
    {
        if (_sheet is null)
        {
            return null;
        }

        var (col, row) = SpriteSets.GetCell(animation, frameIndex);
        int normalizedFrame = col + row * SpriteSets.Columns;
        var key = (animation, normalizedFrame);

        if (_frameCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        int x = col * SpriteSets.CellSize;
        int y = row * SpriteSets.CellSize;

        if (x + SpriteSets.CellSize > _sheet.PixelWidth || y + SpriteSets.CellSize > _sheet.PixelHeight)
        {
            return null;
        }

        var cropped = new CroppedBitmap(_sheet, new Int32Rect(x, y, SpriteSets.CellSize, SpriteSets.CellSize));
        if (cropped.CanFreeze)
        {
            cropped.Freeze();
        }

        _frameCache[key] = cropped;
        return cropped;
    }

    /// <summary>
    /// Returns the idle sprite (col 3, row 3) for skin previews.
    /// </summary>
    public static BitmapSource? LoadIdlePreview(string filePath)
    {
        var renderer = new SpriteSheetRenderer();
        return renderer.LoadSpriteSheet(filePath)
            ? renderer.GetFrame(CatAnimation.Idle, 0)
            : null;
    }
}
