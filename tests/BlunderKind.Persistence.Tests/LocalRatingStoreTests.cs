using BlunderKind.Application;
using BlunderKind.Domain;
using Microsoft.Data.Sqlite;
using Xunit;

namespace BlunderKind.Persistence.Tests;

public sealed class LocalRatingStoreTests
{
    [Fact]
    public async Task SaveAsync_RepeatedRatedCompletion_ReplaysOneResultForTheOwningProfile()
    {
        CancellationToken cancellation = TestContext.Current.CancellationToken;
        DirectoryInfo directory = Directory.CreateTempSubdirectory("blunderkind-rating-");
        string path = Path.Combine(directory.FullName, "games.db");
        try
        {
            SqliteChessGameStore store = new(path);
            Guid owner = (await store.ReadProfilesAsync(cancellation)).Active.Id;
            Guid guest = (await store.CreateProfileAsync("Guest", cancellation)).Id;
            StockfishOpponent opponent = StockfishOpponent.Find("vela-thorn")!;
            GameSettings settings = new(LocalRating.TimeControl, true, OpponentId: opponent.Id, OpponentVersion: StockfishOpponent.CurrentVersion,
                Rules: PlayRules.Rated) { RatedMatch = LocalRating.ForOpponent(opponent) };
            ChessGameSave game = new(Guid.NewGuid(), DateTimeOffset.UtcNow, settings, ["e2e4", "e7e5"], null, null, false);
            await store.SaveAsync(owner, game, cancellation);
            Assert.Null(await store.ReadLocalRatingAsync(owner, cancellation));

            ChessGameSave completed = game with { Outcome = new(ChessEndReason.Resignation, ChessColor.Black) };
            await store.SaveAsync(owner, completed, cancellation);
            await store.SaveAsync(owner, completed with { UpdatedAt = completed.UpdatedAt.AddMinutes(1) }, cancellation);
            SqliteChessGameStore reopened = new(path);

            Assert.Equal(new(1184, 1), await reopened.ReadLocalRatingAsync(owner, cancellation));
            Assert.Null(await reopened.ReadLocalRatingAsync(guest, cancellation));
            LocalRatingChange first = new(1200, new(1184, 1));
            Assert.Equal(first, (await reopened.ReadLocalRatingChangesAsync(owner, game.Id, cancellation))[game.Id]);
            Assert.Empty(await reopened.ReadLocalRatingChangesAsync(guest, game.Id, cancellation));

            ChessGameSave second = game with { Id = Guid.NewGuid(), Outcome = new(ChessEndReason.Checkmate, ChessColor.White) };
            await reopened.SaveAsync(owner, second, cancellation);
            await reopened.SaveAsync(owner, completed with { UpdatedAt = completed.UpdatedAt.AddDays(1) }, cancellation);
            IReadOnlyDictionary<Guid, LocalRatingChange> changes = await reopened.ReadLocalRatingChangesAsync(owner, cancellationToken: cancellation);

            Assert.Equal(2, changes.Count);
            Assert.Equal(first, changes[game.Id]);
            Assert.Equal(LocalRating.CalculateChange(first.After, 1200, 2), changes[second.Id]);

            GameSettings blitz = settings with { TimeControl = ChessTimeControl.BlitzWithIncrement,
                RatedMatch = LocalRating.ForOpponent(opponent, ChessTimeControl.BlitzWithIncrement) };
            GameSettings classical = settings with { TimeControl = ChessTimeControl.Classical,
                RatedMatch = LocalRating.ForOpponent(opponent, ChessTimeControl.Classical) };
            ChessGameSave blitzGame = completed with { Id = Guid.NewGuid(), Settings = blitz };
            ChessGameSave classicalGame = second with { Id = Guid.NewGuid(), Settings = classical };
            await reopened.SaveAsync(owner, blitzGame, cancellation);
            await reopened.SaveAsync(owner, classicalGame, cancellation);

            LocalRatingSummary pools = await reopened.ReadLocalRatingsAsync(owner, cancellation);
            Assert.Equal(new(1184, 1), pools.ForPool(LocalRatingPool.Blitz));
            Assert.Equal(changes[second.Id].After, pools.ForPool(LocalRatingPool.Rapid));
            Assert.Equal(new(1216, 1), pools.ForPool(LocalRatingPool.Classical));
            Assert.Equal(LocalRatingPool.Classical, pools.LastPool);
            Assert.Equal(first with { Pool = LocalRatingPool.Blitz },
                (await reopened.ReadLocalRatingChangesAsync(owner, blitzGame.Id, cancellation))[blitzGame.Id]);
        }
        finally
        {
            SqliteConnectionStringBuilder settings = new() { DataSource = path, ForeignKeys = true };
            using SqliteConnection connection = new(settings.ToString());
            SqliteConnection.ClearPool(connection);
            directory.Delete(recursive: true);
        }
    }
}
