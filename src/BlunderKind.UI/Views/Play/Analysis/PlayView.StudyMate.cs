using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Interactivity;
using BlunderKind.Application;
using BlunderKind.Training;
using static BlunderKind.UI.UiText;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    private sealed record MateLimit(int Moves, string Label)
    {
        public override string ToString() => Label;
    }

    private AnalysisNode? _matePosition;
    private CancellationTokenSource? _mateSearch;

    private void InitializeMateSearch()
    {
        if (AnalysisPage.StudyMateLimit.ItemsSource is not null)
            return;

        List<MateLimit> options = [new(ForcedMateSearch.MaximumMoves, Translate("ShortestForcedMate"))];
        options.AddRange(Enumerable.Range(1, ForcedMateSearch.MaximumMoves)
            .Select(moves => new MateLimit(moves, moves == 1 ? Translate("MateWithinOneMove") : Translate("MateWithinMoves", moves))));
        AnalysisPage.StudyMateLimit.ItemsSource = options;
        AnalysisPage.StudyMateLimit.SelectedIndex = 0;
    }

    private void RefreshMateSearch(AnalysisNode? node)
    {
        AnalysisPage.StudyMatePanel.IsVisible = node is not null;
        if (_matePosition == node)
            return;

        ClearMateSearch();
        _matePosition = node;
    }

    private void StudyMateLimit_Changed(object? sender, SelectionChangedEventArgs e)
    {
        if (_studyOpen)
            ClearMateSearch();
    }

    private void ClearMateSearch()
    {
        CancellationTokenSource? search = _mateSearch;
        _mateSearch = null;
        search?.Cancel();
        AnalysisPage.StudyMateSearchButton.Content = Translate("FindMate");
        AnalysisPage.StudyMateStatus.Text = null;
    }

    private async void StudyMateSearch_Click(object? sender, RoutedEventArgs e)
    {
        if (_mateSearch is not null)
        {
            ClearMateSearch();
            AnalysisPage.StudyMateStatus.Text = Translate("SearchCancelled");
            return;
        }

        if (_matePosition is not { } position || _study is not { } study
            || AnalysisPage.StudyMateLimit.SelectedItem is not MateLimit limit)
            return;

        using CancellationTokenSource search = new();
        _mateSearch = search;
        AnalysisPage.StudyMateSearchButton.Content = Translate("CancelSearch");
        AnalysisPage.StudyMateStatus.Text = Translate("CheckingLegalReplies");
        try
        {
            MateSearchResult result = await Model.FindForcedMateAsync(position.Position.Fen, limit.Moves, search.Token);
            if (_mateSearch != search || study.Current != position)
                return;

            int moves = (result.Line.Count + 1) / 2;
            AnalysisPage.StudyMateStatus.Text = result.Status switch
            {
                MateSearchStatus.Found => Translate("ProvenMate", moves,
                    string.Join(' ', study.PreviewLine(result.Line).Select(node => node.Notation))),
                MateSearchStatus.NoMateWithinLimit => limit.Moves == 1
                    ? Translate("NoForcedMateInOne") : Translate("NoForcedMateWithinMoves", limit.Moves),
                _ => Translate("MateSearchBudgetReached")
            };
        }
        catch (OperationCanceledException) when (search.IsCancellationRequested)
        {
        }
        catch (FormatException error)
        {
            if (_mateSearch == search)
                AnalysisPage.StudyMateStatus.Text = LessonText.Translate(error.Message);
        }
        catch (Exception error)
        {
            Debug.WriteLine(error);
            if (_mateSearch == search)
                AnalysisPage.StudyMateStatus.Text = Translate("MateSearchFailed");
        }
        finally
        {
            if (_mateSearch == search)
            {
                _mateSearch = null;
                AnalysisPage.StudyMateSearchButton.Content = Translate("FindMate");
            }
        }
    }
}
