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

        IReadOnlyList<ReviewMistake> result = await GameReviewer.ReviewAsync(game, () => new ChessGame(),
            ChessGame.FromFen, Analyze, new Progress<(int Done, int Total)>(), TestContext.Current.CancellationToken);

        ReviewMistake mistake = Assert.Single(result);
        Assert.Equal(3, mistake.Ply);
        Assert.Equal("Allowed forced mate", mistake.Reason);
        Assert.Equal("g4", mistake.PlayedNotation);
        Assert.Equal("e4", mistake.BetterNotation);
        Assert.Equal(ChessColor.White, mistake.Before.SideToMove);
        Assert.Equal(ChessColor.Black, mistake.BetterPosition.SideToMove);
        Assert.NotEqual(mistake.PlayedPosition.Fen, mistake.BetterPosition.Fen);
    }
}
