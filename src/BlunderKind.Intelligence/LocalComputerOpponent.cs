using System.Diagnostics;
using BlunderKind.Application;
using BlunderKind.Domain;

namespace BlunderKind.Intelligence;

/// <summary>Provides a bounded, in-process opponent for hosts without a UCI executable.</summary>
public static class LocalComputerOpponent
{
    public static ComputerEngine Create(Func<IChessGame> createGame, Func<string, IChessGame> loadPosition)
        => CreateEngine(createGame, loadPosition, null);

    private const string _id = "blunderkind-local";
    private const string _name = "BlunderKind";

    private static ComputerEngine CreateEngine(Func<IChessGame> createGame, Func<string, IChessGame> loadPosition,
        string? startingFen)
        => new ComputerEngine(_id, _name, (moves, cancellationToken) => Task.Run(() =>
        {
            LocalChessGame game = new(startingFen is null ? createGame() : loadPosition(startingFen));
            foreach (string uci in moves)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!game.TryPlay(new ChessMove(uci)))
                    throw new InvalidDataException("The move history contains an illegal move.");
            }

            IReadOnlyList<ChessMove> legalMoves = game.GetLegalMoves();
            if (legalMoves.Count == 0)
                throw new InvalidOperationException("There is no legal move in this position.");

            return new Search(loadPosition, cancellationToken).FindMove(game.Position, legalMoves).Uci;
        }, cancellationToken))
        {
            FromPosition = fen => CreateEngine(createGame, loadPosition, fen)
        };

    private sealed class Search(Func<string, IChessGame> loadPosition, CancellationToken cancellationToken)
    {
        private const int _mateScore = 100_000;
        private const int _maxDepth = 3;
        private const int _maxPositions = 3_000;
        private static readonly TimeSpan _timeLimit = TimeSpan.FromMilliseconds(400);
        private readonly long _started = Stopwatch.GetTimestamp();
        private int _positions;

        public ChessMove FindMove(ChessPosition position, IReadOnlyList<ChessMove> moves)
        {
            ChessMove[] ordered = OrderMoves(position.ReadPieces(), moves);
            ChessMove best = ordered[0];
            for (int depth = 1; depth <= _maxDepth; depth++)
            {
                ChessMove candidate = best;
                int score = -_mateScore;
                try
                {
                    foreach (ChessMove move in ordered)
                    {
                        CheckBudget();
                        int value = -Score(Play(position, move), depth - 1, 1, -_mateScore, -score);
                        if (value > score)
                        {
                            score = value;
                            candidate = move;
                        }

                        if (score == _mateScore - 1)
                            return candidate;
                    }
                }
                catch (SearchLimitReached)
                {
                    return depth == 1 ? candidate : best;
                }

                best = candidate;
                int index = Array.IndexOf(ordered, best);
                (ordered[0], ordered[index]) = (ordered[index], ordered[0]);
            }

            return best;
        }

        private int Score(IChessGame game, int depth, int ply, int alpha, int beta)
        {
            CheckBudget();
            ChessPosition position = game.Position;
            if (game.BoardOutcome is { } outcome)
                return outcome.Winner is null ? 0 : outcome.Winner == position.SideToMove ? _mateScore - ply : ply - _mateScore;

            if (position.HalfmoveClock >= 150)
                return 0;

            char[] pieces = position.ReadPieces();
            if (depth == 0)
                return EvaluateMaterialAndCenter(position.SideToMove, pieces);

            int best = -_mateScore;
            foreach (ChessMove move in OrderMoves(pieces, game.GetLegalMoves()))
            {
                int score = -Score(Play(position, move), depth - 1, ply + 1, -beta, -alpha);
                best = Math.Max(best, score);
                alpha = Math.Max(alpha, score);
                if (alpha >= beta)
                    break;
            }

            return best;
        }

        private IChessGame Play(ChessPosition position, ChessMove move)
        {
            IChessGame game = loadPosition(position.Fen);
            if (!game.TryPlay(move))
                throw new InvalidOperationException("A search move could not be played.");

            return game;
        }

        private void CheckBudget()
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (++_positions > _maxPositions || Stopwatch.GetElapsedTime(_started) >= _timeLimit)
                throw new SearchLimitReached();
        }

        private static ChessMove[] OrderMoves(char[] pieces, IReadOnlyList<ChessMove> moves)
            => [.. moves.OrderByDescending(move => MovePriority(pieces, move.Uci))];

        private static int MovePriority(char[] pieces, string move)
        {
            char from = pieces[('8' - move[1]) * 8 + move[0] - 'a'];
            char to = pieces[('8' - move[3]) * 8 + move[2] - 'a'];
            int capture = to != '\0' && char.IsUpper(from) != char.IsUpper(to) ? PieceValue(to) : 0;
            return capture + (move.Length == 5 ? PieceValue(move[4]) - PieceValue(from) : 0);
        }

        private static int EvaluateMaterialAndCenter(ChessColor turn, char[] pieces)
        {
            int score = 0;
            for (int index = 0; index < pieces.Length; index++)
            {
                char piece = pieces[index];
                if (piece == '\0')
                    continue;

                int center = 14 - Math.Abs(index % 8 * 2 - 7) - Math.Abs(index / 8 * 2 - 7);
                int value = PieceValue(piece) + (char.ToLowerInvariant(piece) switch
                {
                    'n' or 'b' => 3 * center,
                    'p' => 2 * center,
                    _ => 0
                });
                score += char.IsUpper(piece) ? value : -value;
            }

            return turn == ChessColor.White ? score : -score;
        }

        private static int PieceValue(char piece) => char.ToLowerInvariant(piece) switch
        {
            'p' => 100,
            'n' => 320,
            'b' => 330,
            'r' => 500,
            'q' => 900,
            _ => 0
        };

        private sealed class SearchLimitReached : Exception;
    }
}
