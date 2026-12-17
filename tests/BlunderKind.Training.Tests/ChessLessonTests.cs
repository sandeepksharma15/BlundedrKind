using BlunderKind.Application;
using BlunderKind.Domain;
using BlunderKind.Rules;
using Xunit;

namespace BlunderKind.Training.Tests;

public sealed class ChessLessonTests
{
    [Theory]
    [InlineData("First chess lessons")]
    [InlineData("Rules and fundamentals")]
    [InlineData("Beginning strategy")]
    [InlineData("Tactical drills")]
    [InlineData("Mating and visualization")]
    [InlineData("Pawn endgames")]
    [InlineData("FEN challenges")]
    public void Lessons_EveryAuthoredAnswer_AdvancesThroughTheTrack(string title)
    {
        IReadOnlyList<ChessLesson> track = title switch
        {
            "First chess lessons" => FirstChessLessons.All,
            "Rules and fundamentals" => RulesChessLessons.All,
            "Beginning strategy" => BeginningStrategyLessons.All,
            "Tactical drills" => TacticalChessDrills.ForPiece(),
            "Mating and visualization" => MatingVisualizationLessons.All,
            "Pawn endgames" => PawnEndgameLessons.All,
            "FEN challenges" => FenMateChallenge.Examples,
            _ => throw new ArgumentOutOfRangeException(nameof(title))
        };
        foreach (ChessLesson lesson in track)
        {
            ChessLessonSession session = new(lesson, ChessGame.FromFen);
            for (int index = 0; index < lesson.Exercises.Count; index++)
            {
                if (session.Position is { } position)
                {
                    _ = new AnalysisStudy(ChessGame.FromFen, position.Fen).ReadSetup();
                    if (session.Exercise is LessonMove)
                        Assert.True(ChessGame.FromFen(position.Fen).BoardOutcome is null, session.Exercise.Prompt);
                }

                if (session.Exercise is LessonVisualization)
                    session.HideDiagram();

                bool correct = session.Exercise switch
                {
                    LessonSquare square => session.ChooseSquare(square.Square),
                    LessonChoice choice => session.ChooseOption(choice.Answer),
                    LessonMove move => session.TryMove(new ChessMove(move.Solution)),
                    _ => throw new InvalidOperationException("Unrecognized lesson exercise.")
                };

                Assert.True(correct, $"{lesson.Title}: {session.Exercise.Prompt}");
                Assert.True(session.Answered);
                Assert.Equal(index + 1 < lesson.Exercises.Count, session.Advance());
            }
        }
    }

    [Fact]
    public void TryMove_WrongLegalMove_LeavesTheBoardReadyForAnotherAttempt()
    {
        ChessLesson lesson = FirstChessLessons.All[1];
        ChessLessonSession session = new(lesson, ChessGame.FromFen);
        ChessPosition? start = session.Position;

        Assert.False(session.TryMove(new ChessMove("a1a2")));
        Assert.Equal(start, session.Position);
        Assert.False(session.Advance());

        Assert.True(session.TryMove(new ChessMove("a1a5")));
        Assert.NotEqual(start, session.Position);
        Assert.True(session.Advance());
    }

    [Fact]
    public void Reveal_MateExercise_ShowsTheMatingPosition()
    {
        ChessLessonSession session = new(FirstChessLessons.All[^1], ChessGame.FromFen);
        Assert.True(session.TryMove(new ChessMove("e1e2")));
        Assert.True(session.Advance());

        session.Reveal();

        Assert.True(session.Answered);
        ChessGame board = ChessGame.FromFen(session.Position!.Fen);
        Assert.Equal(ChessEndReason.Checkmate, board.BoardOutcome?.Reason);
    }

    [Fact]
    public void TryMove_UnderpromotionExercise_RequiresTheSelectedPiece()
    {
        ChessLessonSession session = new(RulesChessLessons.All[1], ChessGame.FromFen);
        Assert.True(session.TryMove(new ChessMove("e5d6")));
        Assert.True(session.Advance());
        ChessPosition? start = session.Position;

        Assert.False(session.TryMove(new ChessMove("a7a8q")));
        Assert.Equal(start, session.Position);
        Assert.True(session.TryMove(new ChessMove("a7a8n")));
        Assert.Equal('N', session.Position!.ReadPieces()[0]);
    }

    [Fact]
    public void PawnEndgames_QueenPromotionStalematesButRookPromotionIsAccepted()
    {
        ChessLesson promotion = PawnEndgameLessons.All[^1];
        ChessLessonSession session = new(promotion, ChessGame.FromFen);
        ChessGame queen = ChessGame.FromFen(session.Position!.Fen);

        Assert.True(queen.TryPlay(new ChessMove("c7c8q")));
        Assert.Equal(ChessEndReason.Stalemate, queen.BoardOutcome?.Reason);
        Assert.False(session.TryMove(new ChessMove("c7c8q")));
        Assert.True(session.TryMove(new ChessMove("c7c8r")));
        Assert.Null(ChessGame.FromFen(session.Position!.Fen).BoardOutcome);
    }
}
