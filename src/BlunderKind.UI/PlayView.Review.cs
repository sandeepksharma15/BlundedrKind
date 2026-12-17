using System.Diagnostics;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using BlunderKind.Application;
using BlunderKind.Domain;
using BlunderKind.Intelligence;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    #region Fields

    private enum ReviewPosition
    {
        Before,
        Played,
        Better
    }

    private sealed record ReviewSquare(string Name, bool Light, Grid Cell, Border Highlight, Image Piece);

    private readonly List<ReviewSquare> _reviewSquares = [];
    private CancellationTokenSource? _loadingReviewLibrary;
    private ChessGameSave? _reviewGame;
    private IReadOnlyList<ReviewMistake> _reviewMistakes = [];
    private int _reviewIndex;
    private int _reviewRun;
    private ReviewPosition _reviewPosition;

    #endregion

    #region Methods

    private void SizeReview(double width)
    {
        bool wide = width >= 760;
        ReviewLayout.ColumnDefinitions = new ColumnDefinitions(wide ? "*,*" : "*");
        ReviewLayout.RowDefinitions = new RowDefinitions(wide ? "Auto" : "Auto,Auto");
        Grid.SetColumn(ReviewDetail, wide ? 1 : 0);
        Grid.SetRow(ReviewDetail, wide ? 0 : 1);
        double size = Math.Clamp(wide ? (width - 56) / 2 : width - 38, 0, 460);
        ReviewBoardFrame.Width = ReviewBoardFrame.Height = size;
    }

    private async Task LoadReviewLibraryAsync()
    {
        _loadingReviewLibrary?.Cancel();
        using CancellationTokenSource loading = new();
        _loadingReviewLibrary = loading;
        ReviewLibraryStatus.Text = "Loading completed games…";
        ReviewLibraryGames.Children.Clear();
        try
        {
            IReadOnlyList<ChessGameSave> games = await Model.ReadCompletedGamesAsync(loading.Token);
            if (loading.IsCancellationRequested)
                return;

            ReviewLibraryStatus.Text = games.Count == 0 ? "Completed games will appear here."
                : Model.HasReviewEngine ? null : "Stockfish is required to run a review. You can install it from Settings.";
            foreach (ChessGameSave game in games.Where(game => game.Moves.Length > 0))
            {
                Button review = new()
                {
                    Content = new TextBlock { Text = DescribeReviewGame(game), TextWrapping = TextWrapping.Wrap }
                };
                review.Classes.Add("home-action");
                AutomationProperties.SetAutomationId(review, $"review-game-{game.Id:N}");
                review.Click += async (_, _) => await OpenReviewAsync(game);
                ReviewLibraryGames.Children.Add(review);
            }

            if (games.Count > 0 && ReviewLibraryGames.Children.Count == 0)
                ReviewLibraryStatus.Text = "There are no completed games with moves to review.";
        }
        catch (OperationCanceledException) when (loading.IsCancellationRequested)
        {
        }
        catch (Exception error)
        {
            Debug.WriteLine(error);
            if (!loading.IsCancellationRequested)
                ReviewLibraryStatus.Text = "Completed games could not be loaded.";
        }
        finally
        {
            if (_loadingReviewLibrary == loading)
                _loadingReviewLibrary = null;
        }
    }

    private string DescribeReviewGame(ChessGameSave game)
        => $"{Model.DescribeGameMode(game.Settings)} · {PlayBoardViewModel.DescribeOutcome(game.Outcome)}\n{game.UpdatedAt.LocalDateTime:g}";

    private async void ReviewCompleted_Click(object? sender, RoutedEventArgs e)
    {
        if (Model.CurrentCompletedGame is { } game)
            await OpenReviewAsync(game);
    }

    private async Task OpenReviewAsync(ChessGameSave game)
    {
        _reviewGame = game;
        ReviewGameDetail.Text = DescribeReviewGame(game);
        ReviewPage.Offset = default;
        Refresh();
        ReviewBackButton.Focus();
        await RunReviewAsync(game);
    }

    private async void RetryReview_Click(object? sender, RoutedEventArgs e)
    {
        if (_reviewGame is { } game)
            await RunReviewAsync(game);
    }

    private async Task RunReviewAsync(ChessGameSave game)
    {
        int run = ++_reviewRun;
        _reviewMistakes = [];
        ReviewLayout.IsVisible = ReviewRetryButton.IsVisible = false;
        if (!Model.HasReviewEngine)
        {
            ReviewStatus.Text = "Install Stockfish from Settings to review this game.";
            return;
        }

        ReviewStatus.Text = "Stockfish is checking the game…";
        ReviewProgress.Value = 0;
        ReviewProgress.IsVisible = true;
        Progress<(int Done, int Total)> progress = new(value =>
        {
            if (_reviewRun == run && ReviewProgress.IsVisible)
            {
                ReviewProgress.Value = 100.0 * value.Done / value.Total;
                ReviewStatus.Text = $"Stockfish checked {value.Done} of {value.Total} positions.";
            }
        });

        try
        {
            IReadOnlyList<ReviewMistake> mistakes = await Model.ReviewCompletedGameAsync(game, progress);
            if (_reviewRun != run)
                return;

            _reviewMistakes = mistakes;
            ReviewStatus.Text = mistakes.Count == 0 ? "Stockfish found no clear mistakes at this search depth." : null;
            ReviewLayout.IsVisible = mistakes.Count > 0;
            if (ReviewLayout.IsVisible)
                ShowMistake(0);
        }
        catch (OperationCanceledException)
        {
            if (_reviewRun == run)
            {
                ReviewStatus.Text = "Review stopped.";
                ReviewRetryButton.IsVisible = true;
            }
        }
        catch (Exception error)
        {
            Debug.WriteLine(error);
            if (_reviewRun == run)
            {
                ReviewStatus.Text = "Stockfish could not complete the review.";
                ReviewRetryButton.IsVisible = true;
            }
        }
        finally
        {
            if (_reviewRun == run)
                ReviewProgress.IsVisible = false;
        }
    }

    private void CloseReview_Click(object? sender, RoutedEventArgs e) => CloseReview();

    private void CloseReview()
    {
        _reviewRun++;
        Model.CancelGameReview();
        _reviewGame = null;
        Refresh();
        if (Model.IsHome)
            CloseHomeDestinationButton.Focus();
        else
            ReviewCompletedButton.Focus();
    }

    private void PreviousMistake_Click(object? sender, RoutedEventArgs e) => ShowMistake(_reviewIndex - 1);

    private void NextMistake_Click(object? sender, RoutedEventArgs e) => ShowMistake(_reviewIndex + 1);

    private void ShowMistake(int index)
    {
        if (index < 0 || index >= _reviewMistakes.Count)
            return;

        _reviewIndex = index;
        _reviewPosition = ReviewPosition.Before;
        ReviewMistake mistake = _reviewMistakes[index];
        ReviewCount.Text = $"Mistake {index + 1} of {_reviewMistakes.Count} · Move {(mistake.Ply + 1) / 2} · {mistake.Before.SideToMove}";
        ReviewReason.Text = mistake.Reason;
        ReviewPlayedMove.Text = $"Played {mistake.PlayedNotation}";
        ReviewBetterMove.Text = $"Better {mistake.BetterNotation}";
        ReviewPreviousButton.IsEnabled = index > 0;
        ReviewNextButton.IsEnabled = index < _reviewMistakes.Count - 1;
        PaintReviewBoard(mistake);
    }

    private void ReviewPosition_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string tag } && Enum.TryParse(tag, out ReviewPosition position))
        {
            _reviewPosition = position;
            PaintReviewBoard(_reviewMistakes[_reviewIndex]);
        }
    }

    private void CreateReviewSquares()
    {
        for (int index = 0; index < 64; index++)
        {
            int row = index / 8;
            int column = index % 8;
            string name = string.Concat((char)('a' + column), (char)('8' - row));
            bool light = (row + column) % 2 == 0;
            Image piece = new() { Stretch = Stretch.Uniform, Margin = new Thickness(2) };
            Border highlight = new();
            Grid cell = new();
            cell.Children.Add(highlight);
            cell.Children.Add(piece);
            if (column == 0)
                AddAssessmentCoordinate(cell, name[1..], HorizontalAlignment.Left, VerticalAlignment.Top, light);
            if (row == 7)
                AddAssessmentCoordinate(cell, name[..1], HorizontalAlignment.Right, VerticalAlignment.Bottom, light);

            AutomationProperties.SetAutomationId(cell, $"review-square-{name}");
            ReviewBoard.Children.Add(cell);
            _reviewSquares.Add(new(name, light, cell, highlight, piece));
        }
    }

    private void PaintReviewBoard(ReviewMistake mistake)
    {
        if (_reviewSquares.Count == 0)
            CreateReviewSquares();
        if (_boardTheme is not { } theme)
            return;

        (ChessPosition position, string? move, string caption) = _reviewPosition switch
        {
            ReviewPosition.Played => (mistake.PlayedPosition, mistake.Played.Uci, $"After {mistake.PlayedNotation} in the game"),
            ReviewPosition.Better => (mistake.BetterPosition, mistake.Better.Uci, $"After Stockfish’s {mistake.BetterNotation}"),
            _ => (mistake.Before, null, $"{mistake.Before.SideToMove} to move")
        };
        ReviewBoardCaption.Text = caption;
        ReviewBeforeButton.Classes.Set("primary", _reviewPosition == ReviewPosition.Before);
        ReviewPlayedButton.Classes.Set("primary", _reviewPosition == ReviewPosition.Played);
        ReviewBetterButton.Classes.Set("primary", _reviewPosition == ReviewPosition.Better);
        char[] pieces = position.ReadPieces();
        for (int index = 0; index < _reviewSquares.Count; index++)
        {
            ReviewSquare square = _reviewSquares[index];
            square.Cell.Background = TileBrush(square.Light ? theme.Light : theme.Dark);
            square.Piece.Source = PieceImage(pieces[index]);
            square.Highlight.Background = move is not null && (square.Name == move[..2] || square.Name == move[2..4])
                ? _reviewPosition == ReviewPosition.Better ? CoachTint : PreviousMoveTint
                : null;
            AutomationProperties.SetName(square.Cell, $"{square.Name}, {PieceName(pieces[index])}");
        }
    }

    #endregion
}
