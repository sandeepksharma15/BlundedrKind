using BlunderKind.Application;
using Microsoft.Data.Sqlite;

namespace BlunderKind.Persistence;

public sealed partial class SqliteChessGameStore
{
    public Task<IReadOnlyList<LessonProgress>> ReadLessonProgressAsync(Guid profileId, CancellationToken cancellationToken = default)
        => RunAsync<IReadOnlyList<LessonProgress>>(() =>
        {
            using SqliteConnection connection = Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = """
                SELECT track, lesson, next_exercise, completed FROM lesson_progress
                WHERE profile_id = $profile ORDER BY visited DESC, track, lesson
                """;
            command.Parameters.AddWithValue("$profile", profileId.ToString("D"));
            using SqliteDataReader reader = command.ExecuteReader();
            List<LessonProgress> progress = [];
            while (reader.Read())
                progress.Add(new(reader.GetString(0), reader.GetString(1), reader.GetInt32(2), reader.GetBoolean(3)));

            return progress;
        }, cancellationToken);

    public Task SaveLessonProgressAsync(Guid profileId, LessonProgress progress, CancellationToken cancellationToken = default)
        => RunAsync(() =>
        {
            using SqliteConnection connection = Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = """
                INSERT INTO lesson_progress (profile_id, track, lesson, next_exercise, completed, visited)
                    VALUES ($profile, $track, $lesson, $next, $completed,
                        (SELECT COALESCE(MAX(visited), 0) + 1 FROM lesson_progress WHERE profile_id = $profile))
                ON CONFLICT(profile_id, track, lesson) DO UPDATE SET
                    next_exercise = MAX(lesson_progress.next_exercise, excluded.next_exercise),
                    completed = MAX(lesson_progress.completed, excluded.completed),
                    visited = excluded.visited
                """;
            command.Parameters.AddWithValue("$profile", profileId.ToString("D"));
            command.Parameters.AddWithValue("$track", progress.Track);
            command.Parameters.AddWithValue("$lesson", progress.Lesson);
            command.Parameters.AddWithValue("$next", progress.NextExercise);
            command.Parameters.AddWithValue("$completed", progress.Completed);
            return command.ExecuteNonQuery();
        }, cancellationToken);

    private static void MigrateLessonProgress(SqliteCommand command)
    {
        command.CommandText = """
            CREATE TABLE lesson_progress (
                profile_id TEXT NOT NULL REFERENCES local_profiles(id) ON DELETE CASCADE,
                track TEXT NOT NULL, lesson TEXT NOT NULL,
                next_exercise INTEGER NOT NULL CHECK (next_exercise >= 0),
                completed INTEGER NOT NULL CHECK (completed IN (0, 1)),
                visited INTEGER NOT NULL, PRIMARY KEY (profile_id, track, lesson)
            );
            PRAGMA user_version = 13;
            """;
        command.ExecuteNonQuery();
    }
}
