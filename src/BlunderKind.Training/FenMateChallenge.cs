using BlunderKind.Application;
using BlunderKind.Domain;

namespace BlunderKind.Training;

public sealed record ImportedMateExercise(string Fen, string Solution, ChessColor SideToMove, string Notation)
    : LessonMove($"{SideToMove} to move. Find mate in one.", $"One solution is {Notation}.",
        Fen, Solution, LessonMoveGoal.MateWithAnyPiece);

public static class FenMateChallenge
{
    public const int MaximumFenLength = 128;

    public static IReadOnlyList<ChessLesson> Examples { get; } =
    [
        new("Example: rook mate", "Find one move that leaves the opposing king in check with no legal reply.", [
            new LessonMove("White to move. Find mate in one.",
                "One solution is Rc8#. The rook covers the back rank and the king guards g7 and h7.",
                "7k/8/6K1/8/8/8/8/2R5 w - - 0 1", "c1c8", LessonMoveGoal.MateWithAnyPiece)
        ]),
        new("Example: Black to move", "The active color comes from the FEN. Here Black has the move.", [
            new LessonMove("Black to move. Find mate in one.",
                "One solution is Qg2#. The black king protects the queen on g2.",
                "8/8/8/6q1/8/5k2/8/7K b - - 0 1", "g5g2", LessonMoveGoal.MateWithAnyPiece)
        ])
    ];

    public static ChessLesson Create(string fen, Func<string, IChessGame> loadPosition, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(fen) || fen.Length > MaximumFenLength)
            throw new FormatException("Enter a FEN with six fields.");

        ChessPosition start = new AnalysisStudy(loadPosition, fen).ReadSetup();
        LocalChessGame game = new(loadPosition(start.Fen));
        if (game.Outcome is not null)
            throw new FormatException("The game is already over in this position.");

        MateSearchResult result = new ForcedMateSearch(loadPosition).Solve(start.Fen, 1, cancellationToken);
        if (result.Status == MateSearchStatus.SearchInterrupted)
            throw new InvalidOperationException("The search ended before it could verify this challenge.");
        if (result.Status != MateSearchStatus.Found)
            throw new FormatException("The side to move has no mate in one in this position.");

        string solution = result.Line[0];
        if (!game.TryPlay(new ChessMove(solution)))
            throw new InvalidOperationException("The challenge solution could not be replayed.");

        string notation = game.LastMoveNotation ?? solution;
        return new("Imported FEN", "Find a legal checkmate for the side to move. Any mating move counts.", [
            new ImportedMateExercise(start.Fen, solution, start.SideToMove, notation)
        ]);
    }
}
