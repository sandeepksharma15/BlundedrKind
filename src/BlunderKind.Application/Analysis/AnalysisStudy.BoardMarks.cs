using System.Text;
using System.Text.RegularExpressions;

namespace BlunderKind.Application;

public sealed partial class AnalysisStudy
{
    private static void ReadBoardComment(AnalysisNode node, string comment)
    {
        bool extracted = false;
        string note = PgnBoardMarks().Replace(comment, directive =>
        {
            bool arrow = directive.Groups["kind"].Value == "cal";
            string value = directive.Groups["marks"].Value.Trim();
            if (value.Length == 0)
            {
                extracted = true;
                return "";
            }

            AnalysisBoardMark?[] marks = [.. value.Split(',', StringSplitOptions.TrimEntries)
                .Select(token => AnalysisBoardMark.FromPgn(token, arrow))];
            if (marks.Any(mark => mark is null))
                return directive.Value;

            foreach (AnalysisBoardMark? mark in marks)
                node.AddBoardMark(mark!);

            extracted = true;
            return "";
        });

        if (!extracted || !string.IsNullOrWhiteSpace(note))
            node.AddComment(extracted ? note.Trim() : note);
    }

    private static void WriteBoardMarks(StringBuilder text, IReadOnlyList<AnalysisBoardMark> marks)
    {
        text.Append('{');
        WriteBoardMarkList(text, "csl", marks.Where(mark => mark.End is null));
        WriteBoardMarkList(text, "cal", marks.Where(mark => mark.End is not null));
        text.Append('}');
    }

    private static void WriteBoardMarkList(StringBuilder text, string kind, IEnumerable<AnalysisBoardMark> marks)
    {
        string list = string.Join(',', marks.Select(mark => mark.ToPgn()));
        if (list.Length > 0)
            text.Append("[%").Append(kind).Append(' ').Append(list).Append(']');
    }

    [GeneratedRegex(@"\[%(?<kind>cal|csl)\s+(?<marks>[^\]]*)\]")]
    private static partial Regex PgnBoardMarks();
}
