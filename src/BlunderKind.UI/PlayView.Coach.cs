using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using BlunderKind.Application;
using BlunderKind.Domain;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    private IReadOnlyList<ComputerMoveCandidate>? _shownPracticeLines;

    private void RefreshMatchCommands()
    {
        bool practice = Model.IsPractice;
        CoachModeText.Text = practice ? "Practice" : Model.Settings.EngineMatch is null ? "Unassisted" : "Engine match";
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
            ? "Get a nudge on your turn."
            : "Coaching is off for this match.");

        TakeBackButton.IsVisible = practice && Model.Settings.TimeControl == ChessTimeControl.Untimed;
        TakeBackButton.IsEnabled = Model.CanTakeBack;
        SwapSidesButton.IsVisible = TakeBackButton.IsVisible && Model.Settings.ComputerOpponent;
        SwapSidesButton.IsEnabled = Model.CanSwapSides;
        ResignButton.IsVisible = Model.CanResign;
        OfferDrawButton.IsVisible = Model.CanResign;
        OfferDrawButton.IsEnabled = Model.CanOfferDraw;
        ClaimDrawButton.IsVisible = Model.CanClaimDraw;
    }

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
            : Model.IsAnalyzingPractice ? "Evaluating the position…" : "Evaluation unavailable";
        if (ReferenceEquals(_shownPracticeLines, lines))
            return;

        _shownPracticeLines = lines;
        PracticeVariations.Children.Clear();
        for (int index = 0; index < lines.Count; index++)
        {
            ComputerMoveCandidate candidate = lines[index];
            string continuation = Model.DescribePracticeLine(candidate);
            TextBlock line = new()
            {
                Text = $"{index + 1}. {FormatEvaluation(candidate)}  ·  {continuation}",
                TextWrapping = TextWrapping.Wrap,
                FontSize = 13
            };
            AutomationProperties.SetAutomationId(line, $"practice-line-{index + 1}");
            PracticeVariations.Children.Add(line);
        }
    }

    private string FormatEvaluation(ComputerMoveCandidate candidate)
    {
        bool favorsMover = (candidate.MateIn ?? candidate.Centipawns) >= 0;
        ChessColor favored = Model.IsWhiteTurn == favorsMover ? ChessColor.White : ChessColor.Black;
        return candidate.MateIn is int mate ? $"{favored} mate in {Math.Abs(mate)}"
            : candidate.Centipawns == 0 ? "Even · 0.00"
            : $"{favored} +{Math.Abs(candidate.Centipawns) / 100.0:0.00}";
    }

    private void TakeBack_Click(object? sender, RoutedEventArgs e) => Model.TakeBack();

    private void SwapSides_Click(object? sender, RoutedEventArgs e) => Model.SwapSides();

    private void OfferDraw_Click(object? sender, RoutedEventArgs e) => Model.RequestMatchDecision(MatchDecision.Draw);

    private void Resign_Click(object? sender, RoutedEventArgs e) => Model.RequestMatchDecision(MatchDecision.Resign);

    private void ConfirmMatchDecision_Click(object? sender, RoutedEventArgs e) => Model.ConfirmMatchDecision();
}
