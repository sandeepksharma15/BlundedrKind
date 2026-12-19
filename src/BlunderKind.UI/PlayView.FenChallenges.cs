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
        FenChallengeInput.Text = null;
        FenChallengeStatus.Text = null;
        OpenLessonTrack(Translate("FenChallenges"), FenMateChallenge.Examples, FenChallengesButton);
    }

    private void ShowFenExamples_Click(object? sender, RoutedEventArgs e)
    {
        CancelFenChallengeImport();
        FenChallengeStatus.Text = null;
        SelectLessonList(FenMateChallenge.Examples);
    }

    private async void LoadFenChallenge_Click(object? sender, RoutedEventArgs e)
    {
        if (_lessonReturnButton != FenChallengesButton || _fenChallengeImport is not null)
            return;

        using CancellationTokenSource import = new();
        _fenChallengeImport = import;
        FenChallengeInput.IsEnabled = LoadFenChallengeButton.IsEnabled = false;
        FenChallengeStatus.Text = Translate("CheckingPosition");

        try
        {
            ChessLesson lesson = await Model.ImportFenChallengeAsync(FenChallengeInput.Text?.Trim() ?? "", import.Token);
            if (_fenChallengeImport != import)
                return;

            SelectLessonList([lesson]);
            FenChallengeStatus.Text = null;
            _lessonSquares[0].Button.Focus();
        }
        catch (OperationCanceledException) when (import.IsCancellationRequested)
        {
        }
        catch (FormatException error)
        {
            if (_fenChallengeImport == import)
                FenChallengeStatus.Text = LessonText.Translate(error.Message);
        }
        catch (Exception error)
        {
            Debug.WriteLine(error);
            if (_fenChallengeImport == import)
                FenChallengeStatus.Text = Translate("CouldNotVerifyChallenge");
        }
        finally
        {
            if (_fenChallengeImport == import)
            {
                _fenChallengeImport = null;
                FenChallengeInput.IsEnabled = LoadFenChallengeButton.IsEnabled = true;
            }
        }
    }

    private void CancelFenChallengeImport()
    {
        CancellationTokenSource? import = _fenChallengeImport;
        _fenChallengeImport = null;
        import?.Cancel();
        FenChallengeInput.IsEnabled = LoadFenChallengeButton.IsEnabled = true;
    }
}
