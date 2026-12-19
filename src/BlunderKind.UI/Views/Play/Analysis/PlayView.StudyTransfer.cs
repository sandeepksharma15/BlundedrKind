using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using BlunderKind.Application;
using static BlunderKind.UI.UiText;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    #region Methods

    private void ImportStudyText_Click(object? sender, RoutedEventArgs e)
        => ImportStudyText(AnalysisPage.StudyText.Text ?? "", AnalysisPage.StudyFormat.SelectedIndex == 1);

    private void ImportStudyText(string text, bool fen)
    {
        try
        {
            SetStudy(fen ? Model.OpenAnalysisFen(text) : Model.OpenAnalysisPgn(text));
            ClearStudySelection();
            AnalysisPage.StudyFormat.SelectedIndex = fen ? 1 : 0;
            AnalysisPage.StudyText.Text = text;
            AnalysisPage.StudyTransferStatus.Text = fen ? Translate("FenPositionOpened") : Translate("PgnStudyOpened");
            PaintStudy();
        }
        catch (IllegalPgnMoveException error)
        {
            AnalysisPage.StudyTransferStatus.Text = Translate("IllegalPgnMove", error.Notation, error.MoveNumber);
        }
        catch (FormatException error)
        {
            AnalysisPage.StudyTransferStatus.Text = LessonText.Translate(error.Message);
        }
    }

    private void ExportStudyText_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            AnalysisPage.StudyText.Text = ExportStudy(AnalysisPage.StudyFormat.SelectedIndex == 1);
            AnalysisPage.StudyTransferStatus.Text = Translate("NotationReadyToCopy");
        }
        catch (InvalidOperationException error)
        {
            AnalysisPage.StudyTransferStatus.Text = LessonText.Translate(error.Message);
        }
    }

    private string ExportStudy(bool fen)
        => _study is { } study ? fen ? study.Current.Position.Fen : study.ToPgn() : "";

    private async void OpenStudyFile_Click(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this)?.StorageProvider is not { CanOpen: true } storage)
        {
            AnalysisPage.StudyTransferStatus.Text = Translate("NotationFileBrowsingUnavailable");
            return;
        }

        try
        {
            IReadOnlyList<IStorageFile> files = await storage.OpenFilePickerAsync(new() { Title = Translate("OpenChessNotation") });
            using IStorageFile? file = files.Count == 0 ? null : files[0];
            if (file is null)
                return;

            await using Stream stream = await file.OpenReadAsync();
            using StreamReader reader = new(stream);
            char[] buffer = new char[BlunderKind.Application.AnalysisStudy.MaximumPgnLength + 1];
            int length = await reader.ReadBlockAsync(buffer.AsMemory());
            if (length == buffer.Length)
            {
                AnalysisPage.StudyTransferStatus.Text = Translate("NotationFileTooLarge");
                return;
            }

            bool fen = Path.GetExtension(file.Name).ToLowerInvariant() switch
            {
                ".fen" => true,
                ".pgn" => false,
                _ => AnalysisPage.StudyFormat.SelectedIndex == 1
            };
            ImportStudyText(new string(buffer, 0, length), fen);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            Debug.WriteLine(error);
            AnalysisPage.StudyTransferStatus.Text = Translate("NotationFileOpenFailed");
        }
    }

    private async void SaveStudyFile_Click(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this)?.StorageProvider is not { CanSave: true } storage)
        {
            AnalysisPage.StudyTransferStatus.Text = Translate("NotationFileSavingUnavailable");
            return;
        }

        bool fen = AnalysisPage.StudyFormat.SelectedIndex == 1;
        string extension = fen ? "fen" : "pgn";
        FilePickerFileType format = new(fen ? Translate("FenPosition") : Translate("PgnStudy"))
        {
            Patterns = [$"*.{extension}"],
            MimeTypes = ["text/plain"]
        };
        try
        {
            string notation = ExportStudy(fen);
            using IStorageFile? file = await storage.SaveFilePickerAsync(new()
            {
                Title = Translate("SaveChessNotation"),
                SuggestedFileName = "blunderkind",
                DefaultExtension = extension,
                FileTypeChoices = [format]
            });
            if (file is null)
                return;

            await using (Stream stream = await file.OpenWriteAsync())
            await using (StreamWriter writer = new(stream))
                await writer.WriteAsync(notation);

            AnalysisPage.StudyTransferStatus.Text = Translate("NotationFileSaved", file.Name);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            Debug.WriteLine(error);
            AnalysisPage.StudyTransferStatus.Text = Translate("NotationFileSaveFailed");
        }
    }

    #endregion
}
