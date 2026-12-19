using System.Diagnostics;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media;
using BlunderKind.Application;
using BlunderKind.Domain;
using BlunderKind.Training;
using static BlunderKind.UI.UiText;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    private HomeActivity? _homeActivity;
    private Guid? _homeActivityProfile;
    private CancellationTokenSource? _loadingHomeActivity;
    private HomeBoard? _homeSavedPreview;
    private HomeBoard? _homeMistakePreview;

    private void RefreshHomeActivity()
    {
        if (!HomePage.IsVisible)
        {
            _loadingHomeActivity?.Cancel();
            _homeActivityProfile = null;
            return;
        }

        if (Model.Profile is not { } profile || Model.IsLoading)
            return;

        if (_homeActivityProfile != profile.Id || _homeActivity is null && _loadingHomeActivity is null)
        {
            _homeActivityProfile = profile.Id;
            _homeActivity = null;
            PaintHomeActivity();
            _ = LoadHomeActivityAsync(profile.Id);
        }
        else
        {
            PaintHomeActivity();
        }
    }

    private async Task LoadHomeActivityAsync(Guid profileId)
    {
        _loadingHomeActivity?.Cancel();
        using CancellationTokenSource loading = new();
        _loadingHomeActivity = loading;
        try
        {
            HomeActivity activity = await Model.ReadHomeActivityAsync(profileId, loading.Token);
            if (!loading.IsCancellationRequested && Model.Profile?.Id == profileId && HomePage.IsVisible)
            {
                _homeActivity = activity;
                LoadHomeLessonProgress(profileId, activity.Lessons);
                PaintHomeActivity();
            }
        }
        catch (OperationCanceledException) when (loading.IsCancellationRequested)
        {
        }
        catch (Exception error)
        {
            Debug.WriteLine(error);
            if (!loading.IsCancellationRequested && HomePage.IsVisible && Model.Profile?.Id == profileId)
            {
                HomePage.HomeNotice.Text = Translate("HomeActivityUnavailable");
                HomePage.HomeNotice.IsVisible = true;
                HomePage.HomeContinueDetail.Text = Translate("HomeActivityUnavailable");
            }
        }
        finally
        {
            if (_loadingHomeActivity == loading)
                _loadingHomeActivity = null;
        }
    }

    private void PaintHomeActivity()
    {
        if (Model.Profile is not { } profile)
            return;

        HomeActivity? activity = _homeActivity;
        ChessGameSave? save = activity?.Saved;
        GameSettings? quick = activity?.QuickPlay;
        bool available = !Model.IsLoading;
        StockfishOpponent? opponent = StockfishOpponent.Find(save?.Settings.OpponentId);
        HomePage.HomeOpponentPortraitFrame.IsVisible = opponent is not null;
        HomePage.HomeOpponentPortrait.Source = opponent is null ? null : Artwork($"Opponents/{opponent.Id}.jpg");
        HomePage.HomeOpponentName.IsVisible = save is not null;
        HomePage.HomeOpponentName.Text = save is null ? null : OpponentName(save.Settings);
        HomePage.HomeContinueDetail.Text = save is null
            ? Translate(activity is null ? "HomeLoadingActivity" : "NoGameToResume")
            : save.Settings.ComputerOpponent
                ? Translate("HomeResumeDetail", SideName(save.Settings.PlayerColor), DescribeTimeControl(save.Settings))
                : DescribeTimeControl(save.Settings);
        HomePage.HomeSavedTurn.Text = activity?.SavedPosition is { } savedPosition
            ? Translate("ToMove", SideName(savedPosition.SideToMove)) : null;
        HomePage.HomeLastMove.Text = activity?.LastMoveNotation is { } notation ? Translate("HomeAfterMove", notation) : null;
        HomePage.HomeContinueButton.IsVisible = save is not null;
        HomePage.HomeContinueButton.IsEnabled = available && save is not null;
        HomePage.HomeFirstGameButton.IsVisible = activity is not null && save is null;
        HomePage.HomeSavedGamesButton.IsEnabled = available;
        if (save is not null && activity?.SavedPosition is { } position)
            PaintHomeBoard(HomePage.HomeSavedBoard, ref _homeSavedPreview, position, save.Flipped, save.Moves.LastOrDefault(), false);
        else
            HomePage.HomeSavedBoard.IsVisible = false;

        HomePage.HomeQuickDetail.Text = quick is null ? Translate("HomeNoQuickPlay") : Translate("HomeQuickDetail", OpponentName(quick), DescribeTimeControl(quick));
        HomePage.HomeQuickPlayButton.Content = quick is null ? null : Translate("HomeStartQuickGame", DescribeTimeControl(quick));
        HomePage.HomeQuickPlayButton.IsVisible = quick is not null;
        HomePage.HomeQuickPlayButton.IsEnabled = quick is not null && available && Model.CanStartHomeQuickPlay(quick);
        if (quick is not null && !HomePage.HomeQuickPlayButton.IsEnabled && available)
            HomePage.HomeQuickDetail.Text = Translate("HomeQuickEngineMissing", HomePage.HomeQuickDetail.Text!);

        HomePage.HomePlayerName.Text = profile.Name;
        HomePage.HomeProfilePortrait.Source = ProfileAvatarSource(profile.Avatar) ?? PieceImage('K');
        HomePage.HomeCompletedCount.Text = activity is null ? Translate("HomeLoadingActivity") : CompletedGameSummary(activity.Completed);
        HomePage.HomeWins.Text = activity?.Wins.ToString() ?? "–";
        HomePage.HomeDraws.Text = activity?.Draws.ToString() ?? "–";
        HomePage.HomeLosses.Text = activity?.Losses.ToString() ?? "–";

        PaintHomeLesson();
        ReviewMistake? mistake = activity?.Mistake;
        bool reviewable = activity?.LastCompleted is { Moves.Length: > 0 };
        HomePage.HomeMistakeDetail.Text = mistake is not null
            ? Translate("HomeLastMistake", mistake.PlayedNotation)
            : Translate(reviewable && activity!.ReviewCached ? "HomeNoReviewMistake"
                : reviewable ? "HomeReviewToFindMistake" : "HomeNoReviewGame");
        HomePage.HomeMistakeButton.IsVisible = mistake is not null || reviewable && !activity!.ReviewCached;
        HomePage.HomeMistakeButton.Content = Translate(mistake is not null ? "HomeRetryPosition" : "HomeReviewLastGame");
        if (mistake is not null)
            PaintHomeBoard(HomePage.HomeMistakeBoard, ref _homeMistakePreview, mistake.Before,
                mistake.Before.SideToMove == ChessColor.Black, mistake.Played, true);
        else
            HomePage.HomeMistakeBoard.IsVisible = false;
    }

    private string OpponentName(GameSettings settings) => settings.EngineMatch is not null || !settings.ComputerOpponent
        ? Model.DescribeGameMode(settings)
        : StockfishOpponent.Find(settings.OpponentId)?.Name
            ?? (settings.StockfishElo is { } elo ? $"Stockfish · {elo.TargetElo} Elo" : Model.DescribeComputerEngine(settings));

    private static string CompletedGameSummary(int count) => count switch
    {
        0 => Translate("NoCompletedGamesYet"),
        1 => Translate("OneCompletedGame"),
        _ => Translate("CompletedGameCount", count)
    };

    private sealed class HomeBoard
    {
        public UniformGrid Tiles { get; } = new() { Rows = 8, Columns = 8 };
        public BoardArrows Arrows { get; } = new() { IsHitTestVisible = false, ClipToBounds = true };
    }

    private void PaintHomeBoard(Border frame, ref HomeBoard? preview, ChessPosition position, bool flipped, string? move, bool mistake)
    {
        if (_boardTheme is not { } theme)
            return;

        if (preview is null)
        {
            preview = new HomeBoard();
            Grid board = new() { IsHitTestVisible = false };
            board.Children.Add(preview.Tiles);
            board.Children.Add(preview.Arrows);
            frame.Child = board;
            for (int index = 0; index < 64; index++)
                preview.Tiles.Children.Add(new Border { Child = new Image { Stretch = Stretch.Uniform } });
        }

        char[] pieces = position.ReadPieces();
        for (int index = 0; index < pieces.Length; index++)
        {
            Border tile = (Border)preview.Tiles.Children[index];
            tile.Background = TileBrush((index / 8 + index % 8) % 2 == 0 ? theme.Light : theme.Dark);
            ((Image)tile.Child!).Source = PieceImage(pieces[flipped ? 63 - index : index]);
        }

        if (mistake && move is { Length: >= 4 })
            preview.Arrows.SetStudyMarks([new(StudyMarkColor.Red, move[..2], move[2..4])], flipped);
        else
            preview.Arrows.SetMoves(flipped, move, null, null);

        AutomationProperties.SetName(frame, Translate(mistake ? "HomeMistakeBoardLabel" : "HomeSavedBoardLabel",
            Translate("ToMove", SideName(position.SideToMove))));
        frame.IsVisible = true;
    }

    private void HomeQuickPlay_Click(object? sender, RoutedEventArgs e)
    {
        if (_homeActivity?.QuickPlay is { } settings && !Model.IsLoading && Model.IsHome && Model.Profile is not null
            && Model.CanStartHomeQuickPlay(settings))
        {
            Model.StartNewGame(settings);
            Header.NewGameButton.Focus();
        }
    }

    private async void HomeMistake_Click(object? sender, RoutedEventArgs e)
    {
        if (_homeActivity?.LastCompleted is { Moves.Length: > 0 } game)
            await OpenReviewAsync(game, _homeActivity.Mistake?.Ply);
    }
}
