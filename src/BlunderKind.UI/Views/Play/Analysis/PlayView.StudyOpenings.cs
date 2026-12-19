using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using BlunderKind.Application;
using static BlunderKind.UI.UiText;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    private string? _openingPositionKey;

    private void StudyOpeningExplorer_Expanded(object? sender, RoutedEventArgs e)
    {
        if (_study is { } study && _studyDraft is null && _studyLine is null && _studyMarkDraft is null
            && _studyPromotions.Length == 0)
        {
            RefreshOpeningExplorer(study.Current);
        }
    }

    private void RefreshOpeningExplorer(AnalysisNode? node)
    {
        AnalysisPage.StudyOpeningExplorer.IsVisible = node is not null;
        if (node is null || !AnalysisPage.StudyOpeningExplorer.IsExpanded || node.Position.RepetitionKey == _openingPositionKey)
            return;

        _openingPositionKey = node.Position.RepetitionKey;
        AnalysisPage.StudyOpeningMoves.Children.Clear();
        OpeningExplorerPosition? position = Model.FindOpeningContinuations(node.Position);
        AnalysisPage.StudyOpeningName.Text = position is { Openings.Count: > 0 }
            ? string.Join(" · ", position.Openings.Select(opening => LessonText.Translate(opening.Name))) : null;
        AnalysisPage.StudyOpeningName.IsVisible = AnalysisPage.StudyOpeningName.Text is not null;
        AnalysisPage.StudyOpeningHelp.Text = position switch
        {
            null => Translate("OpeningNoLines"),
            { Continuations.Count: 0 } => Translate("OpeningEndOfLine"),
            _ => Translate("OpeningChooseMove")
        };

        if (position is null)
            return;

        foreach (OpeningContinuation continuation in position.Continuations)
        {
            string names = string.Join(" · ", continuation.Openings.Select(opening => LessonText.Translate(opening.Name)));
            StackPanel label = new()
            {
                Spacing = 2,
                Children =
                {
                    new TextBlock { Text = continuation.Notation, FontWeight = FontWeight.SemiBold },
                    new TextBlock { Text = names, TextWrapping = TextWrapping.Wrap, FontSize = 12 }
                }
            };
            Button button = new()
            {
                Content = label,
                Tag = continuation,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Classes = { "tool" }
            };
            AutomationProperties.SetName(button, $"{continuation.Notation}, {names}");
            AutomationProperties.SetAutomationId(button, $"study-opening-{continuation.Move.Uci}");
            button.Click += PlayOpeningMove_Click;
            AnalysisPage.StudyOpeningMoves.Children.Add(button);
        }
    }

    private void PlayOpeningMove_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: OpeningContinuation continuation } || _study is not { } study
            || study.Current.Position.RepetitionKey != _openingPositionKey || !study.TryPlay(continuation.Move))
        {
            return;
        }

        ClearStudySelection();
        PaintStudy();
        if (AnalysisPage.StudyOpeningMoves.Children.FirstOrDefault() is Button next)
            next.Focus();
        else
            AnalysisPage.StudyPrevious.Focus();
    }
}
