using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Oneko.Windows.Services;

namespace Oneko.Windows.Updates;

public sealed record UpdateCheckResult(
    bool UpdateAvailable,
    string CurrentVersion,
    string LatestVersion,
    string ReleaseNotes,
    string ReleasePageUrl,
    string? DownloadAssetUrl,
    string? DownloadAssetName,
    string? ErrorMessage = null);

/// <summary>
/// Checks GitHub Releases for newer versions and downloads release packages safely without auto-executing.
/// </summary>
public sealed partial class UpdateService : IDisposable
{
    public const long MaxAssetBytes = 200L * 1024 * 1024; // 200 MB
    private const string DefaultReleaseApiUrl = "https://api.github.com/repos/rahulde2007/Oneko/releases/latest";
    private const string FallbackReleasesPage = "https://github.com/rahulde2007/Oneko/releases";

    private readonly HttpClient _httpClient;
    private readonly bool _ownsHttpClient;
    private readonly string _releaseApiUrl;

    [GeneratedRegex(@"^v?(?<major>\d+)\.(?<minor>\d+)(?:\.(?<patch>\d+))?(?:-(?<pre>[0-9A-Za-z.-]+))?(?:\+[0-9A-Za-z.-]+)?$", RegexOptions.CultureInvariant)]
    private static partial Regex SemVerRegex();

    public UpdateService(HttpClient? httpClient = null, string? releaseApiUrl = null)
    {
        _ownsHttpClient = httpClient is null;
        _httpClient = httpClient ?? new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        if (!_httpClient.DefaultRequestHeaders.UserAgent.Any())
        {
            _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Oneko-Windows/1.0");
        }
        if (!_httpClient.DefaultRequestHeaders.Accept.Any())
        {
            _httpClient.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        }

        _releaseApiUrl = releaseApiUrl ?? DefaultReleaseApiUrl;
    }

    public static string CurrentVersion
    {
        get
        {
            var ver = Assembly.GetExecutingAssembly().GetName().Version;
            return ver is null ? "1.0.0" : $"{ver.Major}.{ver.Minor}.{Math.Max(0, ver.Build)}";
        }
    }

    public async Task<UpdateCheckResult> CheckForUpdatesAsync(CancellationToken cancellationToken = default)
    {
        string current = CurrentVersion;
        try
        {
            using var response = await _httpClient.GetAsync(_releaseApiUrl, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new UpdateCheckResult(
                    false,
                    current,
                    current,
                    string.Empty,
                    FallbackReleasesPage,
                    null,
                    null,
                    $"GitHub Releases returned HTTP {(int)response.StatusCode}.");
            }

            string json = await response.Content.ReadAsStringAsync(cancellationToken);
            GitHubReleaseDto? release;
            try
            {
                release = JsonSerializer.Deserialize<GitHubReleaseDto>(json);
            }
            catch (JsonException ex)
            {
                return new UpdateCheckResult(false, current, current, string.Empty, FallbackReleasesPage, null, null, $"Invalid release JSON: {ex.Message}");
            }

            if (release is null || release.Draft || string.IsNullOrWhiteSpace(release.TagName))
            {
                return new UpdateCheckResult(false, current, current, string.Empty, FallbackReleasesPage, null, null, "Invalid release payload.");
            }

            if (!TryParseSemVer(release.TagName.Trim(), out var parsedRemote))
            {
                return new UpdateCheckResult(false, current, current, string.Empty, FallbackReleasesPage, null, null, $"Unrecognized release tag '{release.TagName}'.");
            }

            string latest = release.TagName.Trim().TrimStart('v', 'V');
            bool newer = IsNewerVersion(latest, current);

            var asset = release.Assets?.FirstOrDefault(a =>
                !string.IsNullOrWhiteSpace(a.Name) &&
                !string.IsNullOrWhiteSpace(a.BrowserDownloadUrl) &&
                Uri.TryCreate(a.BrowserDownloadUrl, UriKind.Absolute, out var assetUri) &&
                assetUri.Scheme == Uri.UriSchemeHttps &&
                (a.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) ||
                 a.Name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)));

            string releaseUrl = Uri.TryCreate(release.HtmlUrl, UriKind.Absolute, out var htmlUri) && htmlUri.Scheme == Uri.UriSchemeHttps
                ? htmlUri.ToString()
                : FallbackReleasesPage;

