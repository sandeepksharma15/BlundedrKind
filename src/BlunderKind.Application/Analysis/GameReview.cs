using BlunderKind.Domain;

namespace BlunderKind.Application;

public sealed record ReviewMistake(int Ply, ChessPosition Before, ChessPosition PlayedPosition, ChessPosition BetterPosition,
    string Played, string Better, string PlayedNotation, string BetterNotation, string Reason);

public sealed record GameReview(int Version, string[] Moves, string[] Notation, ChessPosition[] Positions, ReviewMistake[] Mistakes)
{
    public const int CurrentVersion = 1;

    public bool Matches(ChessGameSave game)
        => Version == CurrentVersion && Moves is not null && Notation is not null && Positions is not null && Mistakes is not null
            && Moves.SequenceEqual(game.Moves, StringComparer.Ordinal)
            && Notation.Length == Moves.Length && Positions.Length == Moves.Length + 1
            && (game.Settings.StartingFen is null || Positions[0].Fen == game.Settings.StartingFen)
            && Mistakes.All(mistake => mistake.Ply > 0 && mistake.Ply <= Moves.Length && Moves[mistake.Ply - 1] == mistake.Played);
}

public sealed record SavedPractice(Guid GameId, DateTimeOffset SavedAt, ReviewMistake Mistake);
