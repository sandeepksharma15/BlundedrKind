using BlunderKind.Application;
using BlunderKind.Domain;
using Microsoft.Data.Sqlite;
using Xunit;

namespace BlunderKind.Persistence.Tests;

public sealed class SqliteChessGameStoreTests
{
    [Fact]
    public async Task SaveAsync_UnfinishedGames_ReopenWithMovesAndClocks()
    {
        string path = Path.Combine(Path.GetTempPath(), $"blunderkind-test-{Guid.NewGuid():N}.db");
        CancellationToken cancellation = TestContext.Current.CancellationToken;
        ChessGameSave first = new(Guid.NewGuid(), DateTimeOffset.UtcNow, new(ChessTimeControl.Blitz, false),
            ["e2e4"], new(TimeSpan.FromSeconds(299), TimeSpan.FromMinutes(5), TimeSpan.Zero), null, true);
        ChessGameSave second = new(Guid.NewGuid(), first.UpdatedAt.AddSeconds(1), new(ChessTimeControl.Untimed, true),
            ["d2d4"], null, null, false);

        try
        {
            SqliteChessGameStore store = new(path);
            await store.SaveAsync(first, cancellation);
            await store.SaveAsync(second, cancellation);
            await store.SaveAsync(first with { Moves = ["e2e4", "e7e5"] }, cancellation);
            SqliteChessGameStore reopened = new(path);

            IReadOnlyList<ChessGameSave> games = await reopened.ReadUnfinishedAsync(cancellation);

            Assert.Equal([second.Id, first.Id], games.Select(game => game.Id));
            Assert.Equal(["e2e4", "e7e5"], games[1].Moves);
            Assert.Equal(first.Clock, games[1].Clock);
            Assert.True(games[1].Flipped);

            await store.SaveAsync(second with { Outcome = new ChessOutcome(ChessEndReason.Timeout, ChessColor.White) },
                cancellation);
            Assert.Equal(first.Id, Assert.Single(await reopened.ReadUnfinishedAsync(cancellation)).Id);
        }
        finally
        {
            using SqliteConnection pooled = new(new SqliteConnectionStringBuilder { DataSource = path }.ToString());
            SqliteConnection.ClearPool(pooled);
            File.Delete(path);
        }
    }
}
