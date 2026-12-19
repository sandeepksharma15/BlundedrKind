namespace BlunderKind.Application;

public static class Chess960Start
{
    public const int PositionCount = 960;

    // Scharnagl numbering places the bishops, queen, and knights in that order.
    public static string CreateFen(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, PositionCount);

        char[] rank = new char[8];
        rank[1 + 2 * (index % 4)] = 'B';
        index /= 4;
        rank[2 * (index % 4)] = 'B';
        index /= 4;

        int[] files = [.. Enumerable.Range(0, 8).Where(file => rank[file] == '\0')];
        rank[files[index % 6]] = 'Q';
        index /= 6;
        files = [.. files.Where(file => rank[file] == '\0')];

        int first = 0;
        while (index >= 4 - first)
        {
            index -= 4 - first;
            first++;
        }
        rank[files[first]] = 'N';
        rank[files[first + 1 + index]] = 'N';

        files = [.. files.Where(file => rank[file] == '\0')];
        rank[files[0]] = rank[files[2]] = 'R';
        rank[files[1]] = 'K';

        string white = new(rank);
        string rights = new([(char)('A' + files[2]), (char)('A' + files[0])]);
        return $"{white.ToLowerInvariant()}/pppppppp/8/8/8/8/PPPPPPPP/{white} w {rights}{rights.ToLowerInvariant()} - 0 1";
    }
}
