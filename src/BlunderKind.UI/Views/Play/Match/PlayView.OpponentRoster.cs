using System.Diagnostics;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using BlunderKind.Application;
using static BlunderKind.UI.UiText;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    private StockfishOpponent _selectedOpponent = StockfishOpponent.All[0];
    private CancellationTokenSource? _eloProbe;
    private int _preferredElo = StockfishEloSettings.DefaultTarget;
    private bool _showOpponentRoster;

    private void ConfigureOpponentRoster()
    {
        GameOptions.OpponentEnginePicker.SelectionChanged += async (_, _) =>
        {
            if (_settingUpNewGame)
                return;

            _showOpponentRoster = false;
            if (SelectedEngine?.EloControl is null)
                GameOptions.PersonalityChoice.IsChecked = true;

            RefreshGameOptions();
            await RefreshEloOptionsAsync();
        };
        GameOptions.CustomEloChoice.IsCheckedChanged += async (_, _) =>
        {
            if (_settingUpNewGame)
                return;

            if (GameOptions.CustomEloChoice.IsChecked == true)
                _showOpponentRoster = false;

            RefreshGameOptions();
            await RefreshEloOptionsAsync();
        };
        GameOptions.EloPicker.SelectionChanged += (_, _) =>
        {
            if (GameOptions.EloPicker.SelectedItem is int target)
                _preferredElo = target;
        };
        GameOptions.BrowseOpponentsButton.Click += (_, _) =>
        {
            _showOpponentRoster = !_showOpponentRoster;
            RefreshOpponentPreview();
            if (_showOpponentRoster)
                FilterOpponents();
        };
        GameOptions.PreviousOpponentButton.Click += (_, _) => StepOpponent(-1);
        GameOptions.NextOpponentButton.Click += (_, _) => StepOpponent(1);
        GameOptions.OpponentSearch.TextChanged += (_, _) => FilterOpponents();
    }

    private void SetOpponentOptions(GameSettings settings)
    {
        _eloProbe?.Cancel();
        _showOpponentRoster = false;
        GameOptions.OpponentSearch.Text = string.Empty;
        IReadOnlyList<ComputerEngine> engines = Model.Engines;
        GameOptions.OpponentEnginePicker.ItemsSource = engines;
        GameOptions.WhiteEnginePicker.ItemsSource = engines;
        GameOptions.BlackEnginePicker.ItemsSource = engines;
        GameOptions.OpponentEnginePicker.SelectedItem = Model.FindEngine(settings.ComputerEngineId ?? ComputerEngine.StockfishId)
            ?? engines.FirstOrDefault();
        GameOptions.WhiteEnginePicker.SelectedItem = settings.EngineMatch is { } match ? Model.FindEngine(match.WhiteEngineId) : engines.FirstOrDefault();
        GameOptions.BlackEnginePicker.SelectedItem = settings.EngineMatch is { } other ? Model.FindEngine(other.BlackEngineId)
            : engines.Skip(1).FirstOrDefault() ?? engines.FirstOrDefault();
        _selectedOpponent = StockfishOpponent.Find(settings.OpponentId) ?? StockfishOpponent.All[0];
        _preferredElo = settings.StockfishElo?.TargetElo ?? StockfishEloSettings.DefaultTarget;
        GameOptions.CustomEloChoice.IsChecked = settings.StockfishElo is not null && SelectedEngine?.EloControl is not null;
        GameOptions.PersonalityChoice.IsChecked = GameOptions.CustomEloChoice.IsChecked != true;
    }

    private void SelectNewGameOpponent(StockfishOpponent opponent)
    {
        _selectedOpponent = opponent;
        _showOpponentRoster = false;
        GameOptions.PersonalityChoice.IsChecked = true;
        RefreshGameOptions();
    }

    private void StepOpponent(int direction)
    {
        IReadOnlyList<StockfishOpponent> opponents = StockfishOpponent.All;
        for (int index = 0; index < opponents.Count; index++)
        {
            if (opponents[index] != _selectedOpponent)
                continue;

            int next = (index + direction + opponents.Count) % opponents.Count;
            SelectNewGameOpponent(opponents[next]);
            return;
        }
    }

    private void FilterOpponents()
    {
        GameOptions.OpponentResults.Children.Clear();
        if (!_showOpponentRoster)
            return;

        string query = GameOptions.OpponentSearch.Text?.Trim() ?? string.Empty;
        foreach (StockfishOpponent opponent in StockfishOpponent.All)
        {
            string strength = LessonText.Translate(opponent.SuggestedElo);
            string style = LessonText.Translate(opponent.Style.ToString());
            string label = $"{opponent.Name} · {strength} · {style}";
            if (!label.Contains(query, StringComparison.CurrentCultureIgnoreCase) && !MatchesStrength(query, opponent.SuggestedElo))
                continue;

            Grid content = new() { ColumnDefinitions = new("38,*"), ColumnSpacing = 9, IsHitTestVisible = false };
            content.Children.Add(new Border
            {
                Width = 38, Height = 38, CornerRadius = new CornerRadius(5), ClipToBounds = true,
                Child = new Image { Source = Artwork($"Opponents/{opponent.Id}.jpg"), Stretch = Stretch.UniformToFill }
            });
            StackPanel details = new() { Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
            details.Children.Add(new TextBlock { Text = opponent.Name, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap });
            details.Children.Add(new TextBlock { Text = $"{strength} · {style}", FontSize = 12, TextWrapping = TextWrapping.Wrap });
            Grid.SetColumn(details, 1);
            content.Children.Add(details);
            Button entry = new()
            {
                Content = content, Classes = { "tool" }, HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch, MinHeight = 46
            };
            entry.Classes.Set("primary", opponent == _selectedOpponent);
            AutomationProperties.SetName(entry, label);
            AutomationProperties.SetAutomationId(entry, $"opponent-{opponent.Id}");
            entry.Click += (_, _) =>
            {
                SelectNewGameOpponent(opponent);
                GameOptions.BrowseOpponentsButton.Focus();
            };
            GameOptions.OpponentResults.Children.Add(entry);
        }

        GameOptions.OpponentSearchEmpty.IsVisible = GameOptions.OpponentResults.Children.Count == 0;
        GameOptions.OpponentResultsScroll.IsVisible = !GameOptions.OpponentSearchEmpty.IsVisible;
        GameOptions.OpponentResultsScroll.ScrollToHome();
    }

    private static bool MatchesStrength(string query, string band)
    {
        if (!int.TryParse(query, out int requested))
            return false;

        string[] boundaries = band.Split([' ', '–', '+'], StringSplitOptions.RemoveEmptyEntries);
        return boundaries switch
        {
            ["Under", var high] when int.TryParse(high, out int upper) => requested < upper,
            [var low, var high] when int.TryParse(low, out int lower) && int.TryParse(high, out int upper)
                => requested >= lower && requested <= upper,
            [var low] when int.TryParse(low, out int lower) && band.EndsWith('+') => requested >= lower,
            _ => false
        };
    }

    private void RefreshOpponentPreview()
    {
        bool custom = UsesPersonalities && GameOptions.CustomEloChoice.IsChecked == true;
        GameOptions.CustomEloChoice.IsEnabled = SelectedEngine?.EloControl is not null;
        GameOptions.CustomStrengthOptions.IsVisible = custom;
        GameOptions.OpponentBrowseControls.IsVisible = !custom;
        GameOptions.OpponentPreview.IsVisible = !custom && !_showOpponentRoster;
        GameOptions.OpponentArrows.IsVisible = !_showOpponentRoster;
        GameOptions.OpponentRoster.IsVisible = !custom && _showOpponentRoster;
        GameOptions.BrowseOpponentsButton.Content = Translate(_showOpponentRoster ? "NewGameCloseRoster" : "NewGameBrowseOpponents");
        StockfishOpponent opponent = _selectedOpponent;
        GameOptions.OpponentPreviewPortrait.Source = Artwork($"Opponents/{opponent.Id}.jpg");
        GameOptions.OpponentPreviewName.Text = opponent.Name;
        GameOptions.OpponentPreviewDifficulty.Text = Translate("NewGameOpponentEstimate", LessonText.Translate(opponent.SuggestedElo),
            LessonText.Translate(opponent.Style.ToString()));
        GameOptions.OpponentPreviewStyle.Text = DescribeOpponentStyle(opponent.Style);
    }

    private async Task RefreshEloOptionsAsync()
    {
        _eloProbe?.Cancel();
        GameOptions.EloPicker.ItemsSource = null;
        GameOptions.EloPicker.IsEnabled = false;
        if (!UsesPersonalities || GameOptions.CustomEloChoice.IsChecked != true || SelectedEngine?.EloControl is not { } eloControl)
            return;

        using CancellationTokenSource probe = new();
        _eloProbe = probe;
        GameOptions.EloHelp.Text = Translate("CheckingTheLocalStockfishBuild");
        try
        {
            StockfishEloRange? range = await eloControl.ReadRange(probe.Token);
            if (probe.IsCancellationRequested)
                return;

            const int step = StockfishEloSettings.TargetIncrement;
            int[] targets = [.. Enumerable.Range(StockfishEloSettings.MinimumTarget / step,
                (StockfishEloSettings.MaximumTarget - StockfishEloSettings.MinimumTarget) / step + 1)
                .Select(value => value * step)
                .Where(value => range?.Contains(value) == true)];
            GameOptions.EloPicker.ItemsSource = targets;
            if (targets.Length == 0)
            {
                GameOptions.EloHelp.Text = Translate("ThisStockfishBuildDoesNotOfferASupportedEloTarget");
                return;
            }

            GameOptions.EloPicker.SelectedItem = targets.Contains(_preferredElo) ? _preferredElo : targets[0];
            GameOptions.EloPicker.IsEnabled = true;
            GameOptions.EloHelp.Text = Translate("StockfishStrengthTargetUnratedGame");
        }
        catch (OperationCanceledException) when (probe.IsCancellationRequested)
        {
        }
        catch (Exception error)
        {
            Trace.TraceError(error.ToString());
            if (!probe.IsCancellationRequested)
                GameOptions.EloHelp.Text = Translate("StockfishStrengthCheckFailed");
        }
        finally
        {
            if (ReferenceEquals(_eloProbe, probe))
                _eloProbe = null;
        }
    }

    private static string DescribeOpponentStyle(OpponentStyle style) => LessonText.Translate(style switch
    {
        OpponentStyle.Blunderer => "Considers many moves with a shallow search, leaving room for mistakes.",
        OpponentStyle.Opportunist => "Looks for chances to capture valuable pieces, even when quieter moves are available.",
        OpponentStyle.Gambler => "Pushes forward and heads for the center, accepting more risk.",
        OpponentStyle.Solid => "Brings out knights and bishops and looks for chances to castle.",
        OpponentStyle.Tactician => "Favors promising captures with smaller pieces and looks for promotions.",
        OpponentStyle.Strategist => "Favors central activity and rooks on open files among close alternatives.",
        _ => string.Empty
    });
}
