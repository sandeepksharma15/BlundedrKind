using System.Diagnostics;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using BlunderKind.Application;
using BlunderKind.Domain;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    #region Fields

    private CancellationTokenSource? _loadingStudyLibrary;
    private AnalysisStudyEntry? _savedStudy;
    private bool _savingStudy;

    #endregion

    #region Methods

    private void SetStudy(AnalysisStudy study, AnalysisStudyEntry? entry = null)
    {
        _study = study;
        _studyProfile = Model.Profile?.Id;
        _savedStudy = entry;
        StudyName.Text = entry?.Name;
        StudyCollection.SelectedIndex = entry?.RepertoireSide switch
        {
            ChessColor.White => 1,
            ChessColor.Black => 2,
            _ => 0
        };
        StudySaveStatus.Text = null;
        StudyText.Text = null;
        StudyTransferStatus.Text = null;
        ShowKeptLineStatus(null);
    }

    private void NewStudy_Click(object? sender, RoutedEventArgs e)
    {
        SetStudy(Model.OpenAnalysisFen());
        OpenStudy();
    }

    private void NewRepertoireStudy_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string side })
            return;

        SetStudy(Model.OpenAnalysisFen());
        StudyCollection.SelectedIndex = side == "White" ? 1 : 2;
        StudyOpeningExplorer.IsExpanded = true;
        OpenStudy();
    }

    private async Task LoadStudyLibraryAsync()
    {
        if (Model.Profile is not { } profile)
            return;

        _loadingStudyLibrary?.Cancel();
        using CancellationTokenSource loading = new();
        _loadingStudyLibrary = loading;
        StudyLibraryEntries.Children.Clear();
        WhiteRepertoireEntries.Children.Clear();
        BlackRepertoireEntries.Children.Clear();
        StudyLibraryStatus.Text = "Loading studies…";
        try
        {
            IReadOnlyList<AnalysisStudyEntry> entries = await Model.ReadAnalysisLibraryAsync(profile.Id, loading.Token);
            if (loading.IsCancellationRequested || Model.Profile?.Id != profile.Id)
                return;

            StudyLibraryStatus.Text = entries.All(entry => entry.RepertoireSide is not null) ? "Saved studies appear here." : null;
            for (int index = 0; index < entries.Count; index++)
            {
                AnalysisStudyEntry entry = entries[index];
                Button button = new() { Content = new TextBlock { Text = entry.Name, TextWrapping = Avalonia.Media.TextWrapping.Wrap },
                    Tag = entry, Classes = { "tool" } };
                AutomationProperties.SetAutomationId(button, $"study-library-entry-{index + 1}");
                AutomationProperties.SetName(button, entry.Name);
                button.Click += OpenSavedStudy_Click;
                StackPanel collection = entry.RepertoireSide switch
                {
                    ChessColor.White => WhiteRepertoireEntries,
                    ChessColor.Black => BlackRepertoireEntries,
                    _ => StudyLibraryEntries
                };
                collection.Children.Add(button);
            }
        }
        catch (OperationCanceledException) when (loading.IsCancellationRequested)
        {
        }
        catch (Exception error)
        {
            Debug.WriteLine(error);
            if (!loading.IsCancellationRequested)
                StudyLibraryStatus.Text = "The analysis library could not be loaded.";
        }
        finally
        {
            if (_loadingStudyLibrary == loading)
                _loadingStudyLibrary = null;
        }
    }

    private async void OpenSavedStudy_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: AnalysisStudyEntry entry } || Model.Profile is not { } profile)
            return;

        try
        {
            string? pgn = await Model.ReadAnalysisStudyAsync(profile.Id, entry.Id);
            if (_homeDestination != "Analyze" || _studyOpen || Model.Profile?.Id != profile.Id)
                return;

            if (pgn is null)
            {
                StudyLibraryStatus.Text = "This study is unavailable.";
                return;
            }

            SetStudy(Model.OpenAnalysisPgn(pgn), entry);
            OpenStudy();
        }
        catch (Exception error)
        {
            Debug.WriteLine(error);
            if (_homeDestination == "Analyze" && !_studyOpen && Model.Profile?.Id == profile.Id)
                StudyLibraryStatus.Text = "This study could not be opened.";
        }
    }

    private async void SaveStudy_Click(object? sender, RoutedEventArgs e)
    {
        string name = (StudyName.Text ?? "").Trim();
        if (name.Length == 0 || name.Any(char.IsControl))
        {
            StudySaveStatus.Text = "Enter a study name with 1 to 80 characters.";
            return;
        }

        ChessColor? side = StudyCollection.SelectedIndex switch
        {
            1 => ChessColor.White,
            2 => ChessColor.Black,
            _ => null
        };
        if (side is ChessColor color && _study is { } study && !study.HasOpeningLineFor(color))
        {
            StudySaveStatus.Text = study.Root.Position.Fen == AnalysisStudy.InitialFen
                ? $"Add at least one move for {color} before saving to that repertoire."
                : "Start from the standard chess position to save a repertoire line.";
            return;
        }

        AnalysisStudyEntry entry = new(_savedStudy?.Id ?? Guid.NewGuid(), name) { RepertoireSide = side };
        if (await SaveCurrentStudyAsync(entry))
            StudySaveStatus.Text = side is null ? "Study saved." : $"Saved to your {side} repertoire.";
    }

    private async void KeepStudyLine_Click(object? sender, RoutedEventArgs e)
    {
        if (_savingStudy || _studyLine is not { } line || _study is not { } study
            || !study.AddPreviewLine(line.Positions))
            return;

        _studyLine = null;
        PaintStudy();
        if (_savedStudy is not { } entry)
        {
            ShowKeptLineStatus("Line added. Save the study to keep it.");
            return;
        }

        ShowKeptLineStatus("Saving line…");
        bool saved = await SaveCurrentStudyAsync(entry);
        if (_study == study && _studyOpen)
            ShowKeptLineStatus(saved ? "Line added and saved." : "Line added. Use Save study to retry saving.");
    }

    private async Task<bool> SaveCurrentStudyAsync(AnalysisStudyEntry entry)
    {
        if (_savingStudy || _study is not { } study || _studyProfile is not { } profile)
            return false;

        _savingStudy = true;
        SaveStudyButton.IsEnabled = KeepStudyLineButton.IsEnabled = ApplyStudyAnnotationButton.IsEnabled = false;
        StudySaveStatus.Text = null;
        try
        {
            await Model.SaveAnalysisStudyAsync(profile, entry, study.ToPgn());
            if (_study != study)
                return false;

            _savedStudy = entry;
            return true;
        }
        catch (Exception error)
        {
            Debug.WriteLine(error);
            if (_study == study)
                StudySaveStatus.Text = "The study could not be saved.";
            return false;
        }
        finally
        {
            _savingStudy = false;
            SaveStudyButton.IsEnabled = KeepStudyLineButton.IsEnabled = ApplyStudyAnnotationButton.IsEnabled = true;
        }
    }

    private void ShowKeptLineStatus(string? message)
    {
        StudyKeepStatus.Text = message;
        StudyKeepStatus.IsVisible = message is not null;
    }

    #endregion
}
