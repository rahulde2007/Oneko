using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using Oneko.Windows.Marketplace;
using Oneko.Windows.Models;
using Oneko.Windows.Skins;
using Oneko.Windows.Updates;
using Xunit;

namespace Oneko.Windows.Tests;

public class MarketplaceAndUpdateTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _bundledDir;
    private readonly string _customDir;

    public MarketplaceAndUpdateTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"OnekoMktTests-{Guid.NewGuid():N}");
        _bundledDir = Path.Combine(_tempDir, "bundled");
        _customDir = Path.Combine(_tempDir, "custom");
        Directory.CreateDirectory(_bundledDir);
        Directory.CreateDirectory(_customDir);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, recursive: true);
        }
        catch
        {
            // Ignore cleanup errors.
        }
    }

    [Fact]
    public void ParseAndValidateManifest_ValidatesRepoManifest()
    {
        string repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        string manifestPath = Path.Combine(repoRoot, "marketplace", "manifest.json");
        Assert.True(File.Exists(manifestPath), $"Missing {manifestPath}");

        string json = File.ReadAllText(manifestPath);
        var (isValid, items, error) = MarketplaceService.ParseAndValidateManifest(json);

        Assert.True(isValid, error);
        Assert.Equal(6, items.Count);
        Assert.DoesNotContain(items, i => i.Id is "ginger" or "midnight");
        Assert.DoesNotContain("ginger", SkinManager.BundledSkinOrder);
        Assert.DoesNotContain("midnight", SkinManager.BundledSkinOrder);
        Assert.Equal(new[] { "classic", "dog", "tora", "maia", "vaporwave", "tabby-goldtail" }, SkinManager.BundledSkinOrder);

        foreach (var item in items)
        {
            string expectedFile = Path.Combine(repoRoot, "src", "Oneko.Web", "assets", "sprites", $"oneko-{item.Id}.gif");
            Assert.True(File.Exists(expectedFile), $"Missing sprite file for manifest entry '{item.Id}': {expectedFile}");
            Assert.True(SkinManager.ValidateSpriteSheet(expectedFile, out string gifErr), gifErr);
        }

        Assert.False(File.Exists(Path.Combine(repoRoot, "src", "Oneko.Web", "assets", "sprites", "oneko-ginger.gif")));
        Assert.False(File.Exists(Path.Combine(repoRoot, "src", "Oneko.Web", "assets", "sprites", "oneko-midnight.gif")));
        Assert.False(File.Exists(Path.Combine(repoRoot, "src", "Oneko.Windows", "Resources", "Sprites", "oneko-ginger.gif")));
        Assert.False(File.Exists(Path.Combine(repoRoot, "src", "Oneko.Windows", "Resources", "Sprites", "oneko-midnight.gif")));
    }

    [Fact]
    public void ParseAndValidateManifest_RejectsDuplicatesAndInsecureUrls()
    {
        string dupJson = """
        {
          "version": 1,
          "sprites": [
            { "id": "cat1", "name": "Cat 1", "bundled": false, "url": "https://example.com/a.gif" },
            { "id": "cat1", "name": "Cat 1 Dup", "bundled": false, "url": "https://example.com/b.gif" }
          ]
        }
        """;
        var (dupValid, _, dupErr) = MarketplaceService.ParseAndValidateManifest(dupJson);
        Assert.False(dupValid);
        Assert.Contains("duplicate", dupErr!, StringComparison.OrdinalIgnoreCase);

        string httpJson = """
        {
          "version": 1,
          "sprites": [
            { "id": "cat1", "name": "Cat 1", "bundled": false, "url": "http://example.com/a.gif" }
          ]
        }
        """;
        var (httpValid, _, httpErr) = MarketplaceService.ParseAndValidateManifest(httpJson);
        Assert.False(httpValid);
        Assert.Contains("HTTPS", httpErr!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task MarketplaceService_InstallsValidGif_AndRejectsInvalidOrOversized()
    {
        string repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        string classicGif = Path.Combine(repoRoot, "src", "Oneko.Web", "assets", "oneko.gif");
        byte[] validGifBytes = await File.ReadAllBytesAsync(classicGif);

        var handler = new StubHttpMessageHandler(req =>
        {
            return req.RequestUri!.AbsolutePath switch
            {
                "/valid.gif" => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(validGifBytes) },
                "/corrupt.gif" => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(Encoding.UTF8.GetBytes("not-a-gif")) },
                "/huge.gif" => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(new byte[MarketplaceService.MaxSkinBytes + 10]) },
                _ => new HttpResponseMessage(HttpStatusCode.NotFound)
            };
        });

        using var http = new HttpClient(handler);
        var skinMgr = new SkinManager(_bundledDir, _customDir);
        skinMgr.Refresh();

        using var service = new MarketplaceService(skinMgr, http, "https://example.com/manifest.json");

        var (ok, err) = await service.InstallSkinAsync(new MarketplaceSkinItem
        {
            Id = "my-custom",
            Name = "My Custom",
            Url = "https://example.com/valid.gif"
        });
        Assert.True(ok, err);
        Assert.True(skinMgr.IsInstalled("my-custom"));

        var (corruptOk, _) = await service.InstallSkinAsync(new MarketplaceSkinItem
        {
            Id = "bad-gif",
            Name = "Bad",
            Url = "https://example.com/corrupt.gif"
        });
        Assert.False(corruptOk);

        var (hugeOk, hugeErr) = await service.InstallSkinAsync(new MarketplaceSkinItem
        {
            Id = "huge-gif",
            Name = "Huge",
            Url = "https://example.com/huge.gif"
        });
        Assert.False(hugeOk);
        Assert.Contains("maximum allowed size", hugeErr!, StringComparison.OrdinalIgnoreCase);

        var (notFoundOk, _) = await service.InstallSkinAsync(new MarketplaceSkinItem
        {
            Id = "missing",
            Name = "Missing",
            Url = "https://example.com/missing.gif"
        });
        Assert.False(notFoundOk);

        // Cancellation test
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var (cancelOk, cancelErr) = await service.InstallSkinAsync(new MarketplaceSkinItem
        {
            Id = "cancelled",
            Name = "Cancelled",
            Url = "https://example.com/valid.gif"
        }, cts.Token);
        Assert.False(cancelOk);
        Assert.Contains("cancelled", cancelErr!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void UpdateService_SemVerPrecedence_AlphaBetaRcStableAndBuildMetadata()
    {
        Assert.True(UpdateService.IsNewerVersion("1.0.0-beta.1", "1.0.0-alpha.9"));
        Assert.True(UpdateService.IsNewerVersion("1.0.0-rc.1", "1.0.0-beta.99"));
        Assert.True(UpdateService.IsNewerVersion("1.0.0", "1.0.0-rc.2"));
        Assert.False(UpdateService.IsNewerVersion("1.0.0+build.42", "1.0.0+build.1"));
        Assert.True(UpdateService.IsNewerVersion("1.0.1+build.1", "1.0.0+build.999"));
    }

    [Fact]
    public async Task UpdateService_DownloadFailure_CleansPartFilesAndPreservesExistingFile()
    {
        string downloadsDir = Path.Combine(_tempDir, "downloads");
        Directory.CreateDirectory(downloadsDir);
        string uniqueName = $"oneko-test-preserve-{Guid.NewGuid():N}.zip";
        string targetPath = Path.Combine(downloadsDir, uniqueName);
        await File.WriteAllTextAsync(targetPath, "existing-release-content");

        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));
        using var http = new HttpClient(handler);
        using var svc = new UpdateService(http);

        var (ok, _, _, err) = await svc.DownloadReleaseAssetAsync(
            "https://example.com/Oneko.zip",
            uniqueName,
            CancellationToken.None,
            downloadsDir);
        Assert.False(ok);
        Assert.NotNull(err);
        Assert.Equal("existing-release-content", await File.ReadAllTextAsync(targetPath));
        Assert.Empty(Directory.GetFiles(downloadsDir, $"{uniqueName}.*.part"));
    }

    [Fact]
    public void UpdateService_SemVerComparisons_HandlePrereleasesAndMalformedTags()
    {
        Assert.True(UpdateService.IsNewerVersion("1.2.0", "1.0.0"));
        Assert.True(UpdateService.IsNewerVersion("v1.0.1", "1.0.0"));
        Assert.True(UpdateService.IsNewerVersion("1.0.0", "1.0.0-alpha"));
        Assert.False(UpdateService.IsNewerVersion("1.0.0-alpha", "1.0.0"));
        Assert.True(UpdateService.IsNewerVersion("1.0.0-beta.10", "1.0.0-beta.2"));
        Assert.False(UpdateService.IsNewerVersion("not-a-version", "1.0.0"));
        Assert.False(UpdateService.TryParseSemVer("invalid", out _));
    }

    [Fact]
    public async Task UpdateService_CheckForUpdates_HandlesErrorsAndDrafts()
    {
        var handler = new StubHttpMessageHandler(req =>
        {
            if (req.RequestUri!.AbsolutePath == "/draft")
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("""{"tag_name":"v9.9.9","draft":true}""", Encoding.UTF8, "application/json")
                };
            }

            if (req.RequestUri.AbsolutePath == "/error")
            {
                return new HttpResponseMessage(HttpStatusCode.InternalServerError);
            }

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"tag_name":"v9.9.9","body":"Notes","html_url":"https://github.com/rahulde2007/Oneko/releases/tag/v9.9.9","assets":[{"name":"Oneko-win-x64.zip","browser_download_url":"https://github.com/rahulde2007/Oneko/releases/download/v9.9.9/Oneko-win-x64.zip"}]}""", Encoding.UTF8, "application/json")
            };
        });

        using var http = new HttpClient(handler);
        using var draftSvc = new UpdateService(http, "https://api.github.com/draft");
        var draftRes = await draftSvc.CheckForUpdatesAsync();
        Assert.False(draftRes.UpdateAvailable);
        Assert.NotNull(draftRes.ErrorMessage);

        using var errSvc = new UpdateService(http, "https://api.github.com/error");
        var errRes = await errSvc.CheckForUpdatesAsync();
        Assert.False(errRes.UpdateAvailable);
        Assert.Contains("500", errRes.ErrorMessage!);

        using var okSvc = new UpdateService(http, "https://api.github.com/latest");
        var okRes = await okSvc.CheckForUpdatesAsync();
        Assert.True(okRes.UpdateAvailable);
        Assert.Equal("9.9.9", okRes.LatestVersion);
        Assert.Equal("Oneko-win-x64.zip", okRes.DownloadAssetName);
    }

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

        public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        {
            _responder = responder;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(_responder(request));
        }
    }
}
