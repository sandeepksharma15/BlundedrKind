using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Interactivity;
using BlunderKind.Application;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    private string? _homeDestination;
    private Button? _homeDestinationButton;
    private CancellationTokenSource? _loadingHomeProgress;
    private bool? _wideHome;

    private void SizeHome(double width)
    {
        bool wide = width >= 730;
        if (_wideHome == wide)
            return;

        _wideHome = wide;
        HomeLayout.ColumnDefinitions = new ColumnDefinitions(wide ? "5*,3*" : "*");
        HomeLayout.RowDefinitions = new RowDefinitions(wide ? "Auto" : "Auto,Auto");
        Grid.SetColumn(HomeResumePanel, wide ? 1 : 0);
        Grid.SetRow(HomeResumePanel, wide ? 0 : 1);
        HomeHero.Height = wide ? 224 : 156;
        HomeDestinations.Columns = wide ? 4 : 2;
    }

    private void RefreshHome()
    {
        bool home = Model.IsHome && !Model.IsStarting && !Model.IsIntroductionOpen && !Model.IsSettingsOpen;
        HomePage.IsVisible = home && _homeDestination is null && !IsReviewOpen && !_studyOpen;
        HomeDestinationPage.IsVisible = home && _homeDestination is not null && !IsReviewOpen && !_studyOpen;
        if (!home)
            return;

        if (HomeArtworkImage.Source is null)
            HomeArtworkImage.Source = Artwork("Home/chess-study.jpg");

        bool available = !Model.IsLoading && Model.Profile is not null;
        HomeActions.IsEnabled = HomeDestinations.IsEnabled = available;
        HomeContinueButton.IsEnabled = available && Model.CanContinue;
        HomeContinueButton.Classes.Set("primary", Model.CanContinue);
        HomeNewGameButton.Classes.Set("primary", !Model.CanContinue);
        HomeProfileButton.IsEnabled = available;
        HomeProfileButton.Content = Model.Profile?.Name ?? "Profile";
        HomeContinueDetail.Text = Model.CanContinue ? Model.DescribeGameMode(Model.Settings) : "No game to resume";
        HomeNotice.Text = Model.Notice;
        HomeNotice.IsVisible = Model.Notice is not null;
    }

    private async void ReturnHome_Click(object? sender, RoutedEventArgs e)
    {
        _homeDestination = null;
        _homeDestinationButton = null;
        HomePage.Offset = default;
        await Model.OpenHomeAsync();
        FocusHomeAction();
    }

    private void HomeContinue_Click(object? sender, RoutedEventArgs e)
    {
        Model.ContinueGame();
        NewGameButton.Focus();
    }

    private void HomeIntroduction_Click(object? sender, RoutedEventArgs e) => Model.OpenIntroduction();

    private void HomeFirstGame_Click(object? sender, RoutedEventArgs e)
    {
        Model.OpenIntroduction();
        if (!Model.IsIntroductionOpen)
            return;

        _introductionStep = IntroductionStep.Opponent;
        RefreshIntroduction();
    }

    private void HomeAssessment_Click(object? sender, RoutedEventArgs e)
    {
        Model.OpenIntroduction();
        if (Model.IsIntroductionOpen)
            StartAssessment_Click(sender, e);
    }

    private async void HomeDestination_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string destination } button)
            return;

        _homeDestination = destination;
        _homeDestinationButton = button;
        HomeDestinationTitle.Text = destination;
        HomePlayActions.IsVisible = destination == "Play";
        HomeLearnActions.IsVisible = destination == "Learn";
        SavedPracticeLibrary.IsVisible = false;
        ReviewLibrary.IsVisible = destination == "Analyze";
        HomeProgressPanel.IsVisible = destination == "Progress";
        HomeDestinationPage.Offset = default;
        RefreshHome();
        CloseHomeDestinationButton.Content = "Back to Home";
        CloseHomeDestinationButton.Focus();
        if (ReviewLibrary.IsVisible)
            await Task.WhenAll(LoadReviewLibraryAsync(), LoadStudyLibraryAsync());
        else if (HomeProgressPanel.IsVisible)
            await LoadHomeProgressAsync();
    }

    private void CloseHomeDestination_Click(object? sender, RoutedEventArgs e) => CloseHomeDestination();

    private void CloseHomeDestination()
    {
        if (_homeDestination == "Saved practice")
        {
            _loadingSavedPractice?.Cancel();
            _homeDestination = "Learn";
            HomeDestinationTitle.Text = "Learn";
            HomeLearnActions.IsVisible = true;
            SavedPracticeLibrary.IsVisible = false;
            CloseHomeDestinationButton.Content = "Back to Home";
            HomeDestinationPage.Offset = default;
            SavedPracticeButton.Focus();
            return;
        }

        _loadingReviewLibrary?.Cancel();
        _loadingStudyLibrary?.Cancel();
        _loadingHomeProgress?.Cancel();
        _homeDestination = null;
        RefreshHome();
        if (_homeDestinationButton is { } button)
            button.Focus();
        else
            FocusHomeAction();

        _homeDestinationButton = null;
    }

    private void FocusHomeAction() => (Model.CanContinue ? HomeContinueButton : HomeNewGameButton).Focus();

    private async Task LoadHomeProgressAsync()
    {
        _loadingHomeProgress?.Cancel();
        using CancellationTokenSource loading = new();
        _loadingHomeProgress = loading;
        HomeProgressProfile.Text = Model.Profile?.Name;
        HomeProgressSummary.Text = "Loading completed games…";
        try
        {
            IReadOnlyList<ChessGameSave> games = await Model.ReadCompletedGamesAsync(loading.Token);
            if (!loading.IsCancellationRequested)
            {
                HomeProgressSummary.Text = games.Count switch
                {
                    0 => "No completed games yet.",
                    1 => "1 completed game",
                    _ => $"{games.Count} completed games"
                };
            }
        }
        catch (OperationCanceledException) when (loading.IsCancellationRequested)
        {
        }
        catch (Exception error)
        {
            Debug.WriteLine(error);
            if (!loading.IsCancellationRequested)
                HomeProgressSummary.Text = "Completed games could not be counted.";
        }
        finally
        {
            if (_loadingHomeProgress == loading)
                _loadingHomeProgress = null;
        }
    }
}