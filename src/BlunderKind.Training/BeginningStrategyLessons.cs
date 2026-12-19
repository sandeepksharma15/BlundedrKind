namespace BlunderKind.Training;

public static class BeginningStrategyLessons
{
    private const string _openFilePosition = "6k1/5ppp/7n/8/8/8/5PPP/R5K1 w - - 0 1";
    private const string _pawnChain = "6k1/pp3ppp/2p5/3pP3/3P4/2P5/PP3PPP/6K1 w - - 0 1";

    public static IReadOnlyList<ChessLesson> All { get; } =
    [
        new("Make a short plan",
            "Start with your opponent's threats. Then look at king safety, active pieces, and weak pawns. Pick a reachable goal, such as improving your least active piece or controlling an open file. Check your opponent's reply before committing.",
        [
            new LessonChoice("Black's queen on h4 is checking White's king. What comes first?",
                "Answer the check. After your king is safe, reassess the position and choose a longer-term plan.",
                ["Develop the knight anywhere", "Find a legal response to the check", "Plan to advance a distant pawn"],
                1, "k7/8/8/8/7q/8/2N5/4K3 w - - 0 1"),
            new LessonChoice("The d-file is open and neither king is in check. Which is a useful short-term goal for White’s rook?",
                "Bring the rook to an open file so it can influence squares farther up the board.",
                ["Occupy the open d-file", "Move a pawn simply to avoid moving the rook", "Try for immediate checkmate without checking replies"],
                0, _openFilePosition)
        ]),
        new("The center and opening development",
            "The central squares are d4, e4, d5, and e5. Pawns can occupy them, and pieces can control them from a distance. Develop knights and bishops to useful squares. Moving the same piece again may make sense when there is a threat or a concrete gain.",
        [
            new LessonMove("Develop White's kingside knight to attack the pawn on e5.",
                "Nf3 develops the knight, attacks e5, and clears g1 for kingside castling.",
                "rnbqkbnr/pppp1ppp/8/4p3/4P3/8/PPPP1PPP/RNBQKBNR w KQkq e6 0 2", "g1f3"),
            new LessonMove("Develop the bishop from f1 to the square that attacks f7.",
                "Bc4 develops the bishop and puts pressure on f7. It also clears f1 for castling.",
                "r1bqkbnr/pppp1ppp/2n5/4p3/4P3/5N2/PPPP1PPP/RNBQKB1R w KQkq - 2 3", "f1c4"),
            new LessonChoice("You have a safe king and a knight still on its starting square. There are no immediate threats. Which plan usually helps?",
                "Bring the undeveloped knight into play on a useful square and check what Black can do in reply.",
                ["Bring the knight into play", "Move the queen repeatedly to avoid developing", "Advance a flank pawn at random"], 0)
        ]),
        new("Put rooks to work",
            "Rooks need clear files. An open file has no pawns from either side. A half-open file has no pawn of yours. Connected rooks can protect each other along a rank. A rook on the seventh rank can often pressure pawns or limit the enemy king.",
        [
            new LessonMove("Move the white rook from a1 to the open d-file.",
                "Rd1 puts the rook where no pawn blocks its view up the file.", _openFilePosition, "a1d1"),
            new LessonMove("Use the open d-file to bring White's rook to the seventh rank.",
                "Rd7 can pressure the f7-pawn along the seventh rank. Recheck Black's reply before attacking it.",
                "6k1/5ppp/7n/8/8/8/5PPP/3R2K1 w - - 0 1", "d1d7"),
            new LessonChoice("No white pawn remains on the c-file, but a black pawn is still on c6. How do you describe the file for White?",
                "It is half-open for White. A white rook on the c-file can pressure the remaining black pawn.",
                ["Open", "Half-open", "Closed by a white pawn"], 1)
        ]),
        new("Read the pawn structure",
            "A pawn chain is a set of pawns protecting one another diagonally. Its base is the pawn that supports the rest without support from another pawn in the chain. An isolated pawn has no friendly pawn on either neighboring file. A passed pawn has no enemy pawn ahead on its own or adjacent files.",
        [
            new LessonSquare("Select the base of White's c3–d4–e5 pawn chain.",
                "The c3-pawn supports d4, which supports e5. The c3-pawn is the base.", _pawnChain, "c3"),
            new LessonSquare("Select White's isolated pawn in the center.",
                "White has no pawn on the c- or e-file to support d5. That makes d5 isolated.",
                "6k1/pp3ppp/8/3P4/8/8/PP3PPP/6K1 w - - 0 1", "d5"),
            new LessonMove("Advance White's central passed pawn one square closer to promotion.",
                "d6 brings the pawn closer to promotion. Black still may stop it with the king.",
                "7k/pp5p/8/3P4/8/8/7P/K7 w - - 0 1", "d5d6")
        ]),
        new("Choose a pawn break",
            "When central pawns block each other, a pawn break can challenge the structure. Look for a push that attacks an enemy pawn and think through the possible exchanges. When files are already open, placing a rook on one may be a useful way to improve your position.",
        [
            new LessonMove("Advance White's c-pawn two squares to challenge d5.",
                "c4 challenges the d5-pawn. Black can exchange or support it, so check the replies before choosing the next move.",
                "6k1/pp3ppp/2p5/3pP3/3P4/8/PPP2PPP/6K1 w - - 0 1", "c2c4"),
            new LessonChoice("Your isolated central pawn is under attack and cannot advance safely. What is a useful first plan?",
                "Use a piece to defend the pawn, or calculate a favorable exchange. An isolated pawn cannot be defended by a pawn from a neighboring file.",
                ["Push it anyway", "Consider defending it with a piece or exchanging it safely", "Wait for a friendly pawn on the empty neighboring file"],
                1)
        ])
    ];
}
