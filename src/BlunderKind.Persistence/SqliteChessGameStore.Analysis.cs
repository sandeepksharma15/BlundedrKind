using BlunderKind.Application;
using BlunderKind.Domain;
using Microsoft.Data.Sqlite;

namespace BlunderKind.Persistence;

public sealed partial class SqliteChessGameStore
{
    public Task<IReadOnlyList<AnalysisStudyEntry>> ReadAnalysisLibraryAsync(Guid profileId, CancellationToken cancellationToken = default)
        => RunAsync<IReadOnlyList<AnalysisStudyEntry>>(() =>
        {
            using SqliteConnection connection = Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = """
                SELECT id, name, repertoire_side FROM analysis_studies WHERE profile_id = $profile
                ORDER BY updated DESC, id DESC
                """;
            command.Parameters.AddWithValue("$profile", profileId.ToString("D"));
            using SqliteDataReader reader = command.ExecuteReader();
            List<AnalysisStudyEntry> entries = [];
            while (reader.Read())
                entries.Add(new(Guid.Parse(reader.GetString(0)), reader.GetString(1))
                {
                    RepertoireSide = reader.IsDBNull(2) ? null : (ChessColor)reader.GetInt32(2)
                });

            return entries;
        }, cancellationToken);

    public Task<string?> ReadAnalysisStudyAsync(Guid profileId, Guid studyId, CancellationToken cancellationToken = default)
        => RunAsync(() =>
        {
            using SqliteConnection connection = Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "SELECT pgn FROM analysis_studies WHERE profile_id = $profile AND id = $id";
            command.Parameters.AddWithValue("$profile", profileId.ToString("D"));
            command.Parameters.AddWithValue("$id", studyId.ToString("D"));
            return command.ExecuteScalar() as string;
        }, cancellationToken);

    public Task SaveAnalysisStudyAsync(Guid profileId, AnalysisStudyEntry entry, string pgn, CancellationToken cancellationToken = default)
    {
        if (entry.Name.Length is 0 or > 80 || entry.Name.Any(char.IsControl))
            throw new ArgumentException("Enter a study name with 1 to 80 characters.", nameof(entry));
        if (entry.RepertoireSide is not (null or ChessColor.White or ChessColor.Black))
            throw new ArgumentOutOfRangeException(nameof(entry), "Choose a valid repertoire color.");
        if (string.IsNullOrWhiteSpace(pgn) || pgn.Length > AnalysisStudy.MaximumPgnLength)
            throw new ArgumentException("The study must fit within 512,000 PGN characters.", nameof(pgn));

        return RunAsync(() =>
        {
            using SqliteConnection connection = Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = """
                INSERT INTO analysis_studies (id, profile_id, name, pgn, updated, repertoire_side)
                VALUES ($id, $profile, $name, $pgn, $updated, $repertoireSide)
                ON CONFLICT(id) DO UPDATE SET name = excluded.name, pgn = excluded.pgn, updated = excluded.updated,
                    repertoire_side = excluded.repertoire_side
                WHERE analysis_studies.profile_id = excluded.profile_id
                """;
            command.Parameters.AddWithValue("$id", entry.Id.ToString("D"));
            command.Parameters.AddWithValue("$profile", profileId.ToString("D"));
            command.Parameters.AddWithValue("$name", entry.Name);
            command.Parameters.AddWithValue("$pgn", pgn);
            command.Parameters.AddWithValue("$updated", DateTimeOffset.UtcNow.UtcTicks);
            command.Parameters.AddWithValue("$repertoireSide", entry.RepertoireSide is { } side ? (int)side : DBNull.Value);
            if (command.ExecuteNonQuery() != 1)
                throw new InvalidOperationException("The study belongs to another profile.");

            return true;
        }, cancellationToken);
    }

    private static void MigrateAnalysisLibrary(SqliteCommand command)
    {
        command.CommandText = """
            CREATE TABLE analysis_studies (
                id TEXT PRIMARY KEY, profile_id TEXT NOT NULL REFERENCES local_profiles(id) ON DELETE CASCADE,
                name TEXT NOT NULL, pgn TEXT NOT NULL, updated INTEGER NOT NULL
            );
            CREATE INDEX analysis_studies_by_profile ON analysis_studies (profile_id, updated DESC, id DESC);
            PRAGMA user_version = 6;
            """;
        command.ExecuteNonQuery();
    }

    private static void MigrateRepertoire(SqliteCommand command)
    {
        command.CommandText = """
            ALTER TABLE analysis_studies ADD COLUMN repertoire_side INTEGER CHECK (repertoire_side IN (0, 1));
            PRAGMA user_version = 11;
            """;
        command.ExecuteNonQuery();
    }
}
