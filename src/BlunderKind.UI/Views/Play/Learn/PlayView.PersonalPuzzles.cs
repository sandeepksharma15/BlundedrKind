using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using BlunderKind.Application;
using BlunderKind.Training;
using static BlunderKind.UI.UiText;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    private CancellationTokenSource? _loadingPersonalPuzzles;
    private PersonalPuzzleReview[]? _personalPuzzleSession;
    private Guid _personalPuzzleProfile;
    private int _lastPersonalPuzzle = -1;

    private async void PersonalPuzzles_Click(object? sender, RoutedEventArgs e)
    {
        if (_loadingPersonalPuzzles is not null || Model.Profile is not { } profile)
            return;

        using CancellationTokenSource loading = new();
        _loadingPersonalPuzzles = loading;
        HomeDestinationPage.PersonalPuzzlesButton.IsEnabled = false;
        ShowPersonalPuzzleStatus(Translate("PersonalPuzzlesLoading"));
        try
        {
            IReadOnlyList<PersonalPuzzleReview> all = await Model.ReadPersonalPuzzlesAsync(profile.Id, loading.Token);
            if (loading.IsCancellationRequested || Model.Profile?.Id != profile.Id
                || _homeDestination != "Learn" || _lessonSession is not null)
                return;

            DateTimeOffset now = DateTimeOffset.UtcNow;
            PersonalPuzzleReview[] due = [.. all.TakeWhile(item => item.Schedule.DueAt <= now)];
            if (due.Length == 0)
            {
                ShowPersonalPuzzleStatus(all.Count == 0 ? Translate("PersonalPuzzlesEmpty")
                    : Translate("PersonalPuzzleNextReview", all[0].Schedule.DueAt.ToLocalTime()));
                return;
            }

            _personalPuzzleProfile = profile.Id;
            _personalPuzzleSession = due;
            _lastPersonalPuzzle = -1;
            ShowPersonalPuzzleStatus(null);
            ChessLesson lesson = new(Translate("PersonalPuzzles"), Translate("PersonalPuzzleFindMove"),
                [.. due.Select(item => new LessonPuzzle(Translate("PersonalPuzzleFindMove"),
                    Translate("PersonalPuzzleLineFinished"), item.Puzzle.Position.Fen, item.Puzzle.Solution, EndsInMate: false))]);
            OpenLessonTrack(Translate("PersonalPuzzles"), [lesson], HomeDestinationPage.PersonalPuzzlesButton);
        }
        catch (OperationCanceledException) when (loading.IsCancellationRequested)
        {
        }
        catch (Exception error)
        {
            Debug.WriteLine(error);
            if (!loading.IsCancellationRequested && Model.Profile?.Id == profile.Id)
                ShowPersonalPuzzleStatus(Translate("PersonalPuzzlesLoadFailed"));
        }
        finally
        {
            if (_loadingPersonalPuzzles == loading)
            {
                _loadingPersonalPuzzles = null;
                HomeDestinationPage.PersonalPuzzlesButton.IsEnabled = true;
            }
        }
    }

    private void CancelPersonalPuzzleLoad()
    {
        _loadingPersonalPuzzles?.Cancel();
        _loadingPersonalPuzzles = null;
        HomeDestinationPage.PersonalPuzzlesButton.IsEnabled = true;
        ShowPersonalPuzzleStatus(null);
    }

    private void ShowPersonalPuzzleStatus(string? message)
    {
        HomeDestinationPage.PersonalPuzzleStatus.Text = message;
        HomeDestinationPage.PersonalPuzzleStatus.IsVisible = message is not null;
        if (message is not null)
            Dispatcher.UIThread.Post(() => HomeDestinationPage.PersonalPuzzleStatus.BringIntoView(), DispatcherPriority.Background);
    }

    private async Task GradePersonalPuzzleAsync(ChessLessonSession session, bool recalled)
    {
        if (_personalPuzzleSession is not { } cards || _lastPersonalPuzzle == session.Index || (recalled && !session.Answered))
            return;

        int index = session.Index;
        _lastPersonalPuzzle = index;
        PersonalPuzzleReview previous = cards[index];
        PersonalPuzzleSchedule schedule = PersonalPuzzleTraining.Schedule(previous.Schedule, recalled, DateTimeOffset.UtcNow);
        string status;
        try
        {
            bool saved = await Model.SavePersonalPuzzleAsync(_personalPuzzleProfile, previous, schedule);
            status = saved ? Translate("PersonalPuzzleNextReview", schedule.DueAt.ToLocalTime())
                : Translate("PersonalPuzzleAlreadyScheduled");
        }
        catch (Exception error)
        {
            Debug.WriteLine(error);
            status = Translate("PersonalPuzzleSaveFailed");
        }

        if (_lessonSession == session && session.Index == index)
            LessonPage.RepertoireReviewStatus.Text = status;
    }
}
