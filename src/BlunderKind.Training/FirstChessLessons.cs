using BlunderKind.Application;

namespace BlunderKind.Training;

public static class FirstChessLessons
{
    public static IReadOnlyList<ChessLesson> All { get; } =
    [
        new("The board and its squares",
            "With White at the bottom, the light corner is on your right. Files run from a to h across the board. Ranks run from 1 to 8 from White's side. A square's name gives its file first, then its rank.",
        [
            new LessonSquare("Select White's light corner.",
                "The light corner at White's right is h1.", AnalysisStudy.InitialFen, "h1"),
            new LessonSquare("Find d4.",
                "Start on file d, then follow it up to rank 4.", AnalysisStudy.InitialFen, "d4")
        ]),
        new("Rooks, bishops, and queens",
            "Rooks move along ranks and files. Bishops move diagonally and stay on the same color. Queens can move in either way. These pieces can travel any number of clear squares. To capture, land on an opponent’s piece.",
        [
            new LessonMove("Use the rook to capture the knight.",
                "The rook travels from a1 to a5 along the a-file.", "7k/8/8/n7/8/8/8/R3K3 w - - 0 1", "a1a5"),
            new LessonMove("Use the bishop to capture the rook.",
                "The bishop follows the clear diagonal from c4 to f7.", "7k/5r2/8/8/2B5/8/8/4K3 w - - 0 1", "c4f7"),
            new LessonMove("Use the queen to capture the bishop.",
                "The queen moves horizontally from d3 to h3.", "7k/8/8/8/8/3Q3b/8/4K3 w - - 0 1", "d3h3")
        ]),
        new("Kings, knights, and pawns",
            "A king moves one square in any direction, provided it stays safe. A knight moves two squares in one direction and one across. It can jump over other pieces. A pawn moves straight ahead and captures one square diagonally ahead. From its starting rank it may move two squares if both are clear.",
        [
            new LessonMove("Use the king to capture the pawn on d3.",
                "The king can step diagonally to d3 because no black piece protects that square.", "7k/8/8/8/8/3p4/4K3/8 w - - 0 1", "e2d3"),
            new LessonMove("Use the knight to capture the bishop.",
                "The knight jumps from b1 to c3 even with pawns on the second rank.", "7k/8/8/8/8/2b5/PPP5/1N2K3 w - - 0 1", "b1c3"),
            new LessonMove("Advance the white e-pawn two squares.",
                "Both e3 and e4 are clear. The pawn can move two squares from e2.", "7k/8/8/8/8/8/4P3/4K3 w - - 0 1", "e2e4"),
            new LessonMove("Capture the knight with the white pawn.",
                "The pawn goes diagonally from e4 to d5 to capture.", "7k/8/8/3n4/4P3/8/8/4K3 w - - 0 1", "e4d5")
        ]),
        new("Piece recap",
            "Before moving, check what each piece can reach and whether its path is clear. Knights can jump. Pawns advance and capture in different directions. Every move must leave your own king safe.",
        [
            new LessonChoice("Which piece can jump over an occupied square on its way to a destination?",
                "A knight can jump over other pieces.", ["Bishop", "Knight", "Rook"], 1),
            new LessonChoice("Which piece combines the rook’s and bishop’s movement?",
                "A queen moves in straight lines and diagonally.", ["Queen", "King", "Pawn"], 0)
        ]),
        new("Check and checkmate",
            "A king is in check when an opponent attacks its square. To escape, move the king, capture the attacker, or block a line attack. If none of these is legal, the king is checkmated and the game ends.",
        [
            new LessonMove("White is in check. Capture the checking rook with the king.",
                "Kxe2 is safe because the rook is undefended.", "7k/8/8/8/8/8/4r3/4K3 w - - 0 1", "e1e2"),
            new LessonMove("White to move. Find checkmate in one.",
                "Qb7# mates. The white king protects b7, and the queen covers a7 and b8.",
                "k7/8/2K5/1Q6/8/8/8/8 w - - 0 1", "b5b7", AcceptAnyMate: true)
        ])
    ];
}
