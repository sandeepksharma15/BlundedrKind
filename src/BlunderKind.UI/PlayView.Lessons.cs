using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using BlunderKind.Domain;
using BlunderKind.Training;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    private sealed record TacticalPieceOption(TacticalPiece? Piece, string Label)
    {
        public override string ToString() => Label;
    }

    private static readonly TacticalPieceOption[] _tacticalPieces =
    [
        new(null, "All pieces"),
        new(TacticalPiece.Queen, "Queen"),
        new(TacticalPiece.Rook, "Rook"),
        new(TacticalPiece.Bishop, "Bishop"),
        new(TacticalPiece.Knight, "Knight")
    ];

    private readonly List<TrainingSquare> _lessonSquares = [];
    private ChessLessonSession? _lessonSession;
    private string? _lessonSource;
    private ChessMove[] _lessonPromotions = [];
    private Button? _lessonReturnButton;

    private void FirstChessLessons_Click(object? sender, RoutedEventArgs e)
        => OpenLessonTrack("First chess lessons", FirstChessLessons.All, FirstChessLessonsButton);

    private void RulesChessLessons_Click(object? sender, RoutedEventArgs e)
        => OpenLessonTrack("Rules and fundamentals", RulesChessLessons.All, RulesChessLessonsButton);

    private void BeginningStrategy_Click(object? sender, RoutedEventArgs e)
        => OpenLessonTrack("Beginning strategy", BeginningStrategyLessons.All, BeginningStrategyButton);

    private void MatingVisualization_Click(object? sender, RoutedEventArgs e)
        => OpenLessonTrack("Mating and visualization", MatingVisualizationLessons.All, MatingVisualizationButton);

    private void PawnEndgames_Click(object? sender, RoutedEventArgs e)
        => OpenLessonTrack("Pawn endgames", PawnEndgameLessons.All, PawnEndgamesButton);

    private void PuzzlePacks_Click(object? sender, RoutedEventArgs e)
        => OpenLessonTrack("Puzzle packs", LicensedPuzzlePacks.All, PuzzlePacksButton);

    private void TacticalDrills_Click(object? sender, RoutedEventArgs e)
    {
        TacticalPiecePicker.ItemsSource = _tacticalPieces;
        TacticalPiecePicker.SelectedIndex = 0;
        OpenLessonTrack("Tactical drills", TacticalChessDrills.ForPiece(), TacticalDrillsButton);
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
        LessonInstruction.Text = lesson.Instruction;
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
            LessonInstruction.Text = $"Position {session.Index + 1} of {cards.Count}";
        else if (session.Exercise is LessonPuzzle)
            LessonInstruction.Text = $"Puzzle {session.Index + 1} of {session.Lesson.Exercises.Count}. {session.Lesson.Instruction}";
        LessonFeedback.Text = session.Exercise is LessonMove ? "Select a piece, then its destination." : null;
        LessonBoardFrame.IsVisible = session.Position is not null;
        LessonChoices.Children.Clear();
        if (session.Exercise is LessonChoice choice)
        {
            for (int index = 0; index < choice.Options.Count; index++)
            {
                Button option = new()
                {
                    Content = new TextBlock { Text = choice.Options[index], TextWrapping = TextWrapping.Wrap },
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
            AutomationProperties.SetName(square.Button,
                $"{square.Name}, {PieceName(piece)}{(selected ? ", selected" : answer ? ", answer" : "")}");
        }
    }

    private void RefreshLessonPrompt(ChessLessonSession session)
    {
        LessonPrompt.Text = session.StudyingDiagram ? "Study the starting board." : session.Exercise.Prompt;
        VisualizationMoves.IsVisible = session.VisualizationMoves.Count > 0;
        VisualizationMoves.Text = string.Join("  ·  ", session.VisualizationMoves);
    }

    private void ToggleLessonDiagram_Click(object? sender, RoutedEventArgs e)
    {
        if (_lessonSession is not { Answered: false } session)
            return;

        if (session.StudyingDiagram)
            session.HideDiagram();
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
        LessonFeedback.Text = _lessonSource is null ? "Choose a piece that can move." : "Select its destination.";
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
                Content = char.ToUpperInvariant(kind[0]) + kind[1..],
                Tag = move,
                Classes = { "tool" }
            };
            AutomationProperties.SetAutomationId(choice, $"lesson-promote-{kind}");
            choice.Click += LessonPromotion_Click;
            LessonPromotionChoices.Children.Add(choice);
        }

        LessonPromotionChoices.IsVisible = true;
        LessonFeedback.Text = "Choose a piece for promotion.";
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
            LessonFeedback.Text = "Correct. The reply is on the board. Find your next move.";
            PaintLessonBoard(session);
            return;
        }

        LessonFeedback.Text = correct ? $"Correct. {session.Exercise.Explanation}" : "Try again.";
        if (correct)
            FinishLessonExercise(session);
    }

    private void RevealLessonAnswer_Click(object? sender, RoutedEventArgs e)
    {
        if (_lessonSession is not { Answered: false } session)
            return;

        _ = GradeRepertoireCardAsync(session, recalled: false);
        session.Reveal();
        LessonFeedback.Text = session.Exercise.Explanation;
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
        ToggleLessonDiagram.Content = session.StudyingDiagram ? "Hide pieces" : "Study the starting board again";
        RevealLessonAnswer.IsVisible = !session.Answered && !session.StudyingDiagram;
        NextLessonExercise.IsVisible = session.Answered;
        bool hasNextLesson = LessonPicker.SelectedIndex + 1 < LessonPicker.ItemCount;
        NextLessonExercise.Content = (_repertoireSession is not null, session.Exercise is LessonPuzzle,
            session.IsLastExercise, hasNextLesson) switch
        {
            (true, _, false, _) => "Next position",
            (true, _, true, _) => "Finish practice",
            (_, true, false, _) => "Next puzzle",
            (_, true, true, true) => "Next pack",
            (_, true, true, false) => "Finish packs",
            (_, _, false, _) => "Next question",
            (_, _, true, true) => "Next lesson",
            _ => "Finish track"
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
