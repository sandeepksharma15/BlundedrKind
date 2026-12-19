namespace BlunderKind.Application;

public sealed class IllegalPgnMoveException(string notation, int moveNumber)
    : FormatException($"Illegal PGN move {notation} at move {moveNumber}.")
{
    public string Notation { get; } = notation;

    public int MoveNumber { get; } = moveNumber;
}
