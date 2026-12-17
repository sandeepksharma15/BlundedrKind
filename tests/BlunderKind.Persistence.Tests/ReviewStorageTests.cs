using BlunderKind.Application;
using BlunderKind.Domain;
using Xunit;

namespace BlunderKind.Persistence.Tests;

public sealed class ReviewStorageTests
{
    [Fact]
    public async Task SaveReviewAndPractice_CompletedGame_RoundTripsAndRespectsProfileOwnership()
    {
        string path = Path.Combine(Path.GetTempPath(), $"blunderkind-review-{Guid.NewGuid():N}.db");
        CancellationToken cancellation = TestContext.Current.CancellationToken;
        SqliteChessGameStore store = new(path);
        Guid owner = (await store.ReadProfilesAsync(cancellation)).Active.Id;
        Guid other = (await store.CreateProfileAsync("Other reviewer", cancellation)).Id;
        ChessGameSave game = new(Guid.NewGuid(), DateTimeOffset.UtcNow, new(ChessTimeControl.Untimed, false),
            ["g2g4"], null, new(ChessEndReason.Resignation, ChessColor.Black), false);
        ChessPosition before = new("4k3/8/8/8/8/8/6P1/4K3 w - - 0 1", ChessColor.White, 0, "before");
        ChessPosition played = new("4k3/8/8/8/6P1/8/8/4K3 b - - 0 1", ChessColor.Black, 0, "played");
        ChessPosition better = new("4k3/8/8/8/8/6P1/8/4K3 b - - 0 1", ChessColor.Black, 0, "better");
        ReviewMistake mistake = new(1, before, played, better, "g2g4", "g2g3", "g4", "g3", "Allowed forced mate");
        GameReview review = new(GameReview.CurrentVersion, game.Moves, ["g4"], [before, played], [mistake]);
        SavedPractice item = new(game.Id, DateTimeOffset.UtcNow, mistake);

        try
        {
            await store.SaveAsync(owner, game, cancellation);
            await store.SaveReviewAsync(owner, game.Id, review, cancellation);
            await store.SetSavedPracticeAsync(owner, item, true, cancellation);
            await store.SetSavedPracticeAsync(owner, item, true, cancellation);

            SqliteChessGameStore reopened = new(path);
            GameReview restored = Assert.IsType<GameReview>(await reopened.ReadReviewAsync(owner, game.Id, cancellation));
            Assert.True(restored.Matches(game));
            Assert.Equal(review.Positions, restored.Positions);
            Assert.Equal(mistake, Assert.Single(restored.Mistakes));
            Assert.False(restored.Matches(game with { Moves = ["g2g3"] }));
            Assert.Equal(item, Assert.Single(await reopened.ReadSavedPracticeAsync(owner, game.Id, cancellation)));
            Assert.Null(await reopened.ReadReviewAsync(other, game.Id, cancellation));
            Assert.Empty(await reopened.ReadSavedPracticeAsync(other, cancellationToken: cancellation));
            await Assert.ThrowsAsync<InvalidOperationException>(() => reopened.SaveReviewAsync(other, game.Id, review, cancellation));
            await Assert.ThrowsAsync<InvalidOperationException>(() => reopened.SetSavedPracticeAsync(other, item, true, cancellation));

            await reopened.SetSavedPracticeAsync(owner, item, false, cancellation);

            Assert.Empty(await reopened.ReadSavedPracticeAsync(owner, cancellationToken: cancellation));
            Assert.NotNull(await reopened.ReadReviewAsync(owner, game.Id, cancellation));
        }
        finally
        {
            using Microsoft.Data.Sqlite.SqliteConnection pooled = new(
                new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = path, ForeignKeys = true }.ToString());
            Microsoft.Data.Sqlite.SqliteConnection.ClearPool(pooled);
            File.Delete(path);
        }
    }
}
