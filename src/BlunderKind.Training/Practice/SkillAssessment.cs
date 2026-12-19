using BlunderKind.Application;
using BlunderKind.Domain;

namespace BlunderKind.Training;

public enum AssessmentAttempt
{
    Invalid,
    Correct,
    Incorrect
}

public sealed class SkillAssessment
{
    #region Fields

    private static readonly PositionPrompt[] _prompts =
    [
        new("4k3/8/8/3q4/8/2N5/8/4K3 w - - 0 1", "Capture the undefended queen.",
            "c3d5", "The knight on c3 can capture the queen on d5."),
        new("7k/8/3q4/4N3/8/8/8/4K3 w - - 0 1", "Use the knight to check the king and threaten the queen.",
            "e5f7", "Nf7+ attacks the king on h8 and the queen on d6."),
        new("7k/8/5KQ1/8/8/8/8/8 w - - 0 1", "Find checkmate in one move.",
            null, "Qg7# mates. The white king protects the queen on g7.")
    ];

    private readonly Func<string, IChessGame> _loadPosition;
    private IChessGame _board;
    private int _index;

    #endregion

    #region Constructors

    public SkillAssessment(Func<string, IChessGame> loadPosition)
    {
        _loadPosition = loadPosition;
        _board = _loadPosition(_prompts[0].Fen);
    }

    #endregion

    #region Properties

    public ChessPosition Position => _board.Position;

    public IReadOnlyList<ChessMove> LegalMoves => _board.GetLegalMoves();

    public int Number => _index + 1;

    public static int Total => _prompts.Length;

    public int CorrectCount { get; private set; }

    public string Prompt => _prompts[_index].Task;

    public string Explanation => _prompts[_index].Explanation;

    public AssessmentAttempt? Answer { get; private set; }

    public bool IsComplete { get; private set; }

    public StockfishOpponent Recommendation => IsComplete
        ? StockfishOpponent.Find(CorrectCount switch
        {
            0 => "mira-moss",
            1 => "pippin-thimble",
            2 => "rafe-ember",
            _ => "calder-slate"
        })!
        : throw new InvalidOperationException("Finish the assessment before selecting a recommendation.");

    #endregion

    #region Methods

    public AssessmentAttempt Submit(ChessMove move)
    {
        if (Answer.HasValue || IsComplete || !_board.TryPlay(move))
            return AssessmentAttempt.Invalid;

        PositionPrompt prompt = _prompts[_index];
        bool correct = prompt.Solution is { } solution ? move.Uci == solution
            : _board.BoardOutcome?.Reason == ChessEndReason.Checkmate;
        if (correct)
            CorrectCount++;

        Answer = correct ? AssessmentAttempt.Correct : AssessmentAttempt.Incorrect;
        return Answer.Value;
    }

    public void Advance()
    {
        if (!Answer.HasValue || IsComplete)
            return;

        if (Number == Total)
        {
            IsComplete = true;
            return;
        }

        _board = _loadPosition(_prompts[++_index].Fen);
        Answer = null;
    }

    private sealed record PositionPrompt(string Fen, string Task, string? Solution, string Explanation);

    #endregion
}