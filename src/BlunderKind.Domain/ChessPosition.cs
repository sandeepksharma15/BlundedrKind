namespace BlunderKind.Domain;

public enum ChessColor
{
    White,
    Black
}

public sealed record ChessPosition(string Fen, ChessColor SideToMove, int HalfmoveClock, string RepetitionKey);
