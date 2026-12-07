using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using BlunderKind.Application;
using BlunderKind.Domain;

namespace BlunderKind.UI;

public sealed partial class PlayView : UserControl
{
    #region Fields

    private static readonly IBrush LightSquare = Brush.Parse("#E8D6AC");
    private static readonly IBrush DarkSquare = Brush.Parse("#82957A");
    private static readonly IBrush LightPreviousMove = Brush.Parse("#DBC583");
    private static readonly IBrush DarkPreviousMove = Brush.Parse("#ABB075");
    private static readonly IBrush SelectedBackground = Brush.Parse("#E7B567");
    private static readonly IBrush CheckedBackground = Brush.Parse("#CB826C");
    private static readonly IBrush Ink = Brush.Parse("#192B22");
    private static readonly IBrush Parchment = Brush.Parse("#FBF0D4");
    private static readonly IBrush Accent = Brush.Parse("#C99652");
    private readonly PlayBoardViewModel? _model;
    private readonly SquareVisual[] _squares = new SquareVisual[64];
    private readonly FontFamily _pieceFont;
    private bool? _wideLayout;
    private int _currentFontSize;
    private int _shownMoves;
    private Guid _shownGame;
    private IInputElement? _focusBeforeDecision;

    #endregion

    #region Constructors

    public PlayView()
    {
        InitializeComponent();
        _pieceFont = (FontFamily)Resources["ChessSymbols"]!;
    }

    internal PlayView(PlayBoardViewModel model) : this()
    {
        _model = model;
        CreateSquares();
        ConfigureMatchControls();
        SizeChanged += View_SizeChanged;
        AddHandler(KeyDownEvent, View_KeyDown, RoutingStrategies.Tunnel);
        Squares.AddHandler(PointerPressedEvent, Board_PointerPressed, RoutingStrategies.Tunnel);
        Squares.AddHandler(PointerMovedEvent, Board_PointerMoved, RoutingStrategies.Tunnel);
        Squares.AddHandler(PointerReleasedEvent, Board_PointerReleased, RoutingStrategies.Tunnel);
        Squares.PointerCaptureLost += Board_PointerCaptureLost;
        Refresh();
    }

    #endregion

    private PlayBoardViewModel Model => _model ?? throw new InvalidOperationException("The play view has no game.");

    #region Methods

