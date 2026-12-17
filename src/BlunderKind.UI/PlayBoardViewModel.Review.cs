using BlunderKind.Application;
using BlunderKind.Intelligence;
using BlunderKind.Training;

namespace BlunderKind.UI;

internal sealed partial class PlayBoardViewModel
{
    private CancellationTokenSource? _reviewSearch;
    private Task _reviewFinished = Task.CompletedTask;

    public bool CanReviewCompletedGame => _hasStartedGame && IsFinished && _played.Count > 0;

    public bool HasReviewEngine => FindEngine(ComputerEngine.StockfishId)?.AnalyzePositions is not null;

    public ChessGameSave? CurrentCompletedGame => CanReviewCompletedGame
        ? new(_id, DateTimeOffset.UtcNow, _settings, _played.ToArray(), _clock?.Reading, _game.Outcome, IsFlipped)
        : null;

    public Task<IReadOnlyList<ChessGameSave>> ReadCompletedGamesAsync(CancellationToken cancellationToken)
        => Profile is { } profile ? _store.ReadCompletedAsync(profile.Id, cancellationToken)
            : Task.FromResult<IReadOnlyList<ChessGameSave>>([]);

    public async Task<IReadOnlyList<ReviewMistake>> ReviewCompletedGameAsync(ChessGameSave game,
        IProgress<(int Done, int Total)> progress)
    {
        if (game.Outcome is null || game.Moves.Length == 0
            || FindEngine(ComputerEngine.StockfishId)?.AnalyzePositions is not { } analyze)
        {
            throw new InvalidOperationException("This game cannot be reviewed.");
        }

        CancelGameReview();
        Task previous = _reviewFinished;
        using CancellationTokenSource search = new();
        TaskCompletionSource finished = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _reviewSearch = search;
        _reviewFinished = finished.Task;
        try
        {
            await previous;
            search.Token.ThrowIfCancellationRequested();
            return await GameReviewer.ReviewAsync(game, _createBoard, _loadPosition, analyze, progress, search.Token);
        }
        finally
        {
            if (_reviewSearch == search)
                _reviewSearch = null;

            finished.SetResult();
        }
    }

    public MistakePractice CreateMistakePractice(ReviewMistake mistake)
        => new(_loadPosition(mistake.Before.Fen), mistake.Better);

    public void CancelGameReview() => _reviewSearch?.Cancel();
}
