using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Threading;
using BlunderKind.Application;
using BlunderKind.Domain;

namespace BlunderKind.UI;

public sealed partial class PlayView : UserControl
{
    #region Fields

    private static readonly IBrush Maple = CreateWoodBrush("maple");
    private static readonly IBrush Walnut = CreateWoodBrush("walnut");
    private static readonly IReadOnlyDictionary<char, Bitmap> PieceImages = "KQRBNPkqrbnp".ToDictionary(
        piece => piece, piece => LoadArtwork($"Pieces/{PieceName(piece).Replace(' ', '-')}.png"));
    private static readonly IBrush PreviousMoveTint = Brush.Parse("#80DEBF57");
    private static readonly IBrush SelectedTint = Brush.Parse("#B8F6CB73");
    private static readonly IBrush CheckTint = Brush.Parse("#BFD45545");
    private static readonly IBrush Ink = Brush.Parse("#302016");
    private static readonly IBrush Parchment = Brush.Parse("#FBF0D4");
    private static readonly IBrush Accent = Brush.Parse("#C99652");
    private readonly PlayBoardViewModel? _model;
    private readonly SquareVisual[] _squares = new SquareVisual[64];
    private bool? _wideLayout;
    private double _pieceSize;
    private int _shownMoves;
    private Guid _shownGame;
    private IInputElement? _focusBeforeDecision;

    #endregion

    #region Constructors

    public PlayView()
    {
        InitializeComponent();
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
            Image piece = new()
            {
                Stretch = Stretch.Uniform,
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
            Border highlight = new();
            Grid contents = new() { IsHitTestVisible = false, ClipToBounds = true };
            contents.Children.Add(highlight);
            contents.Children.Add(piece);
            contents.Children.Add(marker);
            contents.Children.Add(rank);
            contents.Children.Add(file);

            Button button = new()
            {
                Theme = theme,
                Content = contents,
                Background = (index / 8 + index % 8) % 2 == 0 ? Maple : Walnut,
                Tag = index,
                Cursor = new Cursor(StandardCursorType.Hand)
            };
            button.Click += Square_Click;
            Squares.Children.Add(button);
            _squares[index] = new(button, piece, rank, file, marker, highlight);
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
        double portraitSize = Math.Clamp(Math.Min(size.Width - 48, size.Height - 152), 90, 280);
        StartupPortrait.Width = portraitSize;
        StartupPortrait.Height = portraitSize;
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
        double pieceSize = Math.Max(0, Math.Floor((boardSize - 18) / 8.0 * 0.94));
        if (_pieceSize == pieceSize)
            return;

        _pieceSize = pieceSize;
        foreach (SquareVisual square in _squares)
        {
            square.Piece.Width = pieceSize;
            square.Piece.Height = pieceSize;
        }

        DraggedPiece.Width = pieceSize;
        DraggedPiece.Height = pieceSize;

        RefreshSquares();
    }

    private void Model_Changed(object? sender, EventArgs e) => Refresh();

    private void Refresh()
    {
        StartupOverlay.IsVisible = Model.IsStarting;
        Header.IsEnabled = !Model.IsStarting;
        PlayScroll.IsEnabled = !Model.IsStarting && !DecisionOverlay.IsVisible;
        GameStatus.Text = Model.Status;
        GameHint.Text = Model.Hint;
        TurnPiece.Source = PieceImage(Model.IsWhiteTurn ? 'K' : 'k');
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
            visual.Highlight.Background = (selected, inCheck, previous) switch
            {
                (_, true, _) => CheckTint,
                (true, _, _) => SelectedTint,
                (_, _, true) => PreviousMoveTint,
                _ => null
            };
            visual.Piece.Source = PieceImage(piece);
            IBrush coordinateColor = light || selected && !inCheck ? Ink : Parchment;
            visual.Rank.Foreground = coordinateColor;
            visual.Rank.Text = column == 0 ? square[1..] : null;
            visual.File.Foreground = coordinateColor;
            visual.File.Text = row == 7 ? square[..1] : null;

            UpdateMarker(visual.Marker, destination, piece != '\0', light);
            string suffix = selected ? ", selected" : destination ? ", legal destination" : string.Empty;
            string check = inCheck ? ", in check" : string.Empty;
            AutomationProperties.SetName(visual.Button, $"{square}, {PieceName(piece)}{check}{suffix}");
            AutomationProperties.SetAutomationId(visual.Button, $"square-{square}");
        }
    }

    private void UpdateMarker(Border marker, bool destination, bool occupied, bool light)
    {
        marker.IsVisible = destination;
        double size = occupied ? _pieceSize : _pieceSize * 0.29;
        marker.Width = size;
        marker.Height = size;
        marker.CornerRadius = new CornerRadius(size / 2);
        marker.Background = occupied ? null : light ? Ink : Parchment;
        marker.BorderBrush = occupied ? Parchment : null;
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
            SetPromotionPiece(QueenButton, 'q');
            SetPromotionPiece(RookButton, 'r');
            SetPromotionPiece(BishopButton, 'b');
            SetPromotionPiece(KnightButton, 'n');
        }

        Dispatcher.UIThread.Post(() =>
        {
            if (DecisionOverlay.IsVisible)
                (promotion ? QueenButton : CancelDecisionButton).Focus();
        });
    }

    private void SetPromotionPiece(Button button, char piece)
    {
        if (Model.IsWhiteTurn)
            piece = char.ToUpperInvariant(piece);

        string kind = PieceKind(piece);
        button.Content = new StackPanel
        {
            Spacing = 3,
            IsHitTestVisible = false,
            Children =
            {
                new Image { Source = PieceImage(piece), Width = 34, Height = 34 },
                new TextBlock { Text = char.ToUpperInvariant(kind[0]) + kind[1..], FontSize = 11, TextAlignment = TextAlignment.Center }
            }
        };
    }

    private string SquareName(int index)
    {
        int square = Model.IsFlipped ? 63 - index : index;
        return string.Concat((char)('a' + square % 8), (char)('8' - square / 8));
    }

    private static Bitmap? PieceImage(char piece) => PieceImages.GetValueOrDefault(piece);

    private static IBrush CreateWoodBrush(string name)
        => new ImageBrush { Source = LoadArtwork($"Board/{name}.jpg"), Stretch = Stretch.Fill };

    private static Bitmap LoadArtwork(string path)
    {
        using Stream stream = AssetLoader.Open(new Uri($"avares://BlunderKind.UI/Assets/{path}"));
        return new Bitmap(stream);
    }

    private static string PieceName(char piece)
    {
        if (piece == '\0')
            return "empty";

        string color = char.IsUpper(piece) ? "white" : "black";
        return $"{color} {PieceKind(piece)}";
    }

    private static string PieceKind(char piece) => char.ToLowerInvariant(piece) switch
    {
        'k' => "king",
        'q' => "queen",
        'r' => "rook",
        'b' => "bishop",
        'n' => "knight",
        _ => "pawn"
    };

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

    private sealed record SquareVisual(Button Button, Image Piece, TextBlock Rank, TextBlock File, Border Marker, Border Highlight);

    #endregion
}
