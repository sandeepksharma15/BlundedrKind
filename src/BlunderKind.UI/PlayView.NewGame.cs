using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using BlunderKind.Application;
using BlunderKind.Domain;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    private static readonly string[] GameModes = ["Local two-player", "Play against Stockfish", "Computer vs computer"];

    private enum GameModeChoice
    {
        Local,
        Stockfish,
        EngineMatch
    }

    private static readonly string[] BonusTypes = ["None", "Fischer increment", "Delay"];

    private void ConfigureNewGameControls()
    {
        BonusPicker.ItemsSource = BonusTypes;
        TimeControlPicker.SelectionChanged += (_, _) => RefreshGameOptions();
        BonusPicker.SelectionChanged += (_, _) => RefreshGameOptions();
        ModePicker.ItemsSource = GameModes;

        ModePicker.SelectionChanged += (_, _) => RefreshGameOptions();
    }

    private void SetGameOptions()
    {
        ComputerEngine[] engines = Model.Engines.ToArray();
        WhiteEnginePicker.ItemsSource = engines;
        BlackEnginePicker.ItemsSource = engines;
        GameSettings settings = Model.Settings;
        TimeControlPicker.SelectedItem = TimeOptions.First(option => option.Control == settings.TimeControl);
        GameModeChoice mode = settings.EngineMatch is not null ? GameModeChoice.EngineMatch
            : settings.ComputerOpponent ? GameModeChoice.Stockfish : GameModeChoice.Local;
        ModePicker.SelectedIndex = (int)mode;
        WhiteEnginePicker.SelectedItem = settings.EngineMatch is { } match ? Model.FindEngine(match.WhiteEngineId)
            : Model.Engines.FirstOrDefault();
        BlackEnginePicker.SelectedItem = settings.EngineMatch is { } other ? Model.FindEngine(other.BlackEngineId)
            : Model.Engines.FirstOrDefault();
        if (settings.PlayerColor == ChessColor.Black)
            PlayBlack.IsChecked = true;
        else
            PlayWhite.IsChecked = true;

        CustomClockSettings clock = settings.CustomClock ?? new CustomClockSettings(600);
        CustomMinutes.Text = (clock.InitialSeconds / 60).ToString(CultureInfo.InvariantCulture);
        CustomSeconds.Text = (clock.InitialSeconds % 60).ToString(CultureInfo.InvariantCulture);
        BonusPicker.SelectedIndex = clock.IncrementSeconds > 0 ? 1 : clock.DelaySeconds > 0 ? 2 : 0;
        BonusSeconds.Text = Math.Max(clock.IncrementSeconds, clock.DelaySeconds).ToString(CultureInfo.InvariantCulture);
        NewGameError.IsVisible = false;
        RefreshGameOptions();
    }

    private void RefreshGameOptions()
    {
        CustomClockOptions.IsVisible = TimeControlPicker.SelectedItem is TimeOption { Control: ChessTimeControl.Custom };
        BonusAmount.IsVisible = BonusPicker.SelectedIndex > 0;
        GameModeChoice mode = (GameModeChoice)ModePicker.SelectedIndex;
        ColorOptions.IsVisible = mode == GameModeChoice.Stockfish && Model.CanPlayComputer;
        EngineOptions.IsVisible = mode == GameModeChoice.EngineMatch && Model.Engines.Count > 0;
        ComputerUnavailable.IsVisible = (mode == GameModeChoice.Stockfish && !Model.CanPlayComputer)
            || (mode == GameModeChoice.EngineMatch && Model.Engines.Count == 0);
        EngineSettingsButton.IsVisible = ComputerUnavailable.IsVisible;
    }

    private bool TryReadGameOptions([NotNullWhen(true)] out GameSettings? settings)
    {
        settings = null;
        NewGameError.IsVisible = false;
        if (TimeControlPicker.SelectedItem is not TimeOption option)
            return false;

        CustomClockSettings? clock = null;
        if (option.Control == ChessTimeControl.Custom)
        {
            if (!TryReadSeconds(CustomMinutes.Text, CustomClockSettings.MaximumMinutes, out int minutes)
                || !TryReadSeconds(CustomSeconds.Text, 59, out int seconds)
                || minutes * 60 + seconds is < 1 or > CustomClockSettings.MaximumMinutes * 60)
            {
                ShowNewGameError("Set a base time between 1 second and 180 minutes.");
                return false;
            }

            int bonus = 0;
            if (BonusPicker.SelectedIndex > 0
                && !TryReadSeconds(BonusSeconds.Text, CustomClockSettings.MaximumBonusSeconds, out bonus))
            {
                ShowNewGameError("Enter 0 to 120 seconds of extra time.");
                return false;
            }

            clock = new(minutes * 60 + seconds,
                incrementSeconds: BonusPicker.SelectedIndex == 1 ? bonus : 0,
                delaySeconds: BonusPicker.SelectedIndex == 2 ? bonus : 0);
        }

        GameModeChoice mode = (GameModeChoice)ModePicker.SelectedIndex;
        if (mode == GameModeChoice.EngineMatch)
        {
            if (WhiteEnginePicker.SelectedItem is not ComputerEngine white || BlackEnginePicker.SelectedItem is not ComputerEngine black)
            {
                ShowNewGameError(Model.Engines.Count == 0 ? "No chess engines are available in this installation."
                    : "Choose an engine for White and Black.");
                return false;
            }

            settings = new(option.Control, false, CustomClock: clock, EngineMatch: new(white.Id, black.Id));
            return true;
        }

        bool computer = mode == GameModeChoice.Stockfish;
        if (computer && !Model.CanPlayComputer)
        {
            ShowNewGameError("Stockfish is unavailable in this installation.");
            return false;
        }

        ComputerColorChoice color = (PlayBlack.IsChecked, PlayRandom.IsChecked) switch
        {
            (true, _) => ComputerColorChoice.Black,
            (_, true) => ComputerColorChoice.Random,
            _ => ComputerColorChoice.White
        };

        settings = GameSettings.ForNewGame(option.Control, computer, color, clock);
        return true;
    }

    private void ShowNewGameError(string message)
    {
        NewGameError.Text = message;
        NewGameError.IsVisible = true;
        DecisionScroll.ScrollToEnd();
    }

    private static bool TryReadSeconds(string? text, int maximum, out int value)
        => int.TryParse(text?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out value) && value <= maximum;

    private static string DescribeTimeControl(GameSettings settings)
    {
        if (settings.TimeControl != ChessTimeControl.Custom || settings.CustomClock is not { } clock)
            return TimeOptions.FirstOrDefault(option => option.Control == settings.TimeControl)?.Label ?? "Time control";

        string baseTime = $"{clock.InitialSeconds / 60}:{clock.InitialSeconds % 60:D2}";
        string bonus = clock.IncrementSeconds > 0 ? $" + {clock.IncrementSeconds} sec"
            : clock.DelaySeconds > 0 ? $" + {clock.DelaySeconds} sec delay" : string.Empty;
        return $"{baseTime}{bonus}";
    }
}
