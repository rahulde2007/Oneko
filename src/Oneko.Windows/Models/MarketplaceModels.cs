using System.Text.Json.Serialization;

namespace Oneko.Windows.Models;

public sealed class MarketplaceManifest
{
    [JsonPropertyName("version")]
    public int Version { get; set; } = 1;

    [JsonPropertyName("sprites")]
    public List<MarketplaceSkinItem> Sprites { get; set; } = new();
}

public sealed class MarketplaceSkinItem
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("author")]
    public string Author { get; set; } = string.Empty;

    [JsonPropertyName("bundled")]
    public bool Bundled { get; set; }

    [JsonPropertyName("url")]
    public string? Url { get; set; }

    [JsonPropertyName("previewUrl")]
    public string? PreviewUrl { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }
}
