using BlunderKind.Application;
using BlunderKind.Intelligence;
using Xunit;

namespace BlunderKind.Intelligence.Tests;

public sealed class DestinationFeedbackTests
{
    [Theory]
    [InlineData(60, 30, null, null, MoveFeedback.Stronger)]
    [InlineData(60, -10, null, null, MoveFeedback.Playable)]
    [InlineData(60, -80, null, null, MoveFeedback.Riskier)]
    [InlineData(0, 0, null, -1, MoveFeedback.Riskier)]
    [InlineData(0, 50, 2, null, MoveFeedback.Riskier)]
    [InlineData(0, 0, -5, -2, MoveFeedback.Riskier)]
    [InlineData(0, 0, -5, -6, MoveFeedback.Stronger)]
    [InlineData(0, 0, 1, 3, MoveFeedback.Stronger)]
    public void Compare_ExactScores_DistinguishesPawnLossAndMatingLines(int bestScore, int candidateScore,
        int? bestMate, int? candidateMate, MoveFeedback expected)
    {
        ComputerMoveCandidate best = new("e2e4", bestScore, bestMate);
        ComputerMoveCandidate candidate = new("d2d4", candidateScore, candidateMate);

        Assert.Equal(expected, DestinationFeedback.Compare(best, candidate));
    }
}
