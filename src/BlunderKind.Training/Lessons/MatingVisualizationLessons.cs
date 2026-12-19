namespace BlunderKind.Training;

public static class MatingVisualizationLessons
{
    public static IReadOnlyList<ChessLesson> All { get; } =
    [
        new("King and queen",
            "Use the queen to confine the opposing king, then bring your king closer. Check that the defender still has a move until you can deliver mate. At the edge, a queen supported by your king can control the final escape squares.",
        [
            new LessonMove("Move the queen from e3 to c5 to cut off the c-file without giving check.",
                "Qc5 confines the king to the a- and b-files. Black can still move, so this is not stalemate.",
                "k7/8/8/8/8/4Q3/8/4K3 w - - 0 1", "e3c5"),
            new LessonMove("White to move. Use the queen to finish the mate.",
                "For example, Qg7# mates. The king on h6 protects g7 and controls h7.",
                "7k/8/7K/6Q1/8/8/8/8 w - - 0 1", "g5g7", LessonMoveGoal.Mate)
        ]),
        new("King and rook",
            "The rook draws a boundary across a rank or file. Your king takes away the squares just inside that boundary. Once the opposing king reaches the edge, use the rook to give check along the edge while your king covers the way out.",
        [
            new LessonMove("Put the rook on the sixth rank at a6 to contain Black's king.",
                "Ra6 bars the sixth rank. White can now bring the king closer while keeping that boundary.",
                "7k/8/8/8/8/8/4K3/R7 w - - 0 1", "a1a6"),
            new LessonMove("White to move. Use the rook to find checkmate in one.",
                "Rc8# takes away the back rank. The king on g6 guards g7 and h7.",
                "7k/8/6K1/8/8/8/8/2R5 w - - 0 1", "c1c8", LessonMoveGoal.Mate)
        ]),
        new("King and two pawns",
            "Advanced pawns can take escape squares away from a king. Look for a pawn check first. If promotion is the way to mate, compare the files and ranks the new piece will control.",
        [
            new LessonMove("Deliver mate with the g-pawn.",
                "g7# checks h8. White's king guards g7 and h7, and the f7-pawn covers g8.",
                "7k/5P2/6PK/8/8/8/8/8 w - - 0 1", "g6g7", LessonMoveGoal.Mate),
            new LessonMove("Promote the e-pawn to a queen and deliver mate.",
                "e8=Q# covers the back rank. The king on g6 covers the two escapes on rank seven.",
                "7k/4PP2/6K1/8/8/8/8/8 w - - 0 1", "e7e8q")
        ]),
        new("Visualize a move sequence",
            "Study the starting board, then hide the pieces and read the moves one at a time. After each move, picture the destination and clear the piece's old square. Use the empty board coordinates as a guide.",
        [
            new LessonVisualization("After the sequence, where is White's knight?",
                "The knight starts on c3, moves to d5, and finishes on e7.", ["c3", "d5", "e7"], 2,
                "7k/8/8/6p1/8/2N5/8/K7 w - - 0 1", ["c3d5", "h8g7", "d5e7"]),
            new LessonVisualization("After the sequence, where is Black's b-pawn?",
                "The black pawn starts on b6, advances to b5, then moves again to b4.", ["b6", "b4", "b5"], 1,
                "6k1/8/1p6/8/8/2B2P2/8/K7 w - - 0 1", ["c3d4", "b6b5", "f3f4", "b5b4"]),
            new LessonVisualization("After the sequence, where is Black's rook?",
                "The rook moves once, from h2 to e2. Neither the pawn moves nor the knight moves change its square.",
                ["e2", "h2", "c6"], 0,
                "7k/5p2/8/8/2P5/5N2/7r/K7 w - - 0 1", ["f3e5", "h2e2", "e5c6", "f7f6", "c4c5"])
        ])
    ];
}
