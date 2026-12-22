using System.IO;
using System.Net.Http;
using System.Text.Json;
using Oneko.Windows.Models;
using Oneko.Windows.Services;
using Oneko.Windows.Skins;

namespace Oneko.Windows.Marketplace;

/// <summary>
/// Manages optional remote marketplace catalog fetching, validation, and safe HTTPS skin downloads.
/// </summary>
public sealed class MarketplaceService : IDisposable
{
    public const int MaxSkinBytes = 5 * 1024 * 1024; // 5 MB

    private const string DefaultManifestUrl =
        "https://raw.githubusercontent.com/rahulde2007/Oneko/main/marketplace/manifest.json";

    private readonly HttpClient _httpClient;
    private readonly bool _ownsHttpClient;
    private readonly SkinManager _skinManager;
    private readonly string _manifestUrl;

    public MarketplaceService(SkinManager skinManager, HttpClient? httpClient = null, string? manifestUrl = null)
    {
        _skinManager = skinManager;
        _ownsHttpClient = httpClient is null;
        _httpClient = httpClient ?? new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
        _manifestUrl = manifestUrl ?? DefaultManifestUrl;
    }

    public IReadOnlyList<MarketplaceSkinItem> GetOfflineBundledCatalog()
    {
        return _skinManager.GetAllSkins()
            .Where(s => s.IsBundled)
            .Select(s => new MarketplaceSkinItem
            {
                Id = s.Id,
                Name = s.Name,
                Author = "Oneko",
                Bundled = true,
                Description = "Bundled offline sprite sheet"
            })
            .ToList();
    }

    public static (bool IsValid, IReadOnlyList<MarketplaceSkinItem> Items, string? Error) ParseAndValidateManifest(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return (false, Array.Empty<MarketplaceSkinItem>(), "Manifest payload is empty.");
        }

        MarketplaceManifest? manifest;
        try
        {
            manifest = JsonSerializer.Deserialize<MarketplaceManifest>(json);
        }
        catch (JsonException ex)
        {
            return (false, Array.Empty<MarketplaceSkinItem>(), $"Invalid manifest JSON: {ex.Message}");
        }

        if (manifest is null || manifest.Version < 1 || manifest.Sprites is null || manifest.Sprites.Count == 0)
        {
            return (false, Array.Empty<MarketplaceSkinItem>(), "Manifest contains no valid sprites.");
        }

        var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var validItems = new List<MarketplaceSkinItem>();

        foreach (var item in manifest.Sprites)
        {
            string normalizedId = SkinManager.NormalizeId(item.Id);
            if (string.IsNullOrWhiteSpace(normalizedId) || string.IsNullOrWhiteSpace(item.Name))
            {
                return (false, Array.Empty<MarketplaceSkinItem>(), "Manifest contains an item with missing id or name.");
            }

            if (!seenIds.Add(normalizedId))
            {
                return (false, Array.Empty<MarketplaceSkinItem>(), $"Manifest contains duplicate skin id '{normalizedId}'.");
            }

            if (!item.Bundled && !IsValidHttpsUrl(item.Url))
            {
                return (false, Array.Empty<MarketplaceSkinItem>(), $"Skin '{normalizedId}' must use a valid HTTPS download URL.");
            }

            validItems.Add(new MarketplaceSkinItem
            {
                Id = normalizedId,
                Name = item.Name.Trim(),
                Author = string.IsNullOrWhiteSpace(item.Author) ? "Community" : item.Author.Trim(),
                Bundled = item.Bundled,
                Url = item.Url,
                PreviewUrl = item.PreviewUrl,
                Description = item.Description
            });
        }

        return (true, validItems, null);
    }

    public async Task<(IReadOnlyList<MarketplaceSkinItem> Items, bool IsOfflineFallback, string? Error)> FetchCatalogAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync(_manifestUrl, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return (GetOfflineBundledCatalog(), true, $"Catalog server returned HTTP {(int)response.StatusCode}. Showing bundled offline skins.");
            }

            string json = await response.Content.ReadAsStringAsync(cancellationToken);
            var (isValid, items, validationError) = ParseAndValidateManifest(json);
            if (isValid)
            {
                return (items, false, null);
            }

            return (GetOfflineBundledCatalog(), true, $"{validationError} Showing bundled offline skins.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return (GetOfflineBundledCatalog(), true, "Catalog refresh cancelled. Showing bundled offline skins.");
        }
        catch (Exception ex)
        {
            AppLogger.Error("Marketplace catalog fetch failed", ex);
            return (GetOfflineBundledCatalog(), true, $"Offline mode ({ex.Message}). Bundled skins remain available.");
        }
    }

    public async Task<(bool Success, string? Error)> InstallSkinAsync(
        MarketplaceSkinItem item,
        CancellationToken cancellationToken = default)
    {
        string normalizedId = SkinManager.NormalizeId(item.Id);
        if (string.IsNullOrWhiteSpace(normalizedId))
        {
            return (false, "Invalid skin identifier.");
        }

        if (item.Bundled || _skinManager.IsInstalled(normalizedId))
        {
            return (true, null);
        }

        if (!IsValidHttpsUrl(item.Url))
        {
            return (false, "Skin download URL must be a valid HTTPS URL.");
        }

        string tempFile = Path.Combine(Path.GetTempPath(), $"oneko-skin-{Guid.NewGuid():N}.gif");
        try
        {
            using var response = await _httpClient.GetAsync(item.Url!, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return (false, $"Download failed with HTTP {(int)response.StatusCode}.");
            }

            if (response.Content.Headers.ContentLength is > MaxSkinBytes)
            {
                return (false, $"Skin file exceeds maximum allowed size ({MaxSkinBytes / (1024 * 1024)} MB).");
            }

            await using (var remoteStream = await response.Content.ReadAsStreamAsync(cancellationToken))
            await using (var fileStream = new FileStream(tempFile, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                var buffer = new byte[16384];
                long totalRead = 0;
                int read;
                while ((read = await remoteStream.ReadAsync(buffer, cancellationToken)) > 0)
                {
                    totalRead += read;
                    if (totalRead > MaxSkinBytes)
                    {
                        return (false, $"Skin file exceeds maximum allowed size ({MaxSkinBytes / (1024 * 1024)} MB).");
                    }

                    await fileStream.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                }

                if (totalRead == 0)
                {
                    return (false, "Downloaded file is empty.");
                }
            }

            if (_skinManager.TryInstallCustomSkin(tempFile, normalizedId, out _, out string? error))
            {
                return (true, null);
            }

            return (false, error ?? "Downloaded file failed sprite sheet validation.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return (false, "Skin download cancelled.");
        }
        catch (Exception ex)
        {
            AppLogger.Error($"Marketplace skin install failed for '{normalizedId}'", ex);
            return (false, $"Download failed: {ex.Message}");
        }
        finally
        {
            try
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
            catch
            {
                // Best effort cleanup.
            }
        }
    }

    public bool UninstallSkin(string id) => _skinManager.UninstallCustomSkin(id);

    private static bool IsValidHttpsUrl(string? url) =>
        !string.IsNullOrWhiteSpace(url) &&
        Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
        uri.Scheme == Uri.UriSchemeHttps;

    public void Dispose()
    {
        if (_ownsHttpClient)
        {
            _httpClient.Dispose();
        }
    }
}
