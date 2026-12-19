using System.Diagnostics;
using BlunderKind.Application;
using BlunderKind.Domain;

namespace BlunderKind.UI;

internal sealed partial class PlayBoardViewModel
{
    #region Fields

    private OpeningExplorer? _openingExplorer;
    private CancellationTokenSource? _practiceSearch;
    private Task _practiceJob = Task.CompletedTask;
    private bool _practiceAnalysisRequested;
    private CancellationTokenSource? _drawOfferSearch;
    private Task _drawOfferJob = Task.CompletedTask;

    #endregion

    #region Properties

    public AnalyzeChessPosition? StudyAnalysis => FindEngine(ComputerEngine.StockfishId)?.AnalyzePosition;

    public bool CanAnalyzePractice => IsPractice && BlunderAnalysis is not null;

    public bool PracticeAnalysisEnabled => CanAnalyzePractice && _settings.PracticeAnalysisEnabled;

    public IReadOnlyList<ComputerMoveCandidate> PracticeLines { get; private set; } = [];

    public bool IsAnalyzingPractice => _practiceSearch is not null;

    #endregion

    #region Methods

    public OpeningExplorerPosition? FindOpeningContinuations(ChessPosition position)
        => (_openingExplorer ??= new OpeningExplorer(_createBoard, OpeningPosition.All)).Find(position);

    public AnalysisStudy OpenAnalysisFen(string fen = AnalysisStudy.InitialFen) => new(_loadPosition, fen);

    public AnalysisStudy OpenAnalysisPgn(string pgn) => AnalysisStudy.FromPgn(_loadPosition, pgn);

    public Task<IReadOnlyList<AnalysisStudyEntry>> ReadAnalysisLibraryAsync(Guid profile, CancellationToken cancellationToken)
        => _store.ReadAnalysisLibraryAsync(profile, cancellationToken);

    public Task<string?> ReadAnalysisStudyAsync(Guid profile, Guid studyId)
        => _store.ReadAnalysisStudyAsync(profile, studyId);

    public Task SaveAnalysisStudyAsync(Guid profile, AnalysisStudyEntry entry, string pgn)
        => _store.SaveAnalysisStudyAsync(profile, entry, pgn);

    public void SetPracticeAnalysis(bool enabled)
    {
        if (!CanAnalyzePractice || _settings.PracticeAnalysisEnabled == enabled)
            return;

        _settings = _settings with { PracticeAnalysisEnabled = enabled };
        ClearPracticeAnalysis();
        RefreshPracticeAnalysis();
        _ = PersistAsync();
        Publish();
    }

    private void RefreshPracticeAnalysis()
    {
        if (!_active || !PracticeAnalysisEnabled || _practiceAnalysisRequested || !IsMatchActionAvailable
            || PendingMatchDecision is not null || _legalMoves.Count == 0 || BlunderAnalysis is not { } analyze)
        {
            return;
        }

        _practiceAnalysisRequested = true;
        _practiceJob = AnalyzePracticeAsync(analyze, [.. _played], _legalMoves, _practiceJob);
    }

    private async Task AnalyzePracticeAsync(FindComputerCandidates analyze, string[] moves,
        IReadOnlyList<ChessMove> legalMoves, Task previous)
    {
        using CancellationTokenSource search = new();
        _practiceSearch = search;
        try
        {
            await previous;
            search.Token.ThrowIfCancellationRequested();
            search.CancelAfter(TimeSpan.FromSeconds(6));
            ComputerMoveCandidates result = await analyze(moves, 10, Math.Min(3, legalMoves.Count), search.Token);
            if (_practiceSearch == search && !search.IsCancellationRequested)
                PracticeLines = [.. result.Candidates.Where(candidate => legalMoves.Contains(new ChessMove(candidate.Move)))];
        }
        catch (Exception error)
        {
            if (!search.IsCancellationRequested)
                Debug.WriteLine(error);
        }
        finally
        {
            if (_practiceSearch == search)
            {
                _practiceSearch = null;
                Publish();
            }
        }
    }

    public IReadOnlyList<(ChessMove Move, string Notation)> ReadPracticeLine(ComputerMoveCandidate candidate)
    {
        IChessGame preview = _loadPosition(_game.Position.Fen);
        IReadOnlyList<string> continuation = candidate.Continuation is { Count: > 0 } line && line[0] == candidate.Move
            ? line : [candidate.Move];
        List<(ChessMove Move, string Notation)> moves = [];
        foreach (string uci in continuation.Take(5))
        {
            ChessMove move = new(uci);
            if (!preview.TryPlay(move))
                break;

            moves.Add((move, preview.LastMoveNotation ?? uci));
        }

        return moves;
    }

    private void ClearPracticeAnalysis()
    {
        CancellationTokenSource? search = _practiceSearch;
        _practiceSearch = null;
        search?.Cancel();
        PracticeLines = [];
        _practiceAnalysisRequested = false;
    }

    private async Task EvaluateDrawOfferAsync(Task previous)
    {
        // Personalities have no UCI draw response. Use a conservative position-based policy for all of them.
        if (_played.Count < 20 || BlunderAnalysis is not { } analyze)
        {
            Notice = _played.Count < 20 ? "The opponent declines early draw offers."
                : "Stockfish is unavailable to consider the draw offer.";
            return;
        }

        using CancellationTokenSource search = new();
        _drawOfferSearch = search;
        Notice = "The opponent is considering your draw offer…";
        try
        {
            string[] moves = [.. _played];
            await previous;
            search.Token.ThrowIfCancellationRequested();
            search.CancelAfter(TimeSpan.FromSeconds(6));
            ComputerMoveCandidates result = await analyze(moves, 11, 1, search.Token);
            if (_drawOfferSearch != search || CheckFlag())
                return;

            ComputerMoveCandidate? score = result.Candidates.FirstOrDefault(candidate => candidate.Move == result.BestMove);
            if (score is { MateIn: null, Centipawns: >= -35 and <= 35 } && _game.TryAgreeDraw())
            {
                Notice = null;
                CompleteMatchDecision();
            }
            else
            {
                Notice = score is null ? "Stockfish could not evaluate this draw offer." : "The opponent declined your draw offer.";
            }
        }
        catch (Exception error)
        {
            Debug.WriteLine(error);
            if (_drawOfferSearch == search)
                Notice = "Stockfish could not evaluate this draw offer.";
        }
        finally
        {
            if (_drawOfferSearch == search)
                _drawOfferSearch = null;

            Publish();
        }
    }

    private void CancelDrawOffer()
    {
        if (_drawOfferSearch is not { } search)
            return;

        _drawOfferSearch = null;
        search.Cancel();
        Notice = null;
    }

    #endregion
}
