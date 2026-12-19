using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using BlunderKind.Application;
using BlunderKind.Domain;
using static BlunderKind.UI.UiText;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    private GameReview? _finishedReview;
    private readonly List<Button> _timelineMoves = [];
    private Button? _selectedTimelineMove;

    private void BuildReviewTimeline(GameReview review)
    {
        ReviewPage.ReviewTimelineRows.Children.Clear();
        _timelineMoves.Clear();
        _selectedTimelineMove = null;
        ReviewPage.ReviewTimelineScroll.Offset = default;
        Dictionary<int, ReviewMistake> mistakes = review.Mistakes.ToDictionary(mistake => mistake.Ply);
        ChessPosition start = review.Positions[0];
        int firstColumn = start.SideToMove == ChessColor.Black ? 1 : 0;
        for (int index = 0; index < review.Moves.Length;)
        {
            Grid row = new() { ColumnDefinitions = [with("34,*,*")], ColumnSpacing = 4 };
            row.Children.Add(new TextBlock
            {
                Text = $"{start.FullmoveNumber + ((long)index + firstColumn) / 2}.",
                Foreground = _parchment,
                VerticalAlignment = VerticalAlignment.Center
            });
            int firstOffset = index == 0 ? firstColumn : 0;
            for (int offset = firstOffset; offset < 2 && index < review.Moves.Length; offset++)
            {
                int ply = ++index;
                string notation = review.Notation[ply - 1];
                mistakes.TryGetValue(ply, out ReviewMistake? mistake);
                Button move = new()
                {
                    Content = mistake is null ? notation : $"! {notation}",
                    Padding = new Thickness(7, 3),
                    MinHeight = 33,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                    Tag = ply
                };
                move.Classes.Add("tool");
                string side = ColorName(offset == 0 ? ChessColor.White : ChessColor.Black);
                AutomationProperties.SetName(move, mistake is null ? $"{side} {notation}" : $"{side} {notation}, {LessonText.Translate(mistake.Reason)}");
                AutomationProperties.SetAutomationId(move, $"review-ply-{ply}");
                if (mistake is not null)
                {
                    move.Classes.Add("review-mistake");
                    ToolTip.SetTip(move, LessonText.Translate(mistake.Reason));
                }

                move.Click += TimelineMove_Click;
                Grid.SetColumn(move, offset + 1);
                row.Children.Add(move);
                _timelineMoves.Add(move);
            }

            ReviewPage.ReviewTimelineRows.Children.Add(row);
        }
    }

    private void TimelineMove_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: int ply })
            ShowTimelinePly(ply);
    }

    private void ShowTimelinePly(int ply)
    {
        if (_finishedReview is not { } review || ply <= 0 || ply > review.Moves.Length)
            return;

        for (int index = 0; index < _reviewMistakes.Length; index++)
        {
            if (_reviewMistakes[index].Ply == ply)
            {
                ShowMistake(index);
                return;
            }
        }

        ResetReviewPractice();
        _reviewIndex = -1;
        SelectTimelinePly(ply);
        ReviewPage.ReviewBackButton.Content = Translate("Back");
        ChessPosition before = review.Positions[ply - 1];
        ReviewPage.ReviewCount.Text = Translate("ReviewMoveAndSide", before.FullmoveNumber, ColorName(before.SideToMove));
        ReviewPage.ReviewReason.IsVisible = ReviewPage.ReviewPlayedMove.IsVisible = ReviewPage.ReviewBetterMove.IsVisible = false;
        ReviewPage.ReviewCompareButtons.IsVisible = ReviewPage.ReviewMistakeNavigation.IsVisible = ReviewPage.ReviewPracticeStatus.IsVisible = false;
        ReviewPage.ReviewPromotionChoices.IsVisible = ReviewPage.ReviewPracticeButton.IsVisible = ReviewPage.ReviewRevealButton.IsVisible = false;
        ReviewPage.ReviewTimelinePanel.IsVisible = true;
        RefreshSavePracticeButton();
        PaintReviewPosition(review.Positions[ply], review.Moves[ply - 1], Translate("ReviewAfterPlayedMove", review.Notation[ply - 1]));
    }

    private void SelectTimelinePly(int ply)
    {
        _selectedTimelineMove?.Classes.Set("primary", false);
        _selectedTimelineMove = _finishedReview is not null ? _timelineMoves[ply - 1] : null;
        _selectedTimelineMove?.Classes.Set("primary", true);
    }
}
