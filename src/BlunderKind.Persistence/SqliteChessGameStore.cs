using System.Text.Json;
using System.Text.Json.Serialization;
using BlunderKind.Application;
using Microsoft.Data.Sqlite;

namespace BlunderKind.Persistence;

public sealed class SqliteChessGameStore : IChessGameStore
{
    #region Fields

    private readonly string _path;
    private readonly SemaphoreSlim _operations = new(1);

    #endregion

    #region Constructors

    public SqliteChessGameStore(string path)
    {
        _path = Path.GetFullPath(path);
    }

    #endregion

    #region Methods

    public Task<IReadOnlyList<ChessGameSave>> ReadUnfinishedAsync(CancellationToken cancellationToken = default)
        => RunAsync<IReadOnlyList<ChessGameSave>>(() =>
        {
            using SqliteConnection connection = Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "SELECT data FROM chess_saves WHERE finished = 0 ORDER BY updated DESC, id DESC";
            using SqliteDataReader reader = command.ExecuteReader();
            List<ChessGameSave> games = [];
            while (reader.Read())
            {
                ChessGameSave? game = JsonSerializer.Deserialize(reader.GetString(0), GameSaveJsonContext.Default.ChessGameSave);
                if (game is not null)
                    games.Add(game);
            }

            return games;
        }, cancellationToken);

    public Task SaveAsync(ChessGameSave game, CancellationToken cancellationToken = default)
        => RunAsync(() =>
        {
            using SqliteConnection connection = Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = """
                INSERT INTO chess_saves (id, updated, finished, data) VALUES ($id, $updated, $finished, $data)
                ON CONFLICT(id) DO UPDATE SET updated = excluded.updated, finished = excluded.finished, data = excluded.data
                """;
            command.Parameters.AddWithValue("$id", game.Id.ToString("D"));
            command.Parameters.AddWithValue("$updated", game.UpdatedAt.UtcTicks);
            command.Parameters.AddWithValue("$finished", game.Outcome is not null);
            command.Parameters.AddWithValue("$data", JsonSerializer.Serialize(game, GameSaveJsonContext.Default.ChessGameSave));
            return command.ExecuteNonQuery();
        }, cancellationToken);

    private async Task<T> RunAsync<T>(Func<T> operation, CancellationToken cancellationToken)
    {
        await _operations.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            // Microsoft.Data.Sqlite executes its I/O synchronously, including its async methods.
            return await Task.Run(operation, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _operations.Release();
        }
    }

    private SqliteConnection Open()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        SqliteConnectionStringBuilder settings = new() { DataSource = _path };
        SqliteConnection connection = new(settings.ToString());
        try
        {
            connection.Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = """
                CREATE TABLE IF NOT EXISTS chess_saves (
                    id TEXT PRIMARY KEY,
                    updated INTEGER NOT NULL,
                    finished INTEGER NOT NULL,
                    data TEXT NOT NULL
                )
                """;
            command.ExecuteNonQuery();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    #endregion
}

[JsonSerializable(typeof(ChessGameSave))]
internal sealed partial class GameSaveJsonContext : JsonSerializerContext
{
}
