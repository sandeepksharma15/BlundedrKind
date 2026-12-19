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
        ReviewPracticeStatus.Text = Translate("SelectPieceAndDestination");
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
        ReviewBetterMove.Text = Translate("ReviewBetterMove", _reviewMistakes[_reviewIndex].BetterNotation);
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
            ChessMove[] moves = [.. practice.LegalMoves.Where(move => move.Uci.StartsWith(coordinates, StringComparison.Ordinal))];
            if (moves.Length == 1)
            {
                SubmitReviewMove(practice, moves[0]);
                return;
            }

            if (moves.Length > 1)
            {
                _practicePromotions = moves;
                ReviewPracticeStatus.Text = Translate("ChoosePromotionPiece");
                RefreshReviewPractice();
                ReviewPromotionChoices.Children[0].Focus();
                return;
            }
        }

        _practiceSource = _practiceSource != target && practice.LegalMoves.Any(move => move.Uci.StartsWith(target, StringComparison.Ordinal))
            ? target : null;
        ReviewPracticeStatus.Text = _practiceSource is null ? Translate("ChoosePieceThatCanMove") : Translate("ChooseDestination", target);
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
            ? Translate("PracticeMatchedStockfish", practice.AttemptNotation!)
            : move.Uci == mistake.Played ? Translate("PracticeRepeatedMistake", practice.AttemptNotation!)
            : Translate("PracticeAnotherMove", practice.AttemptNotation!);
        RefreshReviewPractice();
        ReviewRevealButton.Focus();
    }

    private void RefreshReviewPractice()
    {
        bool practicing = _mistakePractice is not null;
        ReviewBackButton.Content = _savedPracticeItem is not null ? Translate("BackToSavedPractice") : practicing ? Translate("BackToReview") : Translate("Back");
        ReviewTimelinePanel.IsVisible = _finishedReview is not null && !practicing;
        RefreshSavePracticeButton();
        ReviewReason.IsVisible = ReviewPlayedMove.IsVisible = ReviewCompareButtons.IsVisible = ReviewMistakeNavigation.IsVisible = !practicing;
        ReviewMistakeNavigation.IsVisible = !practicing && _reviewMistakes.Length > 1;
        ReviewPracticeStatus.IsVisible = practicing;
        ReviewPromotionChoices.IsVisible = _practicePromotions.Length > 0;
        ReviewBetterButton.IsVisible = ReviewBetterMove.IsVisible = _reviewRevealed && !practicing;
        ReviewRevealButton.IsVisible = !_reviewRevealed;
        ReviewPracticeButton.IsVisible = !practicing || _mistakePractice?.Attempt is not null;
        ReviewPracticeButton.Content = practicing ? Translate("RetryMistake") : Translate("PracticeMistake");
        PaintReviewBoard(_reviewMistakes[_reviewIndex]);
    }
}
