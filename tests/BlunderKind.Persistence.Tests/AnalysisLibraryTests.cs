using BlunderKind.Application;
using Microsoft.Data.Sqlite;
using Xunit;

namespace BlunderKind.Persistence.Tests;

public sealed class AnalysisLibraryTests
{
    [Fact]
    public async Task SaveAnalysisStudyAsync_ExistingDatabase_UpdatesStudyAndKeepsOwnership()
    {
        string path = Path.Combine(Path.GetTempPath(), $"blunderkind-study-{Guid.NewGuid():N}.db");
        CancellationToken cancellation = TestContext.Current.CancellationToken;
        SqliteChessGameStore store = new(path);
        SqliteConnectionStringBuilder settings = new() { DataSource = path, ForeignKeys = true };
        using SqliteConnection connection = new(settings.ToString());

        try
        {
            Guid owner = (await store.ReadProfilesAsync(cancellation)).Active.Id;
            Guid other = (await store.CreateProfileAsync("Other analyst", cancellation)).Id;
            await connection.OpenAsync(cancellation);
            using (SqliteCommand command = connection.CreateCommand())
            {
                command.CommandText = """
                    DROP TABLE analysis_studies;
                    DROP TABLE profile_avatars;
                    ALTER TABLE appearance_settings DROP COLUMN last_move_indicator;
                    ALTER TABLE appearance_settings DROP COLUMN gameplay_sounds_muted;
                    ALTER TABLE appearance_settings DROP COLUMN piece_input;
                    ALTER TABLE appearance_settings DROP COLUMN animate_piece_moves;
                    PRAGMA user_version = 5;
                    """;
                await command.ExecuteNonQueryAsync(cancellation);
            }

            await connection.CloseAsync();
            AnalysisStudyEntry entry = new(Guid.NewGuid(), "Opening ideas");
            await store.SaveAnalysisStudyAsync(owner, entry, "1. e4 *", cancellation);
            const string updated = "1. e4 (1. d4 Nf6) e5 *";
            await store.SaveAnalysisStudyAsync(owner, entry, updated, cancellation);

            SqliteChessGameStore reopened = new(path);
            Assert.Equal(entry, Assert.Single(await reopened.ReadAnalysisLibraryAsync(owner, cancellation)));
            Assert.Equal(updated, await reopened.ReadAnalysisStudyAsync(owner, entry.Id, cancellation));
            Assert.Empty(await reopened.ReadAnalysisLibraryAsync(other, cancellation));
            Assert.Null(await reopened.ReadAnalysisStudyAsync(other, entry.Id, cancellation));
            await Assert.ThrowsAsync<InvalidOperationException>(() => reopened.SaveAnalysisStudyAsync(other, entry, "*", cancellation));
        }
        finally
        {
            SqliteConnection.ClearPool(connection);
            File.Delete(path);
        }
    }
}
