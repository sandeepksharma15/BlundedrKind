using BlunderKind.Application;
using BlunderKind.Domain;
using Xunit;

namespace BlunderKind.Application.Tests;

public sealed class LocalRatingTests
{
    [Theory]
    [InlineData(0, 1184)]
    [InlineData(1, 1200)]
    [InlineData(2, 1216)]
    public void Apply_FirstGameAgainstEqualOpponent_UsesDocumentedPrior(int halfPoints, int elo)
    {
        LocalEloRating rating = LocalRating.Apply(null, 1200, halfPoints);

        Assert.Equal(elo, rating.DisplayElo);
        Assert.True(rating.IsProvisional);
    }

    [Theory]
    [InlineData(2, 18, 1218)]
    [InlineData(1, 2, 1202)]
    [InlineData(0, -14, 1186)]
    public void CalculateChange_SlightlyStrongerOpponent_UsesRoundedDisplayDifference(int halfPoints, int delta, int after)
    {
        LocalRatingChange change = LocalRating.CalculateChange(new(1200.1, 1), 1250, halfPoints);

        Assert.Equal(1200, change.Before);
        Assert.Equal(after, change.After.DisplayElo);
        Assert.Equal(delta, change.Delta);
    }

    [Theory]
    [InlineData(1184, 1250)]
    [InlineData(2150, 2200)]
    [InlineData(2185, 2200)]
    [InlineData(2200, null)]
    public void RecommendOpponent_LocalRating_PicksSlightlyStrongerOpponentWithinRoster(int elo, int? expected)
        => Assert.Equal(expected, LocalRating.RecommendOpponent(new(elo, 4))?.EstimatedElo);

    [Theory]
    [InlineData(ChessTimeControl.BlitzWithIncrement, LocalRatingPool.Blitz)]
    [InlineData(ChessTimeControl.Blitz, LocalRatingPool.Blitz)]
    [InlineData(ChessTimeControl.Rapid, LocalRatingPool.Rapid)]
    [InlineData(ChessTimeControl.RapidWithIncrement, LocalRatingPool.Rapid)]
    [InlineData(ChessTimeControl.RapidWithDelay, LocalRatingPool.Rapid)]
    [InlineData(ChessTimeControl.LongRapidWithIncrement, LocalRatingPool.Rapid)]
    [InlineData(ChessTimeControl.Classical, LocalRatingPool.Classical)]
    [InlineData(ChessTimeControl.ClassicalTournament, LocalRatingPool.Classical)]
    [InlineData(ChessTimeControl.Bullet, null)]
    [InlineData(ChessTimeControl.Untimed, null)]
    [InlineData(ChessTimeControl.Custom, null)]
    public void PoolFor_RatedPreset_MapsOnlyRecognizedClocks(ChessTimeControl control, LocalRatingPool? pool)
        => Assert.Equal(pool, LocalRating.PoolFor(control));

    [Fact]
    public void Score_CompletedRatedGame_RejectsUnratedAndIneligibleSnapshots()
    {
        StockfishOpponent opponent = StockfishOpponent.Find("vela-thorn")!;
        GameSettings settings = new(LocalRating.TimeControl, true, OpponentId: opponent.Id, OpponentVersion: StockfishOpponent.CurrentVersion,
            Rules: PlayRules.Rated) { RatedMatch = LocalRating.ForOpponent(opponent) };
        ChessGameSave game = new(Guid.NewGuid(), DateTimeOffset.UtcNow, settings, ["e2e4", "e7e5"], null,
            new(ChessEndReason.Resignation, ChessColor.Black), false);

        Assert.Equal(0, LocalRating.Score(game));
        Assert.Null(LocalRating.Score(game with { Outcome = null }));
        Assert.Null(LocalRating.Score(game with { Moves = ["e2e4"] }));
        Assert.Null(LocalRating.Score(game with { Settings = settings with { Rules = PlayRules.Unassisted } }));
        Assert.Null(LocalRating.Score(game with { Settings = settings with { TimeControl = ChessTimeControl.Untimed } }));
        Assert.Null(LocalRating.Score(game with { Settings = settings with { TimeControl = ChessTimeControl.Blitz } }));
        Assert.Null(LocalRating.Score(game with { Settings = settings with { CustomOpponent = opponent with { PortraitId = "mira-moss" } } }));
    }
}
