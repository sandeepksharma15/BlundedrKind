using BlunderKind.Application;
using BlunderKind.Domain;
using BlunderKind.Rules;
using Xunit;

namespace BlunderKind.Intelligence.Tests;

public sealed class GameReviewerTests
{
    [Fact]
    public async Task ReviewAsync_ForcedMateAllowed_ProvidesThePlayedAndBetterBoards()
    {
        ChessGameSave game = new(Guid.NewGuid(), DateTimeOffset.UtcNow,
            new(ChessTimeControl.Untimed, false, Rules: PlayRules.Unassisted),
            ["f2f3", "e7e5", "g2g4", "d8h4"], null, new(ChessEndReason.Checkmate, ChessColor.Black), false);
        Task<IReadOnlyList<ComputerMoveCandidate?>> Analyze(string[] moves, int count,
            IProgress<(int Done, int Total)> progress, CancellationToken cancellationToken)
        {
            Assert.Equal(game.Moves, moves);
            Assert.Equal(4, count);
            return Task.FromResult<IReadOnlyList<ComputerMoveCandidate?>>(
                [new("f2f3", 10, null), new("e7e5", 30, null), new("e2e4", -40, null), new("d8h4", 0, 1)]);
        }

        GameReview result = await GameReviewer.ReviewAsync(game, () => new ChessGame(),
            ChessGame.FromFen, Analyze, new Progress<(int Done, int Total)>(), TestContext.Current.CancellationToken);

        ReviewMistake mistake = Assert.Single(result.Mistakes);
        Assert.Equal(3, mistake.Ply);
        Assert.Equal("Allowed forced mate", mistake.Reason);
        Assert.Equal("g4", mistake.PlayedNotation);
        Assert.Equal("e4", mistake.BetterNotation);
        Assert.Equal(ChessColor.White, mistake.Before.SideToMove);
        Assert.Equal(ChessColor.Black, mistake.BetterPosition.SideToMove);
        Assert.NotEqual(mistake.PlayedPosition.Fen, mistake.BetterPosition.Fen);
    }

    [Fact]
    public async Task ReviewAsync_CustomBlackStart_ReplaysMovesFromTheStoredPosition()
    {
        const string Fen = "7k/8/8/8/8/8/1P6/K7 b - - 0 23";
        GameSettings settings = new(ChessTimeControl.Untimed, false) { StartingFen = Fen };
        ChessGameSave game = new(Guid.NewGuid(), DateTimeOffset.UtcNow, settings,
            ["h8g7", "b2b4"], null, new(ChessEndReason.DrawAgreement), false);

        static Task<IReadOnlyList<ComputerMoveCandidate?>> Analyze(string[] moves, int count,
            IProgress<(int Done, int Total)> progress, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<ComputerMoveCandidate?>>(
                [new("h8g7", 0, null), new("b2b4", 0, null), new("g7f6", 0, null)]);

        GameReview result = await GameReviewer.ReviewAsync(game, () => new ChessGame(),
            ChessGame.FromFen, Analyze, new Progress<(int Done, int Total)>(), TestContext.Current.CancellationToken);

        Assert.True(result.Matches(game));
        Assert.False(result.Matches(game with { Settings = settings with { StartingFen = AnalysisStudy.InitialFen } }));
        Assert.Equal(ChessColor.Black, result.Positions[0].SideToMove);
        Assert.Equal(23, result.Positions[0].FullmoveNumber);
        Assert.Equal(24, result.Positions[1].FullmoveNumber);
        Assert.Equal(["Kg7", "b4"], result.Notation);
    }
}
