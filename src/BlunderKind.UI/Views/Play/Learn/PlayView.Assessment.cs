using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using BlunderKind.Domain;
using BlunderKind.Training;
using static BlunderKind.UI.UiText;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    #region Fields

    private readonly List<TrainingSquare> _assessmentSquares = [];
    private SkillAssessment? _assessment;
    private string? _selectedAssessmentSquare;

    #endregion

    #region Methods

    private void StartAssessment_Click(object? sender, RoutedEventArgs e)
    {
        _assessment = Model.CreateAssessment();
        if (_assessmentSquares.Count == 0)
            CreateTrainingSquares(IntroductionPage.AssessmentSquares, _assessmentSquares, AssessmentSquare_Click, "assessment");

        ShowAssessmentPosition();
    }

    private void CreateTrainingSquares(Panel board, List<TrainingSquare> squares,
        EventHandler<RoutedEventArgs> onClick, string automationPrefix)
    {
        ControlTheme theme = (ControlTheme)Resources["ChessSquare"]!;
        for (int index = 0; index < 64; index++)
        {
            int row = index / 8;
            int column = index % 8;
            string name = string.Concat((char)('a' + column), (char)('8' - row));
            bool light = (row + column) % 2 == 0;
            Image piece = new() { Stretch = Stretch.Uniform, Margin = new Thickness(2) };
            Border highlight = new();
            Grid content = new() { IsHitTestVisible = false };
            content.Children.Add(highlight);
            content.Children.Add(piece);
            if (column == 0)
                AddAssessmentCoordinate(content, name[1..], HorizontalAlignment.Left, VerticalAlignment.Top, light);
            if (row == 7)
                AddAssessmentCoordinate(content, name[..1], HorizontalAlignment.Right, VerticalAlignment.Bottom, light);

            Button button = new() { Theme = theme, Content = content, Tag = index };
            AutomationProperties.SetAutomationId(button, $"{automationPrefix}-{name}");
            button.Click += onClick;
            board.Children.Add(button);
            squares.Add(new(name, light, button, piece, highlight));
        }
    }

    private static void AddAssessmentCoordinate(Grid content, string text, HorizontalAlignment horizontal,
        VerticalAlignment vertical, bool light)
    {
        TextBlock coordinate = CreateCoordinate(horizontal, vertical);
        coordinate.Text = text;
        coordinate.FontSize = 9;
        coordinate.Foreground = light ? _ink : _parchment;
        content.Children.Add(coordinate);
    }

    private void ShowAssessmentPosition()
    {
        _introductionStep = IntroductionStep.Assessment;
        _selectedAssessmentSquare = null;
        IntroductionPage.AssessmentFeedback.Text = Translate("SelectPieceThenDestination");
        RefreshIntroduction();
        PaintAssessmentBoard();
        IntroductionPage.Offset = default;
        Dispatcher.UIThread.Post(() =>
        {
            if (IntroductionPage.AssessmentPanel.IsVisible)
                _assessmentSquares[0].Button.Focus();
        });
    }

    private void PaintAssessmentBoard()
    {
        if (_assessment is not { } assessment || _boardTheme is not { } theme)
            return;

        char[] pieces = assessment.Position.ReadPieces();
        for (int index = 0; index < _assessmentSquares.Count; index++)
        {
            TrainingSquare square = _assessmentSquares[index];
            char piece = pieces[index];
            square.Button.Background = TileBrush(square.Light ? theme.Light : theme.Dark);
            square.Button.IsHitTestVisible = !assessment.Answer.HasValue;
            square.Piece.Source = PieceImage(piece);
            bool selected = square.Name == _selectedAssessmentSquare;
            square.Highlight.Background = selected ? _selectedTint : null;
            string state = selected ? Translate("SelectedSquare") : "";
            AutomationProperties.SetName(square.Button, $"{square.Name}, {PieceName(piece)}{state}");
        }
    }

    private void AssessmentSquare_Click(object? sender, RoutedEventArgs e)
    {
        if (_assessment is not { Answer: null } assessment || sender is not Button { Tag: int index })
            return;

        string target = _assessmentSquares[index].Name;
        if (_selectedAssessmentSquare is { } from && from != target)
        {
            AssessmentAttempt answer = assessment.Submit(new ChessMove(from + target));
            if (answer != AssessmentAttempt.Invalid)
            {
                _selectedAssessmentSquare = null;
                IntroductionPage.AssessmentFeedback.Text = Translate(answer == AssessmentAttempt.Correct ? "CorrectWithExplanation" : "AssessmentIncorrect",
                    LessonText.Translate(assessment.Explanation));
                PaintAssessmentBoard();
                RefreshIntroduction();
                IntroductionPage.IntroductionNext.Focus();
                return;
            }
        }

        _selectedAssessmentSquare = assessment.LegalMoves.Any(move => move.Uci.StartsWith(target, StringComparison.Ordinal))
            ? target : null;
        IntroductionPage.AssessmentFeedback.Text = _selectedAssessmentSquare is null
            ? Translate("ChooseWhitePieceThatCanMove") : Translate("SelectItsDestination");
        PaintAssessmentBoard();
    }

    private void AdvanceAssessment()
    {
        if (_assessment is not { Answer: not null } assessment)
            return;

        assessment.Advance();
        if (!assessment.IsComplete)
        {
            ShowAssessmentPosition();
            return;
        }

        ReturnFromAssessment();
    }

    private void SkipAssessment()
    {
        _assessment = null;
        ReturnFromAssessment();
    }

    private void ReturnFromAssessment()
    {
        _introductionStep = IntroductionStep.Opponent;
        RefreshIntroduction();
        IntroductionPage.Offset = default;
        IntroductionPage.IntroductionNext.Focus();
    }

    private sealed record TrainingSquare(string Name, bool Light, Button Button, Image Piece, Border Highlight);

    #endregion
}