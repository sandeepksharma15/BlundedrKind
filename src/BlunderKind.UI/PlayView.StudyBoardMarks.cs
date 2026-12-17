using Avalonia.Controls;
using Avalonia.Interactivity;
using BlunderKind.Application;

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
            StudyMarksStatus.Text = null;
        }

        bool marking = _studyMarkDraft is not null;
        OpenStudyMarksButton.IsVisible = available && !marking;
        StudyMarksTools.IsVisible = marking;
        StudyMarksStatus.IsVisible = available && !string.IsNullOrEmpty(StudyMarksStatus.Text);
        StudyArrowTool.Classes.Set("primary", _studyArrowMode);
        StudyArrowTool.Classes.Set("tool", !_studyArrowMode);
        StudyHighlightTool.Classes.Set("primary", !_studyArrowMode);
        StudyHighlightTool.Classes.Set("tool", _studyArrowMode);
        StudyMarksOverlay.SetStudyMarks(marks);
    }

    private void OpenStudyMarks_Click(object? sender, RoutedEventArgs e)
    {
        if (_savingStudy || _study?.Current is not { Move: not null } node)
            return;

        _studyMarkDraft = [.. node.BoardMarks];
        _studyArrowMode = true;
        _studyMarkStart = null;
        ClearStudySelection();
        StudyMarksStatus.Text = "Select the arrow’s starting square.";
        PaintStudy();
    }

    private void StudyMarkTool_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string tool })
            return;

        _studyArrowMode = tool == "arrow";
        _studyMarkStart = null;
        StudyMarksStatus.Text = _studyArrowMode ? "Select the arrow’s starting square." : "Select a square to highlight it.";
        PaintStudy();
    }

    private void MarkStudySquare(string square)
    {
        if (_studyMarkDraft is not { } marks)
            return;

        StudyMarkColor color = (StudyMarkColor)Math.Max(0, StudyMarkColorChoice.SelectedIndex);
        if (!_studyArrowMode)
        {
            ToggleStudyMark(marks, new(color, square));
            StudyMarksStatus.Text = "Select a square to add or remove its highlight.";
            return;
        }

        if (_studyMarkStart is not { } start)
        {
            _studyMarkStart = square;
            StudyMarksStatus.Text = $"Select the arrow’s destination from {square}.";
            return;
        }

        if (start != square)
            ToggleStudyMark(marks, new(color, start, square));

        _studyMarkStart = null;
        StudyMarksStatus.Text = "Select another starting square, or apply the marks.";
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
        StudyMarksStatus.Text = "Marks cleared. Apply to keep the change.";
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
        StudyMarksStatus.Text = null;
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
            StudyMarksStatus.Text = "Marks applied. Save the study to keep them.";
            PaintStudy();
            return;
        }

        StudyMarksStatus.Text = "Saving marks…";
        PaintStudy();
        bool saved = await SaveCurrentStudyAsync(entry);
        if (_studyOpen && _study == study && study.Current == node)
        {
            StudyMarksStatus.Text = saved ? "Marks saved." : "Marks applied. Use Save study to retry saving.";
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
            string color = mark.Color.ToString().ToLowerInvariant();
            if (mark.Start == square)
                descriptions.Add(mark.End is null ? $"{color} highlight" : $"{color} arrow to {mark.End}");
            else if (mark.End == square)
                descriptions.Add($"{color} arrow from {mark.Start}");
        }

        return descriptions.Count == 0 ? "" : $", {string.Join(", ", descriptions)}";
    }

    #endregion
}
