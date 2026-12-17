using BlunderKind.Application;
using BlunderKind.Domain;
using Microsoft.Data.Sqlite;

namespace BlunderKind.Persistence;

public sealed partial class SqliteChessGameStore
{
    public Task<IReadOnlyList<RepertoireStudy>> ReadRepertoireStudiesAsync(Guid profileId, CancellationToken cancellationToken = default)
        => RunAsync<IReadOnlyList<RepertoireStudy>>(() =>
        {
            using SqliteConnection connection = Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = """
                SELECT id, name, repertoire_side, pgn FROM analysis_studies
                WHERE profile_id = $profile AND repertoire_side IS NOT NULL
                ORDER BY updated DESC, id DESC
                """;
            command.Parameters.AddWithValue("$profile", profileId.ToString("D"));
            using SqliteDataReader reader = command.ExecuteReader();
            List<RepertoireStudy> studies = [];
            while (reader.Read())
            {
                AnalysisStudyEntry entry = new(Guid.Parse(reader.GetString(0)), reader.GetString(1))
                {
                    RepertoireSide = (ChessColor)reader.GetInt32(2)
                };
                studies.Add(new(entry, reader.GetString(3)));
            }

            return studies;
        }, cancellationToken);

    public Task<IReadOnlyList<RepertoireReview>> ReadRepertoireReviewsAsync(Guid profileId, CancellationToken cancellationToken = default)
        => RunAsync<IReadOnlyList<RepertoireReview>>(() =>
        {
            using SqliteConnection connection = Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = """
                SELECT card_key, level, due FROM repertoire_reviews WHERE profile_id = $profile
                """;
            command.Parameters.AddWithValue("$profile", profileId.ToString("D"));
            using SqliteDataReader reader = command.ExecuteReader();
            List<RepertoireReview> reviews = [];
            while (reader.Read())
                reviews.Add(new(reader.GetString(0), reader.GetInt32(1), new DateTimeOffset(reader.GetInt64(2), TimeSpan.Zero)));

            return reviews;
        }, cancellationToken);

    public Task<bool> SaveRepertoireReviewAsync(Guid profileId, RepertoireReview review, RepertoireReview? previous,
        CancellationToken cancellationToken = default)
        => RunAsync(() =>
        {
            using SqliteConnection connection = Open();
            using SqliteCommand command = connection.CreateCommand();
            if (previous is null)
            {
                command.CommandText = """
                    INSERT INTO repertoire_reviews (profile_id, card_key, level, due) VALUES ($profile, $key, $level, $due)
                    ON CONFLICT(profile_id, card_key) DO NOTHING
                    """;
            }
            else
            {
                command.CommandText = """
                    UPDATE repertoire_reviews SET level = $level, due = $due
                    WHERE profile_id = $profile AND card_key = $key AND level = $previousLevel AND due = $previousDue
                    """;
                command.Parameters.AddWithValue("$previousLevel", previous.Level);
                command.Parameters.AddWithValue("$previousDue", previous.DueAt.UtcTicks);
            }

            command.Parameters.AddWithValue("$profile", profileId.ToString("D"));
            command.Parameters.AddWithValue("$key", review.CardKey);
            command.Parameters.AddWithValue("$level", review.Level);
            command.Parameters.AddWithValue("$due", review.DueAt.UtcTicks);
            return command.ExecuteNonQuery() == 1;
        }, cancellationToken);

    private static void MigrateRepertoireReviews(SqliteCommand command)
    {
        command.CommandText = """
            CREATE TABLE repertoire_reviews (
                profile_id TEXT NOT NULL REFERENCES local_profiles(id) ON DELETE CASCADE,
                card_key TEXT NOT NULL, level INTEGER NOT NULL CHECK (level >= 0), due INTEGER NOT NULL,
                PRIMARY KEY (profile_id, card_key)
            );
            PRAGMA user_version = 12;
            """;
        command.ExecuteNonQuery();
    }
}
