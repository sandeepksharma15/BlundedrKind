using BlunderKind.Domain;
using BlunderKind.Rules;
using Xunit;

namespace BlunderKind.Training.Tests;

public sealed class SkillAssessmentTests
{
    [Fact]
    public void Submit_SolvesAllPositions_UsesTheActualRulesAndRecommendsCalder()
    {
        SkillAssessment assessment = new(ChessGame.FromFen);

        foreach (string answer in new[] { "c3d5", "e5f7", "g6g7" })
        {
            Assert.Equal(AssessmentAttempt.Correct, assessment.Submit(new ChessMove(answer)));
            assessment.Advance();
        }

        Assert.True(assessment.IsComplete);
        Assert.Equal(3, assessment.CorrectCount);
        Assert.Equal("calder-slate", assessment.Recommendation.Id);
    }

    [Fact]
    public void Submit_IllegalAndRepeatedMoves_OnlyScoresTheFirstLegalAttempt()
    {
        SkillAssessment assessment = new(ChessGame.FromFen);

        Assert.Equal(AssessmentAttempt.Invalid, assessment.Submit(new ChessMove("c3c4")));
        Assert.Null(assessment.Answer);
        assessment.Advance();
        Assert.Equal(1, assessment.Number);
        Assert.Equal(AssessmentAttempt.Incorrect, assessment.Submit(new ChessMove("c3b5")));
        Assert.Equal(AssessmentAttempt.Invalid, assessment.Submit(new ChessMove("b5d4")));
        Assert.Equal(0, assessment.CorrectCount);

        assessment.Advance();
        Assert.Equal(2, assessment.Number);
        Assert.Null(assessment.Answer);
    }
}