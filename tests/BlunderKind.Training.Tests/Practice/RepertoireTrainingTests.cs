using BlunderKind.Application;
using BlunderKind.Domain;
using BlunderKind.Rules;
using BlunderKind.Training;
using Xunit;

namespace BlunderKind.Training.Tests;

public sealed class RepertoireTrainingTests
{
    [Fact]
    public void Build_Transpositions_MergeSavedMovesAndProduceStableKeys()
    {
        AnalysisStudy london = AnalysisStudy.FromPgn(ChessGame.LoadPosition, "1. d4 d5 2. Nf3 Nf6 3. Bf4 *");
        AnalysisStudy other = AnalysisStudy.FromPgn(ChessGame.LoadPosition, "1. Nf3 Nf6 2. d4 d5 3. c4 *");
        AnalysisStudy black = AnalysisStudy.FromPgn(ChessGame.LoadPosition, "1. e4 e6 *");
        RepertoireCard[] cards = [.. RepertoireTraining.Build([(london, ChessColor.White), (other, ChessColor.White), (black, ChessColor.Black)])];

        RepertoireCard transposition = Assert.Single(cards, card => card.Exercise.Alternatives.Count == 1 && card.Exercise.Solution == "c1f4");
        Assert.Equal(["c2c4"], transposition.Exercise.Alternatives);
        RepertoireExercise whiteExercise = Assert.IsType<RepertoireExercise>(transposition.Exercise);
        Assert.Equal(ChessColor.White, whiteExercise.SideToMove);
        Assert.Equal("Bf4, c4", whiteExercise.SavedNotation);
        RepertoireCard blackCard = Assert.Single(cards, card => card.Exercise.Solution == "e7e6");
        RepertoireExercise blackExercise = Assert.IsType<RepertoireExercise>(blackCard.Exercise);
        Assert.Equal(ChessColor.Black, blackExercise.SideToMove);
        Assert.Equal("e6", blackExercise.SavedNotation);
        Assert.DoesNotContain(cards, card => card.Exercise.Solution == "g8f6");
        Assert.Contains(RepertoireTraining.Build([(other, ChessColor.White), (london, ChessColor.White)]),
            card => card.Key == transposition.Key);
        Assert.DoesNotContain(RepertoireTraining.Build([(london, ChessColor.White)]), card => card.Key == transposition.Key);

        ChessLessonSession practice = new(new("Review", "", [transposition.Exercise]), ChessGame.LoadPosition);
        Assert.False(practice.TryMove(new ChessMove("a2a3")));
        Assert.True(practice.TryMove(new ChessMove("c2c4")));
    }

    [Fact]
    public void Schedule_SuccessExtendsIntervalsAndMissResetsTheSchedule()
    {
        DateTimeOffset now = new(2026, 12, 17, 13, 0, 0, TimeSpan.Zero);
        RepertoireReview first = RepertoireTraining.Schedule("position", null, recalled: true, now);
        RepertoireReview second = RepertoireTraining.Schedule(first.CardKey, first, recalled: true, first.DueAt);
        RepertoireReview missed = RepertoireTraining.Schedule(second.CardKey, second, recalled: false, second.DueAt);

        Assert.Equal(now.AddDays(1), first.DueAt);
        Assert.Equal(first.DueAt.AddDays(3), second.DueAt);
        Assert.Equal(0, missed.Level);
        Assert.Equal(second.DueAt.AddMinutes(10), missed.DueAt);
        Assert.Equal(missed.DueAt.AddDays(1), RepertoireTraining.Schedule(missed.CardKey, missed, recalled: true, missed.DueAt).DueAt);
    }
}
