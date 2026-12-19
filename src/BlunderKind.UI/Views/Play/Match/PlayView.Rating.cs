using System.Diagnostics;
using System.Globalization;
using BlunderKind.Application;
using static BlunderKind.UI.UiText;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    private CancellationTokenSource? _loadingSetupRating;
    private LocalRatingSummary? _setupRatings;
    private bool _setupRatingReady;

    private async Task LoadSetupRatingAsync()
    {
        _loadingSetupRating?.Cancel();
        _setupRatingReady = false;
        _setupRatings = null;
        if (Model.Profile is not { } profile)
            return;

        using CancellationTokenSource loading = new();
        _loadingSetupRating = loading;
        try
        {
            LocalRatingSummary ratings = await Model.ReadLocalRatingsAsync(profile.Id, loading.Token);
            if (!loading.IsCancellationRequested && Model.Profile?.Id == profile.Id)
            {
                _setupRatings = ratings;
                _setupRatingReady = true;
            }
        }
        catch (OperationCanceledException) when (loading.IsCancellationRequested)
        {
        }
        catch (Exception error)
        {
            Debug.WriteLine(error);
        }
        finally
        {
            if (_loadingSetupRating == loading)
            {
                _loadingSetupRating = null;
                if (!loading.IsCancellationRequested && Model.IsNewGamePending)
                    RefreshRatingProjection();
            }
        }
    }

    private void RefreshRatingProjection()
    {
        bool rated = SelectedRules == PlayRules.Rated;
        GameOptions.RatingProjection.IsVisible = rated;
        if (!rated)
            return;

        LocalRatingPool pool = LocalRating.PoolFor(RatedTimeControl) ?? LocalRatingPool.Rapid;
        GameOptions.RatingProjectionTitle.Text = Translate("RatingProjectionPoolTitle", Translate($"RatingPool{pool}"));
        GameOptions.RatingProjections.IsVisible = _setupRatingReady;
        if (!_setupRatingReady)
        {
            GameOptions.RatingProjectionStatus.Text = Translate(_loadingSetupRating is null ? "RatingProjectionUnavailable" : "RatingProjectionLoading");
            return;
        }

        int opponent = _selectedOpponent.EstimatedElo;
        LocalEloRating? rating = _setupRatings?.ForPool(pool);
        LocalRatingChange win = LocalRating.CalculateChange(rating, opponent, 2, pool);
        LocalRatingChange draw = LocalRating.CalculateChange(rating, opponent, 1, pool);
        LocalRatingChange loss = LocalRating.CalculateChange(rating, opponent, 0, pool);
        GameOptions.RatingProjectionStatus.Text = Translate(rating is null ? "RatingProjectionStarting" : "RatingProjectionBasedOn", win.Before);
        GameOptions.RatingWin.Text = SignedElo(win.Delta);
        GameOptions.RatingDraw.Text = SignedElo(draw.Delta);
        GameOptions.RatingLoss.Text = SignedElo(loss.Delta);
    }

    private void RefreshGameRatingResult()
    {
        PlayScroll.GameRatingResult.Text = Model.CompletedRatingChange is { } change ? DescribeRatingChange(change)
            : Model.RatedGameEndedEarly ? Translate("RatingEndedEarly") : null;
        PlayScroll.GameRatingResult.IsVisible = PlayScroll.GameRatingResult.Text is not null;
    }

    private static string DescribeRatingChange(LocalRatingChange change)
        => Translate("RatingPoolRecordedChange", Translate($"RatingPool{change.Pool}"), change.Before, change.After.DisplayElo, SignedElo(change.Delta));

    private static string SignedElo(int points) => points.ToString("+0;-0;0", CultureInfo.CurrentCulture);
}
