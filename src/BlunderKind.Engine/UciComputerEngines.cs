using BlunderKind.Application;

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
        => new(id, name, (moves, cancellationToken) => FindMoveAsync(path, moves, cancellationToken),
            cancellationToken => ReadNameAsync(path, cancellationToken));

    private static void AddIfPresent(List<ComputerEngine> engines, string id, string name, string path)
    {
        if (File.Exists(path))
            engines.Add(Create(id, name, path));
    }

    private static Task<string> ReadNameAsync(string path, CancellationToken cancellationToken)
        => Task.Run(async () =>
        {
            await using UciEngineProcess engine = await UciEngineProcess.StartAsync(path, cancellationToken).ConfigureAwait(false);
            return engine.Name;
        }, cancellationToken);

    private static Task<string> FindMoveAsync(string path, IReadOnlyList<string> moves, CancellationToken cancellationToken)
        => Task.Run(async () =>
        {
            await using UciEngineProcess engine = await UciEngineProcess.StartAsync(path, cancellationToken).ConfigureAwait(false);
            return await engine.FindMoveAsync(moves, 8, cancellationToken).ConfigureAwait(false);
        }, cancellationToken);
}
