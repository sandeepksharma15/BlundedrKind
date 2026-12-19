using System.Text.Json;
using BlunderKind.Application;
using Microsoft.Data.Sqlite;

namespace BlunderKind.Persistence;

public sealed partial class SqliteChessGameStore
{
    public Task<IReadOnlyList<StockfishOpponent>> ReadCustomOpponentsAsync(Guid profileId, CancellationToken cancellationToken = default)
        => RunAsync<IReadOnlyList<StockfishOpponent>>(() =>
        {
            using SqliteConnection connection = Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "SELECT data FROM custom_opponents WHERE profile_id = $profile ORDER BY name, id";
            command.Parameters.AddWithValue("$profile", profileId.ToString("D"));
            using SqliteDataReader reader = command.ExecuteReader();
            List<StockfishOpponent> opponents = [];
            while (reader.Read())
            {
                if (JsonSerializer.Deserialize(reader.GetString(0), GameSaveJsonContext.Default.StockfishOpponent) is { } opponent)
                    opponents.Add(opponent);
            }

            return opponents;
        }, cancellationToken);

    public Task SaveCustomOpponentAsync(Guid profileId, StockfishOpponent opponent, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParseExact(opponent.Id, "N", out _) || StockfishOpponent.Find(opponent.PortraitId) is null
            || opponent.Name.Length is < 1 or > 40 || opponent.Name.Any(char.IsControl)
            || opponent.EstimatedElo is < 0 or > 4000 || !Enum.IsDefined(opponent.Style))
        {
            throw new ArgumentException("The custom personality is invalid.", nameof(opponent));
        }

        return RunAsync(() =>
        {
            using SqliteConnection connection = Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = """
                INSERT INTO custom_opponents (profile_id, id, name, data) VALUES ($profile, $id, $name, $data)
                ON CONFLICT(profile_id, id) DO UPDATE SET name = excluded.name, data = excluded.data
                """;
            command.Parameters.AddWithValue("$profile", profileId.ToString("D"));
            command.Parameters.AddWithValue("$id", opponent.Id);
            command.Parameters.AddWithValue("$name", opponent.Name);
            command.Parameters.AddWithValue("$data", JsonSerializer.Serialize(opponent, GameSaveJsonContext.Default.StockfishOpponent));
            return command.ExecuteNonQuery();
        }, cancellationToken);
    }

    private static void MigrateCustomOpponents(SqliteCommand command)
    {
        command.CommandText = """
            CREATE TABLE custom_opponents (
                profile_id TEXT NOT NULL REFERENCES local_profiles(id) ON DELETE CASCADE,
                id TEXT NOT NULL, name TEXT NOT NULL COLLATE NOCASE, data TEXT NOT NULL,
                PRIMARY KEY (profile_id, id)
            );
            PRAGMA user_version = 14;
            """;
        command.ExecuteNonQuery();
    }
}
