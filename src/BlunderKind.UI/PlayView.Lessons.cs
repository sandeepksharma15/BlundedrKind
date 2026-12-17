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
    private readonly List<TrainingSquare> _lessonSquares = [];
    private ChessLessonSession? _lessonSession;
    private string? _lessonSource;
    private Button? _lessonReturnButton;

    private void FirstChessLessons_Click(object? sender, RoutedEventArgs e)
        => OpenLessonTrack("First chess lessons", FirstChessLessons.All, FirstChessLessonsButton);

    private void OpenLessonTrack(string title, IReadOnlyList<ChessLesson> lessons, Button returnButton)
    {
        if (_lessonSquares.Count == 0)
            CreateTrainingSquares(LessonSquares, _lessonSquares, LessonSquare_Click, "lesson");

        _lessonReturnButton = returnButton;
        LessonTrackTitle.Text = title;
        LessonPicker.ItemsSource = lessons;
        LessonPicker.SelectedIndex = 0;
        if (_lessonSession is null)
            ShowLesson(lessons[0]);

        LessonPage.Offset = default;
        Refresh();
        CloseLessonButton.Focus();
    }

    private void CloseLesson_Click(object? sender, RoutedEventArgs e) => CloseLesson();

    private void CloseLesson()
    {
        _lessonSession = null;
        _lessonSource = null;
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

        _lessonSource = null;
        LessonPrompt.Text = session.Exercise.Prompt;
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

        char[] pieces = position.ReadPieces();
        for (int index = 0; index < _lessonSquares.Count; index++)
        {
            TrainingSquare square = _lessonSquares[index];
            char piece = pieces[index];
            bool selected = square.Name == _lessonSource;
            bool answer = session.Answered && session.Exercise is LessonSquare question && square.Name == question.Square;
            square.Button.Background = TileBrush(square.Light ? theme.Light : theme.Dark);
            square.Button.IsEnabled = !session.Answered;
            square.Piece.Source = PieceImage(piece);
            square.Highlight.Background = selected ? _selectedTint : answer ? _coachTint : null;
            AutomationProperties.SetName(square.Button,
                $"{square.Name}, {PieceName(piece)}{(selected ? ", selected" : answer ? ", answer" : "")}");
        }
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
        if (session.Exercise is LessonSquare)
        {
            CheckLessonAnswer(session, session.ChooseSquare(target));
            return;
        }

        if (_lessonSource is { } source && source != target)
        {
            string coordinates = source + target;
            foreach (ChessMove move in session.LegalMoves)
            {
                if (!move.Uci.StartsWith(coordinates, StringComparison.Ordinal))
                    continue;

                CheckLessonAnswer(session, session.TryMove(move));
                return;
            }
        }

        _lessonSource = _lessonSource != target && session.LegalMoves.Any(move => move.Uci[..2] == target)
            ? target : null;
        LessonFeedback.Text = _lessonSource is null ? "Choose a piece that can move." : "Select its destination.";
        PaintLessonBoard(session);
    }

    private void CheckLessonAnswer(ChessLessonSession session, bool correct)
    {
        LessonFeedback.Text = correct ? $"Correct. {session.Exercise.Explanation}" : "Try again.";
        if (correct)
            FinishLessonExercise(session);
    }

    private void RevealLessonAnswer_Click(object? sender, RoutedEventArgs e)
    {
        if (_lessonSession is not { Answered: false } session)
            return;

        session.Reveal();
        LessonFeedback.Text = session.Exercise.Explanation;
        FinishLessonExercise(session);
    }

    private void FinishLessonExercise(ChessLessonSession session)
    {
        _lessonSource = null;
        if (session.Exercise is LessonChoice choice && LessonChoices.Children[choice.Answer] is Button answer)
            answer.Classes.Add("primary");

        PaintLessonBoard(session);
        RefreshLessonActions(session);
        NextLessonExercise.Focus();
    }

    private void RefreshLessonActions(ChessLessonSession session)
    {
        RevealLessonAnswer.IsVisible = !session.Answered;
        NextLessonExercise.IsVisible = session.Answered;
        NextLessonExercise.Content = !session.IsLastExercise ? "Next question"
            : LessonPicker.SelectedIndex + 1 < LessonPicker.ItemCount ? "Next lesson" : "Finish track";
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

        if (LessonBoardFrame.IsVisible)
            _lessonSquares[0].Button.Focus();
        else if (LessonChoices.Children.FirstOrDefault() is Button option)
            option.Focus();
    }
}
