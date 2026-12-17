using BlunderKind.Domain;
using BlunderKind.Rules;
using Xunit;

namespace BlunderKind.Training.Tests;

public sealed class TacticalChessDrillsTests
{
    [Theory]
    [InlineData(TacticalPiece.Queen, 'Q', 6)]
    [InlineData(TacticalPiece.Rook, 'R', 6)]
    [InlineData(TacticalPiece.Bishop, 'B', 6)]
    [InlineData(TacticalPiece.Knight, 'N', 5)]
    public void ForPiece_FiltersEveryExerciseByTheMovingPiece(TacticalPiece piece, char symbol, int expected)
    {
        LessonMove[] drills = [.. TacticalChessDrills.ForPiece(piece).SelectMany(lesson => lesson.Exercises).Cast<LessonMove>()];

        Assert.Equal(expected, drills.Length);
        foreach (LessonMove drill in drills)
        {
            ChessPosition position = ChessGame.FromFen(drill.Fen).Position;
            int source = ('8' - drill.Solution[1]) * 8 + drill.Solution[0] - 'a';
            Assert.Equal(symbol, position.ReadPieces()[source]);
        }
    }

    [Fact]
    public void TryMove_GoalBasedDrills_AcceptAlternativeChecksAndSafeSquares()
    {
        IReadOnlyList<ChessLesson> rookDrills = TacticalChessDrills.ForPiece(TacticalPiece.Rook);
        ChessLessonSession check = new(Assert.Single(rookDrills, lesson => lesson.Title == "Give check"), ChessGame.FromFen);
        ChessLessonSession escape = new(Assert.Single(TacticalChessDrills.ForPiece(TacticalPiece.Queen),
            lesson => lesson.Title == "Move to safety"), ChessGame.FromFen);

        Assert.False(check.TryMove(new ChessMove("c2c3")));
        Assert.True(check.TryMove(new ChessMove("c2c8")));
        Assert.Contains(new ChessMove("e4e5"), escape.LegalMoves);
        Assert.False(escape.TryMove(new ChessMove("e4e5")));
        Assert.True(escape.TryMove(new ChessMove("e4d4")));
    }

    [Fact]
    public void TryMove_QueenPin_AcceptsAnotherSquareOnThePinningLine()
    {
        ChessLessonSession pin = new(Assert.Single(TacticalChessDrills.ForPiece(TacticalPiece.Queen),
            lesson => lesson.Title == "Pin a piece"), ChessGame.FromFen);

        Assert.False(pin.TryMove(new ChessMove("e3e4")));
        Assert.True(pin.TryMove(new ChessMove("e3g5")));
    }
}
