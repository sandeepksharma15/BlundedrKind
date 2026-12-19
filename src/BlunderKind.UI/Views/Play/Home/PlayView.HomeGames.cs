using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using BlunderKind.Application;
using BlunderKind.Domain;
using static BlunderKind.UI.UiText;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    private IReadOnlyList<ChessGameSave>? _paintedRecentHomeGames;

    private IImage HomeAvatar(LocalProfile? profile)
        => (profile is null ? null : ProfileAvatarSource(profile.Avatar))
            ?? (IImage)HomePage.Resources["HomeAnonymousAvatar"]!;

    private (string White, string Black) HomeSeats(GameSettings settings, LocalProfile profile)
    {
        if (settings.EngineMatch is { } match)
            return (Model.EngineName(match.WhiteEngineId), Model.EngineName(match.BlackEngineId));

        if (!settings.ComputerOpponent)
            return (Translate("HomeLocalSeat"), Translate("HomeLocalSeat"));

        string opponent = OpponentName(settings);
        return settings.PlayerColor == ChessColor.White ? (profile.Name, opponent) : (opponent, profile.Name);
    }

    private void PaintHomeResume(HomeActivity? activity, LocalProfile profile, bool available)
    {
        ChessGameSave? save = activity?.Saved;
        HomePage.HomeResumeGame.IsVisible = save is not null;
        HomePage.HomeEmptyResume.IsVisible = save is null;
        HomePage.HomeContinueDetail.Text = Translate(activity is null ? "HomeLoadingActivity" : "NoGameToResume");
        HomePage.HomeFirstGameButton.IsVisible = activity is { Saved: null };
        HomePage.HomeContinueButton.IsEnabled = available && save is not null;
        HomePage.HomeSavedGamesButton.IsEnabled = available;
        if (save is null)
            return;

        bool topWhite = save.Flipped;
        (string white, string black) = HomeSeats(save.Settings, profile);
        HomePage.HomeTopSeatName.Text = topWhite ? white : black;
        HomePage.HomeBottomSeatName.Text = topWhite ? black : white;
        HomePage.HomeTopSeatSide.Text = SideName(topWhite ? ChessColor.White : ChessColor.Black);
        HomePage.HomeBottomSeatSide.Text = SideName(topWhite ? ChessColor.Black : ChessColor.White);
        StockfishOpponent? opponent = StockfishOpponent.Find(save.Settings.OpponentId);
        IImage opponentAvatar = opponent is null ? HomeAvatar(null) : Artwork($"Opponents/{opponent.Id}.jpg");
        bool human = save.Settings.ComputerOpponent && save.Settings.EngineMatch is null;
        bool humanOnTop = (save.Settings.PlayerColor == ChessColor.White) == topWhite;
        HomePage.HomeTopSeatAvatar.Source = !human ? HomeAvatar(null) : humanOnTop ? HomeAvatar(profile) : opponentAvatar;
        HomePage.HomeBottomSeatAvatar.Source = !human ? HomeAvatar(null) : humanOnTop ? opponentAvatar : HomeAvatar(profile);
        HomePage.HomeResumeClock.Text = DescribeTimeControl(save.Settings);
        ChessColor turn = activity?.SavedPosition?.SideToMove ?? SavedTurn(save);
        HomePage.HomeSavedTurn.Text = Translate("ToMove", SideName(turn));
        if (activity?.SavedPosition is { } position)
            PaintHomeBoard(HomePage.HomeSavedBoard, ref _homeSavedPreview, position, save.Flipped, save.Moves.LastOrDefault(), false);
        else
            HomePage.HomeSavedBoard.IsVisible = false;
    }

    private static ChessColor SavedTurn(ChessGameSave save)
    {
        bool startsBlack = save.Settings.StartingFen?.Split(' ', StringSplitOptions.RemoveEmptyEntries) is [_, "b", ..];
        return startsBlack != (save.Moves.Length % 2 != 0) ? ChessColor.Black : ChessColor.White;
    }

    private void PaintRecentHomeGames(IReadOnlyList<ChessGameSave>? games, LocalProfile profile)
    {
        HomePage.HomeRecentHeading.IsVisible = games is { Count: > 0 };
        HomePage.HomeRecentEmpty.IsVisible = games is { Count: 0 };
        if (ReferenceEquals(games, _paintedRecentHomeGames))
            return;

        _paintedRecentHomeGames = games;
        HomePage.HomeRecentList.Children.Clear();
        foreach (ChessGameSave game in games ?? [])
        {
            (string white, string black) = HomeSeats(game.Settings, profile);
            string turn = SideName(SavedTurn(game));
            Grid details = new() { ColumnDefinitions = new("*,*,82"), ColumnSpacing = 8, IsHitTestVisible = false };
            details.Children.Add(new TextBlock { Text = white, TextTrimming = TextTrimming.CharacterEllipsis });
            TextBlock blackName = new() { Text = black, TextTrimming = TextTrimming.CharacterEllipsis };
            Grid.SetColumn(blackName, 1);
            details.Children.Add(blackName);
            TextBlock turnLabel = new() { Text = turn, TextTrimming = TextTrimming.CharacterEllipsis, Foreground = _parchment };
            Grid.SetColumn(turnLabel, 2);
            details.Children.Add(turnLabel);

            Button choice = new()
            {
                Classes = { "tool" },
                Content = details,
                Tag = game,
                Padding = new Thickness(10, 4),
                MinHeight = 34,
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
                HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Stretch
            };
            AutomationProperties.SetAutomationId(choice, $"home-saved-game-{game.Id:N}");
            string label = Translate("HomeSavedGameDescription", white, black, turn);
            AutomationProperties.SetName(choice, label);
            ToolTip.SetTip(choice, label);
            choice.Click += RecentHomeGame_Click;
            HomePage.HomeRecentList.Children.Add(choice);
        }
    }

    private void RecentHomeGame_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: ChessGameSave game } && _homeActivityProfile == Model.Profile?.Id)
        {
            Model.ResumeHomeGame(game);
            Header.NewGameButton.Focus();
        }
    }
}
