using BlunderKind.Domain;

namespace BlunderKind.Rules;

public sealed partial class ChessGame
{
    private const int _maximumProofDepth = 6;
    private const int _maximumProofPositions = 128;

    public bool IsCheckmateImpossible(ChessColor color)
    {
        int remainingPositions = _maximumProofPositions;
        return ProveNoCheckmate(color, _maximumProofDepth, ref remainingPositions)
            || ChaSolver.ProvesUnwinnable(_board.ToFen(), color);
    }

    private bool ProveNoCheckmate(ChessColor color, int depth, ref int remainingPositions)
    {
        if (remainingPositions == 0)
            return false;

        remainingPositions--;
        if (ReadBasicOutcome() is { } outcome)
            return outcome.Reason != ChessEndReason.Checkmate || outcome.Winner != color;

        ChessPosition position = Position;
        if (position.HalfmoveClock >= 150 || LacksMatingMaterial(position.Fen, color))
            return true;

        if (depth == 0)
            return false;

        // Both players may cooperate. A draw needs a proof for every legal continuation.
        foreach (ChessMove move in GetLegalMoves())
        {
            ChessGame next = FromFen(position.Fen);
            if (!next.TryPlay(move) || !next.ProveNoCheckmate(color, depth - 1, ref remainingPositions))
                return false;
        }

        return true;
    }

    private bool IsDeadPosition()
    {
        string fen = _board.ToFen();
        return (LacksMatingMaterial(fen, ChessColor.White) || ChaSolver.ProvesUnwinnable(fen, ChessColor.White))
            && (LacksMatingMaterial(fen, ChessColor.Black) || ChaSolver.ProvesUnwinnable(fen, ChessColor.Black));
    }

    private bool HasDeadMaterial()
    {
        string fen = _board.ToFen();
        return LacksMatingMaterial(fen, ChessColor.White) && LacksMatingMaterial(fen, ChessColor.Black);
    }

    internal static bool LacksMatingMaterial(string fen, ChessColor color)
    {
        int square = 0;
        int knights = 0;
        int ownBishopColors = 0;
        int bishopColors = 0;
        bool anyPawnOrKnight = false;
        bool defenderCanBlockKnightMate = false;
        bool white = color == ChessColor.White;

        foreach (char symbol in fen.AsSpan(0, fen.IndexOf(' ')))
        {
            if (symbol == '/')
                continue;
            if (symbol is >= '1' and <= '8')
            {
                square += symbol - '0';
                continue;
            }

            bool own = char.IsUpper(symbol) == white;
            char piece = char.ToUpperInvariant(symbol);
            if (own && piece is 'P' or 'R' or 'Q')
                return false;

            if (piece is 'P' or 'N')
                anyPawnOrKnight = true;
            if (!own && piece is 'P' or 'N' or 'B' or 'R')
                defenderCanBlockKnightMate = true;
            if (own && piece == 'N')
                knights++;
            if (piece == 'B')
            {
                int squareColor = 1 << ((square / 8 + square % 8) % 2);
                bishopColors |= squareColor;
                if (own)
                    ownBishopColors |= squareColor;
            }

            square++;
        }

        if (knights != 0)
            return knights == 1 && ownBishopColors == 0 && !defenderCanBlockKnightMate;

        return ownBishopColors == 0 || (bishopColors != 3 && !anyPawnOrKnight);
    }
}
