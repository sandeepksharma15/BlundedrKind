using BlunderKind.Application;
using BlunderKind.Domain;

namespace BlunderKind.Intelligence;


public static class GameReviewer
{
    public static async Task<GameReview> ReviewAsync(ChessGameSave game, Func<IChessGame> createGame,
        Func<string, IChessGame> loadPosition, AnalyzeGamePositions analyze,
        IProgress<(int Done, int Total)> progress, CancellationToken cancellationToken)
    {
        IChessGame board = game.Settings.StartingFen is { } fen ? loadPosition(fen) : createGame();
        ChessPosition[] positions = new ChessPosition[game.Moves.Length + 1];
        string[] notation = new string[game.Moves.Length];
        positions[0] = board.Position;
        for (int index = 0; index < game.Moves.Length; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!board.TryPlay(new ChessMove(game.Moves[index])))
                throw new InvalidDataException("The saved game contains an illegal move.");

            notation[index] = board.LastMoveNotation ?? game.Moves[index];
            positions[index + 1] = board.Position;
        }

        int count = board.GetLegalMoves().Count == 0 ? game.Moves.Length : positions.Length;
        IReadOnlyList<ComputerMoveCandidate?> scores = await analyze(game.Moves, count, progress, cancellationToken)
            .ConfigureAwait(false);

        if (scores.Count != count || scores.All(score => score is null))
            throw new InvalidDataException("Stockfish did not return a usable review.");

        List<(ReviewMistake Mistake, int Priority, long Loss)> mistakes = [];
        for (int index = 0; index + 1 < scores.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (scores[index] is not { } best || scores[index + 1] is not { } reply
                || best.Move == game.Moves[index] || best.MateIn is <= 0)
            {
                continue;
            }

            long loss = (long)best.Centipawns + reply.Centipawns;
            (int priority, string reason) = (best.MateIn, reply.MateIn) switch
            {
                (_, > 0) => (3, "Allowed forced mate"),
                ( > 0, null) => (2, "Missed a forced mate"),
                (null, null) when loss >= 150 => (1, "Significantly worsened the position"),
                _ => (0, string.Empty)
            };
            if (priority == 0)
                continue;

            ChessMove better = new(best.Move);
            IChessGame alternate = loadPosition(positions[index].Fen);
            if (!alternate.TryPlay(better))
                continue;

            ReviewMistake mistake = new(index + 1, positions[index], positions[index + 1], alternate.Position,
                game.Moves[index], better.Uci, notation[index], alternate.LastMoveNotation ?? best.Move, reason);
            mistakes.Add((mistake, priority, loss));
        }

        const int maximumMistakes = 8;
        ReviewMistake[] highlights = [.. mistakes.OrderByDescending(item => item.Priority).ThenByDescending(item => item.Loss)
            .Take(maximumMistakes).Select(item => item.Mistake).OrderBy(mistake => mistake.Ply)];
        return new GameReview(GameReview.CurrentVersion, game.Moves, notation, positions, highlights);
    }
}
