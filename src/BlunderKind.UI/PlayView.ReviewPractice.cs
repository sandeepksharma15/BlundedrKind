using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using BlunderKind.Domain;
using BlunderKind.Application;
using BlunderKind.Training;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    private MistakePractice? _mistakePractice;
    private string? _practiceSource;
    private ChessMove[] _practicePromotions = [];
    private bool _reviewRevealed;

    private void ResetReviewPractice()
    {
        _mistakePractice = null;
        _practiceSource = null;
        _practicePromotions = [];
        _reviewRevealed = false;
    }

    private void StartReviewPractice_Click(object? sender, RoutedEventArgs e)
    {
        StartReviewPractice();
    }

    private void StartReviewPractice()
    {
        ResetReviewPractice();
        _reviewPosition = ReviewPosition.Before;
        _mistakePractice = Model.CreateMistakePractice(_reviewMistakes[_reviewIndex]);
        ReviewPracticeStatus.Text = "Choose a piece and its destination.";
        RefreshReviewPractice();

        if (Bounds.Width < 760)
            ReviewPage.Offset = default;

        // Wait for layout before moving keyboard focus onto the playable board.
        Dispatcher.UIThread.Post(() =>
        {
            if (_mistakePractice is { Attempt: null } && ReviewPage.IsVisible)
                _reviewSquares[0].Button.Focus();
        }, DispatcherPriority.Loaded);
    }

    private void RevealReviewMove_Click(object? sender, RoutedEventArgs e)
    {
        ResetReviewPractice();
        _reviewRevealed = true;
        _reviewPosition = ReviewPosition.Better;
        ReviewBetterMove.Text = $"Better {_reviewMistakes[_reviewIndex].BetterNotation}";
        RefreshReviewPractice();
        ReviewBetterButton.Focus();
    }

    private void ReviewSquare_Click(object? sender, RoutedEventArgs e)
    {
        if (_mistakePractice is not { Attempt: null } practice || _practicePromotions.Length > 0
            || sender is not Button { Tag: int index })
        {
            return;
        }

        string target = _reviewSquares[index].Name;
        if (_practiceSource is { } source)
        {
            string coordinates = source + target;
            ChessMove[] moves = practice.LegalMoves.Where(move => move.Uci.StartsWith(coordinates, StringComparison.Ordinal)).ToArray();
            if (moves.Length == 1)
            {
                SubmitReviewMove(practice, moves[0]);
                return;
            }

            if (moves.Length > 1)
            {
                _practicePromotions = moves;
                ReviewPracticeStatus.Text = "Choose a promotion piece.";
                RefreshReviewPractice();
                ReviewPromotionChoices.Children[0].Focus();
                return;
            }
        }

        _practiceSource = _practiceSource != target && practice.LegalMoves.Any(move => move.Uci.StartsWith(target, StringComparison.Ordinal))
            ? target : null;
        ReviewPracticeStatus.Text = _practiceSource is null ? "Choose a piece that can move." : $"Choose a destination for {target}.";
        PaintReviewBoard(_reviewMistakes[_reviewIndex]);
    }

    private void ReviewPromote_Click(object? sender, RoutedEventArgs e)
    {
        if (_mistakePractice is not { Attempt: null } practice || sender is not Button { Tag: string piece })
            return;

        foreach (ChessMove move in _practicePromotions)
        {
            if (move.Uci[^1] == piece[0])
            {
                SubmitReviewMove(practice, move);
                return;
            }
        }
    }

    private void SubmitReviewMove(MistakePractice practice, ChessMove move)
    {
        if (!practice.TrySubmit(move))
            return;

        _practiceSource = null;
        _practicePromotions = [];
        ReviewMistake mistake = _reviewMistakes[_reviewIndex];
        ReviewPracticeStatus.Text = practice.MatchesRecommendation
            ? $"You played {practice.AttemptNotation}. That matches Stockfish’s recommendation."
            : move.Uci == mistake.Played ? $"You played {practice.AttemptNotation} again. Try a different move or reveal."
            : $"You played {practice.AttemptNotation}. Try again or reveal Stockfish’s recommendation.";
        RefreshReviewPractice();
        ReviewRevealButton.Focus();
    }

    private void RefreshReviewPractice()
    {
        bool practicing = _mistakePractice is not null;
        ReviewBackButton.Content = _savedPracticeItem is not null ? "Back to saved practice" : practicing ? "Back to review" : "Back";
        ReviewTimelinePanel.IsVisible = _finishedReview is not null && !practicing;
        RefreshSavePracticeButton();
        ReviewReason.IsVisible = ReviewPlayedMove.IsVisible = ReviewCompareButtons.IsVisible = ReviewMistakeNavigation.IsVisible = !practicing;
        ReviewMistakeNavigation.IsVisible = !practicing && _reviewMistakes.Count > 1;
        ReviewPracticeStatus.IsVisible = practicing;
        ReviewPromotionChoices.IsVisible = _practicePromotions.Length > 0;
        ReviewBetterButton.IsVisible = ReviewBetterMove.IsVisible = _reviewRevealed && !practicing;
        ReviewRevealButton.IsVisible = !_reviewRevealed;
        ReviewPracticeButton.IsVisible = !practicing || _mistakePractice?.Attempt is not null;
        ReviewPracticeButton.Content = practicing ? "Try again" : "Practice this mistake";
        PaintReviewBoard(_reviewMistakes[_reviewIndex]);
    }

    private void NavigateReviewBoard(KeyEventArgs e)
    {
        if (_mistakePractice is not { Attempt: null } || _practicePromotions.Length > 0
            || TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is not Button { Tag: int index })
        {
            return;
        }

        int next = e.Key switch
        {
            Key.Left when index % 8 > 0 => index - 1,
            Key.Right when index % 8 < 7 => index + 1,
            Key.Up when index >= 8 => index - 8,
            Key.Down when index < 56 => index + 8,
            _ => index
        };
        if (next != index)
        {
            _reviewSquares[next].Button.Focus();
            e.Handled = true;
        }
    }
}
