using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Threading;
using BlunderKind.Application;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    #region Fields

    private static readonly TimeOption[] TimeOptions =
    [
        new(ChessTimeControl.Untimed, "Untimed"),
        new(ChessTimeControl.Rapid, "Rapid · 10 min"),
        new(ChessTimeControl.Blitz, "Blitz · 5 min + 3 sec"),
        new(ChessTimeControl.Classical, "Classical · 30 min"),
        new(ChessTimeControl.RapidWithDelay, "Rapid · 15 min + 5 sec delay"),
        new(ChessTimeControl.Bullet, "Bullet · 1 min")
    ];

    private readonly DispatcherTimer _clockTimer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private IReadOnlyList<ChessGameSave>? _shownSaves;
    private IPointer? _dragPointer;
    private Point _dragOrigin;
    private int _dragIndex;
    private bool _dragging;

    #endregion

    #region Methods

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (_model is null)
            return;

        Model.Changed += Model_Changed;
        Model.ClockChanged += Model_ClockChanged;
        _clockTimer.Start();
        _ = Model.InitializeAsync();
        Refresh();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_model is not null)
        {
            Model.Changed -= Model_Changed;
            Model.ClockChanged -= Model_ClockChanged;
            _clockTimer.Stop();
        }

        base.OnDetachedFromVisualTree(e);
    }

    private void ConfigureMatchControls()
    {
        TimeControlPicker.ItemsSource = TimeOptions;
        _clockTimer.Tick += (_, _) => Model.Tick();
    }

    private void Model_ClockChanged(object? sender, EventArgs e) => RefreshClocks();

    private void RefreshClocks()
    {
        ClockReading? clock = Model.Clock;
        bool visible = clock is not null;
        if (ClockStrip.IsVisible != visible)
        {
            ClockStrip.IsVisible = visible;
            if (Bounds.Width > 0)
                SizeBoard(Bounds.Size);
        }

        if (clock is null)
            return;

        WhiteClock.Text = FormatClock(clock.White);
        BlackClock.Text = FormatClock(clock.Black);
        WhiteClockPanel.BorderBrush = !Model.IsFinished && Model.IsWhiteTurn ? Accent : null;
        BlackClockPanel.BorderBrush = !Model.IsFinished && !Model.IsWhiteTurn ? Accent : null;
    }

    private static string FormatClock(TimeSpan remaining)
    {
        int seconds = (int)Math.Ceiling(remaining.TotalSeconds);
        return $"{seconds / 60}:{seconds % 60:D2}";
    }

    private void SetGameOptions()
    {
        TimeControlPicker.SelectedItem = TimeOptions.First(option => option.Control == Model.Settings.TimeControl);
        ComputerOption.IsEnabled = Model.CanPlayComputer;
        ComputerUnavailable.IsVisible = !Model.CanPlayComputer;
        ComputerOption.IsChecked = Model.CanPlayComputer && Model.Settings.ComputerOpponent;
    }

    private void RefreshSavedGames()
    {
        if (ReferenceEquals(_shownSaves, Model.SavedGames))
            return;

        _shownSaves = Model.SavedGames;
        SavedGameChoices.Children.Clear();
        if (_shownSaves.Count == 0)
        {
            SavedGameChoices.Children.Add(new TextBlock { Text = "No unfinished games.", Foreground = Parchment });
            return;
        }

        foreach (ChessGameSave save in _shownSaves)
        {
            string mode = save.Settings.ComputerOpponent ? "Stockfish" : "Local two-player";
            string control = TimeOptions.FirstOrDefault(option => option.Control == save.Settings.TimeControl)?.Label
                ?? "Time control";
            Button resume = new()
            {
                Content = new TextBlock
                {
                    Text = $"{mode} · {control}\n{save.Moves.Length} plies · {save.UpdatedAt.LocalDateTime:g}",
                    TextWrapping = Avalonia.Media.TextWrapping.Wrap
                },
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Left
            };
            resume.Classes.Add("tool");
            AutomationProperties.SetAutomationId(resume, $"resume-{save.Id:N}");
            resume.Click += (_, _) => Model.ResumeGame(save);
            SavedGameChoices.Children.Add(resume);
        }
    }

    private async void SavedGames_Click(object? sender, RoutedEventArgs e) => await Model.OpenSavedGamesAsync();

    private void RetryEngine_Click(object? sender, RoutedEventArgs e) => Model.RetryComputer();

    private void Board_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_dragPointer is not null || e.Pointer.Type == PointerType.Mouse
                && e.GetCurrentPoint(Squares).Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonPressed)
        {
            return;
        }

        Point position = e.GetPosition(Squares);
        int index = SquareAt(position);
        if (index < 0 || !Model.CanStartDrag(SquareName(index)))
            return;

        _dragPointer = e.Pointer;
        _dragOrigin = position;
        _dragIndex = index;
        _squares[index].Button.Focus(NavigationMethod.Pointer);
        e.Pointer.Capture(Squares);
        e.Handled = true;
    }

    private void Board_PointerMoved(object? sender, PointerEventArgs e)
    {
        if (_dragPointer != e.Pointer)
            return;

        Point position = e.GetPosition(Squares);
        if (!_dragging)
        {
            Vector motion = position - _dragOrigin;
            if (motion.Length < 8)
                return;

            _dragging = true;
            string source = SquareName(_dragIndex);
            Model.BeginDrag(source);
            DraggedPiece.FontSize = _currentFontSize;
            DraggedPiece.Text = PieceGlyph(Model.PieceAt(source));
            DraggedPiece.IsVisible = true;
            _squares[_dragIndex].Glyph.Opacity = 0.35;
        }

        Canvas.SetLeft(DraggedPiece, position.X - _currentFontSize / 2.0);
        Canvas.SetTop(DraggedPiece, position.Y - _currentFontSize / 2.0);
        e.Handled = true;
    }

    private void Board_PointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_dragPointer != e.Pointer)
            return;

        int target = SquareAt(e.GetPosition(Squares));
        string source = SquareName(_dragIndex);
        bool dragging = _dragging;
        ClearDrag();
        e.Pointer.Capture(null);
        e.Handled = true;
        if (!dragging && target >= 0 && SquareName(target) == source)
            Model.SelectSquare(source);
        else if (dragging && target >= 0 && Model.IsDestination(SquareName(target)))
            Model.SelectSquare(SquareName(target));
        else if (dragging)
            Model.Cancel();
    }

    private void Board_PointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        if (_dragPointer != e.Pointer)
            return;

        bool dragging = _dragging;
        ClearDrag();
        if (dragging)
            Model.Cancel();
    }

    private void ClearDrag()
    {
        _dragPointer = null;
        _dragging = false;
        DraggedPiece.IsVisible = false;
        _squares[_dragIndex].Glyph.Opacity = 1;
    }

    private int SquareAt(Point position)
    {
        Size size = Squares.Bounds.Size;
        if (position.X < 0 || position.Y < 0 || position.X >= size.Width || position.Y >= size.Height)
            return -1;

        int row = (int)(position.Y * 8 / size.Height);
        int column = (int)(position.X * 8 / size.Width);
        return row * 8 + column;
    }

    private sealed record TimeOption(ChessTimeControl Control, string Label)
    {
        public override string ToString() => Label;
    }

    #endregion
}
