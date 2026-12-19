using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Interactivity;
using BlunderKind.Application;
using BlunderKind.Training;
using static BlunderKind.UI.UiText;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    private sealed record HomeLessonTrack(string Key, string Title, IReadOnlyList<ChessLesson> Lessons, Button ReturnButton);
    private sealed record HomeLessonSuggestion(HomeLessonTrack Track, ChessLesson Lesson, int Done, int Exercise);

    private static readonly string[] _homeLessonTracks =
        ["FirstChessLessons", "RulesChessLessons", "BeginningStrategy", "TacticalDrills", "MatingVisualization", "PawnEndgames", "PuzzlePacks"];

    private readonly List<LessonProgress> _currentLessonProgress = [];
    private string? _trackedLessonKey;
    private Guid? _lessonProgressProfile;
    private HomeLessonSuggestion? _homeLessonSuggestion;

    private HomeLessonTrack? GetHomeLessonTrack(string key)
    {
        if (key.StartsWith("TacticalDrills.", StringComparison.Ordinal)
            && Enum.TryParse(key.AsSpan("TacticalDrills.".Length), out TacticalPiece piece) && Enum.IsDefined(piece))
        {
            return new(key, Translate("TacticalDrills"), TacticalChessDrills.ForPiece(piece), HomeDestinationPage.TacticalDrillsButton);
        }

        return key switch
        {
            "FirstChessLessons" => new(key, Translate(key), FirstChessLessons.All, HomeDestinationPage.FirstChessLessonsButton),
            "RulesChessLessons" => new(key, Translate(key), RulesChessLessons.All, HomeDestinationPage.RulesChessLessonsButton),
            "BeginningStrategy" => new(key, Translate(key), BeginningStrategyLessons.All, HomeDestinationPage.BeginningStrategyButton),
            "TacticalDrills" => new(key, Translate(key), TacticalChessDrills.ForPiece(), HomeDestinationPage.TacticalDrillsButton),
            "MatingVisualization" => new(key, Translate(key), MatingVisualizationLessons.All, HomeDestinationPage.MatingVisualizationButton),
            "PawnEndgames" => new(key, Translate(key), PawnEndgameLessons.All, HomeDestinationPage.PawnEndgamesButton),
            "PuzzlePacks" => new(key, Translate(key), LicensedPuzzlePacks.All, HomeDestinationPage.PuzzlePacksButton),
            _ => null
        };
    }

    private string? TrackKey(Button button)
    {
        if (button == HomeDestinationPage.TacticalDrillsButton
            && LessonPage.TacticalPiecePicker.SelectedItem is TacticalPieceOption { Piece: { } piece })
        {
            return $"TacticalDrills.{piece}";
        }

        return _homeLessonTracks.FirstOrDefault(key => GetHomeLessonTrack(key)?.ReturnButton == button);
    }

    private void LoadHomeLessonProgress(Guid profileId, IReadOnlyList<LessonProgress> progress)
    {
        _lessonProgressProfile = profileId;
        _currentLessonProgress.Clear();
        _currentLessonProgress.AddRange(progress);
    }

    private LessonProgress? ReadLessonProgress(string track, string lesson) =>
        _lessonProgressProfile == Model.Profile?.Id
            ? _currentLessonProgress.Find(item => item.Track == track && item.Lesson == lesson) : null;

    private async Task RememberLessonProgressAsync(ChessLessonSession session, bool answered)
    {
        if (Model.Profile is not { } profile || _trackedLessonKey is not { } key)
            return;

        if (_lessonProgressProfile != profile.Id)
            LoadHomeLessonProgress(profile.Id, []);

        LessonProgress? previous = ReadLessonProgress(key, session.Lesson.Title);
        int next = Math.Max(previous?.NextExercise ?? 0, session.Index + (answered ? 1 : 0));
        bool complete = previous?.Completed == true || answered && session.IsLastExercise;
        LessonProgress progress = new(key, session.Lesson.Title, next, complete);
        _currentLessonProgress.RemoveAll(item => item.Track == key && item.Lesson == session.Lesson.Title);
        _currentLessonProgress.Insert(0, progress);
        try
        {
            await Model.SaveHomeLessonProgressAsync(profile.Id, progress);
        }
        catch (Exception error)
        {
            Debug.WriteLine(error);
            if (Model.Profile?.Id == profile.Id && _lessonSession == session)
                LessonPage.LessonFeedback.Text = Translate("HomeLessonSaveFailed");
        }
    }

    private void PaintHomeLesson()
    {
        _homeLessonSuggestion = null;
        if (_homeActivity is not null)
        {
            IEnumerable<string> keys = _currentLessonProgress.Select(item => item.Track).Concat(_homeLessonTracks).Distinct();
            foreach (string key in keys)
            {
                if (GetHomeLessonTrack(key) is not { } track)
                    continue;

                LessonProgress? last = _currentLessonProgress.Find(item => item.Track == key);
                ChessLesson? next = last is { Completed: false }
                    ? track.Lessons.FirstOrDefault(lesson => lesson.Title == last.Lesson) : null;
                next ??= track.Lessons.FirstOrDefault(lesson => ReadLessonProgress(key, lesson.Title)?.Completed != true);
                if (next is null)
                    continue;

                int done = track.Lessons.Count(lesson => ReadLessonProgress(key, lesson.Title)?.Completed == true);
                int exercise = Math.Clamp(ReadLessonProgress(key, next.Title)?.NextExercise ?? 0, 0, next.Exercises.Count - 1);
                _homeLessonSuggestion = new(track, next, done, exercise);
                break;
            }
        }

        HomeLessonSuggestion? suggestion = _homeLessonSuggestion;
        HomePage.HomeLessonTitle.Text = suggestion is null ? Translate("HomeChooseLesson") : LessonText.Translate(suggestion.Lesson.Title);
        HomePage.HomeLessonDetail.Text = suggestion is null ? null
            : Translate("HomeLessonTrackProgress", suggestion.Track.Title, suggestion.Done, suggestion.Track.Lessons.Count);
        HomePage.HomeLessonProgressBar.IsVisible = suggestion is not null;
        HomePage.HomeLessonProgressBar.Value = suggestion is null ? 0 : 100.0 * suggestion.Done / suggestion.Track.Lessons.Count;
        HomePage.HomeLessonButton.Content = Translate(suggestion is { Exercise: > 0 } ? "HomeResumeLesson" : "HomeStartLesson");
        HomePage.HomeLessonButton.IsVisible = suggestion is not null;
    }

    private void HomeLesson_Click(object? sender, RoutedEventArgs e)
    {
        if (_homeLessonSuggestion is not { } next)
            return;

        if (next.Track.ReturnButton == HomeDestinationPage.TacticalDrillsButton)
        {
            LessonPage.TacticalPiecePicker.ItemsSource = _tacticalPieces;
            LessonPage.TacticalPiecePicker.SelectedItem = next.Track.Key == "TacticalDrills"
                ? _tacticalPieces[0] : _tacticalPieces.First(option => $"TacticalDrills.{option.Piece}" == next.Track.Key);
        }

        OpenLessonTrack(next.Track.Title, next.Track.Lessons, next.Track.ReturnButton, next.Lesson);
    }
}
