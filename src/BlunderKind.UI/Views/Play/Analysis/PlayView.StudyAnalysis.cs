using System.Diagnostics;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using BlunderKind.Application;
using BlunderKind.Domain;
using static BlunderKind.UI.UiText;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    #region Fields

    private sealed record StudyEngineLine(int Rank, IReadOnlyList<AnalysisNode> Positions);

    private AnalysisNode? _analyzedStudyNode;
    private CancellationTokenSource? _studySearch;
    private Task _studySearchJob = Task.CompletedTask;
    private string? _studyScore;
    private StudyEngineLine? _studyLine;
    private int _studyLinePly;

    #endregion

    #region Methods

    private void RefreshStudyAnalysis(AnalysisStudy study)
    {
        AnalysisPage.StudyEnginePanel.IsVisible = _studyDraft is null;
        if (!AnalysisPage.StudyEnginePanel.IsVisible)
        {
            CancelStudyAnalysis();
            return;
        }

        AnalysisNode node = study.Current;
        if (_analyzedStudyNode == node)
        {
            if (_studyScore is not null)
                ShowStudyScore();

            return;
        }

        CancelStudyAnalysis();
        _analyzedStudyNode = node;
        AnalysisPage.StudyEngineLines.Children.Clear();

        int count = Math.Min(3, study.LegalMoves.Count);
        if (count == 0)
        {
            AnalysisPage.StudyEvaluation.Text = study.IsInCheck
                ? Translate(node.Position.SideToMove == ChessColor.White ? "BlackWinsByCheckmate" : "WhiteWinsByCheckmate")
                : Translate("DrawByStalemate");
            return;
        }

        if (Model.StudyAnalysis is not { } analyze)
        {
            AnalysisPage.StudyEvaluation.Text = Translate("StockfishStudyUnavailable");
            return;
        }

        AnalysisPage.StudyEvaluation.Text = Translate("AnalyzingPosition");
        CancellationTokenSource search = new();
        _studySearch = search;
        _studySearchJob = AnalyzeStudyAsync(study, node, analyze, count, search, _studySearchJob);
    }

    private void CancelStudyAnalysis()
    {
        _analyzedStudyNode = null;
        _studyScore = null;
        _studySearch?.Cancel();
        _studySearch = null;
    }

    private async Task AnalyzeStudyAsync(AnalysisStudy study, AnalysisNode node, AnalyzeChessPosition analyze, int count,
        CancellationTokenSource search, Task previous)
    {
        try
        {
            await Task.Delay(220, search.Token);
            await previous;
            search.Token.ThrowIfCancellationRequested();
            search.CancelAfter(TimeSpan.FromSeconds(18));
            ComputerMoveCandidates result = await analyze(node.Position, 12, count, search.Token);
            if (_studySearch != search)
                return;

            search.Token.ThrowIfCancellationRequested();
            bool whiteToMove = node.Position.SideToMove == ChessColor.White;
            string? bestEvaluation = null;
            List<(StudyEngineLine Line, string Evaluation, string Moves)> lines = [];
            foreach (ComputerMoveCandidate candidate in result.Candidates)
            {
                IReadOnlyList<AnalysisNode> positions = study.PreviewLine(candidate.Continuation ?? [candidate.Move]);
                if (positions.Count == 0)
                    continue;

                string evaluation = FormatEvaluation(candidate, whiteToMove);
                bestEvaluation ??= evaluation;
                if (candidate.Move == result.BestMove)
                    bestEvaluation = evaluation;

                lines.Add((new(lines.Count + 1, positions), evaluation, string.Join(' ', positions.Select(position => position.Notation))));
            }

            _studyScore = bestEvaluation;
            ShowStudyScore();
            foreach ((StudyEngineLine line, string evaluation, string moves) in lines)
                AddStudyEngineLine(line, evaluation, moves);
        }
        catch (OperationCanceledException) when (search.IsCancellationRequested)
        {
            if (_studySearch == search)
                AnalysisPage.StudyEvaluation.Text = Translate("StockfishStudyTimeout");
        }
        catch (Exception error)
        {
            Debug.WriteLine(error);
            if (_studySearch == search)
                AnalysisPage.StudyEvaluation.Text = Translate("StockfishStudyFailed");
        }
        finally
        {
            if (_studySearch == search)
                _studySearch = null;
            search.Dispose();
        }
    }

    private void ShowStudyScore()
    {
        string label = Translate(_studyLine is null ? "PositionEvaluation" : "StudyPositionEvaluation");
        AnalysisPage.StudyEvaluation.Text = _studyScore is null ? Translate("StockfishNoLines") : $"{label} · {_studyScore}";
    }

    private void AddStudyEngineLine(StudyEngineLine line, string evaluation, string moves)
    {
        string title = Translate("EngineLineEvaluation", line.Rank, evaluation);
        TextBlock heading = new() { Text = title, TextWrapping = TextWrapping.Wrap, FontWeight = FontWeight.SemiBold };
        TextBlock notation = new() { Text = moves, TextWrapping = TextWrapping.Wrap, Foreground = _parchment };
        StackPanel content = new() { Spacing = 3, Children = { heading, notation } };
        Button button = new() { Tag = line, Classes = { "tool" }, Content = content };
        AutomationProperties.SetAutomationId(button, $"study-engine-line-{line.Rank}");
        AutomationProperties.SetName(button, $"{title} · {moves}");
        button.Click += StudyEngineLine_Click;
        AnalysisPage.StudyEngineLines.Children.Add(button);
    }

    private void StudyEngineLine_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: StudyEngineLine line })
            return;

        _studyLine = line;
        _studyLinePly = 0;
        ClearStudySelection();
        PaintStudy();
        AnalysisPage.StudyBoardFrame.BringIntoView();
    }

    private void StudyReturnFromLine_Click(object? sender, RoutedEventArgs e)
    {
        _studyLine = null;
        PaintStudy();
    }

    #endregion
}
