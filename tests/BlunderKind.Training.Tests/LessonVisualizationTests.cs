using BlunderKind.Domain;
using BlunderKind.Rules;
using Xunit;

namespace BlunderKind.Training.Tests;

public sealed class LessonVisualizationTests
{
    [Theory]
    [InlineData(0, 4, 3, 'N', "e7")]
    [InlineData(1, 5, 4, 'p', "b4")]
    [InlineData(2, 6, 5, 'r', "e2")]
    public void HideDiagram_ReplaysTheLineAndRevealsTheFinalPositionAfterTheAnswer(
        int exercise, int startingPieces, int moves, char expectedPiece, string expectedSquare)
    {
        ChessLesson sessionLesson = MatingVisualizationLessons.All[^1] with
        {
            Exercises = [MatingVisualizationLessons.All[^1].Exercises[exercise]]
        };
        ChessLessonSession session = new(sessionLesson, ChessGame.FromFen);
        LessonVisualization question = Assert.IsType<LessonVisualization>(session.Exercise);
        ChessPosition start = Assert.IsType<ChessPosition>(session.Position);
        Assert.Equal(startingPieces, start.ReadPieces().Count(piece => piece != '\0'));
        Assert.False(session.ChooseOption(question.Answer));
        Assert.True(session.StudyingDiagram);

        session.HideDiagram();

        Assert.True(session.PiecesHidden);
        Assert.Equal(moves, session.VisualizationMoves.Count);
        Assert.False(session.ChooseOption((question.Answer + 1) % question.Options.Count));
        Assert.Equal(start, session.Position);
        session.StudyDiagramAgain();
        Assert.False(session.PiecesHidden);
        Assert.Empty(session.VisualizationMoves);
        Assert.Equal(start, session.Position);

        session.HideDiagram();
        Assert.True(session.ChooseOption(question.Answer));

        int index = ('8' - expectedSquare[1]) * 8 + (expectedSquare[0] - 'a');
        Assert.Equal(expectedPiece, session.Position!.ReadPieces()[index]);
        Assert.Equal(expectedSquare, question.Options[question.Answer]);
        Assert.False(session.PiecesHidden);
    }
}
