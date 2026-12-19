using System.Globalization;
using System.Resources;
using Avalonia.Markup.Xaml;
using BlunderKind.Application;
using BlunderKind.Domain;

namespace BlunderKind.UI;

internal static class UiText
{
    private static readonly ResourceManager _resources = new("BlunderKind.UI.Resources.UiText", typeof(UiText).Assembly);

    public static string Translate(string key)
        => _resources.GetString(key) ?? throw new MissingManifestResourceException($"No UI text is defined for {key}.");

    public static string Translate(string key, params object[] arguments)
        => string.Format(CultureInfo.CurrentCulture, Translate(key), arguments);

    public static string ColorName(ChessColor color) => Translate(color == ChessColor.White ? "White" : "Black");

    public static string SideName(ChessColor color) => Translate(color == ChessColor.White ? "WhiteSide" : "BlackSide");

    public static string DescribeOdds(MaterialOdds odds)
        => Translate("OddsDescription", SideName(odds.GivingSide), Translate(odds.Piece.ToString()));
}

public sealed class LocalizedExtension(string key) : MarkupExtension
{
    public override object ProvideValue(IServiceProvider serviceProvider) => UiText.Translate(key);
}
