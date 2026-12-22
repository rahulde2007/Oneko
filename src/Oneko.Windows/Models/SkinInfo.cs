namespace Oneko.Windows.Models;

public sealed class SkinInfo
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string FilePath { get; init; }
    public bool IsBundled { get; init; }
    public bool IsCustom { get; init; }
    public string Author { get; init; } = "Oneko";
}