    private void CreateSquares()
    {
        ControlTheme theme = (ControlTheme)Resources["ChessSquare"]!;
        for (int index = 0; index < _squares.Length; index++)
        {
            TextBlock glyph = new()
            {
                FontFamily = _pieceFont,
                Foreground = Ink,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };
            TextBlock rank = CreateCoordinate(HorizontalAlignment.Left, VerticalAlignment.Top);
            TextBlock file = CreateCoordinate(HorizontalAlignment.Right, VerticalAlignment.Bottom);
            Border marker = new()
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };
            Grid contents = new() { IsHitTestVisible = false, ClipToBounds = true };
            contents.Children.Add(glyph);
            contents.Children.Add(marker);
            contents.Children.Add(rank);
            contents.Children.Add(file);

            Button button = new()
            {
                Theme = theme,
                Content = contents,
                Tag = index,
                Cursor = new Cursor(StandardCursorType.Hand)
            };
            button.Click += Square_Click;
            Squares.Children.Add(button);
            _squares[index] = new(button, glyph, rank, file, marker);
        }
    }

    private static TextBlock CreateCoordinate(HorizontalAlignment horizontal, VerticalAlignment vertical)
        => new()
        {
            HorizontalAlignment = horizontal,
            VerticalAlignment = vertical,
            Margin = new Thickness(3, 1),
            FontWeight = FontWeight.SemiBold,
            FontSize = 10
        };

    private void View_SizeChanged(object? sender, SizeChangedEventArgs e) => SizeBoard(e.NewSize);

    private void SizeBoard(Size size)
    {
        DecisionPanel.MaxHeight = Math.Max(0, size.Height - 32);
        bool wide = size.Width >= 780;
        if (_wideLayout != wide)
        {
            _wideLayout = wide;
            Workspace.ColumnDefinitions = new ColumnDefinitions(wide ? "*,20,296" : "*");
            Workspace.RowDefinitions = new RowDefinitions(wide ? "Auto" : "Auto,14,Auto");
            Grid.SetColumn(Sidebar, wide ? 2 : 0);
            Grid.SetRow(Sidebar, wide ? 0 : 2);
        }

        double availableWidth = Math.Min(1060, size.Width - 26) - (wide ? 316 : 0);
        double limit = wide ? Math.Max(250, size.Height - (ClockStrip.IsVisible ? 163 : 108)) : 620;
        double boardSize = Math.Max(0, Math.Min(availableWidth, limit));
        BoardFrame.Width = boardSize;
        BoardFrame.Height = boardSize;
        ClockStrip.Width = boardSize;
        int fontSize = Math.Max(14, (int)(boardSize * 0.091));
        if (_currentFontSize == fontSize)
            return;

        _currentFontSize = fontSize;
        foreach (SquareVisual square in _squares)
            square.Glyph.FontSize = fontSize;

        RefreshSquares();
    }

    private void Model_Changed(object? sender, EventArgs e) => Refresh();

    private void Refresh()
    {
        GameStatus.Text = Model.Status;
        GameHint.Text = Model.Hint;
        TurnPiece.Text = Model.TurnGlyph;
        ClaimDrawButton.IsVisible = Model.CanClaimDraw;
        SavedGamesButton.IsEnabled = !Model.IsLoading && Model.Profile is not null;
        ProfilesButton.IsEnabled = !Model.IsLoading && Model.Profile is not null;
        ProfilesButton.Content = Model.Profile is { } profile ? $"Profile: {profile.Name}" : "Profiles";
        GameMode.Text = Model.DescribeGameMode(Model.Settings);
        PauseEngineMatchButton.IsVisible = Model.CanPauseEngineMatch;
        PauseEngineMatchButton.Content = Model.IsEngineMatchPaused ? "Resume match" : "Pause match";
        GameNotice.Text = Model.Notice;
        GameNotice.IsVisible = Model.Notice is not null;
        RetryEngineButton.IsVisible = Model.CanRetryComputer;
        RefreshClocks();
        RefreshSquares();
        RefreshHistory();
        RefreshDecision();
    }

    private void RefreshSquares()
    {
        string? last = Model.LastMove?.Uci;
        for (int index = 0; index < _squares.Length; index++)
        {
            SquareVisual visual = _squares[index];
            int row = index / 8;
            int column = index % 8;
            string square = SquareName(index);
            char piece = Model.PieceAt(square);
            bool light = (row + column) % 2 == 0;
            bool selected = Model.SelectedSquare == square;
            bool destination = Model.IsDestination(square);
            bool previous = last is not null && (last[..2] == square || last[2..4] == square);
            bool inCheck = Model.IsCheckedKing(piece);
            visual.Button.Background = (selected, inCheck, light, previous) switch
            {
                (true, _, _, _) => SelectedBackground,
                (_, true, _, _) => CheckedBackground,
                (_, _, true, true) => LightPreviousMove,
                (_, _, false, true) => DarkPreviousMove,
                (_, _, true, false) => LightSquare,
                _ => DarkSquare
            };
            visual.Glyph.Text = PieceGlyph(piece);
            IBrush coordinateColor = light || selected || previous ? Ink : Parchment;
            visual.Rank.Foreground = coordinateColor;
            visual.Rank.Text = column == 0 ? square[1..] : null;
            visual.File.Foreground = coordinateColor;
            visual.File.Text = row == 7 ? square[..1] : null;

            UpdateMarker(visual.Marker, destination, piece != '\0');
            string suffix = selected ? ", selected" : destination ? ", legal destination" : string.Empty;
            string check = inCheck ? ", in check" : string.Empty;
            AutomationProperties.SetName(visual.Button, $"{square}, {PieceName(piece)}{check}{suffix}");
            AutomationProperties.SetAutomationId(visual.Button, $"square-{square}");
        }
    }

    private void UpdateMarker(Border marker, bool destination, bool occupied)
    {
        marker.IsVisible = destination;
        double size = occupied ? _currentFontSize * 1.17 : _currentFontSize * 0.32;
        marker.Width = size;
        marker.Height = size;
        marker.CornerRadius = new CornerRadius(size / 2);
        marker.Background = occupied ? null : Ink;
        marker.BorderBrush = occupied ? Accent : null;
        marker.BorderThickness = occupied ? new Thickness(3) : default;
    }

    private void RefreshHistory()
    {
        IReadOnlyList<string> moves = Model.Moves;
        if (_shownGame != Model.GameId)
        {
            MoveRows.Children.Clear();
            _shownMoves = 0;
            _shownGame = Model.GameId;
            EmptyHistory.IsVisible = moves.Count == 0;
            HistoryScroll.IsVisible = moves.Count != 0;
        }

        if (moves.Count == _shownMoves)
            return;

        if (moves.Count < _shownMoves)
        {
            MoveRows.Children.Clear();
            _shownMoves = 0;
        }

        while (_shownMoves < moves.Count)
        {
            if (_shownMoves % 2 == 0)
            {
                Grid row = new()
                {
                    ColumnDefinitions = new ColumnDefinitions("34,*,*"),
                    Background = Brush.Parse(MoveRows.Children.Count % 2 == 0 ? "#26352C" : "#1C2923")
                };
                AddHistoryCell(row, 0, $"{_shownMoves / 2 + 1}.", Parchment, null);
                MoveRows.Children.Add(row);
            }

            Grid current = (Grid)MoveRows.Children[^1];
            AddHistoryCell(current, _shownMoves % 2 + 1, moves[_shownMoves], Parchment, $"move-{_shownMoves + 1}");
            _shownMoves++;
        }

        EmptyHistory.IsVisible = moves.Count == 0;
        HistoryScroll.IsVisible = moves.Count != 0;
        if (moves.Count != 0)
            Dispatcher.UIThread.Post(HistoryScroll.ScrollToEnd);
    }

    private static void AddHistoryCell(Grid row, int column, string text, IBrush color, string? automationId)
    {
        TextBlock cell = new()
        {
            Text = text,
            Foreground = color,
            FontSize = 13,
            Margin = new Thickness(7, 5)
        };
        if (automationId is not null)
            AutomationProperties.SetAutomationId(cell, automationId);

        Grid.SetColumn(cell, column);
        row.Children.Add(cell);
    }

    private void RefreshDecision()
    {
        bool promotion = Model.IsPromotionPending;
        bool savedGames = Model.IsSavedGamesOpen;
        bool profiles = Model.IsProfilesOpen;
        bool visible = promotion || Model.IsNewGamePending || savedGames || profiles;
        if (savedGames)
            RefreshSavedGames();
        if (profiles)
            RefreshProfiles();
        if (visible == DecisionOverlay.IsVisible)
            return;

        if (visible)
            _focusBeforeDecision = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();

        DecisionOverlay.IsVisible = visible;
        PlayScroll.IsEnabled = !visible;
        NewGameButton.IsEnabled = !visible;

        if (!visible)
        {
            _focusBeforeDecision?.Focus();
            _focusBeforeDecision = null;
            return;
        }

        DecisionScroll.Offset = default;

        DecisionTitle.Text = promotion ? "Promote pawn" : savedGames ? "Saved games" : profiles ? "Local profiles" : "New game";
        DecisionMessage.Text = promotion ? "Choose the piece your pawn becomes."
            : savedGames ? "Select a game to resume." : profiles ? "Each profile has its own saved games."
            : "Unfinished games can be resumed later.";
        PromotionChoices.IsVisible = promotion;
        ProfileOptions.IsVisible = profiles;
        CancelDecisionButton.IsEnabled = !profiles || !Model.IsLoading;
        if (profiles)
            ProfileName.Text = string.Empty;
        ConfirmNewGameButton.IsVisible = Model.IsNewGamePending;
        GameOptions.IsVisible = Model.IsNewGamePending;
        SavedGamesScroll.IsVisible = savedGames;
        if (Model.IsNewGamePending)
            SetGameOptions();
        if (promotion)
        {
            SetPromotionGlyph(QueenButton, 'q');
            SetPromotionGlyph(RookButton, 'r');
            SetPromotionGlyph(BishopButton, 'b');
            SetPromotionGlyph(KnightButton, 'n');
        }

        Dispatcher.UIThread.Post(() =>
        {
            if (DecisionOverlay.IsVisible)
                (promotion ? QueenButton : CancelDecisionButton).Focus();
        });
    }

    private void SetPromotionGlyph(Button button, char piece)
    {
        if (Model.TurnGlyph == "♔")
            piece = char.ToUpperInvariant(piece);

        button.Content = new TextBlock { FontFamily = _pieceFont, FontSize = 28, Text = PieceGlyph(piece) };
    }

    private string SquareName(int index)
    {
        int square = Model.IsFlipped ? 63 - index : index;
        return string.Concat((char)('a' + square % 8), (char)('8' - square / 8));
    }

    private static string PieceGlyph(char piece) => piece switch
    {
        'K' => "♔",
        'Q' => "♕",
        'R' => "♖",
        'B' => "♗",
        'N' => "♘",
        'P' => "♙",
        'k' => "♚",
        'q' => "♛",
        'r' => "♜",
        'b' => "♝",
        'n' => "♞",
        'p' => "♟",
        _ => string.Empty
    };

    private static string PieceName(char piece)
    {
        if (piece == '\0')
            return "empty";

        string color = char.IsUpper(piece) ? "white" : "black";
        string type = char.ToLowerInvariant(piece) switch
        {
            'k' => "king",
            'q' => "queen",
            'r' => "rook",
            'b' => "bishop",
            'n' => "knight",
            _ => "pawn"
        };
        return $"{color} {type}";
    }

    private void View_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && (DecisionOverlay.IsVisible || Model.SelectedSquare is not null))
        {
            Model.Cancel();
            e.Handled = true;
            return;
        }

        if (TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is not Button { Tag: int index })
            return;

        int next = e.Key switch
        {
            Key.Left when index % 8 > 0 => index - 1,
            Key.Right when index % 8 < 7 => index + 1,
            Key.Up when index >= 8 => index - 8,
            Key.Down when index < 56 => index + 8,
            _ => index
        };
        if (next != index)
        {
            _squares[next].Button.Focus();
            e.Handled = true;
        }
    }

    private void Square_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: int index })
            Model.SelectSquare(SquareName(index));
    }

    private void Promote_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string piece })
            Model.Promote(piece[0]);
    }

    private void NewGame_Click(object? sender, RoutedEventArgs e) => Model.RequestNewGame();

    private void ConfirmNewGame_Click(object? sender, RoutedEventArgs e)
    {
        if (TryReadGameOptions(out GameSettings? settings))
            Model.StartNewGame(settings);
    }

    private void CancelDecision_Click(object? sender, RoutedEventArgs e) => Model.Cancel();

    private void Flip_Click(object? sender, RoutedEventArgs e) => Model.Flip();

    private void ClaimDraw_Click(object? sender, RoutedEventArgs e) => Model.ClaimDraw();

    private sealed record SquareVisual(Button Button, TextBlock Glyph, TextBlock Rank, TextBlock File, Border Marker);

    #endregion
}
