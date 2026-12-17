using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using BlunderKind.Application;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    private GameReview? _finishedReview;
    private readonly List<Button> _timelineMoves = [];
    private Button? _selectedTimelineMove;

    private void BuildReviewTimeline(GameReview review)
    {
        ReviewTimelineRows.Children.Clear();
        _timelineMoves.Clear();
        _selectedTimelineMove = null;
        ReviewTimelineScroll.Offset = default;
        Dictionary<int, ReviewMistake> mistakes = review.Mistakes.ToDictionary(mistake => mistake.Ply);
        for (int index = 0; index < review.Moves.Length; index += 2)
        {
            Grid row = new() { ColumnDefinitions = new ColumnDefinitions("34,*,*"), ColumnSpacing = 4 };
            row.Children.Add(new TextBlock
            {
                Text = $"{index / 2 + 1}.",
                Foreground = Parchment,
                VerticalAlignment = VerticalAlignment.Center
            });
            for (int offset = 0; offset < 2 && index + offset < review.Moves.Length; offset++)
            {
                int ply = index + offset + 1;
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
                string side = offset == 0 ? "White" : "Black";
                AutomationProperties.SetName(move, mistake is null ? $"{side} {notation}" : $"{side} {notation}, {mistake.Reason}");
                AutomationProperties.SetAutomationId(move, $"review-ply-{ply}");
                if (mistake is not null)
                {
                    move.Classes.Add("review-mistake");
                    ToolTip.SetTip(move, mistake.Reason);
                }

                move.Click += TimelineMove_Click;
                Grid.SetColumn(move, offset + 1);
                row.Children.Add(move);
                _timelineMoves.Add(move);
            }

            ReviewTimelineRows.Children.Add(row);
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

        for (int index = 0; index < _reviewMistakes.Count; index++)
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
        ReviewBackButton.Content = "Back";
        ReviewCount.Text = $"Move {(ply + 1) / 2} · {review.Positions[ply - 1].SideToMove}";
        ReviewReason.IsVisible = ReviewPlayedMove.IsVisible = ReviewBetterMove.IsVisible = false;
        ReviewCompareButtons.IsVisible = ReviewMistakeNavigation.IsVisible = ReviewPracticeStatus.IsVisible = false;
        ReviewPromotionChoices.IsVisible = ReviewPracticeButton.IsVisible = ReviewRevealButton.IsVisible = false;
        ReviewTimelinePanel.IsVisible = true;
        RefreshSavePracticeButton();
        PaintReviewPosition(review.Positions[ply], review.Moves[ply - 1], $"After {review.Notation[ply - 1]} in the game");
    }

    private void SelectTimelinePly(int ply)
    {
        _selectedTimelineMove?.Classes.Set("primary", false);
        _selectedTimelineMove = _finishedReview is not null ? _timelineMoves[ply - 1] : null;
        _selectedTimelineMove?.Classes.Set("primary", true);
    }
}