            _ = parsedRemote;
            return new UpdateCheckResult(
                newer,
                current,
                latest,
                release.Body ?? string.Empty,
                releaseUrl,
                asset?.BrowserDownloadUrl,
                asset?.Name);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return new UpdateCheckResult(false, current, current, string.Empty, FallbackReleasesPage, null, null, "Update check cancelled.");
        }
        catch (TaskCanceledException)
        {
            return new UpdateCheckResult(false, current, current, string.Empty, FallbackReleasesPage, null, null, "Update check timed out.");
        }
        catch (Exception ex)
        {
            AppLogger.Error("Update check failed", ex);
            return new UpdateCheckResult(false, current, current, string.Empty, FallbackReleasesPage, null, null, ex.Message);
        }
    }

    public async Task<(bool Success, string? SavedPath, string? Sha256, string? Error)> DownloadReleaseAssetAsync(
        string downloadUrl,
        string fileName,
        CancellationToken cancellationToken = default,
        string? downloadsDirectory = null)
    {
        if (!Uri.TryCreate(downloadUrl, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
        {
            return (false, null, null, "Release download URL must use HTTPS.");
        }

        string safeName = SanitizeFileName(fileName);
        string downloadsDir = downloadsDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Downloads");
        Directory.CreateDirectory(downloadsDir);

        string targetPath = Path.Combine(downloadsDir, safeName);
        string partPath = Path.Combine(downloadsDir, $"{safeName}.{Guid.NewGuid():N}.part");

        try
        {
            using var response = await _httpClient.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return (false, null, null, $"Download failed with HTTP {(int)response.StatusCode}.");
            }

            if (response.Content.Headers.ContentLength is > MaxAssetBytes)
            {
                return (false, null, null, "Release asset exceeds maximum allowed size.");
            }

            using var sha256 = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            long totalRead = 0;

            await using (var remoteStream = await response.Content.ReadAsStreamAsync(cancellationToken))
            await using (var fileStream = new FileStream(partPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                var buffer = new byte[32768];
                int read;
                while ((read = await remoteStream.ReadAsync(buffer, cancellationToken)) > 0)
                {
                    totalRead += read;
                    if (totalRead > MaxAssetBytes)
                    {
                        return (false, null, null, "Release asset exceeds maximum allowed size.");
                    }

                    sha256.AppendData(buffer, 0, read);
                    await fileStream.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                }
            }

            if (totalRead < 1024)
            {
                return (false, null, null, "Downloaded release file is unexpectedly small.");
            }

            File.Move(partPath, targetPath, overwrite: true);
            string hash = Convert.ToHexString(sha256.GetHashAndReset()).ToLowerInvariant();
            return (true, targetPath, hash, null);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return (false, null, null, "Release download cancelled.");
        }
        catch (TaskCanceledException)
        {
            return (false, null, null, "Release download timed out.");
        }
        catch (Exception ex)
        {
            AppLogger.Error("Release asset download failed", ex);
            return (false, null, null, ex.Message);
        }
        finally
        {
            try
            {
                if (File.Exists(partPath)) File.Delete(partPath);
            }
            catch
            {
                // Best effort cleanup of partial download.
            }
        }
    }

    public static void OpenReleasePage(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            return;
        }

        Process.Start(new ProcessStartInfo(uri.ToString()) { UseShellExecute = true });
    }

    public static bool IsNewerVersion(string remote, string local)
    {
        if (!TryParseSemVer(remote, out var r) || !TryParseSemVer(local, out var l))
        {
            return false;
        }

        if (r.Major != l.Major) return r.Major > l.Major;
        if (r.Minor != l.Minor) return r.Minor > l.Minor;
        if (r.Patch != l.Patch) return r.Patch > l.Patch;

        // Stable release > prerelease of same major.minor.patch
        if (string.IsNullOrEmpty(r.Prerelease) && !string.IsNullOrEmpty(l.Prerelease)) return true;
        if (!string.IsNullOrEmpty(r.Prerelease) && string.IsNullOrEmpty(l.Prerelease)) return false;
        if (string.IsNullOrEmpty(r.Prerelease) && string.IsNullOrEmpty(l.Prerelease)) return false;

        return ComparePrerelease(r.Prerelease!, l.Prerelease!) > 0;
    }

    public static bool TryParseSemVer(string? raw, out (int Major, int Minor, int Patch, string? Prerelease) version)
    {
        version = default;
        if (string.IsNullOrWhiteSpace(raw)) return false;

        var match = SemVerRegex().Match(raw.Trim());
        if (!match.Success) return false;

        if (!int.TryParse(match.Groups["major"].Value, out int major) ||
            !int.TryParse(match.Groups["minor"].Value, out int minor))
        {
            return false;
        }

        int patch = 0;
        if (match.Groups["patch"].Success && !int.TryParse(match.Groups["patch"].Value, out patch))
        {
            return false;
        }

        string? pre = match.Groups["pre"].Success ? match.Groups["pre"].Value : null;
        version = (major, minor, patch, pre);
        return true;
    }

    private static int ComparePrerelease(string left, string right)
    {
        var lParts = left.Split('.');
        var rParts = right.Split('.');
        int count = Math.Max(lParts.Length, rParts.Length);

        for (int i = 0; i < count; i++)
        {
            if (i >= lParts.Length) return -1;
            if (i >= rParts.Length) return 1;

            bool lNum = int.TryParse(lParts[i], out int li);
            bool rNum = int.TryParse(rParts[i], out int ri);

            if (lNum && rNum)
            {
                if (li != ri) return li.CompareTo(ri);
            }
            else if (lNum != rNum)
            {
                return lNum ? -1 : 1; // Numeric identifiers always have lower precedence than non-numeric.
            }
            else
            {
                int cmp = string.Compare(lParts[i], rParts[i], StringComparison.OrdinalIgnoreCase);
                if (cmp != 0) return cmp;
            }
        }

        return 0;
    }

    private static string SanitizeFileName(string fileName)
    {
        string name = Path.GetFileName(fileName ?? string.Empty).Trim();
        var invalid = Path.GetInvalidFileNameChars();
        string cleaned = new string(name.Where(c => !invalid.Contains(c)).ToArray());
        return string.IsNullOrWhiteSpace(cleaned) ? "Oneko-Release.zip" : cleaned;
    }

    public void Dispose()
    {
        if (_ownsHttpClient)
        {
            _httpClient.Dispose();
        }
    }

    private sealed class GitHubReleaseDto
    {
        [JsonPropertyName("tag_name")]
        public string TagName { get; set; } = string.Empty;

        [JsonPropertyName("draft")]
        public bool Draft { get; set; }

        [JsonPropertyName("body")]
        public string? Body { get; set; }

        [JsonPropertyName("html_url")]
        public string? HtmlUrl { get; set; }

        [JsonPropertyName("assets")]
        public List<GitHubAssetDto>? Assets { get; set; }
    }

    private sealed class GitHubAssetDto
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("browser_download_url")]
        public string BrowserDownloadUrl { get; set; } = string.Empty;
    }
}
