namespace BlunderKind.Training;

public enum TacticalPiece
{
    Queen,
    Rook,
    Bishop,
    Knight
}

public static class TacticalChessDrills
{
    private sealed record Drill(TacticalPiece Piece, LessonMove Exercise);

    private sealed record Topic(string Title, string Instruction, Drill[] Drills);

    private static readonly Topic[] _topics =
    [
        new("Capture an undefended piece", "Look for a piece you can capture without an immediate recapture.", [
            Add(TacticalPiece.Queen, "Capture the knight with the queen.", "Qxd4 wins the undefended knight.",
                "7k/8/8/8/3n4/8/3Q4/K7 w - - 0 1", "d2d4"),
            Add(TacticalPiece.Rook, "Capture the bishop with the rook.", "Rxb4 wins the undefended bishop.",
                "6k1/8/8/8/1b6/8/8/1R4K1 w - - 0 1", "b1b4"),
            Add(TacticalPiece.Bishop, "Capture the knight with the bishop.", "Bxf4 wins the undefended knight.",
                "7k/8/8/8/5n2/8/3B4/K7 w - - 0 1", "d2f4"),
            Add(TacticalPiece.Knight, "Capture the rook with the knight.", "Nxg5 wins the undefended rook.",
                "7k/8/8/6r1/8/5N2/8/K7 w - - 0 1", "f3g5")
        ]),
        new("Find a fork", "Find a single move that attacks both named targets. A check can force the opponent to spend a turn saving the king.", [
            Add(TacticalPiece.Queen, "Fork the king on h8 and the rook on a7 with the queen.",
                "Qd4+ checks along d4–h8 and attacks the rook along d4–a7.",
                "7k/r7/8/8/4Q3/8/1K6/8 w - - 0 1", "e4d4"),
            Add(TacticalPiece.Rook, "Fork the king on g8 and the bishop on b2 with the rook.",
                "Rg2+ checks along the g-file and attacks the bishop across the second rank.",
                "6k1/8/8/8/K7/8/1b5R/8 w - - 0 1", "h2g2"),
            Add(TacticalPiece.Bishop, "Fork the king on g8 and the rook on a2 with the bishop.",
                "Bd5+ checks along d5–g8 and attacks the rook along d5–a2.",
                "6k1/8/2B5/8/8/8/r7/7K w - - 0 1", "c6d5"),
            Add(TacticalPiece.Knight, "Fork the king on g7 and the rook on h6 with the knight.",
                "Nf5+ checks on g7 and attacks the rook on h6.",
                "8/6k1/7r/8/3N4/8/8/K7 w - - 0 1", "d4f5")
        ]),
        new("Give check", "Move the named piece so Black’s king is attacked. Any legal check with that piece counts.", [
            Add(TacticalPiece.Queen, "Give check with the queen.", "For example, Qe8+ checks along the eighth rank.",
                "6k1/8/8/8/8/4Q3/8/K7 w - - 0 1", "e3e8", LessonMoveGoal.Check),
            Add(TacticalPiece.Rook, "Give check with the rook.", "For example, Rh2+ checks along the h-file.",
                "7k/8/8/8/8/8/2R5/K7 w - - 0 1", "c2h2", LessonMoveGoal.Check),
            Add(TacticalPiece.Bishop, "Give check with the bishop.", "For example, Bc3+ checks along the long diagonal.",
                "7k/p7/8/8/8/8/3B4/K7 w - - 0 1", "d2c3", LessonMoveGoal.Check),
            Add(TacticalPiece.Knight, "Give check with the knight.", "For example, Ng6+ attacks h8.",
                "7k/p7/8/8/5N2/8/8/K7 w - - 0 1", "f4g6", LessonMoveGoal.Check)
        ]),
        new("Pin a piece", "Position your piece so the named target cannot move out of the line without exposing its king.", [
            Add(TacticalPiece.Queen, "Pin the bishop on g7 to its king with the queen.",
                "Qg3 puts the queen, bishop, and king on the g-file.",
                "6k1/6b1/8/8/8/4Q3/8/1K6 w - - 0 1", "e3g3", alternatives: ["e3g1", "e3g5"]),
            Add(TacticalPiece.Rook, "Pin the knight on e7 to its king with the rook.",
                "Re2 puts the rook and black king on the same file, with the knight between them.",
                "4k3/4n3/8/8/8/8/R7/7K w - - 0 1", "a2e2"),
            Add(TacticalPiece.Bishop, "Pin the knight on f6 to its king with the bishop.",
                "Bg5 pins the knight along the diagonal to e7.",
                "8/4k3/5n2/8/8/8/8/2B4K w - - 0 1", "c1g5")
        ]),
        new("Move to safety", "Move the threatened piece to a square where Black cannot legally capture it on the next move.", [
            Add(TacticalPiece.Queen, "Save the queen on e4 from the rook.", "For example, Qd4 leaves the rook's file.",
                "4r2k/8/8/8/4Q3/8/8/K7 w - - 0 1", "e4d4", LessonMoveGoal.SafeDestination),
            Add(TacticalPiece.Rook, "Save the rook on h4 from the bishop.", "For example, Rh2 leaves the bishop's diagonal.",
                "1k1b4/8/8/8/7R/8/8/K7 w - - 0 1", "h4h2", LessonMoveGoal.SafeDestination),
            Add(TacticalPiece.Bishop, "Save the bishop on d4 from the knight.", "For example, Bc3 leaves the knight's reach.",
                "6k1/8/8/5n2/3B4/8/8/K7 w - - 0 1", "d4c3", LessonMoveGoal.SafeDestination),
            Add(TacticalPiece.Knight, "Save the knight on e4 from the d5-pawn.", "For example, Nc3 is outside the pawn's diagonal.",
                "7k/8/8/3p4/4N3/8/8/K7 w - - 0 1", "e4c3", LessonMoveGoal.SafeDestination)
        ]),
        new("Mate in one", "Give check with the named piece and leave Black no legal reply. Any checkmate with that piece counts.", [
            Add(TacticalPiece.Queen, "Mate in one with the queen.", "Qg7# works because the king protects g7 and the queen covers the escape squares.",
                "7k/8/5K2/6Q1/8/8/8/8 w - - 0 1", "g5g7", LessonMoveGoal.Mate),
            Add(TacticalPiece.Rook, "Mate in one with the rook.", "Re8# controls the back rank while Black's pawns block the squares below it.",
                "6k1/5ppp/8/8/8/8/8/K3R3 w - - 0 1", "e1e8", LessonMoveGoal.Mate),
            Add(TacticalPiece.Bishop, "Mate in one with the bishop.", "Bxg7# checks on h8. White's king protects g7 and controls g8.",
                "7k/5Kpp/5B2/8/8/8/8/8 w - - 0 1", "f6g7", LessonMoveGoal.Mate),
            Add(TacticalPiece.Knight, "Mate in one with the knight.", "Ng6# works because the bishop guards g8 and the rook pins the h7-pawn.",
                "7k/6pp/8/8/2B2N2/8/8/K6R w - - 0 1", "f4g6", LessonMoveGoal.Mate)
        ])
    ];

    public static IReadOnlyList<ChessLesson> ForPiece(TacticalPiece? piece = null)
    {
        List<ChessLesson> lessons = [];
        foreach (Topic topic in _topics)
        {
            LessonExercise[] exercises = [.. topic.Drills.Where(drill => piece is null || drill.Piece == piece)
                .Select(drill => drill.Exercise)];
            if (exercises.Length > 0)
                lessons.Add(new(topic.Title, topic.Instruction, exercises));
        }

        return lessons;
    }

    private static Drill Add(TacticalPiece piece, string prompt, string explanation, string fen, string solution,
        LessonMoveGoal goal = LessonMoveGoal.Exact, string[]? alternatives = null)
        => new(piece, new(prompt, explanation, fen, solution, goal) { Alternatives = alternatives ?? [] });
}
