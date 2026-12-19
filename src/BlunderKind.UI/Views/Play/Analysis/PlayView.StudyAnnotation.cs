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
        AnalysisPage.StudyAnnotationPanel.IsVisible = node is not null;
        if (_annotationNode != node)
        {
            _annotationNode = node;
            AnalysisPage.StudyMoveNote.Text = node?.Note;
            AnalysisPage.StudyMoveMark.SelectedIndex = node?.MoveMark ?? 0;
            AnalysisPage.StudyAnnotationStatus.Text = null;
        }

        if (node is not null)
            AnalysisPage.StudyAnnotationTitle.Text = Translate("AnnotateMove", AnnotatedMove(node));
    }

    private async void ApplyStudyAnnotation_Click(object? sender, RoutedEventArgs e)
    {
        if (_savingStudy || _study is not { } study || _annotationNode != study.Current || AnalysisPage.StudyMoveMark.SelectedIndex < 0)
            return;

        AnalysisNode node = study.Current;
        study.AnnotateCurrentMove(AnalysisPage.StudyMoveNote.Text, (byte)AnalysisPage.StudyMoveMark.SelectedIndex);
        AnalysisPage.StudyMoveNote.Text = node.Note;
        PaintStudy();
        if (_savedStudy is not { } entry)
        {
            AnalysisPage.StudyAnnotationStatus.Text = Translate("AnnotationAppliedUnsaved");
            return;
        }

        AnalysisPage.StudyAnnotationStatus.Text = Translate("SavingAnnotation");
        bool saved = await SaveCurrentStudyAsync(entry);
        if (_studyOpen && _study == study && _annotationNode == node)
            AnalysisPage.StudyAnnotationStatus.Text = saved ? Translate("AnnotationSaved") : Translate("AnnotationSaveRetry");
    }

    #endregion
}
