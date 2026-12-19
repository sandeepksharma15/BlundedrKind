using System.Diagnostics;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Styling;
using BlunderKind.Domain;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    private Guid _slidingGame;
    private int _slidingPly;
    private bool _slidingBoardFlipped;
    private string? _droppedPiece;
    private Image? _slideDestination;
    private CancellationTokenSource? _pieceSlide;

    private void RefreshPieceSlide(string? move)
    {
        int ply = Model.Moves.Count;
        bool sameBoard = _slidingGame == Model.GameId && _slidingBoardFlipped == Model.IsFlipped;
        bool advanced = sameBoard && ply == _slidingPly + 1;
        bool changed = !sameBoard || ply != _slidingPly;
        (_slidingGame, _slidingPly, _slidingBoardFlipped) = (Model.GameId, ply, Model.IsFlipped);

        if (changed || !PieceSlidesEnabled || !PlayScroll.IsVisible)
            StopPieceSlide();

        if (!advanced || !PieceSlidesEnabled || !PlayScroll.IsVisible || move is null || move[..4] == _droppedPiece
            || (ChessPosition.HasChess960CastlingRights(Model.Settings.StartingFen)
                && Model.Moves.Count > 0
                && Model.Moves[^1].StartsWith("O-O", StringComparison.Ordinal))
            || PlayScroll.Squares.Bounds.Width <= 0 || PlayScroll.Squares.Bounds.Height <= 0)
        {
            return;
        }

        int origin = SlideSquareIndex(move[0], move[1]);
        int destination = SlideSquareIndex(move[2], move[3]);
        Image piece = _squares[destination].Piece;
        if (piece.Source is not null)
            _ = AnimatePieceSlideAsync(origin, destination, piece);
    }

    private int SlideSquareIndex(char file, char rank)
        => Model.IsFlipped ? (rank - '1') * 8 + ('h' - file) : ('8' - rank) * 8 + (file - 'a');

    private async Task AnimatePieceSlideAsync(int origin, int destination, Image piece)
    {
        using CancellationTokenSource slide = new();
        _pieceSlide = slide;
        _slideDestination = piece;

        double cellWidth = PlayScroll.Squares.Bounds.Width / 8;
        double cellHeight = PlayScroll.Squares.Bounds.Height / 8;
        double startX = (origin % 8 + 0.5) * cellWidth - _pieceSize / 2;
        double startY = (origin / 8 + 0.5) * cellHeight - _pieceSize / 2;
        double endX = (destination % 8 + 0.5) * cellWidth - _pieceSize / 2;
        double endY = (destination / 8 + 0.5) * cellHeight - _pieceSize / 2;
        PlayScroll.SlidingPiece.Source = piece.Source;
        Canvas.SetLeft(PlayScroll.SlidingPiece, startX);
        Canvas.SetTop(PlayScroll.SlidingPiece, startY);
        PlayScroll.SlidingPiece.IsVisible = true;
        piece.Opacity = 0;

        Animation animation = new()
        {
            Duration = TimeSpan.FromMilliseconds(140),
            Children =
            {
                SlideKeyFrame(0, startX, startY),
                SlideKeyFrame(1, endX, endY)
            }
        };

        try
        {
            await animation.RunAsync(PlayScroll.SlidingPiece, slide.Token);
        }
        catch (OperationCanceledException) when (slide.IsCancellationRequested)
        {
        }
        catch (Exception error)
        {
            Debug.WriteLine(error);
        }
        finally
        {
            if (_pieceSlide == slide)
                StopPieceSlide();
        }
    }

    private static KeyFrame SlideKeyFrame(double progress, double x, double y)
        => new()
        {
            Cue = new(progress),
            Setters = { new Setter(Canvas.LeftProperty, x), new Setter(Canvas.TopProperty, y) }
        };

    private void StopPieceSlide()
    {
        CancellationTokenSource? slide = _pieceSlide;
        _pieceSlide = null;
        slide?.Cancel();
        if (_slideDestination is { } piece)
            piece.Opacity = 1;

        _slideDestination = null;
        PlayScroll.SlidingPiece.IsVisible = false;
        PlayScroll.SlidingPiece.Source = null;
    }
}
