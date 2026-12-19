using BlunderKind.Domain;

namespace BlunderKind.Application;

public sealed record OpeningContinuation(ChessMove Move, string Notation, IReadOnlyList<OpeningPosition> Openings);

public sealed record OpeningExplorerPosition(
    IReadOnlyList<OpeningPosition> Openings,
    IReadOnlyList<OpeningContinuation> Continuations);

public sealed class OpeningExplorer
{
    private readonly Dictionary<string, OpeningExplorerPosition> _positions;

    public OpeningExplorer(Func<IChessGame> createGame, IEnumerable<OpeningPosition> openings)
    {
        Dictionary<string, PositionIndex> positions = [with(StringComparer.Ordinal)];

        foreach (OpeningPosition opening in openings)
        {
            IChessGame board = createGame();
            foreach (string coordinates in opening.Moves)
            {
                PositionIndex source = GetPosition(positions, board.Position.RepetitionKey);
                ChessMove move = new(coordinates);
                if (!board.TryPlay(move))
                    throw new InvalidDataException($"{opening.Name} contains an illegal move: {coordinates}.");

                if (!source.Continuations.TryGetValue(move, out ContinuationIndex? continuation))
                {
                    continuation = new ContinuationIndex(board.LastMoveNotation ?? coordinates);
                    source.Continuations.Add(move, continuation);
                }

                if (!continuation.Openings.Contains(opening))
                    continuation.Openings.Add(opening);
            }

            GetPosition(positions, board.Position.RepetitionKey).Openings.Add(opening);
        }

        _positions = positions.ToDictionary(pair => pair.Key, pair => new OpeningExplorerPosition(
            [.. pair.Value.Openings.OrderBy(opening => opening.Name, StringComparer.Ordinal)],
            [.. pair.Value.Continuations.OrderBy(entry => entry.Value.Notation, StringComparer.Ordinal)
                .Select(entry => new OpeningContinuation(entry.Key, entry.Value.Notation,
                    [.. entry.Value.Openings.OrderBy(opening => opening.Name, StringComparer.Ordinal)]))]),
            StringComparer.Ordinal);
    }

    // The key excludes move counters and preserves rights that can change the legal continuations.
    public OpeningExplorerPosition? Find(ChessPosition position) => _positions.GetValueOrDefault(position.RepetitionKey);

    private static PositionIndex GetPosition(Dictionary<string, PositionIndex> positions, string key)
    {
        if (!positions.TryGetValue(key, out PositionIndex? position))
        {
            position = new();
            positions.Add(key, position);
        }

        return position;
    }

    private sealed record ContinuationIndex(string Notation)
    {
        public List<OpeningPosition> Openings { get; } = [];
    }

    private sealed class PositionIndex
    {
        public List<OpeningPosition> Openings { get; } = [];

        public Dictionary<ChessMove, ContinuationIndex> Continuations { get; } = [];
    }
}
