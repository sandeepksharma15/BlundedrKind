using System.Diagnostics;
using BlunderKind.Application;
using BlunderKind.Domain;
using BlunderKind.Intelligence;

namespace BlunderKind.UI;

internal sealed partial class PlayBoardViewModel
{
    private CancellationTokenSource? _destinationSearch;
    private Task _destinationJob = Task.CompletedTask;
    private string? _assessedSource;
    private string? _destinationMessage;
    private IReadOnlyDictionary<string, MoveFeedback> _destinations = new Dictionary<string, MoveFeedback>();

    private AnalyzeLegalDestinations? DestinationAnalysis => FindEngine(ComputerEngine.StockfishId)?.AnalyzeDestinations;

    public bool HasAssistedAnalysis => IsPractice && DestinationAnalysis is not null;

    public bool CanAssessDestinations => HasAssistedAnalysis && CanUseBoard && SelectedSquare is not null && _destinationSearch is null;

    public string? DestinationStatus => IsPractice && SelectedSquare == _assessedSource ? _destinationMessage : null;

    public MoveFeedback? GetDestinationFeedback(string square)
        => IsPractice && CanUseBoard && SelectedSquare == _assessedSource && _destinations.TryGetValue(square, out MoveFeedback feedback)
            ? feedback : null;

    public Task AssessDestinationsAsync()
    {
        if (!CanAssessDestinations || SelectedSquare is not { } source || DestinationAnalysis is not { } analyze || CheckFlag())
            return Task.CompletedTask;

        ChessMove[] candidates = _legalMoves.Where(move => move.Uci.StartsWith(source, StringComparison.Ordinal)).ToArray();
        if (candidates.Length == 0)
            return Task.CompletedTask;

        ClearDestinationAnalysis();
        return _destinationJob = AssessDestinationsAsync(analyze, _played.ToArray(), candidates, source, _destinationJob);
    }

    private async Task AssessDestinationsAsync(AnalyzeLegalDestinations analyze, string[] moves, ChessMove[] candidates,
        string source, Task previous)
    {
        using CancellationTokenSource search = new();
        _destinationSearch = search;
        _assessedSource = source;
        _destinationMessage = "Stockfish is comparing legal destinations…";
        Publish();
        try
        {
            await previous;
            search.Token.ThrowIfCancellationRequested();
            search.CancelAfter(TimeSpan.FromSeconds(12));
            LegalDestinationScores result = await analyze(moves, candidates, search.Token);
            if (_destinationSearch != search || search.IsCancellationRequested)
                return;

            _destinations = result.Destinations.ToDictionary(score => score.Move[2..4],
                score => DestinationFeedback.Compare(result.Best, score), StringComparer.Ordinal);
            _destinationMessage = _destinations.Count == 0 ? "Stockfish had no destination scores."
                : "★ Stronger   • Playable   ! Riskier";
        }
        catch (Exception error)
        {
            if (_destinationSearch == search)
            {
                Debug.WriteLine(error);
                _destinationMessage = "Stockfish could not finish comparing these destinations. Try again.";
            }
        }
        finally
        {
            if (_destinationSearch == search)
            {
                _destinationSearch = null;
                Publish();
            }
        }
    }

    private void ClearDestinationAnalysis()
    {
        CancellationTokenSource? search = _destinationSearch;
        _destinationSearch = null;
        search?.Cancel();
        _assessedSource = null;
        _destinationMessage = null;
        _destinations = new Dictionary<string, MoveFeedback>();
    }
}
