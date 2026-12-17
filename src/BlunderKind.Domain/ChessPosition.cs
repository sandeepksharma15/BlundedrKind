namespace BlunderKind.Domain;

public enum ChessColor
{
    White,
    Black
}

public sealed record ChessPosition(string Fen, ChessColor SideToMove, int HalfmoveClock, string RepetitionKey)
{
    public static bool HasChess960CastlingRights(string? fen)
        => fen?.Split(' ', StringSplitOptions.RemoveEmptyEntries) is [_, _, var rights, ..]
            && rights.Any(file => file is >= 'A' and <= 'H' or >= 'a' and <= 'h');

    public int FullmoveNumber => int.TryParse(Fen.AsSpan(Fen.LastIndexOf(' ') + 1), out int number) ? number : 1;

    /// <summary>Reads the pieces from a8 through h1, using an empty character for an empty square.</summary>
    public char[] ReadPieces()
    {
        char[] pieces = new char[64];
        int index = 0;
        ReadOnlySpan<char> placement = Fen.AsSpan();
        foreach (char square in placement[..placement.IndexOf(' ')])
        {
            if (square is >= '1' and <= '8')
                index += square - '0';
            else if (square != '/')
                pieces[index++] = square;
        }

        return pieces;
    }
}
