using BlunderKind.Application;
using Microsoft.Data.Sqlite;

namespace BlunderKind.Persistence;

public sealed partial class SqliteChessGameStore
{
    public Task<LocalEloRating?> ReadLocalRatingAsync(Guid profileId, CancellationToken cancellationToken = default)
        => RunAsync<LocalEloRating?>(() =>
        {
            using SqliteConnection connection = Open();
            return ReplayRating(connection, profileId).LastOrDefault().Change?.After;
        }, cancellationToken);

    public Task<IReadOnlyDictionary<Guid, LocalRatingChange>> ReadLocalRatingChangesAsync(Guid profileId, Guid? gameId = null,
        CancellationToken cancellationToken = default)
        => RunAsync<IReadOnlyDictionary<Guid, LocalRatingChange>>(() =>
        {
            using SqliteConnection connection = Open();
            Dictionary<Guid, LocalRatingChange> changes = [];
            foreach ((Guid id, LocalRatingChange change) in ReplayRating(connection, profileId))
            {
                if (gameId is null || id == gameId)
                {
                    changes.Add(id, change);
                    if (gameId is not null)
                        break;
                }
            }

            return changes;
        }, cancellationToken);

    private static IEnumerable<(Guid GameId, LocalRatingChange Change)> ReplayRating(SqliteConnection connection, Guid profileId)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT r.game_id, r.opponent_elo, r.half_points FROM local_rating_results AS r
            JOIN chess_saves AS s ON s.id = r.game_id
            WHERE s.profile_id = $profile ORDER BY r.sequence
            """;
        command.Parameters.AddWithValue("$profile", profileId.ToString("D"));
        using SqliteDataReader reader = command.ExecuteReader();
        LocalEloRating? rating = null;
        while (reader.Read())
        {
            LocalRatingChange change = LocalRating.CalculateChange(rating, reader.GetInt32(1), reader.GetInt32(2));
            rating = change.After;
            yield return (Guid.Parse(reader.GetString(0)), change);
        }
    }

    private static void SaveRatingResult(SqliteCommand command, ChessGameSave game, int halfPoints)
    {
        command.Parameters.Clear();
        command.CommandText = """
            INSERT INTO local_rating_results (game_id, opponent_elo, half_points, version)
                VALUES ($game, $opponent, $points, $version) ON CONFLICT(game_id) DO NOTHING
            """;
        command.Parameters.AddWithValue("$game", game.Id.ToString("D"));
        command.Parameters.AddWithValue("$opponent", game.Settings.RatedMatch!.OpponentElo);
        command.Parameters.AddWithValue("$points", halfPoints);
        command.Parameters.AddWithValue("$version", game.Settings.RatedMatch.Version);
        command.ExecuteNonQuery();
    }

    private static void MigrateLocalRating(SqliteCommand command)
    {
        command.CommandText = """
            CREATE TABLE local_rating_results (
                sequence INTEGER PRIMARY KEY, game_id TEXT NOT NULL UNIQUE REFERENCES chess_saves(id) ON DELETE CASCADE,
                opponent_elo INTEGER NOT NULL, half_points INTEGER NOT NULL CHECK (half_points BETWEEN 0 AND 2),
                version INTEGER NOT NULL
            );
            PRAGMA user_version = 15;
            """;
        command.ExecuteNonQuery();
    }
}
