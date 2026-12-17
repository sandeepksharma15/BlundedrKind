using System.Text;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using BlunderKind.Application;
using BlunderKind.Domain;
using static BlunderKind.UI.UiText;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    #region Fields

    private readonly List<ReviewSquare> _studySquares = [];
    private AnalysisStudy? _study;
    private Guid? _studyProfile;
    private bool _studyOpen;
    private char[]? _studyDraft;
    private char _studyBrush;
    private string? _studySource;
    private ChessMove[] _studyPromotions = [];

    #endregion

    #region Methods

    private void OpenStudy_Click(object? sender, RoutedEventArgs e)
    {
        if (_study is null || _studyProfile != Model.Profile?.Id)
            SetStudy(Model.OpenAnalysisFen());

        OpenStudy();
        if ((sender == CustomMateButton || sender == CustomPositionGameButton) && _studyDraft is null)
            EditStudy_Click(sender, e);
    }

    private void OpenStudy()
    {
        if (_studySquares.Count == 0)
            CreateStudySquares();

        _studyOpen = true;
        CloseStudyButton.Content = _homeDestination switch
        {
            "Learn" => Translate("BackToLearn"),
            "Play" => Translate("BackToPlay"),
            _ => Translate("BackToAnalyze")
        };
        InitializeMateSearch();
        AnalysisPage.Offset = default;
        Refresh();
        PaintStudy();
    }

    private void CloseStudy_Click(object? sender, RoutedEventArgs e) => CloseStudy();

    private void CloseStudy()
    {
        _studyOpen = false;
        CancelStudyAnalysis();
        ClearMateSearch();
        _studyLine = null;
        _studyDraft = null;
        ResetStudyMarks();
        ClearStudySelection();
        Refresh();
        if (_homeDestination == "Learn")
            CustomMateButton.Focus();
        else if (_homeDestination == "Play")
            CustomPositionGameButton.Focus();
        else
        {
            OpenStudyButton.Focus();
            _ = LoadStudyLibraryAsync();
        }
    }

    private void SizeStudy(double width)
    {
        bool wide = width >= 760;
        double size = Math.Clamp(wide ? width - 352 : width - 36, 1, 530);
        StudyBoardFrame.Width = StudyBoardFrame.Height = size;
        StudyLayout.ColumnDefinitions = new ColumnDefinitions(wide ? "Auto,*" : "*");
        StudyLayout.RowDefinitions = new RowDefinitions(wide ? "Auto" : "Auto,Auto");
        Grid.SetColumn(StudyDetails, wide ? 1 : 0);
        Grid.SetRow(StudyDetails, wide ? 0 : 1);
    }

    private void CreateStudySquares()
    {
        for (int index = 0; index < 64; index++)
        {
            int row = index / 8;
            int column = index % 8;
            string name = string.Concat((char)('a' + column), (char)('8' - row));
            bool light = (row + column) % 2 == 0;
            Image piece = new() { Stretch = Stretch.Uniform, Margin = new Thickness(2) };
            Border highlight = new();
            Grid cell = new() { IsHitTestVisible = false, Children = { highlight, piece } };
            if (column == 0)
                AddAssessmentCoordinate(cell, name[1..], HorizontalAlignment.Left, VerticalAlignment.Top, light);
            if (row == 7)
                AddAssessmentCoordinate(cell, name[..1], HorizontalAlignment.Right, VerticalAlignment.Bottom, light);

            Button button = new() { Theme = (ControlTheme)Resources["ChessSquare"]!, Content = cell, Tag = index };
            button.Click += StudySquare_Click;
            AutomationProperties.SetAutomationId(button, $"study-square-{name}");
            StudySquares.Children.Add(button);
            _studySquares.Add(new(name, light, button, highlight, piece));
        }
    }

    private void PaintStudy()
    {
        if (_study is not { } study || _boardTheme is not { } theme)
            return;

        AnalysisNode node = study.Current;
        bool previewing = _studyLine is not null;
        if (_studyLine is { } line && _studyLinePly >= 0)
            node = line.Positions[_studyLinePly];

        bool editing = _studyDraft is not null;
        bool marking = _studyMarkDraft is not null;
        IReadOnlyList<AnalysisBoardMark> marks = editing || previewing ? [] : _studyMarkDraft ?? node.BoardMarks;
        RefreshStudyMarks(node, marks, !editing && !previewing && node.Move.HasValue && _studyPromotions.Length == 0);
        char[] pieces = _studyDraft ?? node.Position.ReadPieces();
        string? lastMove = editing ? null : node.Move?.Uci;
        string[] destinations = _studySource is { } source
            ? [.. study.LegalMoves.Where(move => move.Uci[..2] == source).Select(move => move.Uci[2..4])]
            : [];
        for (int index = 0; index < _studySquares.Count; index++)
        {
            ReviewSquare square = _studySquares[index];
            square.Button.IsEnabled = _studyPromotions.Length == 0;
            square.Button.IsHitTestVisible = !previewing;
            square.Button.Background = TileBrush(square.Light ? theme.Light : theme.Dark);
            square.Piece.Source = PieceImage(pieces[index]);
            bool selected = square.Name == _studySource || square.Name == _studyMarkStart;
            bool legal = destinations.Contains(square.Name);
            bool previous = lastMove is not null && (square.Name == lastMove[..2] || square.Name == lastMove[2..4]);
            square.Highlight.Background = selected ? _selectedTint : legal ? _coachTint : previous ? _previousMoveTint : null;
            string description = selected ? Translate("SelectedSquare") : legal ? Translate("LegalDestination") : "";
            AutomationProperties.SetName(square.Button,
                $"{square.Name}, {PieceName(pieces[index])}{description}{DescribeStudyMarks(square.Name, marks)}");
        }

        string turn = Translate("ToMove", SideName(node.Position.SideToMove));
        StudyPosition.Text = editing ? Translate("EditingPosition") : node.Move.HasValue ? Translate("PositionAfterMove", AnnotatedMove(node), turn) : turn;
        StudyNavigation.IsVisible = !editing && !marking;
        StudyDetails.IsVisible = !marking;
        StudyVariationPanel.IsVisible = StudyTransferPanel.IsVisible = !editing && !previewing;
        StudyEditor.IsVisible = editing;
        EditStudyButton.IsVisible = !editing && !previewing;
        StudyPromotions.IsVisible = _studyPromotions.Length > 0;
        StudyReturnFromLine.IsVisible = KeepStudyLineButton.IsVisible = previewing;
        StudySavePanel.IsVisible = !editing && !previewing;
        PlayStudyPositionButton.IsVisible = !editing && !previewing && !marking;
        StudyPlayError.IsVisible = false;
        RefreshMateSearch(!editing && !previewing && !marking ? node : null);
        if (_studyLine is { } selectedLine)
        {
            int move = _studyLinePly + 1;
            string step = move == 0 ? Translate("StartingPosition") : Translate("EnginePreviewMove", move, selectedLine.Positions.Count);
            StudyPosition.Text = Translate("StockfishPreviewPosition", selectedLine.Rank, step, StudyPosition.Text ?? "");
            StudyStart.IsEnabled = StudyPrevious.IsEnabled = move > 0;
            StudyNext.IsEnabled = move < selectedLine.Positions.Count;
        }
        else
        {
            StudyStart.IsEnabled = StudyPrevious.IsEnabled = node.Parent is not null;
            StudyNext.IsEnabled = node.Next is not null;
        }

        RefreshStudyAnnotation(!editing && !previewing && node.Move.HasValue ? node : null);
        RefreshStudyAnalysis(study);
        RefreshOpeningExplorer(!editing && !previewing && !marking && _studyPromotions.Length == 0 ? node : null);

        StudyBranches.Children.Clear();
        if (previewing)
            return;

        StudyVariationHelp.IsVisible = node.Variations.Count == 0;
        foreach (AnalysisNode branch in node.Variations)
        {
            Button button = new() { Content = AnnotatedMove(branch), Tag = branch, Classes = { "tool" } };
            AutomationProperties.SetAutomationId(button, $"study-branch-{StudyBranches.Children.Count + 1}");
            button.Click += StudyBranch_Click;
            StudyBranches.Children.Add(button);
        }
    }

    private void StudySquare_Click(object? sender, RoutedEventArgs e)
    {
        if (_study is not { } study || _studyLine is not null || sender is not Button { Tag: int index })
            return;

        if (_studyMarkDraft is not null)
        {
            MarkStudySquare(_studySquares[index].Name);
        }
        else if (_studyDraft is { } draft)
        {
            draft[index] = _studyBrush;
            StudyEditError.Text = null;
        }
        else
        {
            string square = _studySquares[index].Name;
            IReadOnlyList<ChessMove> moves = study.LegalMoves;
            ChessMove[] candidates = [.. moves.Where(move => move.Uci[..2] == _studySource && move.Uci[2..4] == square)];
            if (candidates.Length == 1)
            {
                study.TryPlay(candidates[0]);
                _studySource = null;
            }
            else if (candidates.Length > 1)
            {
                _studyPromotions = candidates;
                _studySource = null;
                PaintStudy();
                StudyPromotions.Children[0].Focus(NavigationMethod.Tab);
                return;
            }
            else
            {
                _studySource = _studySource != square && moves.Any(move => move.Uci[..2] == square) ? square : null;
            }
        }

        PaintStudy();
    }

    private void StudyPromote_Click(object? sender, RoutedEventArgs e)
    {
        if (_study is not { } study || sender is not Button { Tag: string promotion })
            return;

        ChessMove move = _studyPromotions.Single(move => move.Uci.EndsWith(promotion, StringComparison.Ordinal));
        study.TryPlay(move);
        ClearStudySelection();
        PaintStudy();
        int index = ('8' - move.Uci[3]) * 8 + move.Uci[2] - 'a';
        _studySquares[index].Button.Focus(NavigationMethod.Tab);
    }

    private void StudyStep_Click(object? sender, RoutedEventArgs e)
    {
        if (_study is not { } study || sender is not Button { Tag: string step })
            return;

        if (_studyLine is { } line)
        {
            _studyLinePly = step switch
            {
                "start" => -1,
                "previous" => Math.Max(-1, _studyLinePly - 1),
                _ => Math.Min(line.Positions.Count - 1, _studyLinePly + 1)
            };
            PaintStudy();
            return;
        }

        AnalysisNode? position = step switch
        {
            "start" => study.Root,
            "previous" => study.Current.Parent,
            _ => study.Current.Next
        };
        if (position is not null)
            GoToStudyPosition(position);
    }

    private void StudyBranch_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: AnalysisNode branch })
            GoToStudyPosition(branch);
    }

    private void GoToStudyPosition(AnalysisNode position)
    {
        _study?.GoTo(position);
        ClearStudySelection();
        PaintStudy();
    }

    private void ClearStudySelection()
    {
        _studySource = null;
        _studyPromotions = [];
    }

    private void EditStudy_Click(object? sender, RoutedEventArgs e)
    {
        if (_study is not { } study)
            return;

        _studyDraft = study.Current.Position.ReadPieces();
        _studyBrush = '\0';
        ClearStudySelection();
        StudyEditError.Text = null;
        StudyBlackToMove.IsChecked = study.Current.Position.SideToMove == ChessColor.Black;
        StudyPalette.Children.Clear();
        foreach (char piece in "KQRBNPkqrbnp\0")
        {
            Button button = new()
            {
                Classes = { piece == '\0' ? "primary" : "tool" },
                Tag = piece,
                Content = piece == '\0' ? Translate("Erase") : new Image { Source = PieceImage(piece), Width = 23, Height = 23 }
            };
            AutomationProperties.SetAutomationId(button, piece == '\0' ? "study-palette-erase"
                : $"study-palette-{(char.IsUpper(piece) ? "white" : "black")}-{char.ToLowerInvariant(piece)}");
            AutomationProperties.SetName(button, piece == '\0' ? Translate("Erase") : PieceName(piece));
            button.Click += StudyPalette_Click;
            StudyPalette.Children.Add(button);
        }

        PaintStudy();
    }

    private void StudyPalette_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: char piece } selected)
            return;

        _studyBrush = piece;
        foreach (Button button in StudyPalette.Children.OfType<Button>())
        {
            button.Classes.Set("primary", button == selected);
            button.Classes.Set("tool", button != selected);
        }
    }

    private void ClearStudyEdit_Click(object? sender, RoutedEventArgs e)
    {
        _studyDraft = new char[64];
        StudyEditError.Text = null;
        PaintStudy();
    }

    private void CancelStudyEdit_Click(object? sender, RoutedEventArgs e) => CloseStudyEditor();

    private void CloseStudyEditor()
    {
        _studyDraft = null;
        StudyEditError.Text = null;
        PaintStudy();
    }

    private void ApplyStudyEdit_Click(object? sender, RoutedEventArgs e)
    {
        if (_studyDraft is not { } draft)
            return;

        StringBuilder fen = new();
        for (int rank = 0; rank < 8; rank++)
        {
            if (rank > 0)
                fen.Append('/');
            int empty = 0;
            foreach (char piece in draft.AsSpan(rank * 8, 8))
            {
                if (piece == '\0')
                {
                    empty++;
                    continue;
                }

                if (empty > 0)
                    fen.Append(empty);
                empty = 0;
                fen.Append(piece);
            }

            if (empty > 0)
                fen.Append(empty);
        }

        fen.Append(StudyBlackToMove.IsChecked == true ? " b - - 0 1" : " w - - 0 1");
        try
        {
            SetStudy(Model.OpenAnalysisFen(fen.ToString()));
            CloseStudyEditor();
            if (_homeDestination == "Learn")
                StudyMatePanel.BringIntoView();
            else if (_homeDestination == "Play")
                PlayStudyPositionButton.BringIntoView();
        }
        catch (FormatException error)
        {
            StudyEditError.Text = LessonText.Translate(error.Message);
        }
    }

    #endregion
}
