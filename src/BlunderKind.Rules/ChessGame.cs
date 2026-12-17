using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using BlunderKind.Domain;
using Chess;

namespace BlunderKind.Rules;

public sealed partial class ChessGame : IChessGame
{
    #region Fields

    private readonly ChessBoard _board;

    #endregion

    #region Constructors

    public ChessGame() : this(new ChessBoard())
    {
    }

    private ChessGame(ChessBoard board)
    {
        _board = board;
    }

    #endregion

    #region Properties

    public ChessPosition Position => ReadPosition(_board);

    public ChessOutcome? BoardOutcome => ReadBasicOutcome() ?? (IsDeadPosition() ? new(ChessEndReason.DeadPosition) : null);

    public int MoveCount => _board.MoveIndex + 1;

    public bool IsInCheck => _board.Turn == PieceColor.White ? _board.WhiteKingChecked : _board.BlackKingChecked;

    public string? LastMoveNotation => MoveCount == 0 ? null : _board.ExecutedMoves[^1].San;

    #endregion

    #region Methods

    public static IChessGame LoadPosition(string fen)
        => ChessPosition.HasChess960CastlingRights(fen) ? new Chess960Game(fen) : FromFen(fen);

    public static ChessGame FromFen(string fen)
    {
        ArgumentNullException.ThrowIfNull(fen);
        string[] ranks = fen.Split(' ', 2)[0].Split('/');
        if (ranks.Length != 8
            || ranks.Any(rank => rank.Sum(piece => piece is >= '1' and <= '8' ? piece - '0' : 1) != 8))
        {
            throw new FormatException("Each of the eight FEN ranks must describe exactly eight squares.");
        }

        try
        {
            return new(ChessBoard.LoadFromFen(fen));
        }
        catch (Exception error) when (error is ChessException or OverflowException)
        {
            throw new FormatException("The chess position has an invalid FEN.", error);
        }
    }

    /// <summary>
    /// Loads the main line of a PGN game for reading or analysis.
    /// </summary>
    public static ChessGame FromPgn(string pgn)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pgn);
        try
        {
            return new(ChessBoard.LoadFromPgn(pgn));
        }
        catch (ChessException error)
        {
            throw new FormatException("The chess game has an invalid PGN.", error);
        }
    }

    public IReadOnlyList<ChessMove> GetLegalMoves()
        => [.. _board.Moves(generateSan: false).Select(ConvertMove)];

    public bool TryPlay(ChessMove move)
        => TryFindMove(move, out Move? legalMove) && _board.Move(legalMove);

    public ChessMove? TryPlaySan(string notation)
    {
        try
        {
            return _board.Move(notation) ? ConvertMove(_board.ExecutedMoves[^1]) : null;
        }
        catch (ChessException)
        {
            return null;
        }
    }

    public bool TryPreview(ChessMove move, [NotNullWhen(true)] out ChessPosition? position)
    {
        ChessGame preview = FromFen(_board.ToFen());
        if (preview.TryPlay(move))
        {
            position = preview.Position;
            return true;
        }

        position = null;
        return false;
    }

    public string ToPgn() => _board.ToPgn();

    private ChessOutcome? ReadBasicOutcome() => _board.EndGame switch
    {
        { EndgameType: EndgameType.Checkmate, WonSide: { } winner } =>
            new(ChessEndReason.Checkmate, ConvertColor(winner)),
        { EndgameType: EndgameType.Stalemate } => new(ChessEndReason.Stalemate),
        { EndgameType: EndgameType.Resigned, WonSide: { } winner } =>
            new(ChessEndReason.Resignation, ConvertColor(winner)),
        { EndgameType: EndgameType.DrawDeclared } => new(ChessEndReason.DrawAgreement),
        _ when HasDeadMaterial() => new(ChessEndReason.DeadPosition),
        _ => null
    };

    private bool TryFindMove(ChessMove move, [NotNullWhen(true)] out Move? legalMove)
    {
        legalMove = null;
        if (move.Uci is null || _board.IsEndGame || _board[move.Uci[..2]]?.Color != _board.Turn)
            return false;

        legalMove = _board.Moves(new Position(move.Uci[..2]), generateSan: false)
            .FirstOrDefault(candidate => ConvertMove(candidate) == move);
        return legalMove is not null;
    }

    private static ChessPosition ReadPosition(ChessBoard board)
    {
        string fen = board.ToFen();
        string[] fields = fen.Split(' ');
        // FIDE positions differ only when en passant is a legal option.
        if (fields[3] != "-" && !board.Moves(generateSan: false).Any(move => move.IsEnPassant))
            fields[3] = "-";

        return new(fen, ConvertColor(board.Turn),
            int.Parse(fields[4], CultureInfo.InvariantCulture), string.Join(' ', fields, 0, 4));
    }

    private static ChessColor ConvertColor(PieceColor color)
        => color == PieceColor.White ? ChessColor.White : ChessColor.Black;

    private static ChessMove ConvertMove(Move move)
    {
        string promotion = move.Promotion?.ToFenChar().ToString().ToLowerInvariant() ?? string.Empty;
        return new($"{move.OriginalPosition}{move.NewPosition}{promotion}");
    }

    #endregion
}
