using BlunderKind.Application;
using BlunderKind.Domain;
using Xunit;

namespace BlunderKind.Rules.Tests;

public sealed class AnalysisStudyTests
{
    [Fact]
    public void FromPgn_NestedVariations_RoundTripAndNavigate()
    {
        const string pgn = "1. e4 (1. d4 d5 (1... Nf6)) e5 2. Nf3 *";
        AnalysisStudy imported = AnalysisStudy.FromPgn(ChessGame.FromFen, pgn);
        AnalysisStudy study = AnalysisStudy.FromPgn(ChessGame.FromFen, imported.ToPgn());

        Assert.Equal(new[] { "e4", "d4" }, study.Root.Variations.Select(branch => branch.Notation));
        AnalysisNode alternative = study.Root.Variations[1];
        study.GoTo(alternative);
        Assert.Equal(new[] { "d5", "Nf6" }, study.Current.Variations.Select(branch => branch.Notation));
        AnalysisNode reply = study.Current.Variations[1];
        study.GoTo(reply);
        Assert.Equal('n', study.Current.Position.ReadPieces()[21]);

        study.GoTo(alternative);
        Assert.Same(reply, study.Current.Next);
    }

    [Fact]
    public void ToPgn_BlackToMoveFromFen_PreservesSetupAndNumber()
    {
        const string fen = "4k3/7p/8/8/8/8/P7/4K3 b - - 0 23";
        AnalysisStudy study = new(ChessGame.FromFen, fen);

        Assert.True(study.TryPlay(new ChessMove("h7h6")));
        string pgn = study.ToPgn();
        AnalysisStudy imported = AnalysisStudy.FromPgn(ChessGame.FromFen, pgn);

        Assert.Contains("[SetUp \"1\"]", pgn);
        Assert.Contains("23... h6", pgn);
        Assert.Equal(fen, imported.Root.Position.Fen);
        Assert.Equal(study.Current.Position.Fen, imported.Root.Next!.Position.Fen);
    }

    [Fact]
    public void PreviewLine_FromCustomPosition_DoesNotChangeTheStudy()
    {
        const string fen = "4k3/7p/8/8/8/8/P7/4K3 b - - 0 23";
        AnalysisStudy study = new(ChessGame.FromFen, fen);

        IReadOnlyList<AnalysisNode> preview = study.PreviewLine(["h7h6", "a2a4"]);

        Assert.Equal(new[] { "h6", "a4" }, preview.Select(node => node.Notation));
        Assert.Equal(ChessColor.White, preview[0].Position.SideToMove);
        Assert.Same(study.Root, study.Current);
        Assert.Empty(study.Root.Variations);
        Assert.DoesNotContain("h6", study.ToPgn());
    }

    [Theory]
    [InlineData("1. e5 *")]
    [InlineData("1. e4 (1. d4 *")]
    [InlineData("1. e4 * 1. d4 *")]
    public void FromPgn_InvalidMovetext_ReportsFormatError(string pgn)
        => Assert.Throws<FormatException>(() => AnalysisStudy.FromPgn(ChessGame.FromFen, pgn));

    [Theory]
    [InlineData("8/8/8/8/8/8/8/4K3 w - - 0 1")]
    [InlineData("8/8/8/8/8/8/4k3/4K3 w - - 0 1")]
    public void Constructor_InvalidFen_ReportsFormatError(string fen)
        => Assert.Throws<FormatException>(() => new AnalysisStudy(ChessGame.FromFen, fen));
}
