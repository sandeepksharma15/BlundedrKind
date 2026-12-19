using BlunderKind.Domain;
using BlunderKind.Rules;
using Xunit;

namespace BlunderKind.Training.Tests;

public sealed class FenMateChallengeTests
{
    [Theory]
    [InlineData("c1c8")]
    [InlineData("e2e8")]
    public void Create_AlternateMateWithADifferentPiece_AcceptsBothSolutions(string move)
    {
        const string Fen = "7k/8/6K1/8/8/8/4Q3/2R5 w - - 0 1";
        ChessLesson challenge = FenMateChallenge.Create(Fen, ChessGame.FromFen, TestContext.Current.CancellationToken);
        ChessLessonSession session = new(challenge, ChessGame.FromFen);

        Assert.False(session.TryMove(new ChessMove("c1c2")));
        Assert.Equal(Fen, session.Position?.Fen);
        Assert.True(session.TryMove(new ChessMove(move)));
        Assert.Equal(ChessEndReason.Checkmate, ChessGame.FromFen(session.Position!.Fen).BoardOutcome?.Reason);
    }

    [Fact]
    public void Create_BlackToMove_RevealsTheMatingPosition()
    {
        const string Fen = "8/8/8/6q1/8/5k2/8/7K b - - 0 1";
        ChessLesson challenge = FenMateChallenge.Create(Fen, ChessGame.FromFen, TestContext.Current.CancellationToken);
        ChessLessonSession session = new(challenge, ChessGame.FromFen);

        ImportedMateExercise exercise = Assert.IsType<ImportedMateExercise>(session.Exercise);
        Assert.Equal(ChessColor.Black, session.Position?.SideToMove);
        Assert.Equal(ChessColor.Black, exercise.SideToMove);
        Assert.Equal("Qg2#", exercise.Notation);
        session.Reveal();

        Assert.True(session.Answered);
        Assert.Equal(ChessColor.Black, ChessGame.FromFen(session.Position!.Fen).BoardOutcome?.Winner);
    }

    [Theory]
    [InlineData("not a FEN", "six valid fields")]
    [InlineData("k7/8/2K5/8/7Q/8/8/8 w - - 0 1", "no mate in one")]
    [InlineData("k7/2Q5/2K5/8/8/8/8/8 b - - 0 1", "already over")]
    public void Create_InvalidOrUnsolvablePosition_ExplainsTheProblem(string fen, string message)
    {
        FormatException error = Assert.Throws<FormatException>(() =>
            FenMateChallenge.Create(fen, ChessGame.FromFen, TestContext.Current.CancellationToken));

        Assert.Contains(message, error.Message);
    }
}
