using Avalonia.Controls;
using Avalonia.Interactivity;
using BlunderKind.Application;
using static BlunderKind.UI.UiText;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    #region Fields

    private AnalysisNode? _studyMarkNode;
    private List<AnalysisBoardMark>? _studyMarkDraft;
    private string? _studyMarkStart;
    private bool _studyArrowMode;

    #endregion

    #region Methods

    private void RefreshStudyMarks(AnalysisNode node, IReadOnlyList<AnalysisBoardMark> marks, bool available)
    {
        if (_studyMarkNode != node)
        {
            _studyMarkNode = node;
            AnalysisPage.StudyMarksStatus.Text = null;
        }

        bool marking = _studyMarkDraft is not null;
        AnalysisPage.OpenStudyMarksButton.IsVisible = available && !marking;
        AnalysisPage.StudyMarksTools.IsVisible = marking;
        AnalysisPage.StudyMarksStatus.IsVisible = available && !string.IsNullOrEmpty(AnalysisPage.StudyMarksStatus.Text);
        AnalysisPage.StudyArrowTool.Classes.Set("primary", _studyArrowMode);
        AnalysisPage.StudyArrowTool.Classes.Set("tool", !_studyArrowMode);
        AnalysisPage.StudyHighlightTool.Classes.Set("primary", !_studyArrowMode);
        AnalysisPage.StudyHighlightTool.Classes.Set("tool", _studyArrowMode);
        AnalysisPage.StudyMarksOverlay.SetStudyMarks(marks);
    }

    private void OpenStudyMarks_Click(object? sender, RoutedEventArgs e)
    {
        if (_savingStudy || _study?.Current is not { Move: not null } node)
            return;

        _studyMarkDraft = [.. node.BoardMarks];
        _studyArrowMode = true;
        _studyMarkStart = null;
        ClearStudySelection();
        AnalysisPage.StudyMarksStatus.Text = Translate("ArrowStartSquare");
        PaintStudy();
    }

    private void StudyMarkTool_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string tool })
            return;

        _studyArrowMode = tool == "arrow";
        _studyMarkStart = null;
        AnalysisPage.StudyMarksStatus.Text = _studyArrowMode ? Translate("ArrowStartSquare") : Translate("HighlightSelectSquare");
        PaintStudy();
    }

    private void MarkStudySquare(string square)
    {
        if (_studyMarkDraft is not { } marks)
            return;

        StudyMarkColor color = (StudyMarkColor)Math.Max(0, AnalysisPage.StudyMarkColorChoice.SelectedIndex);
        if (!_studyArrowMode)
        {
            ToggleStudyMark(marks, new(color, square));
            AnalysisPage.StudyMarksStatus.Text = Translate("HighlightToggleSquare");
            return;
        }

        if (_studyMarkStart is not { } start)
        {
            _studyMarkStart = square;
            AnalysisPage.StudyMarksStatus.Text = Translate("ArrowDestinationSquare", square);
            return;
        }

        if (start != square)
            ToggleStudyMark(marks, new(color, start, square));

        _studyMarkStart = null;
        AnalysisPage.StudyMarksStatus.Text = Translate("AnotherArrowOrApply");
    }

    private static void ToggleStudyMark(List<AnalysisBoardMark> marks, AnalysisBoardMark mark)
    {
        int index = marks.FindIndex(item => item.Start == mark.Start && item.End == mark.End);
        if (index < 0)
            marks.Add(mark);
        else if (marks[index] == mark)
            marks.RemoveAt(index);
        else
            marks[index] = mark;
    }

    private void ClearStudyMarks_Click(object? sender, RoutedEventArgs e)
    {
        _studyMarkDraft?.Clear();
        _studyMarkStart = null;
        AnalysisPage.StudyMarksStatus.Text = Translate("MarksCleared");
        PaintStudy();
    }

    private void CancelStudyMarks_Click(object? sender, RoutedEventArgs e) => CancelStudyMarks();

    private void CancelStudyMarks()
    {
        ResetStudyMarks();
        PaintStudy();
    }

    private void ResetStudyMarks()
    {
        _studyMarkDraft = null;
        _studyMarkStart = null;
        AnalysisPage.StudyMarksStatus.Text = null;
    }

    private async void ApplyStudyMarks_Click(object? sender, RoutedEventArgs e)
    {
        if (_savingStudy || _studyMarkDraft is not { } marks || _study is not { } study || study.Current != _studyMarkNode)
            return;

        AnalysisNode node = study.Current;
        study.SetCurrentMoveBoardMarks(marks);
        ResetStudyMarks();

        if (_savedStudy is not { } entry)
        {
            AnalysisPage.StudyMarksStatus.Text = Translate("MarksAppliedUnsaved");
            PaintStudy();
            return;
        }

        AnalysisPage.StudyMarksStatus.Text = Translate("SavingMarks");
        PaintStudy();
        bool saved = await SaveCurrentStudyAsync(entry);
        if (_studyOpen && _study == study && study.Current == node)
        {
            AnalysisPage.StudyMarksStatus.Text = saved ? Translate("MarksSaved") : Translate("MarksSaveRetry");
            PaintStudy();
        }
    }

    private static string DescribeStudyMarks(string square, IReadOnlyList<AnalysisBoardMark> marks)
    {
        if (marks.Count == 0)
            return "";

        List<string> descriptions = [];
        foreach (AnalysisBoardMark mark in marks)
        {
            string color = Translate(mark.Color.ToString()).ToLower(System.Globalization.CultureInfo.CurrentUICulture);
            if (mark.Start == square)
                descriptions.Add(mark.End is null ? Translate("StudySquareHighlight", color) : Translate("StudySquareArrowTo", color, mark.End));
            else if (mark.End == square)
                descriptions.Add(Translate("StudySquareArrowFrom", color, mark.Start));
        }

        return descriptions.Count == 0 ? "" : $", {string.Join(", ", descriptions)}";
    }

    #endregion
}
