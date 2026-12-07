namespace BlunderKind.Domain;

public readonly record struct ChessMove
{
    public ChessMove(string uci)
    {
        ArgumentNullException.ThrowIfNull(uci);
        if (uci.Length is not (4 or 5) || !IsSquare(uci[0], uci[1]) || !IsSquare(uci[2], uci[3])
            || (uci.Length == 5 && uci[4] is not ('q' or 'r' or 'b' or 'n')))
        {
            throw new ArgumentException("Expected a move in UCI coordinate notation.", nameof(uci));
        }

        Uci = uci;
    }

    public string Uci { get; }

    private static bool IsSquare(char file, char rank)
        => file is >= 'a' and <= 'h' && rank is >= '1' and <= '8';
}
