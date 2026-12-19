using System.Diagnostics;
using System.Globalization;
using BlunderKind.Application;
using static BlunderKind.UI.UiText;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    private CancellationTokenSource? _loadingSetupRating;
    private LocalEloRating? _setupRating;
    private bool _setupRatingReady;

    private async Task LoadSetupRatingAsync()
    {
        _loadingSetupRating?.Cancel();
        _setupRatingReady = false;
        _setupRating = null;
        if (Model.Profile is not { } profile)
            return;

        using CancellationTokenSource loading = new();
        _loadingSetupRating = loading;
        try
        {
            LocalEloRating? rating = await Model.ReadLocalRatingAsync(profile.Id, loading.Token);
            if (!loading.IsCancellationRequested && Model.Profile?.Id == profile.Id)
            {
                _setupRating = rating;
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

        GameOptions.RatingProjections.IsVisible = _setupRatingReady;
        if (!_setupRatingReady)
        {
            GameOptions.RatingProjectionStatus.Text = Translate(_loadingSetupRating is null ? "RatingProjectionUnavailable" : "RatingProjectionLoading");
            return;
        }

        int opponent = _selectedOpponent.EstimatedElo;
        LocalRatingChange win = LocalRating.CalculateChange(_setupRating, opponent, 2);
        LocalRatingChange draw = LocalRating.CalculateChange(_setupRating, opponent, 1);
        LocalRatingChange loss = LocalRating.CalculateChange(_setupRating, opponent, 0);
        GameOptions.RatingProjectionStatus.Text = Translate(_setupRating is null ? "RatingProjectionStarting" : "RatingProjectionBasedOn", win.Before);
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
        => Translate("RatingRecordedChange", change.Before, change.After.DisplayElo, SignedElo(change.Delta));

    private static string SignedElo(int points) => points.ToString("+0;-0;0", CultureInfo.CurrentCulture);
}
