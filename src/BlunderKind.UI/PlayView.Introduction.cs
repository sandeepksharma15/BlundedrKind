using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using BlunderKind.Application;
using BlunderKind.Domain;
using BlunderKind.Training;
using static BlunderKind.UI.UiText;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    #region Fields

    private enum IntroductionStep
    {
        Welcome,
        Practice,
        Opponent,
        Assessment
    }

    private static readonly string[] _experienceChoices = [Translate("NewToChess"), Translate("KnowChessRules"), Translate("PlayChessRegularly")];
    private IntroductionStep _introductionStep;
    private bool _practiceSelected;
    private bool _practiceComplete;

    #endregion

    #region Methods

    private void RefreshIntroduction()
    {
        bool visible = Model.IsIntroductionOpen && !Model.IsStarting;
        bool opened = visible && !IntroductionPage.IsVisible;
        IntroductionPage.IsVisible = visible;
        if (!visible)
            return;

        if (opened)
        {
            _introductionStep = IntroductionStep.Welcome;
            _practiceSelected = _practiceComplete = false;
            _assessment = null;
            IntroductionExperience.ItemsSource = _experienceChoices;
            IntroductionExperience.SelectedIndex = 0;
            IntroductionPage.Offset = default;
            Dispatcher.UIThread.Post(() =>
            {
                if (IntroductionPage.IsVisible)
                    IntroductionNext.Focus();
            });
        }

        bool welcome = _introductionStep == IntroductionStep.Welcome;
        bool practice = _introductionStep == IntroductionStep.Practice;
        bool opponent = _introductionStep == IntroductionStep.Opponent;
        bool assessing = _introductionStep == IntroductionStep.Assessment;
        bool hasResult = _assessment?.IsComplete == true;
        IntroductionWizard.IsVisible = welcome;
        IntroductionPractice.IsVisible = practice;
        IntroductionRecommendation.IsVisible = opponent && Model.CanPlayComputer;
        IntroductionBack.IsVisible = !welcome;
        IntroductionBack.Content = assessing ? Translate("SkipAssessment") : Translate("Back");
        IntroductionSkip.IsVisible = !assessing;
        IntroductionSkip.IsEnabled = IntroductionBack.IsEnabled = !Model.IsDismissingIntroduction;
        IntroductionNext.IsEnabled = !Model.IsDismissingIntroduction && (!assessing || _assessment?.Answer is not null);
        IntroductionNext.Content = opponent ? Translate("SetUpGame") : assessing && _assessment?.Number == SkillAssessment.Total
            ? Translate("SeeRecommendation") : Translate("Next");
        AssessmentPanel.IsVisible = assessing;
        AssessmentSummary.IsVisible = opponent && hasResult;
        IntroductionExperience.IsVisible = IntroductionExperienceLabel.IsVisible = !hasResult;
        StartAssessment.IsVisible = opponent && !hasResult;

        (IntroductionTitle.Text, IntroductionDescription.Text) = _introductionStep switch
        {
            IntroductionStep.Welcome => (Translate("WelcomeToBlunderKind"),
                Translate("IntroductionWelcome")),
            IntroductionStep.Practice => (Translate("TryYourFirstMove"),
                Translate("IntroductionPawnLesson")),
            IntroductionStep.Assessment => (Translate("PracticePositionCounter", _assessment!.Number, SkillAssessment.Total),
                Translate("PuzzleSideAndGoal", SideName(ChessColor.White), LessonText.Translate(_assessment.Prompt))),
            _ when hasResult => (Translate("AssessmentResult"), Translate("AssessmentResultHelp")),
            _ => (Translate("ChooseFirstGame"), Model.CanPlayComputer
                ? Translate("IntroductionStockfishHelp")
                : Model.Engines.Count > 0 ? Translate("IntroductionLocalEngineHelp")
                : Translate("IntroductionEngineSettingsHelp"))
        };

        if (practice)
            RefreshPawnPractice();
        if (opponent)
        {
            if (_assessment is { IsComplete: true } result)
                AssessmentSummary.Text = Translate("AssessmentScore", result.CorrectCount, SkillAssessment.Total);

            RefreshRecommendedOpponent();
        }
    }

    private void RefreshPawnPractice()
    {
        if (_boardTheme is { } theme)
        {
            PracticeE2.Background = PracticeE4.Background = TileBrush(theme.Light);
            PracticeE3.Background = TileBrush(theme.Dark);
        }

        PracticeStartPiece.Source = _practiceComplete ? null : PieceImage('P');
        PracticeDestinationPiece.Source = _practiceComplete ? PieceImage('P') : null;
        PracticeE2.IsEnabled = !_practiceComplete;
        PracticeE4.IsEnabled = _practiceSelected && !_practiceComplete;
        PracticeSelection.IsVisible = _practiceSelected && !_practiceComplete;
        PracticeHint.Text = _practiceComplete ? Translate("IntroductionPawnMoved")
            : _practiceSelected ? Translate("IntroductionSelectE4")
            : Translate("IntroductionSelectE2");
    }

    private StockfishOpponent RecommendedOpponent => _assessment is { IsComplete: true } result
        ? result.Recommendation : StockfishOpponent.Find(IntroductionExperience.SelectedIndex switch
        {
            1 => "pippin-thimble",
            2 => "calder-slate",
            _ => "mira-moss"
        })!;

    private void RefreshRecommendedOpponent()
    {
        StockfishOpponent opponent = RecommendedOpponent;
        RecommendedName.Text = opponent.Name;
        RecommendedDifficulty.Text = LessonText.DescribeOpponent(opponent);
        RecommendedPortrait.Source = Artwork($"Opponents/{opponent.Id}.jpg");
    }

    private void IntroductionExperience_Changed(object? sender, SelectionChangedEventArgs e)
        => RefreshRecommendedOpponent();

    private void PracticeE2_Click(object? sender, RoutedEventArgs e)
    {
        _practiceSelected = true;
        RefreshPawnPractice();
        PracticeE4.Focus();
    }

    private void PracticeE4_Click(object? sender, RoutedEventArgs e)
    {
        _practiceComplete = true;
        RefreshPawnPractice();
        IntroductionNext.Focus();
    }

    private void ReplayIntroduction_Click(object? sender, RoutedEventArgs e)
    {
        if (_savingAppearance)
            return;

        _checkingEngines?.Cancel();
        _downloadingStockfish?.Cancel();
        Model.OpenIntroduction();
    }

    private async void IntroductionNext_Click(object? sender, RoutedEventArgs e)
    {
        if (_introductionStep == IntroductionStep.Assessment)
        {
            AdvanceAssessment();
            return;
        }

        if (_introductionStep == IntroductionStep.Opponent)
        {
            await CloseIntroductionAsync(setUpGame: true);
            return;
        }

        _introductionStep++;
        RefreshIntroduction();
        IntroductionPage.Offset = default;
    }

    private void IntroductionBack_Click(object? sender, RoutedEventArgs e)
    {
        if (_introductionStep == IntroductionStep.Assessment)
        {
            SkipAssessment();
            return;
        }

        if (_introductionStep == IntroductionStep.Welcome)
            return;

        _introductionStep--;
        RefreshIntroduction();
        IntroductionPage.Offset = default;
        if (!IntroductionBack.IsVisible)
            IntroductionNext.Focus();
    }

    private async void IntroductionSkip_Click(object? sender, RoutedEventArgs e)
        => await CloseIntroductionAsync(setUpGame: false);

    private async Task CloseIntroductionAsync(bool setUpGame)
    {
        if (!await Model.DismissIntroductionAsync())
            return;

        if (HomeDestinationPage.IsVisible)
            CloseHomeDestinationButton.Focus();
        else
            (Model.IsHome ? HomeNewGameButton : NewGameButton).Focus();
        if (!setUpGame)
            return;

        Model.RequestNewGame();
        ModePicker.SelectedIndex = (int)(Model.CanPlayComputer ? GameModeChoice.Stockfish
            : Model.Engines.Count > 0 ? GameModeChoice.LocalEngine : GameModeChoice.Local);
        if (Model.CanPlayComputer)
            OpponentPicker.SelectedItem = RecommendedOpponent;
    }

    #endregion
}
