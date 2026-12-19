using BlunderKind.Application;
using BlunderKind.Domain;
using BlunderKind.Rules;
using Xunit;

namespace BlunderKind.Training.Tests;

public sealed class ForcedMateSearchTests
{
    [Fact]
    public void Solve_MateInTwo_ProvesItIsShortestAndReturnsALegalLine()
    {
        const string Fen = "k7/8/2K5/8/7Q/8/8/8 w - - 0 1";
        ForcedMateSearch solver = new(ChessGame.FromFen);

        MateSearchResult tooShort = solver.Solve(Fen, 1, TestContext.Current.CancellationToken);
        MateSearchResult solution = solver.Solve(Fen, 3, TestContext.Current.CancellationToken);

        Assert.Equal(MateSearchStatus.NoMateWithinLimit, tooShort.Status);
        Assert.Empty(tooShort.Line);
        Assert.Equal(MateSearchStatus.Found, solution.Status);
        Assert.Equal(3, solution.Line.Count);

        LocalChessGame game = new(ChessGame.FromFen(Fen));
        foreach (string move in solution.Line)
            Assert.True(game.TryPlay(new ChessMove(move)));

        Assert.Equal(new ChessOutcome(ChessEndReason.Checkmate, ChessColor.White), game.Outcome);
    }

    [Fact]
    public void Solve_DefenderCanClaimFiftyMoveDraw_RejectsOtherwiseMatingLine()
    {
        ForcedMateSearch solver = new(ChessGame.FromFen);

        MateSearchResult result = solver.Solve("k7/8/2K5/8/7Q/8/8/8 w - - 99 1", 2, TestContext.Current.CancellationToken);

        Assert.Equal(MateSearchStatus.NoMateWithinLimit, result.Status);
    }

    [Fact]
    public void Solve_MateOnTheSeventyFifthMove_CheckmateTakesPrecedence()
    {
        ForcedMateSearch solver = new(ChessGame.FromFen);

        MateSearchResult result = solver.Solve("k7/8/2K5/1Q6/8/8/8/8 w - - 149 1", 1, TestContext.Current.CancellationToken);

        Assert.Equal(MateSearchStatus.Found, result.Status);
        Assert.Equal("b5b7", Assert.Single(result.Line));
    }

    [Fact]
    public void Solve_SideWaitingToMoveIsInCheck_RejectsThePosition()
    {
        ForcedMateSearch solver = new(ChessGame.FromFen);

        Assert.Throws<FormatException>(() => solver.Solve("k7/8/2K5/Q7/8/8/8/8 w - - 0 1", 2, TestContext.Current.CancellationToken));
    }

    [Fact]
    public void Solve_CancelledRequest_StopsTheSearch()
    {
        ForcedMateSearch solver = new(ChessGame.FromFen);
        using CancellationTokenSource search = new();
        search.Cancel();

        Assert.Throws<OperationCanceledException>(() => solver.Solve(AnalysisStudy.InitialFen, 3, search.Token));
    }
}
