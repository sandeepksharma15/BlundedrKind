using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Interactivity;
using BlunderKind.Application;
using BlunderKind.Training;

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
        if (StudyMateLimit.ItemsSource is not null)
            return;

        List<MateLimit> options = [new(ForcedMateSearch.MaximumMoves, "Shortest forced mate")];
        options.AddRange(Enumerable.Range(1, ForcedMateSearch.MaximumMoves)
            .Select(moves => new MateLimit(moves, $"Mate within {moves} {(moves == 1 ? "move" : "moves")}")));
        StudyMateLimit.ItemsSource = options;
        StudyMateLimit.SelectedIndex = 0;
    }

    private void RefreshMateSearch(AnalysisNode? node)
    {
        StudyMatePanel.IsVisible = node is not null;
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
        StudyMateSearchButton.Content = "Find mate";
        StudyMateStatus.Text = null;
    }

    private async void StudyMateSearch_Click(object? sender, RoutedEventArgs e)
    {
        if (_mateSearch is not null)
        {
            ClearMateSearch();
            StudyMateStatus.Text = "Search cancelled.";
            return;
        }

        if (_matePosition is not { } position || _study is not { } study
            || StudyMateLimit.SelectedItem is not MateLimit limit)
            return;

        using CancellationTokenSource search = new();
        _mateSearch = search;
        StudyMateSearchButton.Content = "Cancel search";
        StudyMateStatus.Text = "Checking legal replies…";
        try
        {
            MateSearchResult result = await Model.FindForcedMateAsync(position.Position.Fen, limit.Moves, search.Token);
            if (_mateSearch != search || study.Current != position)
                return;

            int moves = (result.Line.Count + 1) / 2;
            StudyMateStatus.Text = result.Status switch
            {
                MateSearchStatus.Found => $"Mate in {moves}: {string.Join(' ', study.PreviewLine(result.Line).Select(node => node.Notation))}",
                MateSearchStatus.NoMateWithinLimit => $"No forced mate within {limit.Moves} {(limit.Moves == 1 ? "move" : "moves")}.",
                _ => "Search limit reached before a result was proven."
            };
        }
        catch (OperationCanceledException) when (search.IsCancellationRequested)
        {
        }
        catch (FormatException error)
        {
            if (_mateSearch == search)
                StudyMateStatus.Text = error.Message;
        }
        catch (Exception error)
        {
            Debug.WriteLine(error);
            if (_mateSearch == search)
                StudyMateStatus.Text = "The mate search could not finish.";
        }
        finally
        {
            if (_mateSearch == search)
            {
                _mateSearch = null;
                StudyMateSearchButton.Content = "Find mate";
            }
        }
    }
}
