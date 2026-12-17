using BlunderKind.Domain;
using BlunderKind.Rules;
using Xunit;

namespace BlunderKind.Training.Tests;

public sealed class MistakePracticeTests
{
    [Fact]
    public void TrySubmit_IllegalThenLegalMove_KeepsTheFirstLegalAttempt()
    {
        IChessGame board = new ChessGame();
        MistakePractice practice = new(board, new ChessMove("e2e4"));
        ChessPosition before = practice.Position;

        Assert.False(practice.TrySubmit(new ChessMove("e2e5")));
        Assert.Equal(before, practice.Position);
        Assert.Null(practice.Attempt);
        Assert.True(practice.TrySubmit(new ChessMove("d2d4")));
        Assert.False(practice.TrySubmit(new ChessMove("e7e5")));

        Assert.Equal("d4", practice.AttemptNotation);
        Assert.False(practice.MatchesRecommendation);
        Assert.Equal(ChessColor.Black, practice.Position.SideToMove);
    }

    [Theory]
    [InlineData("a7a8n", true)]
    [InlineData("a7a8q", false)]
    public void TrySubmit_Promotion_ComparesTheChosenPiece(string move, bool matches)
    {
        IChessGame board = ChessGame.FromFen("4k3/P7/8/8/8/8/8/4K3 w - - 0 1");
        MistakePractice practice = new(board, new ChessMove("a7a8n"));

        Assert.False(practice.TrySubmit(new ChessMove("a7a8")));
        Assert.True(practice.TrySubmit(new ChessMove(move)));

        Assert.Equal(matches, practice.MatchesRecommendation);
        Assert.Equal(char.ToUpperInvariant(move[^1]), practice.Position.ReadPieces()[0]);
    }
}
