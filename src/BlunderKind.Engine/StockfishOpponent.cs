namespace BlunderKind.Engine;

public static class StockfishOpponent
{
    public static Task<string> FindMoveAsync(string path, IReadOnlyList<string> moves, CancellationToken cancellationToken)
        => Task.Run(async () =>
        {
            await using StockfishProcess engine = await StockfishProcess.StartAsync(path, cancellationToken).ConfigureAwait(false);
            return await engine.FindMoveAsync(moves, 8, cancellationToken).ConfigureAwait(false);
        }, cancellationToken);
}
