using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using BlunderKind.Domain;
using BlunderKind.Training;
using static BlunderKind.UI.UiText;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    private sealed record TacticalPieceOption(TacticalPiece? Piece, string Label)
    {
        public override string ToString() => Label;
    }

    private static readonly TacticalPieceOption[] _tacticalPieces =
    [
        new(null, Translate("AllPieces")),
        new(TacticalPiece.Queen, Capitalize(Translate("Queen"))),
        new(TacticalPiece.Rook, Capitalize(Translate("Rook"))),
        new(TacticalPiece.Bishop, Capitalize(Translate("Bishop"))),
        new(TacticalPiece.Knight, Capitalize(Translate("Knight")))
    ];

    private readonly List<TrainingSquare> _lessonSquares = [];
    private ChessLessonSession? _lessonSession;
    private string? _lessonSource;
    private ChessMove[] _lessonPromotions = [];
    private Button? _lessonReturnButton;

    private void FirstChessLessons_Click(object? sender, RoutedEventArgs e)
        => OpenLessonTrack(Translate("FirstChessLessons"), FirstChessLessons.All, FirstChessLessonsButton);

    private void RulesChessLessons_Click(object? sender, RoutedEventArgs e)
        => OpenLessonTrack(Translate("RulesChessLessons"), RulesChessLessons.All, RulesChessLessonsButton);

    private void BeginningStrategy_Click(object? sender, RoutedEventArgs e)
        => OpenLessonTrack(Translate("BeginningStrategy"), BeginningStrategyLessons.All, BeginningStrategyButton);

    private void MatingVisualization_Click(object? sender, RoutedEventArgs e)
        => OpenLessonTrack(Translate("MatingVisualization"), MatingVisualizationLessons.All, MatingVisualizationButton);

    private void PawnEndgames_Click(object? sender, RoutedEventArgs e)
        => OpenLessonTrack(Translate("PawnEndgames"), PawnEndgameLessons.All, PawnEndgamesButton);

    private void PuzzlePacks_Click(object? sender, RoutedEventArgs e)
        => OpenLessonTrack(Translate("PuzzlePacks"), LicensedPuzzlePacks.All, PuzzlePacksButton);

    private void TacticalDrills_Click(object? sender, RoutedEventArgs e)
    {
        TacticalPiecePicker.ItemsSource = _tacticalPieces;
        TacticalPiecePicker.SelectedIndex = 0;
        OpenLessonTrack(Translate("TacticalDrills"), TacticalChessDrills.ForPiece(), TacticalDrillsButton);
    }

    private void TacticalPiecePicker_Changed(object? sender, SelectionChangedEventArgs e)
    {
        if (_lessonReturnButton == TacticalDrillsButton && TacticalPiecePicker.SelectedItem is TacticalPieceOption option)
            SelectLessonList(TacticalChessDrills.ForPiece(option.Piece));
    }

    private void OpenLessonTrack(string title, IReadOnlyList<ChessLesson> lessons, Button returnButton)
    {
        if (returnButton != RepertoireTrainingButton)
            CancelRepertoireTrainingLoad();

        if (_lessonSquares.Count == 0)
            CreateTrainingSquares(LessonSquares, _lessonSquares, LessonSquare_Click, "lesson");

        _lessonReturnButton = returnButton;
        LessonTrackTitle.Text = title;
        LessonPicker.IsVisible = returnButton != RepertoireTrainingButton;
        TacticalPiecePicker.IsVisible = returnButton == TacticalDrillsButton;
        FenChallengeSetup.IsVisible = returnButton == FenChallengesButton;
        SelectLessonList(lessons);

        LessonPage.Offset = default;
        Refresh();
        CloseLessonButton.Focus();
    }

    private void SelectLessonList(IReadOnlyList<ChessLesson> lessons)
    {
        LessonPicker.ItemTemplate ??= new FuncDataTemplate<ChessLesson>((lesson, _) =>
            new TextBlock { Text = lesson is null ? null : LessonText.Translate(lesson.Title), TextWrapping = TextWrapping.Wrap });
        LessonPicker.ItemsSource = lessons;
        LessonPicker.SelectedItem = lessons[0];
    }

    private void CloseLesson_Click(object? sender, RoutedEventArgs e) => CloseLesson();

    private void CloseLesson()
    {
        CancelFenChallengeImport();
        _lessonSession = null;
        _repertoireSession = null;
        ClearLessonSelection();
        LessonPicker.ItemsSource = null;
        Refresh();
        _lessonReturnButton?.Focus();
        _lessonReturnButton = null;
    }

    private void SizeLesson(double width)
    {
        bool wide = width >= 650;
        double size = Math.Clamp(width - (wide ? 330 : 38), 1, wide ? 360 : 315);
        LessonBoardFrame.Width = LessonBoardFrame.Height = size;
        LessonLayout.ColumnDefinitions = new ColumnDefinitions(wide ? "Auto,*" : "*");
        LessonLayout.RowDefinitions = new RowDefinitions(wide ? "Auto" : "Auto,Auto");
        Grid.SetColumn(LessonActions, wide ? 1 : 0);
        Grid.SetRow(LessonActions, wide ? 0 : 1);
    }

    private void LessonPicker_Changed(object? sender, SelectionChangedEventArgs e)
    {
        if (LessonPicker.SelectedItem is ChessLesson lesson)
            ShowLesson(lesson);
    }

    private void ShowLesson(ChessLesson lesson)
    {
        _lessonSession = Model.OpenLesson(lesson);
        LessonInstruction.Text = LessonText.Translate(lesson.Instruction);
        ShowLessonExercise();
    }

    private void ShowLessonExercise()
    {
        if (_lessonSession is not { } session)
            return;

        ClearLessonSelection();
        RefreshLessonPrompt(session);
        RepertoireReviewStatus.Text = null;
        RepertoireReviewStatus.IsVisible = _repertoireSession is not null;
        if (_repertoireSession is { } cards)
            LessonInstruction.Text = Translate("PracticePositionCounter", session.Index + 1, cards.Count);
        else if (session.Exercise is LessonPuzzle)
            LessonInstruction.Text = Translate("PuzzleCounterWithInstruction", session.Index + 1, session.Lesson.Exercises.Count,
                LessonText.Translate(session.Lesson.Instruction));
        LessonFeedback.Text = session.Exercise is LessonMove ? Translate("SelectPieceThenDestination") : null;
        LessonBoardFrame.IsVisible = session.Position is not null;
        LessonChoices.Children.Clear();
        if (session.Exercise is LessonChoice choice)
        {
            for (int index = 0; index < choice.Options.Count; index++)
            {
                Button option = new()
                {
                    Content = new TextBlock { Text = LessonText.Translate(choice.Options[index]), TextWrapping = TextWrapping.Wrap },
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                    Tag = index,
                    Classes = { "tool" }
                };
                AutomationProperties.SetAutomationId(option, $"lesson-option-{index + 1}");
                option.Click += LessonOption_Click;
                LessonChoices.Children.Add(option);
            }
        }

        RefreshLessonActions(session);
        PaintLessonBoard(session);
    }

    private void PaintLessonBoard(ChessLessonSession session)
    {
        if (session.Position is not { } position || _boardTheme is not { } theme)
            return;

        char[] pieces = session.PiecesHidden ? new char[64] : position.ReadPieces();
        for (int index = 0; index < _lessonSquares.Count; index++)
        {
            TrainingSquare square = _lessonSquares[index];
            char piece = pieces[index];
            bool selected = square.Name == _lessonSource;
            bool answer = session.Answered && session.Exercise is LessonSquare question && square.Name == question.Square;
            square.Button.Background = TileBrush(square.Light ? theme.Light : theme.Dark);
            square.Button.IsHitTestVisible = !session.Answered && session.Exercise is not LessonChoice;
            square.Piece.Source = PieceImage(piece);
            square.Highlight.Background = selected ? _selectedTint : answer ? _coachTint : null;
            string state = selected ? Translate("SelectedSquare") : answer ? Translate("AnswerSquare") : "";
            AutomationProperties.SetName(square.Button, $"{square.Name}, {PieceName(piece)}{state}");
        }
    }

    private void RefreshLessonPrompt(ChessLessonSession session)
    {
        LessonPrompt.Text = session.StudyingDiagram ? Translate("StudyStartingBoard") : LessonText.Translate(session.Exercise.Prompt);
        VisualizationMoves.IsVisible = session.VisualizationMoves.Count > 0;
        VisualizationMoves.Text = string.Join("  ·  ", session.VisualizationMoves);
    }

    private static string Capitalize(string label) => char.ToUpperInvariant(label[0]) + label[1..];

    private void ToggleLessonDiagram_Click(object? sender, RoutedEventArgs e)
    {
        if (_lessonSession is not { Answered: false } session)
            return;

        if (session.StudyingDiagram)
            session.HideDiagram(static (side, notation) => Translate("VisualizationMove", ColorName(side), notation));
        else
            session.StudyDiagramAgain();

        LessonFeedback.Text = null;
        RefreshLessonPrompt(session);
        PaintLessonBoard(session);
        RefreshLessonActions(session);
        if (session.PiecesHidden && LessonChoices.Children.FirstOrDefault() is Button option)
            option.Focus();
        else
            ToggleLessonDiagram.Focus();
    }

    private void LessonOption_Click(object? sender, RoutedEventArgs e)
    {
        if (_lessonSession is { Answered: false } session && sender is Button { Tag: int index })
            CheckLessonAnswer(session, session.ChooseOption(index));
    }

    private void LessonSquare_Click(object? sender, RoutedEventArgs e)
    {
        if (_lessonSession is not { Answered: false } session || sender is not Button { Tag: int index })
            return;

        string target = _lessonSquares[index].Name;
        if (session.Exercise is LessonChoice)
            return;

        if (session.Exercise is LessonSquare)
        {
            CheckLessonAnswer(session, session.ChooseSquare(target));
            return;
        }

        if (_lessonSource is { } source && source != target)
        {
            string coordinates = source + target;
            ChessMove[] matches = [.. session.LegalMoves.Where(move => move.Uci.StartsWith(coordinates, StringComparison.Ordinal))];
            if (matches.Length == 1)
            {
                CheckLessonAnswer(session, session.TryMove(matches[0]));
                return;
            }

            if (matches.Length > 1)
            {
                ShowLessonPromotionChoices(matches);
                return;
            }
        }

        ClearLessonPromotionChoices();
        _lessonSource = _lessonSource != target && session.LegalMoves.Any(move => move.Uci[..2] == target)
            ? target : null;
        LessonFeedback.Text = _lessonSource is null ? Translate("ChoosePieceThatCanMove") : Translate("SelectItsDestination");
        PaintLessonBoard(session);
    }

    private void ShowLessonPromotionChoices(ChessMove[] moves)
    {
        ClearLessonPromotionChoices();
        _lessonPromotions = moves;
        foreach (ChessMove move in moves)
        {
            string kind = PieceKind(move.Uci[^1]);
            Button choice = new()
            {
                Content = Capitalize(PieceLabel(move.Uci[^1])),
                Tag = move,
                Classes = { "tool" }
            };
            AutomationProperties.SetAutomationId(choice, $"lesson-promote-{kind}");
            choice.Click += LessonPromotion_Click;
            LessonPromotionChoices.Children.Add(choice);
        }

        LessonPromotionChoices.IsVisible = true;
        LessonFeedback.Text = Translate("ChoosePromotionPiece");
        ((Button)LessonPromotionChoices.Children[0]).Focus();
    }

    private void LessonPromotion_Click(object? sender, RoutedEventArgs e)
    {
        if (_lessonSession is { Answered: false } session && sender is Button { Tag: ChessMove move }
            && _lessonPromotions.Contains(move))
        {
            CheckLessonAnswer(session, session.TryMove(move));
        }
    }

    private void ClearLessonSelection()
    {
        _lessonSource = null;
        ClearLessonPromotionChoices();
    }

    private void ClearLessonPromotionChoices()
    {
        if (_lessonPromotions.Length == 0)
            return;

        _lessonPromotions = [];
        LessonPromotionChoices.IsVisible = false;
        LessonPromotionChoices.Children.Clear();
    }

    private void CheckLessonAnswer(ChessLessonSession session, bool correct)
    {
        _ = GradeRepertoireCardAsync(session, correct);
        if (correct && !session.Answered)
        {
            ClearLessonSelection();
            LessonFeedback.Text = Translate("CorrectFindNextMove");
            PaintLessonBoard(session);
            return;
        }

        LessonFeedback.Text = correct ? Translate("CorrectWithExplanation", LessonText.Translate(session.Exercise.Explanation))
            : Translate("TryAgain");
        if (correct)
            FinishLessonExercise(session);
    }

    private void RevealLessonAnswer_Click(object? sender, RoutedEventArgs e)
    {
        if (_lessonSession is not { Answered: false } session)
            return;

        _ = GradeRepertoireCardAsync(session, recalled: false);
        session.Reveal();
        LessonFeedback.Text = LessonText.Translate(session.Exercise.Explanation);
        FinishLessonExercise(session);
    }

    private void FinishLessonExercise(ChessLessonSession session)
    {
        ClearLessonSelection();
        if (session.Exercise is LessonChoice choice && LessonChoices.Children[choice.Answer] is Button answer)
            answer.Classes.Add("primary");

        PaintLessonBoard(session);
        RefreshLessonActions(session);
        NextLessonExercise.Focus();
    }

    private void RefreshLessonActions(ChessLessonSession session)
    {
        ToggleLessonDiagram.IsVisible = session.Exercise is LessonVisualization && !session.Answered;
        ToggleLessonDiagram.Content = session.StudyingDiagram ? Translate("HidePieces") : Translate("StudyStartingBoardAgain");
        RevealLessonAnswer.IsVisible = !session.Answered && !session.StudyingDiagram;
        NextLessonExercise.IsVisible = session.Answered;
        bool hasNextLesson = LessonPicker.SelectedIndex + 1 < LessonPicker.ItemCount;
        NextLessonExercise.Content = (_repertoireSession is not null, session.Exercise is LessonPuzzle,
            session.IsLastExercise, hasNextLesson) switch
        {
            (true, _, false, _) => Translate("NextPosition"),
            (true, _, true, _) => Translate("FinishPractice"),
            (_, true, false, _) => Translate("NextPuzzle"),
            (_, true, true, true) => Translate("NextPack"),
            (_, true, true, false) => Translate("FinishPacks"),
            (_, _, false, _) => Translate("NextQuestion"),
            (_, _, true, true) => Translate("NextLesson"),
            _ => Translate("FinishTrack")
        };
        LessonChoices.IsVisible = !session.StudyingDiagram;
        LessonChoices.IsEnabled = !session.Answered;
    }

    private void NextLessonExercise_Click(object? sender, RoutedEventArgs e)
    {
        if (_lessonSession is not { Answered: true } session)
            return;

        if (session.Advance())
            ShowLessonExercise();
        else if (LessonPicker.SelectedIndex + 1 < LessonPicker.ItemCount)
            LessonPicker.SelectedIndex++;
        else
        {
            CloseLesson();
            return;
        }

        if (session.StudyingDiagram)
            ToggleLessonDiagram.Focus();
        else if (LessonChoices.Children.FirstOrDefault() is Button option)
            option.Focus();
        else if (LessonBoardFrame.IsVisible)
            _lessonSquares[0].Button.Focus();
    }
}
