using BlunderKind.Application;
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
                SELECT id, name FROM analysis_studies WHERE profile_id = $profile
                ORDER BY updated DESC, id DESC
                """;
            command.Parameters.AddWithValue("$profile", profileId.ToString("D"));
            using SqliteDataReader reader = command.ExecuteReader();
            List<AnalysisStudyEntry> entries = [];
            while (reader.Read())
                entries.Add(new(Guid.Parse(reader.GetString(0)), reader.GetString(1)));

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
        if (string.IsNullOrWhiteSpace(pgn) || pgn.Length > AnalysisStudy.MaximumPgnLength)
            throw new ArgumentException("The study must fit within 512,000 PGN characters.", nameof(pgn));

        return RunAsync(() =>
        {
            using SqliteConnection connection = Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = """
                INSERT INTO analysis_studies (id, profile_id, name, pgn, updated) VALUES ($id, $profile, $name, $pgn, $updated)
                ON CONFLICT(id) DO UPDATE SET name = excluded.name, pgn = excluded.pgn, updated = excluded.updated
                WHERE analysis_studies.profile_id = excluded.profile_id
                """;
            command.Parameters.AddWithValue("$id", entry.Id.ToString("D"));
            command.Parameters.AddWithValue("$profile", profileId.ToString("D"));
            command.Parameters.AddWithValue("$name", entry.Name);
            command.Parameters.AddWithValue("$pgn", pgn);
            command.Parameters.AddWithValue("$updated", DateTimeOffset.UtcNow.UtcTicks);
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
}
