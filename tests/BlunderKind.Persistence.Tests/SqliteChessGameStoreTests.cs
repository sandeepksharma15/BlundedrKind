using BlunderKind.Application;
using BlunderKind.Domain;
using Microsoft.Data.Sqlite;
using Xunit;

namespace BlunderKind.Persistence.Tests;

public sealed class SqliteChessGameStoreTests
{
    [Theory]
    [InlineData(null, 0, null)]
    [InlineData(null, 1, null)]
    [InlineData(2300, 0, null)]
    [InlineData(2300, 0, "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 14")]
    public async Task SaveAsync_UnfinishedGames_ReopenWithMovesClocksAndComputerStrength(int? targetElo, int opponentVersion, string? startingFen)
    {
        string path = Path.Combine(Path.GetTempPath(), $"blunderkind-test-{Guid.NewGuid():N}.db");
        CancellationToken cancellation = TestContext.Current.CancellationToken;
        GameSettings custom = new(ChessTimeControl.Custom, true, ChessColor.Black, new CustomClockSettings(192, 7),
            OpponentId: targetElo is null ? "calder-slate" : null,
            StockfishElo: targetElo is { } elo ? new StockfishEloSettings(elo) : null,
            OpponentVersion: opponentVersion) { StartingFen = startingFen };
        ChessGameSave first = new(Guid.NewGuid(), DateTimeOffset.UtcNow, custom,
            ["e2e4"], new(TimeSpan.FromSeconds(299), TimeSpan.FromMinutes(5), TimeSpan.Zero), null, true);
        EngineMatchSettings match = new(ComputerEngine.StockfishId, "test-engine");
        ChessGameSave second = new(Guid.NewGuid(), first.UpdatedAt.AddSeconds(1),
            new(ChessTimeControl.Untimed, false, EngineMatch: match), ["d2d4"], null, null, false, EngineMatchPaused: true);

        try
        {
            SqliteChessGameStore store = new(path);
            Guid owner = (await store.ReadProfilesAsync(cancellation)).Active.Id;
            await store.SaveAsync(owner, first, cancellation);
            await store.SaveAsync(owner, second, cancellation);
            await store.SaveAsync(owner, first with { Moves = ["e2e4", "e7e5"] }, cancellation);
            SqliteChessGameStore reopened = new(path);

            IReadOnlyList<ChessGameSave> games = await reopened.ReadUnfinishedAsync(owner, cancellation);

            Assert.Equal([second.Id, first.Id], games.Select(game => game.Id));
            Assert.Equal(["e2e4", "e7e5"], games[1].Moves);
            Assert.Equal(first.Clock, games[1].Clock);
            Assert.Equal(custom, games[1].Settings);
            Assert.Equal(targetElo, games[1].Settings.StockfishElo?.TargetElo);
            Assert.True(games[1].Flipped);
            Assert.False(games[1].EngineMatchPaused);
            Assert.Equal(match, games[0].Settings.EngineMatch);
            Assert.True(games[0].EngineMatchPaused);

            await store.SaveAsync(owner, second with { Outcome = new ChessOutcome(ChessEndReason.Timeout, ChessColor.White) },
                cancellation);
            Assert.Equal(first.Id, Assert.Single(await reopened.ReadUnfinishedAsync(owner, cancellation)).Id);
            ChessGameSave completed = Assert.Single(await reopened.ReadCompletedAsync(owner, cancellation));
            Assert.Equal(second.Id, completed.Id);
            Assert.Equal(ChessEndReason.Timeout, completed.Outcome?.Reason);

            LocalProfile other = await store.CreateProfileAsync("Another player", cancellation);
            Assert.Empty(await reopened.ReadCompletedAsync(other.Id, cancellation));
        }
        finally
        {
            using SqliteConnection pooled = new(new SqliteConnectionStringBuilder { DataSource = path, ForeignKeys = true }.ToString());
            SqliteConnection.ClearPool(pooled);
            File.Delete(path);
        }
    }
}