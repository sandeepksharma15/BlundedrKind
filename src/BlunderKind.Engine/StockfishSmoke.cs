namespace BlunderKind.Engine;

public static class StockfishSmoke
{
    public static async Task VerifyAsync(string executablePath, Action<string> report)
    {
        UciEngineProcess engine = await UciEngineProcess.StartAsync(executablePath).ConfigureAwait(false);
        string reply;
        await using (engine.ConfigureAwait(false))
        {
            reply = await VerifySessionAsync(engine, report).ConfigureAwait(false);
        }

        report($"PASS: {reply} from the same engine session after 1.e4.");
    }

    private static async Task<string> VerifySessionAsync(UciEngineProcess engine, Action<string> report)
    {
        if (!engine.Name.StartsWith("Stockfish", StringComparison.Ordinal))
            throw new InvalidDataException($"Expected Stockfish, got {engine.Name}.");

        report($"Ready: {engine.Name}.");
        string move = await engine.FindMoveAsync([], 6).ConfigureAwait(false);
        AssertOpeningMove(move, '2', '3', '4', "b1a3", "b1c3", "g1f3", "g1h3");
        report($"Move: {move}.");

        using CancellationTokenSource cancellation = new();
        try
        {
            await engine.FindMoveAsync([], null, _ => cancellation.Cancel(), null, cancellation.Token)
                .ConfigureAwait(false);
            throw new InvalidOperationException("The infinite search finished without being cancelled.");
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            report("Cancelled: sent stop after search output and drained bestmove.");
        }

        // Black to move, so a buffered reply from the cancelled White search cannot pass.
        string reply = await engine.FindMoveAsync(["e2e4"], 6).ConfigureAwait(false);
        AssertOpeningMove(reply, '7', '6', '5', "b8a6", "b8c6", "g8f6", "g8h6");
        return reply;
    }

    private static void AssertOpeningMove(
        string move, char pawnRank, char singleStep, char doubleStep, params string[] knightMoves)
    {
        bool isPawnMove = move.Length == 4 && move[0] == move[2] && move[1] == pawnRank
            && (move[3] == singleStep || move[3] == doubleStep);
        if (!isPawnMove && !knightMoves.Contains(move, StringComparer.Ordinal))
            throw new InvalidDataException($"Expected a legal opening move, got {move}.");
    }
}
