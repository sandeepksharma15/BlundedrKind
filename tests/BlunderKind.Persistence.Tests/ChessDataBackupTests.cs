using BlunderKind.Application;
using Microsoft.Data.Sqlite;
using Xunit;

namespace BlunderKind.Persistence.Tests;

public sealed class ChessDataBackupTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("blunderkind-backup-test-");

    [Fact]
    public async Task RestoreBackupAsync_AnotherDevice_ReplacesLocalDataWithTheExportedSnapshot()
    {
        CancellationToken cancellation = TestContext.Current.CancellationToken;
        SqliteChessGameStore original = new(FilePath("original.db"));
        SqliteChessGameStore otherDevice = new(FilePath("destination.db"));
        LocalProfile player = await original.CreateProfileAsync("Riley", cancellation);
        await original.SelectProfileAsync(player.Id, cancellation);
        await original.SaveProfileAvatarAsync(player.Id, new(ProfileAvatarKind.Imported, [1, 2, 3]), cancellation);
        AppearanceSettings appearance = new("ivory-plum", "workshop") { GameplaySoundsMuted = true };
        await original.SaveAppearanceAsync(appearance, cancellation);
        StockfishOpponent opponent = StockfishOpponent.All[0] with
        {
            Id = Guid.NewGuid().ToString("N"), Name = "Custom original", EstimatedElo = 0, PortraitId = "iona-flint",
            Style = OpponentStyle.Solid, LegacySkillLevel = null
        };
        await original.SaveCustomOpponentAsync(player.Id, opponent, cancellation);
        GameSettings settings = new(ChessTimeControl.Untimed, true, OpponentId: opponent.Id, OpponentVersion: StockfishOpponent.CurrentVersion)
        {
            CustomOpponent = opponent
        };
        ChessGameSave game = new(Guid.NewGuid(), DateTimeOffset.UtcNow, settings,
            ["e2e4"], null, null, false);
        await original.SaveAsync(player.Id, game, cancellation);
        StockfishOpponent updated = opponent with { Name = "Custom edited", EstimatedElo = 875, Style = OpponentStyle.Gambler };
        await original.SaveCustomOpponentAsync(player.Id, updated, cancellation);
        await otherDevice.CreateProfileAsync("Local only", cancellation);

        using MemoryStream backup = new();
        await original.WriteBackupAsync(backup, cancellation);
        await original.CreateProfileAsync("After export", cancellation);
        backup.Position = 0;
        await otherDevice.RestoreBackupAsync(backup, cancellation);

        LocalProfileSelection profiles = await otherDevice.ReadProfilesAsync(cancellation);
        Assert.Equal(["Player", "Riley"], profiles.Profiles.Select(profile => profile.Name));
        Assert.Equal(player.Id, profiles.Active.Id);
        Assert.Equal(new byte[] { 1, 2, 3 }, profiles.Active.Avatar?.Png);
        Assert.Equal(appearance, await otherDevice.ReadAppearanceAsync(cancellation));
        ChessGameSave restored = Assert.Single(await otherDevice.ReadUnfinishedAsync(player.Id, cancellation));
        Assert.Equal(game.Id, restored.Id);
        Assert.Equal(game.Moves, restored.Moves);
        Assert.Equal(opponent, restored.Settings.ResolveOpponent());
        Assert.Null(restored.Settings.StockfishElo);
        Assert.Equal(updated, Assert.Single(await otherDevice.ReadCustomOpponentsAsync(player.Id, cancellation)));
        Assert.Empty(await otherDevice.ReadCustomOpponentsAsync(profiles.Profiles[0].Id, cancellation));
        Assert.Empty(_directory.GetDirectories(".backup-*"));
    }

    [Theory]
    [InlineData("DROP TABLE local_rating_results; DROP TABLE lesson_progress; DROP TABLE custom_opponents; PRAGMA user_version = 12;")]
    [InlineData("DROP TABLE local_rating_results; DROP TABLE custom_opponents; PRAGMA user_version = 13;")]
    [InlineData("DROP TABLE local_rating_results; PRAGMA user_version = 14;")]
    public async Task RestoreBackupAsync_PrePersonalitiesSnapshot_UpgradesAndPreservesProfiles(string downgrade)
    {
        CancellationToken cancellation = TestContext.Current.CancellationToken;
        string backupPath = FilePath("snapshot.db");
        SqliteChessGameStore original = new(FilePath("original.db"));
        SqliteChessGameStore otherDevice = new(FilePath("destination.db"));
        LocalProfile player = await original.CreateProfileAsync("Original player", cancellation);
        await original.SelectProfileAsync(player.Id, cancellation);
        await using (FileStream backup = File.Create(backupPath))
            await original.WriteBackupAsync(backup, cancellation);

        using (SqliteConnection legacy = new(new SqliteConnectionStringBuilder { DataSource = backupPath, Pooling = false }.ToString()))
        {
            legacy.Open();
            using SqliteCommand command = legacy.CreateCommand();
            command.CommandText = downgrade;
            command.ExecuteNonQuery();
        }

        await using FileStream source = File.OpenRead(backupPath);
        await otherDevice.RestoreBackupAsync(source, cancellation);

        Assert.Equal(player, (await otherDevice.ReadProfilesAsync(cancellation)).Active);
        Assert.Empty(await otherDevice.ReadLessonProgressAsync(player.Id, cancellation));
        Assert.Empty(await otherDevice.ReadCustomOpponentsAsync(player.Id, cancellation));
    }

    [Theory]
    [InlineData("CREATE TABLE unrelated (id INTEGER); PRAGMA user_version = 12;")]
    [InlineData("DELETE FROM profile_state;")]
    [InlineData("PRAGMA user_version = 99;")]
    public async Task RestoreBackupAsync_IncompatibleOrIncompleteDatabase_PreservesLocalData(string modification)
    {
        CancellationToken cancellation = TestContext.Current.CancellationToken;
        string backupPath = FilePath("snapshot.db");
        SqliteChessGameStore original = new(FilePath("original.db"));
        SqliteChessGameStore otherDevice = new(FilePath("destination.db"));
        LocalProfile existing = await otherDevice.CreateProfileAsync("Keep this profile", cancellation);
        await otherDevice.SelectProfileAsync(existing.Id, cancellation);

        await using (FileStream backup = File.Create(backupPath))
            await original.WriteBackupAsync(backup, cancellation);

        using (SqliteConnection malformed = new(new SqliteConnectionStringBuilder
        {
            DataSource = backupPath,
            Pooling = false
        }.ToString()))
        {
            malformed.Open();
            using SqliteCommand command = malformed.CreateCommand();
            command.CommandText = modification;
            command.ExecuteNonQuery();
        }

        await using FileStream source = File.OpenRead(backupPath);
        await Assert.ThrowsAsync<InvalidDataException>(() => otherDevice.RestoreBackupAsync(source, cancellation));

        Assert.Equal(existing.Id, (await otherDevice.ReadProfilesAsync(cancellation)).Active.Id);
        Assert.Empty(_directory.GetDirectories(".backup-*"));
    }

    public void Dispose()
    {
        foreach (string name in new[] { "original.db", "destination.db" })
        {
            using SqliteConnection pooled = new(new SqliteConnectionStringBuilder
            {
                DataSource = FilePath(name),
                ForeignKeys = true
            }.ToString());
            SqliteConnection.ClearPool(pooled);
        }

        _directory.Delete(recursive: true);
    }

    private string FilePath(string name) => Path.Combine(_directory.FullName, name);
}
