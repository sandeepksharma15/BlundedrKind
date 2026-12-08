using Avalonia.Interactivity;
using BlunderKind.Application;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    private void RefreshMatchCommands()
    {
        bool practice = Model.IsPractice;
        CoachModeText.Text = practice ? "Practice" : Model.Settings.EngineMatch is null ? "Unassisted" : "Engine match";
        CoachOptions.IsVisible = practice;
        LegalMarkersButton.Content = Model.ShowLegalMarkers ? "Legal moves: On" : "Legal moves: Off";
        BlunderAlertsButton.Content = Model.CanUseBlunderAlerts
            ? (Model.BlunderAlertsEnabled ? "Blunder alerts: On" : "Blunder alerts: Off")
            : "Blunder alerts need Stockfish";
        BlunderAlertsButton.IsEnabled = Model.CanUseBlunderAlerts;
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
        OfferDrawButton.IsVisible = Model.CanOfferDraw;
        ClaimDrawButton.IsVisible = Model.CanClaimDraw;
    }

    private async void QuickHint_Click(object? sender, RoutedEventArgs e) => await Model.AskCoachAsync(showMove: false);

    private async void Advice_Click(object? sender, RoutedEventArgs e) => await Model.AskCoachAsync(showMove: true);

    private void LegalMarkers_Click(object? sender, RoutedEventArgs e) => Model.SetLegalMarkers(!Model.ShowLegalMarkers);

    private void BlunderAlerts_Click(object? sender, RoutedEventArgs e) => Model.SetBlunderAlerts(!Model.BlunderAlertsEnabled);

    private void TakeBack_Click(object? sender, RoutedEventArgs e) => Model.TakeBack();

    private void SwapSides_Click(object? sender, RoutedEventArgs e) => Model.SwapSides();

    private void OfferDraw_Click(object? sender, RoutedEventArgs e) => Model.RequestMatchDecision(MatchDecision.Draw);

    private void Resign_Click(object? sender, RoutedEventArgs e) => Model.RequestMatchDecision(MatchDecision.Resign);

    private void ConfirmMatchDecision_Click(object? sender, RoutedEventArgs e) => Model.ConfirmMatchDecision();
}
