using BlunderKind.Domain;

namespace BlunderKind.Application;

public static class LocalChessGameSmoke
{
    public static ChessOutcome Verify(IChessGame board)
    {
        LocalChessGame game = new(board);
        if (game.GetLegalMoves().Count != 20 || game.TryPlay(new ChessMove("e2e5")))
            throw new InvalidOperationException("The standard starting position did not validate correctly.");

        foreach (string uci in new[] { "e2e4", "f7f6", "d2d4", "g7g5", "d1h5" })
        {
            if (!game.TryPlay(new ChessMove(uci)))
                throw new InvalidOperationException($"The smoke game rejected {uci}.");
        }

        if (game.Outcome is not { Reason: ChessEndReason.Checkmate, Winner: ChessColor.White } outcome
            || game.GetLegalMoves().Count != 0)
        {
            throw new InvalidOperationException("The smoke game did not end in checkmate for White.");
        }

        if (game.TryPlay(new ChessMove("e8f7")) || !board.ToPgn().Contains("Qh5#", StringComparison.Ordinal))
            throw new InvalidOperationException("The completed game did not preserve its checkmate result.");

        return outcome;
    }
}
