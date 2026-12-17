using BlunderKind.Application;
using BlunderKind.Domain;

namespace BlunderKind.Engine;

public static class UciComputerEngines
{
    public static IReadOnlyList<ComputerEngine> Discover(string stockfishPath, string berserkPath)
    {
        List<ComputerEngine> engines = [];
        AddIfPresent(engines, ComputerEngine.StockfishId, "Stockfish", stockfishPath);
        AddIfPresent(engines, ComputerEngine.BerserkId, "Berserk", berserkPath);
        return engines;
    }

    public static ComputerEngine Create(string id, string name, string path)
        => new(id, name,
            (moves, cancellationToken) => FindMoveAsync(path, moves, cancellationToken: cancellationToken),
            cancellationToken => ReadNameAsync(path, cancellationToken),
            id == ComputerEngine.StockfishId
                ? (moves, skillLevel, cancellationToken) => FindMoveAsync(path, moves, skillLevel: skillLevel, cancellationToken: cancellationToken)
                : null,
            id == ComputerEngine.StockfishId ? new StockfishEloControl(
                cancellationToken => ReadEloRangeAsync(path, cancellationToken),
                (moves, elo, cancellationToken) => FindMoveAsync(path, moves, targetElo: elo, cancellationToken: cancellationToken)) : null,
            id == ComputerEngine.StockfishId
                ? (moves, depth, count, cancellationToken) => FindCandidatesAsync(path, moves, depth, count, cancellationToken)
                : null,
            id == ComputerEngine.StockfishId
                ? (moves, count, progress, cancellationToken) => AnalyzePositionsAsync(path, moves, count, progress, cancellationToken)
                : null,
            id == ComputerEngine.StockfishId
                ? (moves, candidates, cancellationToken) => AnalyzeDestinationsAsync(path, moves, candidates, cancellationToken)
                : null,
            id == ComputerEngine.StockfishId
                ? (position, depth, count, cancellationToken) => AnalyzePositionAsync(path, position, depth, count, cancellationToken)
                : null);

    private static void AddIfPresent(List<ComputerEngine> engines, string id, string name, string path)
    {
        if (File.Exists(path))
            engines.Add(Create(id, name, path));
    }

    private static Task<string> ReadNameAsync(string path, CancellationToken cancellationToken)
        => Task.Run(async () =>
        {
            await using UciEngineProcess engine = await UciEngineProcess.StartAsync(path, null, null, 1, cancellationToken).ConfigureAwait(false);
            return engine.Name;
        }, cancellationToken);

    private static Task<StockfishEloRange?> ReadEloRangeAsync(string path, CancellationToken cancellationToken)
        => Task.Run(async () =>
        {
            await using UciEngineProcess engine = await UciEngineProcess.StartAsync(path, null, null, 1, cancellationToken).ConfigureAwait(false);
            return engine.EloRange;
        }, cancellationToken);

    private static Task<ComputerMoveCandidates> FindCandidatesAsync(string path, IReadOnlyList<string> moves,
        int depth, int count, CancellationToken cancellationToken)
        => Task.Run(async () =>
        {
            await using UciEngineProcess engine = await UciEngineProcess.StartAsync(path, null, null, count, cancellationToken)
                .ConfigureAwait(false);
            UciCandidates candidates = new(depth);
            string best = await engine.FindMoveAsync(moves, depth, candidates.Read, null, cancellationToken).ConfigureAwait(false);
            return new ComputerMoveCandidates(best, candidates.Moves);
        }, cancellationToken);

    private static Task<ComputerMoveCandidates> AnalyzePositionAsync(string path, ChessPosition position,
        int depth, int count, CancellationToken cancellationToken)
        => Task.Run(async () =>
        {
            await using UciEngineProcess engine = await UciEngineProcess.StartAsync(path, cancellationToken, candidateCount: count)
                .ConfigureAwait(false);
            UciCandidates candidates = new();
            string best = await engine.FindPositionMoveAsync(position.Fen, depth, candidates.Read, cancellationToken)
                .ConfigureAwait(false);
            return new ComputerMoveCandidates(best, candidates.Moves);
        }, cancellationToken);

    private static Task<IReadOnlyList<ComputerMoveCandidate?>> AnalyzePositionsAsync(string path, string[] moves,
        int positionCount, IProgress<(int Done, int Total)> progress, CancellationToken cancellationToken)
        => Task.Run<IReadOnlyList<ComputerMoveCandidate?>>(async () =>
        {
            const int depth = 11;
            await using UciEngineProcess engine = await UciEngineProcess.StartAsync(path, null, null, 1, cancellationToken).ConfigureAwait(false);
            ComputerMoveCandidate?[] scores = new ComputerMoveCandidate?[positionCount];
            for (int ply = 0; ply < positionCount; ply++)
            {
                UciCandidates candidates = new(depth);
                string best = await engine.FindMoveAsync(new ArraySegment<string>(moves, 0, ply), depth, candidates.Read, null, cancellationToken).ConfigureAwait(false);
                scores[ply] = candidates.Moves.FirstOrDefault(candidate => candidate.Move == best);
                progress.Report((ply + 1, positionCount));
            }

            return scores;
        }, cancellationToken);

    private static Task<LegalDestinationScores> AnalyzeDestinationsAsync(string path, IReadOnlyList<string> moves,
        IReadOnlyList<ChessMove> candidates, CancellationToken cancellationToken)
        => Task.Run(async () =>
        {
            await using UciEngineProcess engine = await UciEngineProcess.StartAsync(path, null, null, 1, cancellationToken).ConfigureAwait(false);
            const int depth = 8;
            ComputerMoveCandidate best = await ReadScoreAsync(engine, moves, depth, null, cancellationToken).ConfigureAwait(false)
                ?? throw new InvalidDataException("Stockfish did not score its preferred move.");

            List<ComputerMoveCandidate> scores = [];
            foreach (IGrouping<string, ChessMove> destination in candidates.GroupBy(move => move.Uci[2..4]))
            {
                string[] allowed = [.. destination.Select(move => move.Uci)];
                ComputerMoveCandidate? score = allowed.Contains(best.Move) ? best
                    : await ReadScoreAsync(engine, moves, depth, allowed, cancellationToken).ConfigureAwait(false);
                if (score is not null && allowed.Contains(score.Move))
                    scores.Add(score);
            }

            return new LegalDestinationScores(best, scores);
        }, cancellationToken);

    private static async Task<ComputerMoveCandidate?> ReadScoreAsync(UciEngineProcess engine,
        IReadOnlyList<string> moves, int depth, IReadOnlyList<string>? searchMoves, CancellationToken cancellationToken)
    {
        UciCandidates candidates = new(depth);
        string best = await engine.FindMoveAsync(moves, depth, candidates.Read, searchMoves, cancellationToken).ConfigureAwait(false);
        return candidates.Moves.FirstOrDefault(candidate => candidate.Move == best);
    }

    private static Task<string> FindMoveAsync(string path, IReadOnlyList<string> moves,
        CancellationToken cancellationToken, int? skillLevel = null, int? targetElo = null)
        => Task.Run(async () =>
        {
            await using UciEngineProcess engine = await UciEngineProcess.StartAsync(path, skillLevel, targetElo, 1, cancellationToken).ConfigureAwait(false);
            return await engine.FindMoveAsync(moves, skillLevel is null && targetElo is null ? 8 : 12, null, null, cancellationToken).ConfigureAwait(false);
        }, cancellationToken);
}
