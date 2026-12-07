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
        if (Outcome is not null)
            return false;

        ChessPosition position = Position;
        int occurrences = _positionCounts[position.RepetitionKey];
        if (intendedMove is ChessMove move)
        {
            if (!_board.TryPreview(move, out ChessPosition? nextPosition))
                return false;

            position = nextPosition;
            occurrences = _positionCounts.GetValueOrDefault(position.RepetitionKey) + 1;
        }

        Outcome = claim switch
        {
            DrawClaim.ThreefoldRepetition when occurrences >= 3 => new(ChessEndReason.ThreefoldRepetition),
            DrawClaim.FiftyMoves when position.HalfmoveClock >= 100 => new(ChessEndReason.FiftyMoveRule),
            _ => null
        };
        return Outcome is not null;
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
