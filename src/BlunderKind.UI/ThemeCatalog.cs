using System.Text.Json;
using System.Text.Json.Serialization;
using Avalonia.Platform;
using BlunderKind.Application;

namespace BlunderKind.UI;

internal sealed record ThemeCatalog(ThemeDefaults Defaults, BoardTheme[] Boards, PieceTheme[] PieceSets)
{
    public static ThemeCatalog Load()
    {
        using Stream stream = AssetLoader.Open(ArtworkUri("Themes/catalog.json"));
        return JsonSerializer.Deserialize(stream, ThemeCatalogJsonContext.Default.ThemeCatalog)
            ?? throw new InvalidDataException("The theme catalog is empty.");
    }

    public static Uri ArtworkUri(string path) => new($"avares://BlunderKind.UI/Assets/{path}");

    public BoardTheme Board(AppearanceSettings? appearance) => Boards.FirstOrDefault(board => board.Id == appearance?.BoardId)
        ?? Boards.First(board => board.Id == Defaults.Board);

    public PieceTheme Pieces(AppearanceSettings? appearance) => PieceSets.FirstOrDefault(pieces => pieces.Id == appearance?.PieceSetId)
        ?? PieceSets.First(pieces => pieces.Id == Defaults.PieceSet);
}

internal sealed record ThemeDefaults(string Board, string PieceSet);
internal sealed record BoardTheme(string Id, string Name, string Light, string Dark)
{
    public override string ToString() => Name;
}

internal sealed record PieceTheme(string Id, string Name, string Directory, string FilePattern)
{
    public string Artwork(string color, string piece) => $"{Directory}/{FilePattern
        .Replace("{color}", color, StringComparison.Ordinal).Replace("{piece}", piece, StringComparison.Ordinal)}";

    public override string ToString() => Name;
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(ThemeCatalog))]
internal sealed partial class ThemeCatalogJsonContext : JsonSerializerContext
{
}