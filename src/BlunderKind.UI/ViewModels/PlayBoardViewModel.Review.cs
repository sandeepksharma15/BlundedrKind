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

    public async Task<(GameReview Review, bool FromCache)> ReviewCompletedGameAsync(ChessGameSave game, int depth,
        IProgress<(int Done, int Total)> progress)
    {
        if (game.Outcome is null || game.Moves.Length == 0 || Profile is not { } profile)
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
            GameReview? cached = await _store.ReadReviewAsync(profile.Id, game.Id, search.Token);
            if (cached?.Matches(game) != true)
                cached = null;
            if (cached is { Version: GameReview.CurrentVersion } && cached.Depth == depth)
                return (cached, true);

            if (FindEngineForPosition(ComputerEngine.StockfishId, game.Settings.StartingFen)?.AnalyzePositions is not { } analyze)
                return cached is not null ? (cached, true) : throw new InvalidOperationException("Stockfish is required to create a review.");

            progress.Report((0, game.Moves.Length));
            GameReview review;
            try
            {
                review = await GameReviewer.ReviewAsync(game, _createBoard, _loadPosition, analyze, depth, progress, search.Token);
            }
            catch (Exception error) when (cached is not null && error is not OperationCanceledException && !search.IsCancellationRequested)
            {
                System.Diagnostics.Debug.WriteLine(error);
                return (cached, true);
            }
            await _store.SaveReviewAsync(profile.Id, game.Id, review, search.Token);
            return (review, false);
        }
        finally
        {
            if (_reviewSearch == search)
                _reviewSearch = null;

            finished.SetResult();
        }
    }

    public MistakePractice CreateMistakePractice(ReviewMistake mistake)
        => new(_loadPosition(mistake.Before.Fen), new(mistake.Better));

    public Task<IReadOnlyList<SavedPractice>> ReadSavedPracticeAsync(Guid? gameId = null, CancellationToken cancellationToken = default)
        => Profile is { } profile ? _store.ReadSavedPracticeAsync(profile.Id, gameId, cancellationToken)
            : Task.FromResult<IReadOnlyList<SavedPractice>>([]);

    public Task SetSavedPracticeAsync(SavedPractice item, bool saved)
        => Profile is { } profile ? _store.SetSavedPracticeAsync(profile.Id, item, saved)
            : throw new InvalidOperationException("Select a local profile to save practice.");

    public void CancelGameReview() => _reviewSearch?.Cancel();
}
