using BlunderKind.Application;

namespace BlunderKind.Training;

public static class RulesChessLessons
{
    private const string _castlePosition = "r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1";

    public static IReadOnlyList<ChessLesson> All { get; } =
    [
        new("Castling",
            "Castling moves the king two squares toward a rook, then brings that rook to the square the king crossed. Neither piece may have moved. The squares between them must be empty, and the king must start, cross, and finish on safe squares.",
        [
            new LessonMove("Castle kingside as White.",
                "Move the king from e1 to g1. The rook moves from h1 to f1.", _castlePosition, "e1g1"),
            new LessonMove("Castle queenside as White.",
                "Move the king from e1 to c1. The rook moves from a1 to d1.", _castlePosition, "e1c1"),
            new LessonChoice("White's king is safe on e1 and would be safe on g1, but Black attacks f1. Can White castle kingside?",
                "No. The king would cross the attacked square f1.", ["Yes", "No"], 1)
        ]),
        new("En passant and promotion",
            "If a pawn advances two squares and lands beside an enemy pawn, that enemy pawn may capture it as if it had moved one square. This is available only on the very next move. A pawn reaching the far rank becomes a queen, rook, bishop, or knight of its own color.",
        [
            new LessonMove("Black just played d7–d5. Capture en passant as White.",
                "e5xd6 removes the pawn from d5, even though White's pawn finishes on d6.",
                "7k/8/8/3pP3/8/8/8/4K3 w - d6 0 24", "e5d6"),
            new LessonMove("Promote on a8 to a knight and give check.",
                "a8=N+ attacks the king on c7. A queen on a8 would not give check in this position.",
                "8/P1k5/8/8/8/8/8/4K3 w - - 0 1", "a7a8n")
        ]),
        new("Piece values and defense",
            "A rough material guide is pawn 1, knight and bishop 3, rook 5, queen 9. The king cannot be traded. These values help you compare exchanges. Also look for threats and whether a piece is safely defended.",
        [
            new LessonChoice("If you trade a rook for a knight with no other captures, about how much material do you give up?",
                "A rook is worth about five pawns and a knight about three, so the trade costs about two.",
                ["One pawn", "Two pawns", "Five pawns"], 1),
            new LessonMove("White is in check. Use the bishop to block the rook on the e-file.",
                "Be2 blocks the rook's attack along the e-file.", "k3r3/8/8/8/2B5/8/8/4K3 w - - 0 1", "c4e2")
        ]),
        new("Pins, forks, and discovered attacks",
            "A pin makes moving a piece expose something behind it. A piece pinned to its own king cannot expose that king. A fork attacks two targets at once. A discovered attack opens a line for another piece by moving the piece that blocked it.",
        [
            new LessonMove("Move the bishop so the knight on c6 is pinned to the king on e8.",
                "Bb5 puts c6 and e8 on the same diagonal. The knight cannot leave that line to expose its king.",
                "4k3/8/2n5/8/8/8/8/4KB2 w - - 0 1", "f1b5"),
            new LessonMove("Fork the king on e7 and the rook on f6 with the knight.",
                "Nd5+ attacks both e7 and f6. Black must answer the check.",
                "8/4k3/5r2/8/8/2N5/8/K7 w - - 0 1", "c3d5"),
            new LessonMove("Find a second knight fork, this time against the king on e8 and the queen on a8.",
                "Nc7+ attacks both e8 and a8. The queen is threatened while the king is in check.",
                "q3k3/8/8/3N4/8/8/7K/8 w - - 0 1", "d5c7"),
            new LessonMove("Move the bishop to attack the rook on a8 while uncovering check along the e-file.",
                "Bd5+ attacks a8 and opens the line from the white rook on e1 to the black king on e8.",
                "r3k3/8/8/8/4B3/8/8/4R1K1 w - - 0 1", "e4d5")
        ]),
        new("Stalemate and notation",
            "A player with no legal move is stalemated if their king is safe. The game is a draw. In algebraic notation N means knight, x means capture, + means check, and # means checkmate. A pawn move usually starts with the destination square.",
        [
            new LessonChoice("Black to move. Black's king is safe on a8 but has no legal move. What is the result?",
                "Stalemate. The king on a8 is safe, but Black cannot move to a7, b7, or b8.",
                ["White wins", "Draw by stalemate", "Black can pass"], 1, "k7/2Q5/2K5/8/8/8/8/8 b - - 0 1"),
            new LessonMove("Play the move written as Nf3.",
                "Nf3 sends the knight from g1 to f3. There is no x because nothing is captured.",
                AnalysisStudy.InitialFen, "g1f3"),
            new LessonChoice("What does Qxe5+ mean?",
                "The queen captures on e5 and gives check.",
                ["Queen moves to e5 and mates", "Queen captures on e5 and gives check", "Pawn captures on e5"], 1)
        ]),
        new("Opening basics and tournament play",
            "In the opening, fight for central squares, develop your pieces, and get your king to safety. For over-the-board competition, check the event’s rules. Tournament play commonly uses a clock, touch-move, and an arbiter to resolve disputes.",
        [
            new LessonMove("Advance the e-pawn two squares to occupy the center.",
                "e4 occupies the center and opens lines for the bishop on f1 and the queen on d1.",
                AnalysisStudy.InitialFen, "e2e4"),
            new LessonChoice("On your turn, you deliberately touch a piece that can legally move. What does touch-move usually require?",
                "You must move that piece. To adjust a piece without moving it, announce your intention first, on your turn.",
                ["Move the piece you touched", "Move any piece", "Press the clock and pass"], 0),
            new LessonChoice("You and your opponent disagree about an illegal move. What should you do?",
                "Ask the arbiter to apply the event's rules and resolve the position and clock if necessary.",
                ["Reset the board", "Make another move", "Ask the arbiter"], 2)
        ])
    ];
}
