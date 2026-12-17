using System.Diagnostics.CodeAnalysis;

namespace BlunderKind.Domain;

/// <summary>
/// A mutable standard chess board, used by one game session at a time.
/// </summary>
public interface IChessGame
{
    ChessPosition Position { get; }

    ChessOutcome? BoardOutcome { get; }

    bool IsInCheck { get; }

    int MoveCount { get; }

    string? LastMoveNotation { get; }

    IReadOnlyList<ChessMove> GetLegalMoves();

    /// <summary>
    /// Returns true only when the given color is proven unable to deliver checkmate.
    /// </summary>
    bool IsCheckmateImpossible(ChessColor color);

    bool TryPlay(ChessMove move);

    ChessMove? TryPlaySan(string notation);

    bool TryPreview(ChessMove move, [NotNullWhen(true)] out ChessPosition? position);

    string ToPgn();
}
