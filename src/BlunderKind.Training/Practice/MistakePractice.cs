using BlunderKind.Domain;

namespace BlunderKind.Training;

public sealed class MistakePractice(IChessGame board, ChessMove recommendation)
{
    public ChessPosition Position => board.Position;

    public IReadOnlyList<ChessMove> LegalMoves { get; } = board.GetLegalMoves();

    public ChessMove? Attempt { get; private set; }

    public string? AttemptNotation => Attempt is { } move ? board.LastMoveNotation ?? move.Uci : null;

    public bool MatchesRecommendation => Attempt == recommendation;

    public bool TrySubmit(ChessMove move)
    {
        if (Attempt.HasValue || !LegalMoves.Contains(move) || !board.TryPlay(move))
            return false;

        Attempt = move;
        return true;
    }
}
