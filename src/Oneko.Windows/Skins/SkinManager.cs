using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows.Media.Imaging;
using Oneko.Windows.Engine.Rendering;
using Oneko.Windows.Engine.Simulation;
using Oneko.Windows.Models;
using Oneko.Windows.Services;

namespace Oneko.Windows.Skins;

/// <summary>
/// Discovers, validates, installs, and manages bundled and custom Oneko GIF sprite sheets.
/// </summary>
public sealed class SkinManager
{
    public const int MaxSpriteSheetDimension = 4096;
    private const string EmbeddedSpriteResourcePrefix = "Oneko.Windows.Resources.Sprites.";

    public static readonly IReadOnlyList<string> BundledSkinOrder = new[]
    {
        "classic", "dog", "tora", "maia", "vaporwave", "tabby-goldtail"
    };

    private readonly string _bundledDir;
    private readonly string _customDir;
    private readonly bool _useEmbeddedBundledFallback;
    private readonly Dictionary<string, SkinInfo> _skins = new(StringComparer.OrdinalIgnoreCase);

    public event Action? SkinsChanged;

    public SkinManager(string? bundledSpritesDir = null, string? customSpritesDir = null)
    {
        _useEmbeddedBundledFallback = bundledSpritesDir is null;
        _bundledDir = bundledSpritesDir ?? Path.Combine(AppContext.BaseDirectory, "Resources", "Sprites");
        _customDir = customSpritesDir ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Oneko",
            "Sprites");
    }

    public string CustomSpritesDirectory => _customDir;

    public IReadOnlyList<SkinInfo> GetAllSkins()
    {
        return _skins.Values
            .OrderByDescending(s => s.IsBundled)
            .ThenBy(s =>
            {
                int idx = Array.IndexOf(BundledSkinOrder.ToArray(), s.Id);
                return idx >= 0 ? idx : int.MaxValue;
            })
            .ThenBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public SkinInfo? GetSkin(string id)
    {
        if (!string.IsNullOrWhiteSpace(id) && _skins.TryGetValue(id, out var skin))
        {
            return skin;
        }

        return _skins.TryGetValue("classic", out var fallback) ? fallback : _skins.Values.FirstOrDefault();
    }

    public bool IsInstalled(string id) => !string.IsNullOrWhiteSpace(id) && _skins.ContainsKey(id);

    public void Refresh()
    {
        _skins.Clear();
        Directory.CreateDirectory(_customDir);

        LoadDirectory(_bundledDir, isBundled: true);
        if (_useEmbeddedBundledFallback)
        {
            LoadEmbeddedBundledSkins();
        }
        LoadDirectory(_customDir, isBundled: false);

        SkinsChanged?.Invoke();
    }

    public bool TryInstallCustomSkin(string sourceFilePath, string? preferredId, out string? errorMessage)
    {
        return TryInstallCustomSkin(sourceFilePath, preferredId, out _, out errorMessage);
    }

    public bool TryInstallCustomSkin(
        string sourceFilePath,
        string? preferredId,
        out string installedId,
        out string? errorMessage)
    {
        installedId = string.Empty;
        errorMessage = null;

        if (!ValidateSpriteSheet(sourceFilePath, out string validationError))
        {
            errorMessage = validationError;
            return false;
        }

        string rawName = string.IsNullOrWhiteSpace(preferredId)
            ? Path.GetFileNameWithoutExtension(sourceFilePath)
            : preferredId.Trim();

        string id = NormalizeId(rawName);
        if (string.IsNullOrWhiteSpace(id))
        {
            errorMessage = "Invalid skin identifier.";
            return false;
        }

        if (_skins.TryGetValue(id, out var existing) && existing.IsBundled)
        {
            errorMessage = $"Cannot overwrite bundled skin '{id}'.";
            return false;
        }

        Directory.CreateDirectory(_customDir);
        string fullCustomDir = Path.GetFullPath(_customDir).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        string destPath = Path.GetFullPath(Path.Combine(_customDir, $"oneko-{id}.gif"));

        if (!destPath.StartsWith(fullCustomDir, StringComparison.OrdinalIgnoreCase))
        {
            errorMessage = "Invalid skin destination path.";
            return false;
        }

        try
        {
            File.Copy(sourceFilePath, destPath, overwrite: true);
            installedId = id;
            Refresh();
            return true;
        }
        catch (Exception ex)
        {
            AppLogger.Error($"Failed to install custom skin '{id}'", ex);
            errorMessage = $"Failed to copy sprite file: {ex.Message}";
            return false;
        }
    }

    public bool UninstallCustomSkin(string id)
    {
        if (string.IsNullOrWhiteSpace(id) || !_skins.TryGetValue(id, out var skin) || !skin.IsCustom)
        {
            return false;
        }

        try
        {
            if (File.Exists(skin.FilePath))
            {
                File.Delete(skin.FilePath);
            }
            Refresh();
            return true;
        }
        catch (Exception ex)
        {
            AppLogger.Error($"Failed to uninstall custom skin '{id}'", ex);
            return false;
        }
    }

    public static string NormalizeId(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        string trimmed = Path.GetFileNameWithoutExtension(raw.Trim()).ToLowerInvariant();
        if (trimmed.StartsWith("oneko-", StringComparison.Ordinal))
        {
            trimmed = trimmed["oneko-".Length..];
        }

        var chars = trimmed.Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_').ToArray();
        return new string(chars).Trim('-', '_');
    }

    public static bool ValidateSpriteSheet(string filePath, out string error)
    {
        error = string.Empty;
        if (string.IsNullOrWhiteSpace(filePath))
        {
            error = "Sprite file does not exist.";
            return false;
        }

        try
        {
            using var stream = SpriteSheetRenderer.OpenSpriteStream(filePath);
            if (stream is null)
            {
                error = "Sprite file does not exist.";
                return false;
            }

            var decoder = new GifBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            if (decoder.Frames.Count == 0)
            {
                error = "GIF contains no frames.";
                return false;
            }

            var frame = decoder.Frames[0];
            if (frame.PixelWidth < SpriteSets.ExpectedWidth || frame.PixelHeight < SpriteSets.ExpectedHeight)
            {
                error = $"Sprite sheet must be at least {SpriteSets.ExpectedWidth}x{SpriteSets.ExpectedHeight} px (found {frame.PixelWidth}x{frame.PixelHeight}).";
                return false;
            }

            if (frame.PixelWidth > MaxSpriteSheetDimension || frame.PixelHeight > MaxSpriteSheetDimension)
            {
                error = $"Sprite sheet dimensions exceed maximum allowed size ({MaxSpriteSheetDimension}x{MaxSpriteSheetDimension}).";
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            error = $"Invalid GIF sprite sheet: {ex.Message}";
            return false;
        }
    }

    private void LoadDirectory(string directory, bool isBundled)
    {
        if (!Directory.Exists(directory))
        {
            return;
        }

        foreach (string file in Directory.EnumerateFiles(directory, "*.gif"))
        {
            if (!ValidateSpriteSheet(file, out _))
            {
                continue;
            }

            string id = NormalizeId(Path.GetFileNameWithoutExtension(file));
            if (string.IsNullOrWhiteSpace(id))
            {
                continue;
            }

            if (!isBundled && _skins.TryGetValue(id, out var existing) && existing.IsBundled)
            {
                // Preserve bundled skins against accidental override by custom files.
                continue;
            }

            _skins[id] = new SkinInfo
            {
                Id = id,
                Name = FormatDisplayName(id),
                FilePath = file,
                IsBundled = isBundled,
                IsCustom = !isBundled
            };
        }
    }

    private void LoadEmbeddedBundledSkins()
    {
        var assembly = Assembly.GetExecutingAssembly();
        foreach (string resourceName in assembly.GetManifestResourceNames())
        {
            if (!resourceName.StartsWith(EmbeddedSpriteResourcePrefix, StringComparison.OrdinalIgnoreCase) ||
                !resourceName.EndsWith(".gif", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string fileName = resourceName[EmbeddedSpriteResourcePrefix.Length..];
            string id = NormalizeId(Path.GetFileNameWithoutExtension(fileName));
            if (string.IsNullOrWhiteSpace(id) || _skins.ContainsKey(id))
            {
                continue;
            }

            string embeddedUri = $"{SpriteSheetRenderer.EmbeddedUriPrefix}{resourceName}";
            if (!ValidateSpriteSheet(embeddedUri, out _))
            {
                continue;
            }

            _skins[id] = new SkinInfo
            {
                Id = id,
                Name = FormatDisplayName(id),
                FilePath = embeddedUri,
                IsBundled = true,
                IsCustom = false
            };
        }
    }

    private static string FormatDisplayName(string id)
    {
        string spaced = id.Replace('-', ' ').Replace('_', ' ');
        return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(spaced);
    }
}
