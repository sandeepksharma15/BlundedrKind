using Avalonia.Interactivity;
using BlunderKind.Application;
using static BlunderKind.UI.UiText;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    #region Fields

    private static readonly string[] _studyMoveSymbols = ["", "!", "?", "!!", "??", "!?", "?!"];
    private AnalysisNode? _annotationNode;

    #endregion

    #region Methods

    private static string AnnotatedMove(AnalysisNode node) => $"{node.Notation}{_studyMoveSymbols[node.MoveMark]}";

    private void RefreshStudyAnnotation(AnalysisNode? node)
    {
        StudyAnnotationPanel.IsVisible = node is not null;
        if (_annotationNode != node)
        {
            _annotationNode = node;
            StudyMoveNote.Text = node?.Note;
            StudyMoveMark.SelectedIndex = node?.MoveMark ?? 0;
            StudyAnnotationStatus.Text = null;
        }

        if (node is not null)
            StudyAnnotationTitle.Text = Translate("AnnotateMove", AnnotatedMove(node));
    }

    private async void ApplyStudyAnnotation_Click(object? sender, RoutedEventArgs e)
    {
        if (_savingStudy || _study is not { } study || _annotationNode != study.Current || StudyMoveMark.SelectedIndex < 0)
            return;

        AnalysisNode node = study.Current;
        study.AnnotateCurrentMove(StudyMoveNote.Text, (byte)StudyMoveMark.SelectedIndex);
        StudyMoveNote.Text = node.Note;
        PaintStudy();
        if (_savedStudy is not { } entry)
        {
            StudyAnnotationStatus.Text = Translate("AnnotationAppliedUnsaved");
            return;
        }

        StudyAnnotationStatus.Text = Translate("SavingAnnotation");
        bool saved = await SaveCurrentStudyAsync(entry);
        if (_studyOpen && _study == study && _annotationNode == node)
            StudyAnnotationStatus.Text = saved ? Translate("AnnotationSaved") : Translate("AnnotationSaveRetry");
    }

    #endregion
}
