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
    private IReadOnlyList<ComputerMoveCandidate>? _shownPracticeLines;

    private void RefreshMatchCommands()
    {
        bool practice = Model.IsPractice;
        CoachModeText.Text = practice ? Translate("Practice") : Model.Settings.EngineMatch is null ? Translate("Unassisted") : Translate("EngineMatch");
        CoachOptions.IsVisible = practice;
        LegalMarkersButton.IsChecked = Model.ShowLegalMarkers;
        BlunderAlertsButton.IsChecked = Model.BlunderAlertsEnabled;
        BlunderAlertsButton.IsEnabled = Model.CanUseBlunderAlerts;
        PracticeAnalysisToggle.IsChecked = Model.PracticeAnalysisEnabled;
        PracticeAnalysisToggle.IsEnabled = Model.CanAnalyzePractice;
        RefreshPracticeLines();
        BlunderAlertText.Text = Model.BlunderAlert;
        BlunderAlertPanel.IsVisible = Model.BlunderAlert is not null;
        QuickHintButton.IsEnabled = Model.CanAskCoach;
        AdviceButton.IsEnabled = Model.CanAskAdvice;
        CoachStatus.Text = Model.CoachMessage ?? (practice
            ? Translate("CoachPrompt")
            : Translate("CoachingDisabled"));

        TakeBackButton.IsVisible = practice && Model.Settings.TimeControl == ChessTimeControl.Untimed;
        TakeBackButton.IsEnabled = Model.CanTakeBack;
        SwapSidesButton.IsVisible = TakeBackButton.IsVisible && Model.Settings.ComputerOpponent;
        SwapSidesButton.IsEnabled = Model.CanSwapSides;
        ChooseComputerMoveButton.IsVisible = practice && Model.Settings.ComputerOpponent && !Model.IsFinished;
        ChooseComputerMoveButton.IsEnabled = Model.CanRequestComputerMove;
        ChooseComputerMoveButton.Content = Model.IsComputerMoveRequested ? Translate("LetComputerChoose") : Translate("ChooseComputerMove");
        ResignButton.IsVisible = Model.CanResign;
        OfferDrawButton.IsVisible = Model.CanResign;
        OfferDrawButton.IsEnabled = Model.CanOfferDraw;
        ClaimDrawButton.IsVisible = Model.CanClaimDraw;
        AssessDestinationsButton.IsVisible = Model.HasAssistedAnalysis && !Model.IsFinished;
        AssessDestinationsButton.IsEnabled = Model.CanAssessDestinations;
        DestinationFeedbackText.Text = Model.DestinationStatus;
        DestinationFeedbackText.IsVisible = Model.DestinationStatus is not null;
    }

    private void ChooseComputerMove_Click(object? sender, RoutedEventArgs e) => Model.ToggleComputerMoveRequest();

    private async void QuickHint_Click(object? sender, RoutedEventArgs e) => await Model.AskCoachAsync(showMove: false);

    private async void Advice_Click(object? sender, RoutedEventArgs e) => await Model.AskCoachAsync(showMove: true);

    private void LegalMarkers_Click(object? sender, RoutedEventArgs e) => Model.SetLegalMarkers(LegalMarkersButton.IsChecked == true);

    private void BlunderAlerts_Click(object? sender, RoutedEventArgs e) => Model.SetBlunderAlerts(BlunderAlertsButton.IsChecked == true);

    private void PracticeAnalysis_Click(object? sender, RoutedEventArgs e)
        => Model.SetPracticeAnalysis(PracticeAnalysisToggle.IsChecked == true);

    private void RefreshPracticeLines()
    {
        PracticeAnalysisPanel.IsVisible = Model.PracticeAnalysisEnabled && !Model.IsFinished;
        IReadOnlyList<ComputerMoveCandidate> lines = Model.PracticeLines;
        PracticeEvaluation.Text = lines.Count > 0 ? FormatEvaluation(lines[0])
            : Model.IsAnalyzingPractice ? Translate("EvaluatingPosition") : Translate("EvaluationUnavailable");
        if (!PracticeAnalysisPanel.IsVisible)
            _selectedVariation = 0;

        if (ReferenceEquals(_shownPracticeLines, lines))
        {
            PaintVariationBoards();
            return;
        }

        _shownPracticeLines = lines;
        PracticeVariations.Children.Clear();
        ClearVariationBoards();
        for (int index = 0; index < lines.Count; index++)
        {
            ComputerMoveCandidate candidate = lines[index];
            IReadOnlyList<(ChessMove Move, string Notation)> moves = Model.ReadPracticeLine(candidate);
            string evaluation = FormatEvaluation(candidate);
            string continuation = string.Join(' ', moves.Select(move => move.Notation));
            if (index < 2 && moves.Count > 0)
                AddVariationBoard(index, evaluation, moves);
            TextBlock line = new()
            {
                Text = $"{index + 1}. {evaluation}  ·  {continuation}",
                TextWrapping = TextWrapping.Wrap,
                FontSize = 13
            };
            AutomationProperties.SetAutomationId(line, $"practice-line-{index + 1}");
            PracticeVariations.Children.Add(line);
        }

        LayoutVariationBoards();
        PaintVariationBoards();
    }

    private string FormatEvaluation(ComputerMoveCandidate candidate)
        => FormatEvaluation(candidate, Model.IsWhiteTurn);

    private static string FormatEvaluation(ComputerMoveCandidate candidate, bool whiteToMove)
    {
        bool favorsMover = (candidate.MateIn ?? candidate.Centipawns) >= 0;
        ChessColor favored = whiteToMove == favorsMover ? ChessColor.White : ChessColor.Black;
        return candidate.MateIn is int mate ? Translate("EngineScoreMate", SideName(favored), Math.Abs(mate))
            : candidate.Centipawns == 0 ? Translate("EngineScoreEven", 0.0)
            : Translate("EngineScoreAdvantage", ColorName(favored), Math.Abs(candidate.Centipawns) / 100.0);
    }

    private async void AssessDestinations_Click(object? sender, RoutedEventArgs e) => await Model.AssessDestinationsAsync();

    private void TakeBack_Click(object? sender, RoutedEventArgs e) => Model.TakeBack();

    private void SwapSides_Click(object? sender, RoutedEventArgs e) => Model.SwapSides();

    private void OfferDraw_Click(object? sender, RoutedEventArgs e) => Model.RequestMatchDecision(MatchDecision.Draw);

    private void Resign_Click(object? sender, RoutedEventArgs e) => Model.RequestMatchDecision(MatchDecision.Resign);

    private void ConfirmMatchDecision_Click(object? sender, RoutedEventArgs e) => Model.ConfirmMatchDecision();
}
