using BlunderKind.Application;
using BlunderKind.Domain;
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
                    DROP TABLE local_rating_results;
                    DROP TABLE custom_opponents;
                    DROP TABLE lesson_progress;
                    DROP TABLE repertoire_reviews;
                    DROP TABLE analysis_studies;
                    DROP TABLE profile_avatars;
                    ALTER TABLE appearance_settings DROP COLUMN last_move_indicator;
                    ALTER TABLE appearance_settings DROP COLUMN gameplay_sounds_muted;
                    ALTER TABLE appearance_settings DROP COLUMN piece_input;
                    ALTER TABLE appearance_settings DROP COLUMN animate_piece_moves;
                    DROP TABLE review_notes;
                    DROP TABLE personal_puzzles;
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
            connection.Close();
            SqliteConnection.ClearPool(connection);
            File.Delete(path);
        }
    }

    [Fact]
    public async Task Repertoire_VersionTenDatabase_PreservesOrdinaryStudiesAndScopesColorsToProfile()
    {
        string path = Path.Combine(Path.GetTempPath(), $"blunderkind-repertoire-{Guid.NewGuid():N}.db");
        CancellationToken cancellation = TestContext.Current.CancellationToken;
        Guid owner = Guid.NewGuid();
        Guid other = Guid.NewGuid();
        AnalysisStudyEntry existing = new(Guid.NewGuid(), "Existing study");
        SqliteConnectionStringBuilder settings = new() { DataSource = path, ForeignKeys = true };
        using SqliteConnection connection = new(settings.ToString());

        try
        {
            await connection.OpenAsync(cancellation);
            using (SqliteCommand command = connection.CreateCommand())
            {
                command.CommandText = """
                    CREATE TABLE local_profiles (
                        id TEXT PRIMARY KEY, name TEXT NOT NULL, name_key TEXT NOT NULL UNIQUE,
                        introduction_seen INTEGER NOT NULL DEFAULT 0 CHECK (introduction_seen IN (0, 1))
                    );
                    INSERT INTO local_profiles (id, name, name_key) VALUES ($owner, 'Player', 'PLAYER'), ($other, 'Guest', 'GUEST');
                    CREATE TABLE analysis_studies (
                        id TEXT PRIMARY KEY, profile_id TEXT NOT NULL REFERENCES local_profiles(id) ON DELETE CASCADE,
                        name TEXT NOT NULL, pgn TEXT NOT NULL, updated INTEGER NOT NULL
                    );
                    CREATE INDEX analysis_studies_by_profile ON analysis_studies (profile_id, updated DESC, id DESC);
                    INSERT INTO analysis_studies (id, profile_id, name, pgn, updated) VALUES ($id, $owner, $name, '*', 0);
                    PRAGMA user_version = 10;
                    """;
                command.Parameters.AddWithValue("$owner", owner.ToString("D"));
                command.Parameters.AddWithValue("$other", other.ToString("D"));
                command.Parameters.AddWithValue("$id", existing.Id.ToString("D"));
                command.Parameters.AddWithValue("$name", existing.Name);
                await command.ExecuteNonQueryAsync(cancellation);
            }
            await connection.CloseAsync();

            SqliteChessGameStore migrated = new(path);
            Assert.Equal(existing, Assert.Single(await migrated.ReadAnalysisLibraryAsync(owner, cancellation)));
            AnalysisStudyEntry white = new(Guid.NewGuid(), "Italian Game") { RepertoireSide = ChessColor.White };
            AnalysisStudyEntry black = new(Guid.NewGuid(), "French Defense") { RepertoireSide = ChessColor.Black };
            const string whiteLine = "1. e4 e5 2. Nf3 Nc6 3. Bc4 *";
            const string blackLine = "1. e4 e6 (1... c6) 2. d4 d5 *";
            await migrated.SaveAnalysisStudyAsync(owner, white, whiteLine, cancellation);
            await migrated.SaveAnalysisStudyAsync(owner, black, blackLine, cancellation);
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => migrated.SaveAnalysisStudyAsync(other, black, blackLine, cancellation));

            SqliteChessGameStore reopened = new(path);
            IReadOnlyList<AnalysisStudyEntry> entries = await reopened.ReadAnalysisLibraryAsync(owner, cancellation);
            Assert.Contains(white, entries);
            Assert.Contains(black, entries);
            Assert.Equal(blackLine, await reopened.ReadAnalysisStudyAsync(owner, black.Id, cancellation));
            Assert.Empty(await reopened.ReadAnalysisLibraryAsync(other, cancellation));

            AnalysisStudyEntry moved = black with { RepertoireSide = null };
            await reopened.SaveAnalysisStudyAsync(owner, moved, blackLine, cancellation);
            Assert.Contains(moved, await reopened.ReadAnalysisLibraryAsync(owner, cancellation));
        }
        finally
        {
            connection.Close();
            SqliteConnection.ClearPool(connection);
            File.Delete(path);
        }
    }
}
