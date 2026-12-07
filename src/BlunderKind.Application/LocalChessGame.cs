using BlunderKind.Domain;

namespace BlunderKind.Application;

public enum DrawClaim
{
    ThreefoldRepetition,
    FiftyMoves
}

public sealed class LocalChessGame
{
    #region Fields

    private readonly IChessGame _board;
    private readonly Dictionary<string, int> _positionCounts = new(StringComparer.Ordinal);

    #endregion

    #region Constructors

    public LocalChessGame(IChessGame board)
    {
        ArgumentNullException.ThrowIfNull(board);
        if (board.MoveCount != 0)
            throw new ArgumentException("Start a session from its initial position and replay prior moves.", nameof(board));

        _board = board;
        RecordPosition();
    }

    #endregion

    #region Properties

    public ChessPosition Position => _board.Position;

    public ChessOutcome? Outcome { get; private set; }

    public bool IsInCheck => _board.IsInCheck;

    public string? LastMoveNotation => _board.LastMoveNotation;

    #endregion

    #region Methods

    public IReadOnlyList<ChessMove> GetLegalMoves()
        => Outcome is null ? _board.GetLegalMoves() : [];

    public bool TryPlay(ChessMove move)
    {
        if (Outcome is not null || !_board.TryPlay(move))
            return false;

        RecordPosition();
        return true;
    }

    public bool TryClaimDraw(DrawClaim claim, ChessMove? intendedMove = null)
    {
        ChessOutcome? outcome = GetDrawClaimOutcome(claim, intendedMove);
        if (outcome is null)
            return false;

        Outcome = outcome;
        return true;
    }

    public bool CanClaimDraw(DrawClaim claim) => GetDrawClaimOutcome(claim, null) is not null;

    public bool FlagOnTime(ChessColor side)
    {
        if (Outcome is not null || Position.SideToMove != side)
            return false;

        ChessColor opponent = side == ChessColor.White ? ChessColor.Black : ChessColor.White;
        string placement = Position.Fen.Split(' ', 2)[0];
        // A bare king cannot deliver mate, even with cooperation.
        string matingPieces = opponent == ChessColor.White ? "QRBNP" : "qrbnp";
        Outcome = new(ChessEndReason.Timeout, placement.AsSpan().IndexOfAny(matingPieces) >= 0 ? opponent : null);
        return true;
    }

    private ChessOutcome? GetDrawClaimOutcome(DrawClaim claim, ChessMove? intendedMove)
    {
        if (Outcome is not null)
            return null;

        ChessPosition position = Position;
        int occurrences = _positionCounts[position.RepetitionKey];
        if (intendedMove is ChessMove move)
        {
            if (!_board.TryPreview(move, out ChessPosition? nextPosition))
                return null;

            position = nextPosition;
            occurrences = _positionCounts.GetValueOrDefault(position.RepetitionKey) + 1;
        }

        return claim switch
        {
            DrawClaim.ThreefoldRepetition when occurrences >= 3 => new(ChessEndReason.ThreefoldRepetition),
            DrawClaim.FiftyMoves when position.HalfmoveClock >= 100 => new(ChessEndReason.FiftyMoveRule),
            _ => null
        };
    }

    private void RecordPosition()
    {
        ChessPosition position = Position;
        int occurrences = _positionCounts.GetValueOrDefault(position.RepetitionKey) + 1;
        _positionCounts[position.RepetitionKey] = occurrences;

        Outcome = _board.BoardOutcome;
        if (Outcome is not null)
            return;

        if (occurrences >= 5)
            Outcome = new(ChessEndReason.FivefoldRepetition);
        else if (position.HalfmoveClock >= 150)
            Outcome = new(ChessEndReason.SeventyFiveMoveRule);
    }

    #endregion
}
