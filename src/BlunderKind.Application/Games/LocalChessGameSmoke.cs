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

    public static string VerifyAdjudication(Func<string, IChessGame> fromFen)
    {
        const string locked = "2b1k3/8/8/1p1p1p1p/1P1P1P1P/8/8/2B1K3 w - - 0 1";
        const string beforeLock = "2b1k3/8/7p/1p1p1p2/1P1P1P1P/8/8/2B1K3 b - - 0 1";
        const string fullSearch = "2k5/6p1/6P1/6PK/6P1/6PR/7P/8 b - - 0 1";
        const string whiteToMove = "Bb1k1b2/bKp1p1p1/1pP1P1P1/pP6/6P1/P7/8/8 w - - 0 1";
        const string blackToMove = "Bb2kb2/bKp1p1p1/1pP1P1P1/pP6/6P1/P7/8/8 b - - 0 1";

        LocalChessGame dead = new(fromFen(locked));
        if (dead.Outcome != new ChessOutcome(ChessEndReason.DeadPosition) || dead.FlagOnTime(ChessColor.White))
            throw new InvalidOperationException("The locked board should already be drawn.");

        LocalChessGame locksAfterMove = new(fromFen(beforeLock));
        if (locksAfterMove.Outcome is not null || !locksAfterMove.TryPlay(new ChessMove("h6h5"))
            || locksAfterMove.Outcome != new ChessOutcome(ChessEndReason.DeadPosition))
        {
            throw new InvalidOperationException("A legal move into the pawn lock should end the game immediately.");
        }

        LocalChessGame deepDead = new(fromFen(fullSearch));
        if (deepDead.Outcome != new ChessOutcome(ChessEndReason.DeadPosition))
            throw new InvalidOperationException("The full search did not recognize the dead rook and pawn ending.");

        LocalChessGame whiteFlags = new(fromFen(whiteToMove));
        if (!whiteFlags.FlagOnTime(ChessColor.White) || whiteFlags.Outcome != new ChessOutcome(ChessEndReason.Timeout))
            throw new InvalidOperationException("White should draw on time because only White can mate.");

        LocalChessGame blackFlags = new(fromFen(blackToMove));
        if (!blackFlags.FlagOnTime(ChessColor.Black) || blackFlags.Outcome != new ChessOutcome(ChessEndReason.Timeout, ChessColor.White))
            throw new InvalidOperationException("Black should lose on time because White can mate.");

        return "Locked positions drew at load and after a move, full search proved a dead ending, and one-sided timeouts were correct.";
    }
}
