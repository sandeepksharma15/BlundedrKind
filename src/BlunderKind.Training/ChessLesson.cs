using BlunderKind.Domain;

namespace BlunderKind.Training;

public abstract record LessonExercise(string Prompt, string Explanation);

public record LessonChoice(string Prompt, string Explanation, IReadOnlyList<string> Options, int Answer, string? Fen = null)
    : LessonExercise(Prompt, Explanation);

public sealed record LessonVisualization(string Prompt, string Explanation, IReadOnlyList<string> Options, int Answer,
    string Fen, IReadOnlyList<string> Moves) : LessonChoice(Prompt, Explanation, Options, Answer, Fen);

public sealed record LessonSquare(string Prompt, string Explanation, string Fen, string Square)
    : LessonExercise(Prompt, Explanation);

public enum LessonMoveGoal
{
    Exact,
    Check,
    Mate,
    SafeDestination,
    MateWithAnyPiece
}

public sealed record LessonMove(string Prompt, string Explanation, string Fen, string Solution, LessonMoveGoal Goal = LessonMoveGoal.Exact)
    : LessonExercise(Prompt, Explanation)
{
    public IReadOnlyList<string> Alternatives { get; init; } = [];
}

public sealed record ChessLesson(string Title, string Instruction, IReadOnlyList<LessonExercise> Exercises)
{
    public override string ToString() => Title;
}

public sealed class ChessLessonSession
{
    private readonly Func<string, IChessGame> _loadPosition;
    private IChessGame? _board;
    private ChessMove[] _legalMoves = [];
    private IChessGame? _visualizationEnd;

    public ChessLessonSession(ChessLesson lesson, Func<string, IChessGame> loadPosition)
    {
        ArgumentOutOfRangeException.ThrowIfZero(lesson.Exercises.Count);
        Lesson = lesson;
        _loadPosition = loadPosition;
        LoadExercise();
    }

    public ChessLesson Lesson { get; }

    public int Index { get; private set; }

    public LessonExercise Exercise => Lesson.Exercises[Index];

    public ChessPosition? Position => _board?.Position;

    public IReadOnlyList<ChessMove> LegalMoves => _legalMoves;

    public bool Answered { get; private set; }

    public bool IsLastExercise => Index == Lesson.Exercises.Count - 1;

    public bool StudyingDiagram => Exercise is LessonVisualization && _visualizationEnd is null;

    public bool PiecesHidden => _visualizationEnd is not null && !Answered;

    public IReadOnlyList<string> VisualizationMoves { get; private set; } = [];

    public bool ChooseOption(int index)
        => !Answered && !StudyingDiagram && Exercise is LessonChoice choice && Answer(index == choice.Answer);

    public bool ChooseSquare(string square)
        => !Answered && Exercise is LessonSquare question && Answer(square == question.Square);

    public bool TryMove(ChessMove move)
    {
        if (Answered || Exercise is not LessonMove question || _board is null || !_legalMoves.Contains(move))
            return false;

        IChessGame trial = _loadPosition(question.Fen);
        if (!trial.TryPlay(move))
            return false;

        bool samePiece = move.Uci.AsSpan(0, 2).SequenceEqual(question.Solution.AsSpan(0, 2));
        bool solved = question.Goal switch
        {
            LessonMoveGoal.Check => samePiece && trial.IsInCheck,
            LessonMoveGoal.Mate => samePiece && trial.BoardOutcome?.Reason == ChessEndReason.Checkmate,
            LessonMoveGoal.MateWithAnyPiece => trial.BoardOutcome?.Reason == ChessEndReason.Checkmate,
            LessonMoveGoal.SafeDestination => samePiece && !trial.GetLegalMoves().Any(
                reply => reply.Uci.AsSpan(2, 2).SequenceEqual(move.Uci.AsSpan(2, 2))),
            _ => move.Uci == question.Solution || question.Alternatives.Contains(move.Uci)
        };
        if (!solved)
            return false;

        _board = trial;
        return Answer(true);
    }

    public void HideDiagram()
    {
        if (Exercise is not LessonVisualization exercise || !StudyingDiagram || _board is not { } board)
            return;

        IChessGame final = _loadPosition(board.Position.Fen);
        List<string> notation = [];
        foreach (string coordinates in exercise.Moves)
        {
            ChessColor side = final.Position.SideToMove;
            if (!final.TryPlay(new ChessMove(coordinates)))
                throw new InvalidOperationException("A visualization move could not be played.");

            notation.Add($"{side}: {final.LastMoveNotation ?? coordinates}");
        }

        _visualizationEnd = final;
        VisualizationMoves = notation;
    }

    public void StudyDiagramAgain()
    {
        if (!PiecesHidden)
            return;

        _visualizationEnd = null;
        VisualizationMoves = [];
    }

    public void Reveal()
    {
        if (Answered || StudyingDiagram)
            return;

        if (Exercise is LessonMove move)
            TryMove(new ChessMove(move.Solution));

        Answer(true);
    }

    public bool Advance()
    {
        if (!Answered || IsLastExercise)
            return false;

        Index++;
        LoadExercise();
        return true;
    }

    private bool Answer(bool correct)
    {
        Answered = correct;
        if (correct && _visualizationEnd is { } final)
            _board = final;

        return correct;
    }

    private void LoadExercise()
    {
        _board = Exercise switch
        {
            LessonChoice { Fen: { } fen } => _loadPosition(fen),
            LessonSquare square => _loadPosition(square.Fen),
            LessonMove move => _loadPosition(move.Fen),
            _ => null
        };
        _legalMoves = Exercise is LessonMove && _board is { } board ? [.. board.GetLegalMoves()] : [];
        _visualizationEnd = null;
        VisualizationMoves = [];
        Answered = false;
    }
}
