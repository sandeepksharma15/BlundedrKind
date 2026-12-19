using BlunderKind.Application;
using BlunderKind.Domain;

namespace BlunderKind.UI;

internal sealed record HomeActivity(
    IReadOnlyList<ChessGameSave> RecentSaved, ChessPosition? SavedPosition,
    GameSettings? QuickPlay, int Completed, int Wins, int Draws, int Losses,
    ChessGameSave? LastCompleted, bool ReviewCached, ReviewMistake? Mistake, IReadOnlyList<LessonProgress> Lessons, LocalRatingSummary RatingSummary)
{
    public ChessGameSave? Saved => RecentSaved.FirstOrDefault();
}

internal sealed partial class PlayBoardViewModel
{
    public async Task<HomeActivity> ReadHomeActivityAsync(Guid profileId, CancellationToken cancellationToken)
    {
        Task<IReadOnlyList<ChessGameSave>> unfinishedTask = _store.ReadUnfinishedAsync(profileId, cancellationToken);
        Task<IReadOnlyList<ChessGameSave>> completedTask = _store.ReadCompletedAsync(profileId, cancellationToken);
        Task<IReadOnlyList<LessonProgress>> lessonTask = _store.ReadLessonProgressAsync(profileId, cancellationToken);
        Task<LocalRatingSummary> ratingTask = _store.ReadLocalRatingsAsync(profileId, cancellationToken);
        await Task.WhenAll(unfinishedTask, completedTask, lessonTask, ratingTask);
        IReadOnlyList<ChessGameSave> unfinished = await unfinishedTask;
        IReadOnlyList<ChessGameSave> completed = await completedTask;
        ChessGameSave? saved = unfinished.FirstOrDefault();
        ChessPosition? position = null;

        if (saved is not null)
        {
            try
            {
                position = ReplaySavedGame(saved, out _, out _).Position;
            }
            catch (Exception error) when (error is InvalidDataException or FormatException or ArgumentException)
            {
                System.Diagnostics.Debug.WriteLine(error);
            }
        }

        GameSettings? quickPlay = unfinished.Concat(completed)
            .Where(static game => IsPlayerGame(game.Settings))
            .MaxBy(static game => game.UpdatedAt)?.Settings;
        if (quickPlay is not null)
            quickPlay = quickPlay with { StartingFen = null, Odds = null, OpeningId = null, Chess960Index = null };
        if (quickPlay?.Rules == PlayRules.Rated)
            quickPlay = quickPlay with { Rules = PlayRules.Unassisted, RatedMatch = null };

        int wins = 0, draws = 0, losses = 0;
        foreach (ChessGameSave game in completed)
        {
            if (!IsPlayerGame(game.Settings) || game.Outcome is not { } outcome)
                continue;

            if (outcome.Winner is null)
                draws++;
            else if (outcome.Winner == game.Settings.PlayerColor)
                wins++;
            else
                losses++;
        }

        ChessGameSave? lastCompleted = completed.FirstOrDefault();
        GameReview? review = lastCompleted is { Moves.Length: > 0 }
            ? await _store.ReadReviewAsync(profileId, lastCompleted.Id, cancellationToken) : null;
        bool cached = lastCompleted is not null && review?.Matches(lastCompleted) == true;
        ReviewMistake? mistake = cached && lastCompleted is { } gameWithReview
            ? review!.Mistakes.FirstOrDefault(m => gameWithReview.Settings.EngineMatch is null
                && (!gameWithReview.Settings.ComputerOpponent || m.Before.SideToMove == gameWithReview.Settings.PlayerColor))
            : null;

        return new(unfinished.Take(5).ToArray(), position, quickPlay, completed.Count, wins, draws, losses,
            lastCompleted, cached, mistake, await lessonTask, await ratingTask);
    }

    public Task SaveHomeLessonProgressAsync(Guid profileId, LessonProgress progress)
        => _store.SaveLessonProgressAsync(profileId, progress);

    public void ResumeHomeGame(ChessGameSave saved)
    {
        if (IsHome && !IsLoading && Profile is not null)
            ResumeSavedGame(saved);
    }

    public bool CanStartHomeQuickPlay(GameSettings settings)
    {
        ComputerEngine? engine = FindEngine(settings.ComputerEngineId ?? ComputerEngine.StockfishId);
        return engine is not null && (settings.StockfishElo is null || engine.EloControl is not null);
    }

    private static bool IsPlayerGame(GameSettings settings) => settings.ComputerOpponent && settings.EngineMatch is null;
}
