using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using BlunderKind.Application;

namespace BlunderKind.UI;

public sealed class BoardArrows : Control
{
    private static readonly IBrush _lastMoveBrush = Brush.Parse("#80977346");
    private static readonly IBrush _lastMoveCircleBrush = Brush.Parse("#90DEBF57");
    private static readonly IBrush _bestMoveBrush = Brush.Parse("#E51B765B");
    private static readonly IBrush _alternateMoveBrush = Brush.Parse("#A8499C8B");

    private static readonly IBrush _candidateBrush = Brush.Parse("#E7B85E");
    private static readonly IBrush _replyBrush = Brush.Parse("#78D4BE");
    private static readonly IBrush _labelInk = Brush.Parse("#14241C");
    private static readonly Pen _labelOutline = new(_labelInk, 1.25);

    private static readonly IBrush[] _studyStrokes =
        [Brush.Parse("#DE38AB7E"), Brush.Parse("#DEEA5A56"), Brush.Parse("#E8F2BD43"), Brush.Parse("#E54C9DF2")];
    private static readonly IBrush[] _studyFills =
        [Brush.Parse("#5538AB7E"), Brush.Parse("#55EA5A56"), Brush.Parse("#55F2BD43"), Brush.Parse("#554C9DF2")];

    private IReadOnlyList<AnalysisBoardMark>? _studyMarks;
    private bool _flipped;
    private bool _numbered;
    private LastMoveIndicator _lastMoveIndicator;
    private string? _last;
    private string? _best;
    private string? _alternate;

    public void SetMoves(bool flipped, string? last, string? best, string? alternate,
        LastMoveIndicator lastMoveIndicator = LastMoveIndicator.SquaresAndArrow)
    {
        if (!_numbered && _flipped == flipped && _last == last && _best == best && _alternate == alternate
            && _lastMoveIndicator == lastMoveIndicator)
            return;

        (_flipped, _last, _best, _alternate) = (flipped, last, best, alternate);
        _lastMoveIndicator = lastMoveIndicator;
        _numbered = false;
        InvalidateVisual();
    }

    public void SetVariation(bool flipped, string? candidate, string? reply)
    {
        if (_numbered && _flipped == flipped && _best == candidate && _alternate == reply)
            return;

        (_flipped, _best, _alternate) = (flipped, candidate, reply);
        _numbered = true;
        InvalidateVisual();
    }

    public void SetStudyMarks(IReadOnlyList<AnalysisBoardMark> marks, bool flipped = false)
    {
        _studyMarks = marks;
        _flipped = flipped;
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        double cell = Bounds.Width / 8;
        if (cell <= 0)
            return;

        if (_studyMarks is { } marks)
        {
            DrawStudyMarks(context, marks, cell);
            return;
        }

        if (_numbered)
        {
            DrawArrow(context, _best, cell, 0.22, _candidateBrush);
            DrawArrow(context, _alternate, cell, 0.18, _replyBrush);
            DrawNumber(context, _best, cell, "1", _candidateBrush);
            DrawNumber(context, _alternate, cell, "2", _replyBrush);
            return;
        }

        if (_lastMoveIndicator is LastMoveIndicator.Arrow or LastMoveIndicator.SquaresAndArrow)
            DrawArrow(context, _last, cell, 0.11, _lastMoveBrush);
        else if (_lastMoveIndicator == LastMoveIndicator.Circles && _last is { } move)
        {
            Pen outline = new(_lastMoveCircleBrush, cell * 0.065);
            double radius = cell * 0.39;
            context.DrawEllipse(null, outline, SquareCenter(move[0], move[1], cell), radius, radius);
            context.DrawEllipse(null, outline, SquareCenter(move[2], move[3], cell), radius, radius);
        }

        DrawArrow(context, _alternate, cell, 0.09, _alternateMoveBrush);
        DrawArrow(context, _best, cell, 0.17, _bestMoveBrush);
    }

    private void DrawStudyMarks(DrawingContext context, IReadOnlyList<AnalysisBoardMark> marks, double cell)
    {
        foreach (AnalysisBoardMark mark in marks.Where(mark => mark.End is null))
        {
            Point center = SquareCenter(mark.Start[0], mark.Start[1], cell);
            double inset = cell * 0.05;
            double size = cell - (inset * 2);
            Rect square = new(center.X - size / 2, center.Y - size / 2, size, size);
            context.DrawRectangle(_studyFills[(int)mark.Color], new Pen(_studyStrokes[(int)mark.Color], cell * 0.055),
                square, cell * 0.09, cell * 0.09);
        }

        foreach (AnalysisBoardMark mark in marks)
        {
            if (mark.End is { } end)
                DrawArrow(context, mark.Start + end, cell, 0.19, _studyStrokes[(int)mark.Color]);
        }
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

    private void DrawNumber(DrawingContext context, string? move, double cell, string number, IBrush brush)
    {
        if (move is null)
            return;

        Point start = SquareCenter(move[0], move[1], cell);
        Point end = SquareCenter(move[2], move[3], cell);
        Vector delta = end - start;
        double length = Math.Sqrt((delta.X * delta.X) + (delta.Y * delta.Y));
        if (length < cell / 2)
            return;

        Point center = start + ((delta / length) * (cell * 0.36));
        double radius = Math.Clamp(cell * 0.28, 4, 8);
        FormattedText text = new(number, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(FontFamily.Default, weight: FontWeight.Bold), radius * 1.48, _labelInk);
        context.DrawEllipse(brush, _labelOutline, center, radius, radius);
        context.DrawText(text, new Point(center.X - (text.Width / 2), center.Y - (text.Height / 2)));
    }

    private Point SquareCenter(char file, char rank, double cell)
    {
        int column = _flipped ? 'h' - file : file - 'a';
        int row = _flipped ? rank - '1' : '8' - rank;
        return new((column + 0.5) * cell, (row + 0.5) * cell);
    }
}
