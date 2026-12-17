using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace BlunderKind.UI;

public sealed class BoardArrows : Control
{
    private static readonly IBrush LastMoveBrush = Brush.Parse("#80977346");
    private static readonly IBrush BestMoveBrush = Brush.Parse("#E51B765B");
    private static readonly IBrush AlternateMoveBrush = Brush.Parse("#A8499C8B");

    private bool _flipped;
    private string? _last;
    private string? _best;
    private string? _alternate;

    public void SetMoves(bool flipped, string? last, string? best, string? alternate)
    {
        if (_flipped == flipped && _last == last && _best == best && _alternate == alternate)
            return;

        (_flipped, _last, _best, _alternate) = (flipped, last, best, alternate);
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        double cell = Bounds.Width / 8;
        if (cell <= 0)
            return;

        DrawArrow(context, _last, cell, 0.11, LastMoveBrush);
        DrawArrow(context, _alternate, cell, 0.09, AlternateMoveBrush);
        DrawArrow(context, _best, cell, 0.17, BestMoveBrush);
    }

    private void DrawArrow(DrawingContext context, string? move, double cell, double thickness, IBrush brush)
    {
        if (move is null)
            return;

        Point start = SquareCenter(move[0], move[1], cell);
        Point end = SquareCenter(move[2], move[3], cell);
        Vector delta = end - start;
        double length = Math.Sqrt((delta.X * delta.X) + (delta.Y * delta.Y));
        if (length < cell / 2)
            return;

        Vector direction = delta / length;
        Vector normal = new(-direction.Y, direction.X);
        double width = cell * thickness;
        start += direction * (cell * 0.16);
        end -= direction * (cell * 0.16);
        Point shoulder = end - (direction * (width * 2.4));
        Vector head = normal * (width * 1.25);
        Vector shaft = normal * (width / 2);
        StreamGeometry arrow = new();
        using (StreamGeometryContext geometry = arrow.Open())
        {
            geometry.BeginFigure(start + shaft, true);
            geometry.LineTo(shoulder + shaft);
            geometry.LineTo(shoulder + head);
            geometry.LineTo(end);
            geometry.LineTo(shoulder - head);
            geometry.LineTo(shoulder - shaft);
            geometry.LineTo(start - shaft);
            geometry.EndFigure(true);
        }

        context.DrawGeometry(brush, null, arrow);
    }

    private Point SquareCenter(char file, char rank, double cell)
    {
        int column = _flipped ? 'h' - file : file - 'a';
        int row = _flipped ? rank - '1' : '8' - rank;
        return new((column + 0.5) * cell, (row + 0.5) * cell);
    }
}
