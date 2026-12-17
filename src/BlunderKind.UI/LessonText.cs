using System.Resources;

namespace BlunderKind.UI;

internal static class LessonText
{
    private static readonly ResourceManager _resources = new("BlunderKind.UI.Resources.LessonText", typeof(LessonText).Assembly);

    public static string Translate(string english) => _resources.GetString(english) ?? english;
}
