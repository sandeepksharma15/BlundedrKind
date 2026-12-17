using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    #region Methods

    private void ImportStudyText_Click(object? sender, RoutedEventArgs e)
        => ImportStudyText(StudyText.Text ?? "", StudyFormat.SelectedIndex == 1);

    private void ImportStudyText(string text, bool fen)
    {
        try
        {
            SetStudy(fen ? Model.OpenAnalysisFen(text) : Model.OpenAnalysisPgn(text));
            ClearStudySelection();
            StudyFormat.SelectedIndex = fen ? 1 : 0;
            StudyText.Text = text;
            StudyTransferStatus.Text = fen ? "FEN position opened." : "PGN study opened.";
            PaintStudy();
        }
        catch (FormatException error)
        {
            StudyTransferStatus.Text = error.Message;
        }
    }

    private void ExportStudyText_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            StudyText.Text = ExportStudy(StudyFormat.SelectedIndex == 1);
            StudyTransferStatus.Text = "Notation is ready to copy.";
        }
        catch (InvalidOperationException error)
        {
            StudyTransferStatus.Text = error.Message;
        }
    }

    private string ExportStudy(bool fen)
        => _study is { } study ? fen ? study.Current.Position.Fen : study.ToPgn() : "";

    private async void OpenStudyFile_Click(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this)?.StorageProvider is not { CanOpen: true } storage)
        {
            StudyTransferStatus.Text = "File browsing is unavailable. Paste notation to import it.";
            return;
        }

        try
        {
            IReadOnlyList<IStorageFile> files = await storage.OpenFilePickerAsync(new() { Title = "Open chess notation" });
            using IStorageFile? file = files.Count == 0 ? null : files[0];
            if (file is null)
                return;

            await using Stream stream = await file.OpenReadAsync();
            using StreamReader reader = new(stream);
            char[] buffer = new char[BlunderKind.Application.AnalysisStudy.MaximumPgnLength + 1];
            int length = await reader.ReadBlockAsync(buffer.AsMemory());
            if (length == buffer.Length)
            {
                StudyTransferStatus.Text = "Choose a notation file up to 512,000 characters.";
                return;
            }

            bool fen = Path.GetExtension(file.Name).ToLowerInvariant() switch
            {
                ".fen" => true,
                ".pgn" => false,
                _ => StudyFormat.SelectedIndex == 1
            };
            ImportStudyText(new string(buffer, 0, length), fen);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            Debug.WriteLine(error);
            StudyTransferStatus.Text = "The notation file could not be opened.";
        }
    }

    private async void SaveStudyFile_Click(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this)?.StorageProvider is not { CanSave: true } storage)
        {
            StudyTransferStatus.Text = "File saving is unavailable. Use Export to text to copy the notation.";
            return;
        }

        bool fen = StudyFormat.SelectedIndex == 1;
        string extension = fen ? "fen" : "pgn";
        FilePickerFileType format = new(fen ? "FEN position" : "PGN study")
        {
            Patterns = [$"*.{extension}"],
            MimeTypes = ["text/plain"]
        };
        try
        {
            string notation = ExportStudy(fen);
            using IStorageFile? file = await storage.SaveFilePickerAsync(new()
            {
                Title = "Save chess notation",
                SuggestedFileName = "blunderkind",
                DefaultExtension = extension,
                FileTypeChoices = [format]
            });
            if (file is null)
                return;

            await using (Stream stream = await file.OpenWriteAsync())
            await using (StreamWriter writer = new(stream))
                await writer.WriteAsync(notation);

            StudyTransferStatus.Text = $"Saved {file.Name}.";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            Debug.WriteLine(error);
            StudyTransferStatus.Text = "The notation file could not be saved. Use Export to text to copy it.";
        }
    }

    #endregion
}
