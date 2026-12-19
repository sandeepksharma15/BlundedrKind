namespace BlunderKind.Application;

public enum StudyMarkColor
{
    Green,
    Red,
    Yellow,
    Blue
}

public sealed record AnalysisBoardMark
{
    public AnalysisBoardMark(StudyMarkColor color, string start, string? end = null)
    {
        if (!Enum.IsDefined(color))
            throw new ArgumentOutOfRangeException(nameof(color));
        if (!IsSquare(start) || (end is not null && (!IsSquare(end) || end == start)))
            throw new ArgumentException("A highlight needs one square and an arrow needs two distinct squares.");

        Color = color;
        Start = start;
        End = end;
    }

    public StudyMarkColor Color { get; }
    public string Start { get; }
    public string? End { get; }

    internal string ToPgn() => $"{Color.ToString()[0]}{Start}{End}";

    internal static AnalysisBoardMark? FromPgn(string token, bool arrow)
    {
        if (token.Length != (arrow ? 5 : 3))
            return null;

        StudyMarkColor? color = char.ToUpperInvariant(token[0]) switch
        {
            'G' => StudyMarkColor.Green,
            'R' => StudyMarkColor.Red,
            'Y' => StudyMarkColor.Yellow,
            'B' => StudyMarkColor.Blue,
            _ => null
        };
        string start = token.Substring(1, 2);
        string? end = arrow ? token[3..] : null;
        return color.HasValue && IsSquare(start) && (end is null || (IsSquare(end) && end != start))
            ? new(color.Value, start, end) : null;
    }

    private static bool IsSquare(string? square)
        => square is { Length: 2 } && square[0] is >= 'a' and <= 'h' && square[1] is >= '1' and <= '8';
}
