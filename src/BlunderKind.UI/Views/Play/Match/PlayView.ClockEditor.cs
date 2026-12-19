using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using BlunderKind.Application;
using static BlunderKind.UI.UiText;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    private sealed record NewGameClockChoice(ChessTimeControl TimeControl, CustomClockSettings? CustomClock = null,
        CustomClockSettings? ComputerClock = null, int? ComputerThinkSeconds = null);

    private NewGameClockChoice _newGameClock = new(ChessTimeControl.Untimed);
    private bool _editingClock;
    private Vector _newGameScrollOffset;

    private bool SupportsComputerThinkLimit => _gameModeChoice switch
    {
        GameModeChoice.Computer => SelectedEngine?.FindTimedMove is not null,
        GameModeChoice.EngineMatch => GameOptions.WhiteEnginePicker.SelectedItem is ComputerEngine { FindTimedMove: not null }
            && GameOptions.BlackEnginePicker.SelectedItem is ComputerEngine { FindTimedMove: not null },
        _ => false
    };

    private void ConfigureClockEditor()
    {
        DecisionOverlay.TimeControlPicker.ItemsSource = _timeOptions;
        DecisionOverlay.PlayerClock.SetAutomationIds(string.Empty);
        DecisionOverlay.ComputerClock.SetAutomationIds("computer-");
        DecisionOverlay.TimeControlPicker.SelectionChanged += (_, _) => RefreshClockEditor();
        DecisionOverlay.SeparateClocks.IsCheckedChanged += (_, _) => RefreshClockEditor();
        DecisionOverlay.LimitThinkTime.IsCheckedChanged += (_, _) => RefreshClockEditor();
        DecisionOverlay.ApplyClockButton.Click += (_, _) => ApplyClockEditor();
    }

    private void OpenClockEditor()
    {
        _newGameScrollOffset = DecisionOverlay.DecisionScroll.Offset;
        DecisionOverlay.TimeControlPicker.SelectedItem = _timeOptions.First(option => option.Control == ChessTimeControl.Custom);
        DecisionOverlay.PlayerClock.Load(_newGameClock.CustomClock ?? new(600));
        DecisionOverlay.ComputerClock.Load(_newGameClock.ComputerClock ?? new(300));
        DecisionOverlay.SeparateClocks.IsChecked = _newGameClock.ComputerClock is not null;
        DecisionOverlay.ThinkSeconds.Text = (_newGameClock.ComputerThinkSeconds ?? 3).ToString(CultureInfo.InvariantCulture);
        DecisionOverlay.LimitThinkTime.IsChecked = _newGameClock.ComputerThinkSeconds is not null;
        DecisionOverlay.ClockEditorError.IsVisible = false;
        _editingClock = true;
        GameOptions.IsVisible = false;
        DecisionOverlay.ClockEditor.IsVisible = true;
        DecisionOverlay.ConfirmNewGameButton.IsVisible = false;
        DecisionOverlay.ApplyClockButton.IsVisible = true;
        DecisionOverlay.DecisionTitle.Text = Translate("NewGameAdvancedClocks");
        DecisionOverlay.DecisionMessage.Text = Translate("NewGameOtherTimeControls");
        LayoutNewGame(Bounds.Width);
        DecisionOverlay.DecisionScroll.ScrollToHome();
        DecisionOverlay.TimeControlPicker.Focus();
    }

    private void RefreshClockEditor()
    {
        if (!_editingClock)
            return;

        bool computer = _gameModeChoice == GameModeChoice.Computer;
        bool separate = computer && DecisionOverlay.SeparateClocks.IsChecked == true;
        DecisionOverlay.CustomClockOptions.IsVisible = DecisionOverlay.TimeControlPicker.SelectedItem is TimeOption { Control: ChessTimeControl.Custom };
        DecisionOverlay.TournamentClockHelp.IsVisible = DecisionOverlay.TimeControlPicker.SelectedItem
            is TimeOption { Control: ChessTimeControl.ClassicalTournament };
        DecisionOverlay.SeparateClocks.IsVisible = computer;
        DecisionOverlay.PrimaryClockLabel.Text = Translate(separate ? "NewGameYourClock" : "TimeControl");
        DecisionOverlay.ComputerClockOptions.IsVisible = separate;
        DecisionOverlay.ClockColumns.Columns = separate && Bounds.Width >= 680 ? 2 : 1;
        DecisionOverlay.ThinkTimeOptions.IsVisible = SupportsComputerThinkLimit;
        DecisionOverlay.ThinkTimeValue.IsVisible = DecisionOverlay.LimitThinkTime.IsChecked == true;
        DecisionOverlay.ClockEditorError.IsVisible = false;
    }

    private void ApplyClockEditor()
    {
        if (DecisionOverlay.TimeControlPicker.SelectedItem is not TimeOption time)
            return;

        CustomClockSettings? player = _newGameClock.CustomClock;
        CustomClockSettings? computer = _newGameClock.ComputerClock;
        if (time.Control == ChessTimeControl.Custom)
        {
            if (!DecisionOverlay.PlayerClock.TryRead(out player, out string? error))
            {
                ShowClockEditorError(error!);
                return;
            }

            computer = null;
            if (DecisionOverlay.SeparateClocks.IsVisible && DecisionOverlay.SeparateClocks.IsChecked == true
                && !DecisionOverlay.ComputerClock.TryRead(out computer, out error))
            {
                ShowClockEditorError(Translate("NewGameComputerClockError", error!));
                return;
            }
        }

        int? thinkSeconds = null;
        if (SupportsComputerThinkLimit && DecisionOverlay.LimitThinkTime.IsChecked == true)
        {
            if (!NewGameClockView.TryReadNumber(DecisionOverlay.ThinkSeconds.Text, ComputerSearchLimit.MaximumSeconds, out int limit) || limit == 0)
            {
                ShowClockEditorError(Translate("NewGameThinkSecondsError", ComputerSearchLimit.MaximumSeconds));
                return;
            }

            thinkSeconds = limit;
        }

        _newGameClock = new(time.Control, player, computer, thinkSeconds);
        SelectRatedTimeControl(time.Control);
        CloseClockEditor();
    }

    private void ShowClockEditorError(string error)
    {
        DecisionOverlay.ClockEditorError.Text = error;
        DecisionOverlay.ClockEditorError.IsVisible = true;
        Dispatcher.UIThread.Post(DecisionOverlay.DecisionScroll.ScrollToEnd, DispatcherPriority.Loaded);
    }

    private void CloseClockEditor()
    {
        ResetClockEditor();
        ReturnFromNewGameEditor();
    }

    private void ReturnFromNewGameEditor()
    {
        GameOptions.IsVisible = true;
        DecisionOverlay.ConfirmNewGameButton.IsVisible = true;
        DecisionOverlay.DecisionTitle.Text = Translate(_pendingStartingFen is null ? "NewGame" : "PlayCustomPosition");
        DecisionOverlay.DecisionMessage.Text = Translate(_pendingStartingFen is null ? "UnfinishedGamesCanBeResumedLater" : "CustomGameHelp");
        RefreshGameOptions();
        Dispatcher.UIThread.Post(() =>
        {
            if (Model.IsNewGamePending && !_editingClock && _personalityDraft is null)
            {
                DecisionOverlay.DecisionScroll.Offset = _newGameScrollOffset;
                DecisionOverlay.ConfirmNewGameButton.Focus();
            }
        }, DispatcherPriority.Loaded);
    }

    private void ResetClockEditor()
    {
        _editingClock = false;
        DecisionOverlay.ClockEditor.IsVisible = false;
        DecisionOverlay.ApplyClockButton.IsVisible = false;
    }

    private NewGameClockChoice EffectiveNewGameClock() => SelectedRules == PlayRules.Rated ? new(RatedTimeControl) : _newGameClock with
    {
        CustomClock = _newGameClock.TimeControl == ChessTimeControl.Custom ? _newGameClock.CustomClock : null,
        ComputerClock = _newGameClock.TimeControl == ChessTimeControl.Custom && _gameModeChoice == GameModeChoice.Computer
            ? _newGameClock.ComputerClock : null,
        ComputerThinkSeconds = SupportsComputerThinkLimit ? _newGameClock.ComputerThinkSeconds : null
    };
}
