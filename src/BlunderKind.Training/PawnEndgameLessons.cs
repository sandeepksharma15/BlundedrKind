namespace BlunderKind.Training;

public static class PawnEndgameLessons
{
    public static IReadOnlyList<ChessLesson> All { get; } =
    [
        new("Take the opposition",
            "With one square between the kings on the same file, the side to move often has to step aside. Use the opposition to make room for your king or stop the opposing king from advancing.",
        [
            new LessonMove("White to move. Take the opposition and keep the win.",
                "Kd5 faces Black’s king on the d-file. Black must move first, giving White room to advance the king.",
                "8/3k4/8/4K3/3P4/8/8/8 w - - 0 1", "e5d5"),
            new LessonMove("Black to move. Take the opposition to draw.",
                "Ke7 faces the white king across e6. White must give ground or push the pawn before the king is ready.",
                "8/3k4/8/4K3/3P4/8/8/8 b - - 0 1", "d7e7"),
            new LessonChoice("White is to move with the kings facing each other. What is the result with best play?",
                "It is a draw. White must move the king away from d5, and the pawn has no move.",
                ["White wins", "Draw", "Black wins"], 1, "8/3k4/8/3K4/3P4/8/8/8 w - - 0 1")
        ]),
        new("Reach a key square",
            "When a non-rook pawn is on the fourth rank, its three key squares are two ranks ahead on its own file and the neighboring files. Reaching one with your king secures the win in a king-and-pawn endgame.",
        [
            new LessonChoice("Which of these is a key square for White’s d4-pawn?",
                "c6 is one of the three key squares, alongside d6 and e6.",
                ["a6", "c6", "d5"], 1, "8/4k3/8/1K6/3P4/8/8/8 w - - 0 1"),
            new LessonMove("White to move. Find a king move that keeps the win.",
                "Kc6 reaches a key square immediately. Kc5 also wins. The pawn push lets Black draw.",
                "8/4k3/8/1K6/3P4/8/8/8 w - - 0 1", "b5c6") { Alternatives = ["b5c5"] },
            new LessonMove("Black to move. Find a king move that keeps the win for the d5-pawn.",
                "Kc3 reaches a key square. Kc4 also wins. For Black, the key squares are counted toward rank one.",
                "8/8/8/3p4/1k6/8/4K3/8 b - - 0 1", "b4c3") { Alternatives = ["b4c4"] }
        ]),
        new("Count the pawn’s square",
            "Picture a square with one side running from the pawn to its promotion square. If the defending king can enter it on its turn, check whether it can catch the pawn. Count a legal initial double push as one turn. An escort can also change the result.",
        [
            new LessonMove("White to move. Send the passed pawn toward promotion.",
                "c5 starts the race. Black’s king is too far from the c-file to stop this pawn.",
                "8/7k/8/8/2P5/8/8/K7 w - - 0 1", "c4c5"),
            new LessonMove("Black to move. Enter the pawn’s square and hold a draw.",
                "Kf6, Kf7 and Kf8 all bring the king close enough to catch the pawn.",
                "8/6k1/8/8/2P5/8/8/K7 b - - 0 1", "g7f6") { Alternatives = ["g7f7", "g7f8"] },
            new LessonMove("White to move. The pawn cannot run alone. Keep the win with a king move.",
                "Kb2 and Ka2 both bring the king toward the pawn in time. The immediate c5 allows Black to draw.",
                "8/6k1/8/8/2P5/8/8/K7 w - - 0 1", "a1b2") { Alternatives = ["a1a2"] }
        ]),
        new("Defend against a rook pawn",
            "A rook pawn promotes on the edge of the board. If the defending king can control that corner, the attacker may run out of moves without finding a way through.",
        [
            new LessonMove("Black to move. Find a king move that draws against the a-pawn.",
                "Ka8 occupies the promotion square. Ka7 also holds by staying close to that corner. Kc8 lets White win.",
                "1k6/8/P1K5/8/8/8/8/8 b - - 0 1", "b8a8") { Alternatives = ["b8a7"] },
            new LessonChoice("What happens immediately after White plays Kb6?",
                "Black has no legal move and is out of check. The pawn covers b8 and White’s king covers a7 and b7.",
                ["Checkmate", "Stalemate", "Black captures the pawn"], 1, "k7/P7/2K5/8/8/8/8/8 w - - 0 1")
        ]),
        new("Promotion and pawn races",
            "Check whether promotion gives check or stalemates the king. In a pawn race, look for captures and checks before deciding which pawn to push.",
        [
            new LessonMove("White to move. Promote the pawn and keep the win.",
                "c8=R leaves a6 available and wins. A queen on c8 would also cover a6 and end the game in stalemate.",
                "8/k1P5/2K5/8/8/8/8/8 w - - 0 1", "c7c8r"),
            new LessonMove("White to move. Promote with check so Black has to answer it.",
                "c8=Q+ and c8=R+ both give check. Black must answer before the g-pawn can promote.",
                "7k/2P5/8/8/8/7K/6p1/8 w - - 0 1", "c7c8q") { Alternatives = ["c7c8r"] },
            new LessonMove("White to move. Find the only move that wins this pawn race.",
                "Kxg2 stops Black’s promotion and leaves White’s c-pawn free to advance. Immediate promotion to a queen allows a draw.",
                "8/2P5/8/8/8/7K/4k1p1/8 w - - 0 1", "h3g2")
        ])
    ];
}
