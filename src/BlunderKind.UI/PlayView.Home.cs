using Avalonia.Controls;
using Avalonia.Interactivity;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    private string? _homeDestination;
    private bool? _wideHome;

    private void SizeHome(double width)
    {
        bool wide = width >= 730;
        if (_wideHome == wide)
            return;

        _wideHome = wide;
        HomeLayout.ColumnDefinitions = new ColumnDefinitions(wide ? "5*,3*" : "*");
        HomeLayout.RowDefinitions = new RowDefinitions(wide ? "Auto" : "Auto,Auto");
        Grid.SetColumn(HomeActions, wide ? 1 : 0);
        Grid.SetRow(HomeActions, wide ? 0 : 1);
        HomeHero.MinHeight = wide ? 360 : 185;
        HomeHero.Height = wide ? 360 : 185;
    }

    private void RefreshHome()
    {
        bool home = Model.IsHome && !Model.IsStarting && !Model.IsIntroductionOpen && !Model.IsSettingsOpen;
        HomePage.IsVisible = home && _homeDestination is null;
        HomeDestinationPage.IsVisible = home && _homeDestination is not null;
        if (!home)
            return;

        if (HomeArtworkImage.Source is null)
            HomeArtworkImage.Source = Artwork("Home/chess-study.jpg");

        bool available = !Model.IsLoading && Model.Profile is not null;
        HomeActions.IsEnabled = available;
        HomeContinueButton.IsEnabled = available && Model.CanContinue;
        HomeContinueButton.Classes.Set("primary", Model.CanContinue);
        HomeNewGameButton.Classes.Set("primary", !Model.CanContinue);
        HomeNewGameButton.IsEnabled = HomeSavedButton.IsEnabled = HomeProfileButton.IsEnabled = available;
        HomeProfileButton.Content = Model.Profile?.Name ?? "Profile";
        HomeContinueDetail.Text = Model.CanContinue ? Model.DescribeGameMode(Model.Settings) : "No game to resume";
        HomeNotice.Text = Model.Notice;
        HomeNotice.IsVisible = Model.Notice is not null;
    }

    private async void ReturnHome_Click(object? sender, RoutedEventArgs e)
    {
        _homeDestination = null;
        await Model.OpenHomeAsync();
        HomeNewGameButton.Focus();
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

    private void HomeDestination_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string destination })
            return;

        _homeDestination = destination;
        HomeDestinationTitle.Text = destination;
        HomeLearnActions.IsVisible = destination == "Learn";
        HomeDestinationDescription.Text = destination switch
        {
            "Learn" => "Guided lessons, tactical puzzles, and endgame practice.",
            "Analyze" => "Game review, an analysis board, and a library for studying saved games.",
            _ => "Playing strength, rating history, and practice progress."
        };
        RefreshHome();
        CloseHomeDestinationButton.Focus();
    }

    private void CloseHomeDestination_Click(object? sender, RoutedEventArgs e) => CloseHomeDestination();

    private void CloseHomeDestination()
    {
        _homeDestination = null;
        RefreshHome();
        HomeNewGameButton.Focus();
    }
}