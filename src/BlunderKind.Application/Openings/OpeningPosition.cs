using System.Globalization;
using System.Text;
using BlunderKind.Domain;

namespace BlunderKind.Application;

public sealed record OpeningStart(ChessPosition Position, string Notation);

public sealed record OpeningPosition(string Id, string Name, IReadOnlyList<string> Moves)
{
    public static IReadOnlyList<OpeningPosition> All { get; } =
    [
        new("italian", "Italian Game", ["e2e4", "e7e5", "g1f3", "b8c6", "f1c4"]),
        new("ruy-lopez", "Ruy Lopez", ["e2e4", "e7e5", "g1f3", "b8c6", "f1b5", "a7a6"]),
        new("scotch", "Scotch Game", ["e2e4", "e7e5", "g1f3", "b8c6", "d2d4", "e5d4"]),
        new("queens-gambit", "Queen’s Gambit", ["d2d4", "d7d5", "c2c4"]),
        new("london", "London System", ["d2d4", "d7d5", "g1f3", "g8f6", "c1f4"]),
        new("open-sicilian", "Open Sicilian", ["e2e4", "c7c5", "g1f3", "d7d6", "d2d4", "c5d4", "f3d4"]),
        new("french-advance", "French Defense, Advance", ["e2e4", "e7e6", "d2d4", "d7d5", "e4e5"]),
        new("caro-kann-advance", "Caro-Kann Defense, Advance", ["e2e4", "c7c6", "d2d4", "d7d5", "e4e5", "c8f5"])
    ];

    public static OpeningPosition? Find(string? id) => All.FirstOrDefault(opening => opening.Id == id);

    public OpeningStart CreateStart(Func<IChessGame> createGame)
    {
        IChessGame board = createGame();
        StringBuilder notation = new();
        for (int index = 0; index < Moves.Count; index++)
        {
            string coordinates = Moves[index];
            if (!board.TryPlay(new ChessMove(coordinates)))
                throw new InvalidDataException($"{Name} contains an illegal move: {coordinates}.");

            if (index > 0)
                notation.Append(' ');
            if (index % 2 == 0)
                notation.Append((index / 2 + 1).ToString(CultureInfo.InvariantCulture)).Append(". ");
            notation.Append(board.LastMoveNotation ?? coordinates);
        }

        return new(board.Position, notation.ToString());
    }

    public override string ToString() => Name;
}
