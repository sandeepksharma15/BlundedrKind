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
using BlunderKind.Intelligence;
using static BlunderKind.UI.UiText;

namespace BlunderKind.UI;

public sealed partial class PlayView : UserControl
{
    #region Fields


    private static readonly IBrush _previousMoveTint = Brush.Parse("#80DEBF57");
    private static readonly IBrush _selectedTint = Brush.Parse("#B8F6CB73");
    private static readonly IBrush _coachTint = Brush.Parse("#B95CA79A");
    private static readonly IBrush _checkTint = Brush.Parse("#BFD45545");
    private static readonly IBrush _coordinateBackground = Brush.Parse("#E5251E18");
    private static readonly IBrush _ink = Brush.Parse("#302016");
    private static readonly IBrush _parchment = Brush.Parse("#FBF0D4");
    private static readonly IBrush _accent = Brush.Parse("#C99652");
    private readonly PlayBoardViewModel? _model;
    private readonly SquareVisual[] _squares = new SquareVisual[64];
    private int _layoutColumns;
    private int _matchSidebarWidth;
    private double _pieceSize;
    private int _shownMoves;
    private TextBlock? _latestMoveCell;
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
        ConfigureSettings();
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
            TextBlock rank = CreateBoardCoordinate(HorizontalAlignment.Left, VerticalAlignment.Top);
            TextBlock file = CreateBoardCoordinate(HorizontalAlignment.Right, VerticalAlignment.Bottom);
            Border marker = new()
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };
            TextBlock feedback = new() { FontSize = 12, FontWeight = FontWeight.Bold, Foreground = _ink };
            Border feedbackBadge = new()
            {
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(4, 0),
                Margin = new Thickness(2),
                Child = feedback,
                IsVisible = false
            };
            Border highlight = new();
            Grid contents = new() { IsHitTestVisible = false, ClipToBounds = true };
            contents.Children.Add(highlight);
            contents.Children.Add(piece);
            contents.Children.Add(marker);
            contents.Children.Add(rank);
            contents.Children.Add(file);
            contents.Children.Add(feedbackBadge);

            Button button = new()
            {
                Theme = theme,
                Content = contents,
                Tag = index,
                Cursor = new Cursor(StandardCursorType.Hand)
            };
            button.Click += Square_Click;
            Squares.Children.Add(button);
            _squares[index] = new(button, piece, rank, file, marker, highlight, feedbackBadge, feedback);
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

    private static TextBlock CreateBoardCoordinate(HorizontalAlignment horizontal, VerticalAlignment vertical)
        => new()
        {
            HorizontalAlignment = horizontal,
            VerticalAlignment = vertical,
            Background = _coordinateBackground,
            Foreground = _parchment,
            FontWeight = FontWeight.Bold,
            FontSize = 11,
            Margin = new Thickness(1),
            Padding = new Thickness(2, 0)
        };

    private void View_SizeChanged(object? sender, SizeChangedEventArgs e) => SizeBoard(e.NewSize);

    private void SizeBoard(Size size)
    {
        DecisionPanel.MaxHeight = Math.Max(0, size.Height - 32);
        LayoutNewGame(size.Width);
        AssessmentSquares.Width = AssessmentSquares.Height = Math.Clamp(size.Width - 86, 170, 296);
        SizeHome(size.Width);
        SizeLesson(size.Width);
        SizeReview(size.Width);
        SizeStudy(size.Width);
        double portraitSize = Math.Clamp(Math.Min(size.Width - 48, size.Height - 152), 90, 280);
        StartupPortrait.Width = portraitSize;
        StartupPortrait.Height = portraitSize;
        bool wide = size.Width >= 780;
        bool coachOnLeft = size.Width >= 1020;
        int layoutColumns = coachOnLeft ? 3 : wide ? 2 : 1;
        double limit = wide ? Math.Max(246, size.Height - 292) : 620;
        double usableWidth = Math.Max(0, size.Width - 26);
        int coachWidth = coachOnLeft ? 223 : 0;
        int rightWidth = wide ? (int)Math.Clamp(usableWidth - coachWidth - limit - 16, 278, 460) : 0;
        if (_layoutColumns != layoutColumns || _matchSidebarWidth != rightWidth)
        {
            if (_layoutColumns != layoutColumns)
                CoachExpander.IsExpanded = coachOnLeft;

            _layoutColumns = layoutColumns;
            _matchSidebarWidth = rightWidth;
            Workspace.ColumnDefinitions = [with(coachOnLeft ? $"209,14,*,16,{rightWidth}"
                : wide ? $"*,16,{rightWidth}" : "*")];
            Workspace.RowDefinitions = [with(coachOnLeft ? "Auto" : wide ? "Auto,10,Auto" : "Auto,10,Auto,10,Auto")];
            Grid.SetColumn(BoardColumn, coachOnLeft ? 2 : 0);
            Grid.SetColumn(CoachPanel, 0);
            Grid.SetRow(CoachPanel, coachOnLeft ? 0 : 2);
            Grid.SetColumn(Sidebar, coachOnLeft ? 4 : wide ? 2 : 0);
            Grid.SetRow(Sidebar, wide ? 0 : 4);
            HistoryScroll.MaxHeight = wide ? 280 : 140;

        }

        int sidebarWidth = coachWidth + (wide ? 16 + rightWidth : 0);
        double availableWidth = Math.Min(1600, usableWidth) - sidebarWidth;
        double boardSize = Math.Max(0, Math.Min(availableWidth, limit));
        Workspace.Width = boardSize + sidebarWidth;
        BoardFrame.Width = boardSize;
        BoardFrame.Height = boardSize;
        WhiteClockPanel.Width = BlackClockPanel.Width = boardSize;
        SizeVariationBoards(wide, wide ? rightWidth : boardSize);
        double pieceSize = Math.Max(0, Math.Floor((boardSize - 18) / 8.0 * 0.94));
        if (_pieceSize == pieceSize)
            return;

        StopPieceSlide();
        _pieceSize = pieceSize;
        foreach (SquareVisual square in _squares)
        {
            square.Piece.Width = pieceSize;
            square.Piece.Height = pieceSize;
        }

        DraggedPiece.Width = DraggedPiece.Height = pieceSize;
        SlidingPiece.Width = SlidingPiece.Height = pieceSize;

        RefreshSquares();
    }

    private void Model_Changed(object? sender, EventArgs e) => Refresh();

    private void Refresh()
    {
        StartupOverlay.IsVisible = Model.IsStarting;
        ReviewPage.IsVisible = IsReviewOpen;
        AnalysisPage.IsVisible = _studyOpen;
        LessonPage.IsVisible = _lessonSession is not null;
        Header.IsVisible = PlayScroll.IsVisible = !Model.IsHome && !Model.IsSettingsOpen
            && !Model.IsIntroductionOpen && !ReviewPage.IsVisible;
        ReviewCompletedButton.IsVisible = Model.CanReviewCompletedGame;
        RefreshHome();
        Header.IsEnabled = !Model.IsStarting;
        RefreshSettings();
        ApplyAppearance();
        RefreshIntroduction();
        GameStatus.Text = Model.Status;
        GameHint.Text = Model.Hint;

        RefreshMatchCommands();
        SavedGamesButton.IsEnabled = !Model.IsLoading && Model.Profile is not null;
        ProfilesButton.IsEnabled = !Model.IsLoading && Model.Profile is not null;

        GameMode.Text = Model.DescribeGameMode(Model.Settings);
        RefreshMatchSeats();
        PauseEngineMatchButton.IsVisible = Model.CanPauseEngineMatch;
        PauseEngineMatchButton.Content = Model.IsEngineMatchPaused ? Translate("ResumeMatch") : Translate("PauseMatch");
        GameNotice.Text = Model.Notice;
        GameNotice.IsVisible = Model.Notice is not null;
        RetryEngineButton.IsVisible = Model.CanRetryComputer;
        RefreshClocks();
        RefreshSquares();
        RefreshLastMoveStatus();
        RefreshHistory();
        RefreshDecision();
        SettingsButton.IsEnabled = !Model.IsLoading && !DecisionOverlay.IsVisible;
        HomePage.IsEnabled = HomeDestinationPage.IsEnabled = !DecisionOverlay.IsVisible;
        PlayScroll.IsEnabled = !Model.IsStarting && !DecisionOverlay.IsVisible && !Model.IsSettingsOpen && !Model.IsIntroductionOpen;
    }

    private void RefreshSquares()
    {
        BoardTurnMarker.IsVisible = !Model.IsFinished;
        BoardTurnMarker.VerticalAlignment = Model.IsWhiteTurn != Model.IsFlipped
            ? VerticalAlignment.Bottom : VerticalAlignment.Top;
        BoardTurnMarker.Background = Model.IsWhiteTurn ? _parchment : _ink;
        BoardTurnMarker.BorderBrush = Model.IsWhiteTurn ? _ink : _parchment;

        string? last = Model.LastMove?.Uci;
        IReadOnlyList<ComputerMoveCandidate> lines = Model.PracticeLines;
        LastMoveIndicator indicator = CurrentLastMoveIndicator;
        bool shadeLastMove = indicator is LastMoveIndicator.Squares or LastMoveIndicator.SquaresAndArrow;
        MoveArrows.SetMoves(Model.IsFlipped, last, lines.Count > 0 ? lines[0].Move : null,
            lines.Count > 1 ? lines[1].Move : null, indicator);
        for (int index = 0; index < _squares.Length; index++)
        {
            SquareVisual visual = _squares[index];
            int row = index / 8;
            int column = index % 8;
            string square = SquareName(index);
            char piece = Model.PieceAt(square);
            bool light = (row + column) % 2 == 0;
            bool selected = Model.SelectedSquare == square;
            bool destination = Model.ShowLegalMarkers && Model.IsDestination(square);
            bool previous = last is not null && (last[..2] == square || last[2..4] == square);
            bool inCheck = Model.IsCheckedKing(piece);
            string? coach = Model.CoachMove?.Uci;
            bool suggested = coach is not null && (coach[..2] == square || (Model.ShowCoachDestination && coach[2..4] == square));
            visual.Highlight.Background = (selected, inCheck, suggested, previous) switch
            {
                (_, true, _, _) => _checkTint,
                (true, _, _, _) => _selectedTint,
                (_, _, true, _) => _coachTint,
                (_, _, _, true) when shadeLastMove => _previousMoveTint,
                _ => null
            };
            visual.Piece.Source = PieceImage(piece);
            visual.Rank.IsVisible = column == 0;
            visual.Rank.Text = column == 0 ? square[1..] : null;
            visual.File.IsVisible = row == 7;
            visual.File.Text = row == 7 ? square[..1] : null;

            string advice = UpdateDestinationBadge(visual, Model.GetDestinationFeedback(square));
            UpdateMarker(visual.Marker, destination && advice.Length == 0, piece != '\0', light);
            string suffix = selected ? Translate("SelectedSquare") : destination ? Translate("LegalDestination") : string.Empty;
            string check = inCheck ? Translate("InCheck") : string.Empty;
            string suggestion = suggested ? Translate("CoachSuggestion") : string.Empty;
            string lastMove = !previous ? string.Empty : last![..2] == square
                ? Translate("LastMoveOrigin") : Translate("LastMoveDestination");
            AutomationProperties.SetName(visual.Button, $"{square}, {PieceName(piece)}{check}{suffix}{suggestion}{advice}{lastMove}");
            AutomationProperties.SetAutomationId(visual.Button, $"square-{square}");
        }

        RefreshPieceSlide(last);
    }

    private static readonly IBrush _strongerDestination = Brush.Parse("#9ADB9B");
    private static readonly IBrush _playableDestination = Brush.Parse("#EAD7AA");
    private static readonly IBrush _riskierDestination = Brush.Parse("#FAA486");

    private static string UpdateDestinationBadge(SquareVisual square, MoveFeedback? feedback)
    {
        square.FeedbackBadge.IsVisible = feedback.HasValue;
        if (feedback is null)
            return string.Empty;

        (string symbol, IBrush brush, string label) = feedback switch
        {
            MoveFeedback.Stronger => ("★", _strongerDestination, "stronger destination"),
            MoveFeedback.Riskier => ("!", _riskierDestination, "riskier destination"),
            _ => ("•", _playableDestination, "playable destination")
        };
        square.FeedbackBadge.Background = brush;
        square.Feedback.Text = symbol;
        return $", {label}";
    }

    private void UpdateMarker(Border marker, bool destination, bool occupied, bool light)
    {
        marker.IsVisible = destination;
        double size = occupied ? _pieceSize : _pieceSize * 0.29;
        marker.Width = size;
        marker.Height = size;
        marker.CornerRadius = new CornerRadius(size / 2);
        marker.Background = occupied ? null : light ? _ink : _parchment;
        marker.BorderBrush = occupied ? _parchment : null;
        marker.BorderThickness = occupied ? new Thickness(3) : default;
    }

    private void RefreshHistory()
    {
        IReadOnlyList<string> moves = Model.Moves;
        if (_shownGame != Model.GameId)
        {
            MoveRows.Children.Clear();
            _shownMoves = 0;
            _latestMoveCell = null;
            _shownGame = Model.GameId;
            EmptyHistory.IsVisible = moves.Count == 0;
            HistoryHeading.IsVisible = HistoryScroll.IsVisible = moves.Count != 0;
        }

        if (moves.Count == _shownMoves)
            return;

        if (moves.Count < _shownMoves)
        {
            MoveRows.Children.Clear();
            _shownMoves = 0;
            _latestMoveCell = null;
        }

        ChessPosition start = Model.StartingPosition;
        int startOffset = start.SideToMove == ChessColor.Black ? 1 : 0;
        while (_shownMoves < moves.Count)
        {
            int offset = _shownMoves + startOffset;
            if (_shownMoves == 0 || offset % 2 == 0)
            {
                Grid row = new()
                {
                    ColumnDefinitions = [with("34,*,*")],
                    Background = Brush.Parse(MoveRows.Children.Count % 2 == 0 ? "#26352C" : "#1C2923")
                };
                AddHistoryCell(row, 0, $"{start.FullmoveNumber + (long)offset / 2}.", _parchment, null);
                MoveRows.Children.Add(row);
            }

            Grid current = (Grid)MoveRows.Children[^1];
            if (_latestMoveCell is { } previous)
            {
                previous.Foreground = _parchment;
                previous.FontWeight = FontWeight.Normal;
            }

            _latestMoveCell = AddHistoryCell(current, offset % 2 + 1, moves[_shownMoves], _accent, $"move-{_shownMoves + 1}");
            _latestMoveCell.FontWeight = FontWeight.SemiBold;
            _shownMoves++;
        }

        EmptyHistory.IsVisible = moves.Count == 0;
        HistoryHeading.IsVisible = HistoryScroll.IsVisible = moves.Count != 0;
        if (moves.Count != 0)
            Dispatcher.UIThread.Post(HistoryScroll.ScrollToEnd);
    }

    private static TextBlock AddHistoryCell(Grid row, int column, string text, IBrush color, string? automationId)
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
        return cell;
    }

    private void RefreshDecision()
    {
        bool promotion = Model.IsPromotionPending;
        bool savedGames = Model.IsSavedGamesOpen;
        bool profiles = Model.IsProfilesOpen;
        MatchDecision? decision = Model.PendingMatchDecision;
        bool visible = promotion || Model.IsNewGamePending || savedGames || profiles || decision is not null;
        if (savedGames)
            RefreshSavedGames();
        if (profiles)
            RefreshProfiles();
        if (visible == DecisionOverlay.IsVisible)
            return;

        if (visible)
            _focusBeforeDecision = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();

        DecisionOverlay.IsVisible = visible;
        LayoutNewGame(Bounds.Width);

        NewGameButton.IsEnabled = !visible;

        if (!visible)
        {
            CloseAvatarEditor();
            IInputElement? focus = _focusBeforeDecision;
            _focusBeforeDecision = null;
            if (focus is not null)
            {
                Dispatcher.UIThread.Post(() =>
                {
                    if (!DecisionOverlay.IsVisible)
                        focus.Focus(NavigationMethod.Tab);
                });
            }
            _pendingStartingFen = null;
            return;
        }

        DecisionScroll.Offset = default;

        DecisionTitle.Text = decision switch
        {
            MatchDecision.Draw => Translate("OfferDraw"),
            MatchDecision.Resign => Translate("Resign"),
            _ => promotion ? Translate("PromotePawn") : savedGames ? Translate("SavedGames") : profiles ? Translate("LocalProfiles")
                : _pendingStartingFen is null ? Translate("NewGame") : Translate("PlayCustomPosition")
        };
        DecisionMessage.Text = decision == MatchDecision.Draw
            ? (Model.Settings.ComputerOpponent ? Translate("AskYourOpponentToEndTheGameAsADraw") : Translate("BothPlayersMustAgreeToEndTheGameInADraw"))
            : decision == MatchDecision.Resign ? Translate("ResigningEndsThisMatchAreYouSure")
            : promotion ? Translate("ChooseThePieceYourPawnBecomes")
            : savedGames ? Translate("SelectAGameToResume") : profiles ? Translate("EachProfileHasItsOwnSavedGames")
            : _pendingStartingFen is null ? Translate("UnfinishedGamesCanBeResumedLater")
            : Translate("CustomGameHelp");
        PromotionChoices.IsVisible = promotion;
        ProfileOptions.IsVisible = profiles;
        CancelDecisionButton.IsEnabled = !profiles || !Model.IsLoading;
        if (profiles)
            ProfileName.Text = string.Empty;
        ConfirmNewGameButton.IsVisible = Model.IsNewGamePending;
        ConfirmMatchDecisionButton.IsVisible = decision is not null;
        ConfirmMatchDecisionButton.Content = decision == MatchDecision.Draw
            ? (Model.Settings.ComputerOpponent ? Translate("SendOffer") : Translate("AcceptDraw")) : Translate("Resign");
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

        string kind = PieceLabel(piece);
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


    private static string PieceName(char piece)
    {
        if (piece == '\0')
            return Translate("Empty");

        return Translate(char.IsUpper(piece) ? "WhitePiece" : "BlackPiece", PieceLabel(piece));
    }

    private static string PieceLabel(char piece)
    {
        string kind = PieceKind(piece);
        return Translate(char.ToUpperInvariant(kind[0]) + kind[1..]);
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
        if (_lessonSession is not null)
        {
            if (e.Key == Key.Escape && !LessonPicker.IsDropDownOpen && !TacticalPiecePicker.IsDropDownOpen)
            {
                CloseLesson();
                e.Handled = true;
            }
            else
                NavigateBoard(LessonSquares, e);

            return;
        }

        if (Model.IsIntroductionOpen)
        {
            if (_introductionStep == IntroductionStep.Assessment)
            {
                if (e.Key == Key.Escape)
                {
                    SkipAssessment();
                    e.Handled = true;
                }
                else
                    NavigateBoard(AssessmentSquares, e);
            }
            else if (e.Key == Key.Escape && !IntroductionExperience.IsDropDownOpen)
            {
                _ = CloseIntroductionAsync(setUpGame: false);
                e.Handled = true;
            }

            return;
        }

        if (Model.IsSettingsOpen)
        {
            if (e.Key == Key.Escape && !BoardThemeChoice.IsDropDownOpen && !PieceThemeChoice.IsDropDownOpen
                && !LastMoveIndicatorChoice.IsDropDownOpen && !PieceInputChoice.IsDropDownOpen)
            {
                CloseSettings();
                e.Handled = true;
            }

            return;
        }

        if (_studyOpen)
        {
            if (e.Key == Key.Escape && !StudyFormat.IsDropDownOpen && !StudyMarkColorChoice.IsDropDownOpen)
            {
                if (_studyMarkDraft is not null)
                    CancelStudyMarks();
                else
                    CloseStudy();
                e.Handled = true;
            }
            else
            {
                NavigateBoard(StudySquares, e);
            }

            return;
        }

        if (ReviewPage.IsVisible)
        {
            if (e.Key == Key.Escape)
            {
                BackFromReview();
                e.Handled = true;
            }
            else
            {
                NavigateBoard(ReviewBoard, e);
            }

            return;
        }

        if (e.Key == Key.Escape && HomeDestinationPage.IsVisible)
        {
            CloseHomeDestination();
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Escape && (DecisionOverlay.IsVisible || Model.SelectedSquare is not null || Model.IsComputerMoveRequested))
        {
            if (Model.IsNewGamePending && (StartingPositionPicker.IsDropDownOpen || OddsPiecePicker.IsDropDownOpen
                || OddsSidePicker.IsDropDownOpen || OpeningPositionPicker.IsDropDownOpen))
            {
                return;
            }

            if (Model.IsProfilesOpen && AvatarChoice.IsDropDownOpen)
                return;

            Model.Cancel();
            e.Handled = true;
            return;
        }

        NavigateBoard(Squares, e);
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

    private sealed record SquareVisual(Button Button, Image Piece, TextBlock Rank, TextBlock File, Border Marker,
        Border Highlight, Border FeedbackBadge, TextBlock Feedback);

    #endregion
}
