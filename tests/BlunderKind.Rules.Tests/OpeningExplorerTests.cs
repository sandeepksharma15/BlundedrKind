using BlunderKind.Application;
using BlunderKind.Domain;
using BlunderKind.Rules;
using Xunit;

namespace BlunderKind.Rules.Tests;

public sealed class OpeningExplorerTests
{
    [Fact]
    public void Find_InitialPosition_GroupsOpeningLinesByLegalMove()
    {
        OpeningExplorer explorer = new(() => new ChessGame(), OpeningPosition.All);
        AnalysisStudy study = new(ChessGame.LoadPosition);

        OpeningExplorerPosition entry = Assert.IsType<OpeningExplorerPosition>(explorer.Find(study.Current.Position));
        Assert.Equal(["d4", "e4"], entry.Continuations.Select(move => move.Notation));
        Assert.Equal(2, entry.Continuations[0].Openings.Count);
        Assert.Equal(6, entry.Continuations[1].Openings.Count);
        Assert.All(entry.Continuations, move => Assert.Contains(move.Move, study.LegalMoves));
        Assert.Empty(study.Root.Variations);
    }

    [Fact]
    public void Find_TransposedPositionWithDifferentMoveClock_FindsTheSameContinuation()
    {
        OpeningExplorer explorer = new(() => new ChessGame(), OpeningPosition.All);
        AnalysisStudy study = new(ChessGame.LoadPosition);
        foreach (string move in new[] { "g1f3", "g8f6", "d2d4", "d7d5" })
            Assert.True(study.TryPlay(new ChessMove(move)));

        OpeningExplorerPosition entry = Assert.IsType<OpeningExplorerPosition>(explorer.Find(study.Current.Position));
        OpeningContinuation continuation = Assert.Single(entry.Continuations);
        Assert.Equal("Bf4", continuation.Notation);
        Assert.Equal("london", Assert.Single(continuation.Openings).Id);

        Assert.True(study.TryPlay(continuation.Move));
        OpeningExplorerPosition end = Assert.IsType<OpeningExplorerPosition>(explorer.Find(study.Current.Position));
        Assert.Equal("london", Assert.Single(end.Openings).Id);
        Assert.Empty(end.Continuations);
        Assert.Contains("Bf4", study.ToPgn());
    }

    [Fact]
    public void Find_DifferentCastlingRightsOrAnUnlistedPosition_ReturnsNoMatch()
    {
        OpeningExplorer explorer = new(() => new ChessGame(), OpeningPosition.All);
        IChessGame withoutCastling = ChessGame.LoadPosition(AnalysisStudy.InitialFen.Replace("KQkq", "-", StringComparison.Ordinal));
        IChessGame chess960 = ChessGame.LoadPosition(Chess960Start.CreateFen(518));
        ChessGame outsideCatalog = new();
        Assert.True(outsideCatalog.TryPlay(new ChessMove("a2a3")));

        Assert.Null(explorer.Find(withoutCastling.Position));
        Assert.Null(explorer.Find(chess960.Position));
        Assert.Null(explorer.Find(outsideCatalog.Position));
    }

    [Fact]
    public void HasOpeningLineFor_RequiresStandardStartAndMoveForThatColor()
    {
        AnalysisStudy study = new(ChessGame.LoadPosition);
        Assert.False(study.HasOpeningLineFor(ChessColor.White));
        Assert.True(study.TryPlay(new ChessMove("e2e4")));
        Assert.True(study.HasOpeningLineFor(ChessColor.White));
        Assert.False(study.HasOpeningLineFor(ChessColor.Black));
        Assert.True(study.TryPlay(new ChessMove("e7e6")));
        study.GoTo(study.Root);
        Assert.True(study.HasOpeningLineFor(ChessColor.Black));

        AnalysisStudy custom = new(ChessGame.LoadPosition, "4k3/8/8/8/8/8/8/R3K3 w - - 0 1");
        Assert.True(custom.TryPlay(new ChessMove("a1a2")));
        Assert.False(custom.HasOpeningLineFor(ChessColor.White));
    }
}
