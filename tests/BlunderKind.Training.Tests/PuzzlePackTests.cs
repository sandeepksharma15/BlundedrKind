using BlunderKind.Domain;
using BlunderKind.Rules;
using BlunderKind.Training;
using Xunit;

namespace BlunderKind.Training.Tests;

public sealed class PuzzlePackTests
{
    [Fact]
    public void BundledPacks_ReplayEveryPuzzleToItsExpectedOutcome()
    {
        Assert.Equal(3, LicensedPuzzlePacks.All.Count);
        HashSet<string> positions = new(StringComparer.Ordinal);
        foreach (ChessLesson pack in LicensedPuzzlePacks.All)
        {
            Assert.Equal(40, pack.Exercises.Count);
            ChessLessonSession session = new(pack, ChessGame.LoadPosition);
            for (int exercise = 0; exercise < pack.Exercises.Count; exercise++)
            {
                LessonPuzzle puzzle = Assert.IsType<LessonPuzzle>(session.Exercise);
                IChessGame expected = ChessGame.LoadPosition(puzzle.Fen);
                LichessPuzzleSource source = Assert.IsType<LichessPuzzleSource>(puzzle.Source);
                Assert.Equal(expected.Position.SideToMove, source.SideToMove);
                Assert.Contains(source.Notation, puzzle.Explanation);
                Assert.Contains(source.Id, puzzle.Explanation);
                Assert.Contains(source.Rating, puzzle.Explanation);
                Assert.True(positions.Add(expected.Position.RepetitionKey));

                for (int move = 0; move < puzzle.Line.Count; move += 2)
                {
                    ChessMove response = new(puzzle.Line[move]);
                    Assert.True(session.TryMove(response), puzzle.Explanation);
                    Assert.True(expected.TryPlay(response), puzzle.Explanation);
                    if (move + 1 < puzzle.Line.Count)
                    {
                        Assert.False(session.Answered);
                        Assert.True(expected.TryPlay(new ChessMove(puzzle.Line[move + 1])), puzzle.Explanation);
                    }
                    Assert.Equal(expected.Position.Fen, session.Position!.Fen);
                }

                Assert.True(session.Answered);
                if (puzzle.EndsInMate)
                    Assert.Equal(ChessEndReason.Checkmate, expected.BoardOutcome?.Reason);
                Assert.Equal(exercise + 1 < pack.Exercises.Count, session.Advance());
            }
        }
    }

    [Fact]
    public void Reveal_AfterAutomaticReply_ReplaysTheRemainingMoves()
    {
        ChessLesson pack = LicensedPuzzlePacks.All[2];
        ChessLessonSession session = new(pack, ChessGame.LoadPosition);
        LessonPuzzle puzzle = Assert.IsType<LessonPuzzle>(session.Exercise);

        Assert.True(session.TryMove(new ChessMove(puzzle.Line[0])));
        string position = session.Position!.Fen;
        Assert.False(session.TryMove(session.LegalMoves.First(move => move.Uci != puzzle.Line[2])));
        Assert.Equal(position, session.Position.Fen);

        session.Reveal();
        Assert.True(session.Answered);
        Assert.NotEqual(position, session.Position.Fen);
    }

    [Fact]
    public void TryMove_AnyLegalMate_AcceptsAnAlternateToTheRecordedMate()
    {
        int alternatives = 0;
        foreach (LessonPuzzle puzzle in LicensedPuzzlePacks.All[0].Exercises.Cast<LessonPuzzle>())
        {
            foreach (ChessMove move in ChessGame.LoadPosition(puzzle.Fen).GetLegalMoves())
            {
                if (move.Uci == puzzle.Line[0])
                    continue;
                IChessGame trial = ChessGame.LoadPosition(puzzle.Fen);
                if (!trial.TryPlay(move) || trial.BoardOutcome?.Reason != ChessEndReason.Checkmate)
                    continue;

                ChessLessonSession session = new(new ChessLesson("Alternate mate", "", [puzzle]), ChessGame.LoadPosition);
                Assert.True(session.TryMove(move));
                Assert.True(session.Answered);
                alternatives++;
            }
        }

        Assert.True(alternatives > 0);
    }
}
