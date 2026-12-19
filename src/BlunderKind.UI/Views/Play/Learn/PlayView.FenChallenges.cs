using System.Diagnostics;
using Avalonia.Interactivity;
using BlunderKind.Training;
using static BlunderKind.UI.UiText;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    private CancellationTokenSource? _fenChallengeImport;

    private void FenChallenges_Click(object? sender, RoutedEventArgs e)
    {
        LessonPage.FenChallengeInput.Text = null;
        LessonPage.FenChallengeStatus.Text = null;
        OpenLessonTrack(Translate("FenChallenges"), FenMateChallenge.Examples, HomeDestinationPage.FenChallengesButton);
    }

    private void ShowFenExamples_Click(object? sender, RoutedEventArgs e)
    {
        CancelFenChallengeImport();
        LessonPage.FenChallengeStatus.Text = null;
        SelectLessonList(FenMateChallenge.Examples);
    }

    private async void LoadFenChallenge_Click(object? sender, RoutedEventArgs e)
    {
        if (_lessonReturnButton != HomeDestinationPage.FenChallengesButton || _fenChallengeImport is not null)
            return;

        using CancellationTokenSource import = new();
        _fenChallengeImport = import;
        LessonPage.FenChallengeInput.IsEnabled = LessonPage.LoadFenChallengeButton.IsEnabled = false;
        LessonPage.FenChallengeStatus.Text = Translate("CheckingPosition");

        try
        {
            ChessLesson lesson = await Model.ImportFenChallengeAsync(LessonPage.FenChallengeInput.Text?.Trim() ?? "", import.Token);
            if (_fenChallengeImport != import)
                return;

            SelectLessonList([lesson]);
            LessonPage.FenChallengeStatus.Text = null;
            _lessonSquares[0].Button.Focus();
        }
        catch (OperationCanceledException) when (import.IsCancellationRequested)
        {
        }
        catch (FormatException error)
        {
            if (_fenChallengeImport == import)
                LessonPage.FenChallengeStatus.Text = LessonText.Translate(error.Message);
        }
        catch (Exception error)
        {
            Debug.WriteLine(error);
            if (_fenChallengeImport == import)
                LessonPage.FenChallengeStatus.Text = Translate("CouldNotVerifyChallenge");
        }
        finally
        {
            if (_fenChallengeImport == import)
            {
                _fenChallengeImport = null;
                LessonPage.FenChallengeInput.IsEnabled = LessonPage.LoadFenChallengeButton.IsEnabled = true;
            }
        }
    }

    private void CancelFenChallengeImport()
    {
        CancellationTokenSource? import = _fenChallengeImport;
        _fenChallengeImport = null;
        import?.Cancel();
        LessonPage.FenChallengeInput.IsEnabled = LessonPage.LoadFenChallengeButton.IsEnabled = true;
    }
}
