namespace BlunderKind.Application;

public sealed record StockfishEloSettings(int TargetElo, int Version = 1)
{
    public const int MinimumTarget = 1400;
    public const int MaximumTarget = 3100;
    public const int TargetIncrement = 100;
    public const int DefaultTarget = 1500;

    public static bool IsSelectable(int target)
        => target is >= MinimumTarget and <= MaximumTarget && target % TargetIncrement == 0;
}

public readonly record struct StockfishEloRange(int Minimum, int Maximum)
{
    public bool Contains(int elo) => elo >= Minimum && elo <= Maximum;
}

public sealed record StockfishEloControl(
    Func<CancellationToken, Task<StockfishEloRange?>> ReadRange,
    FindComputerMoveAtElo FindMove);

public delegate Task<string> FindComputerMoveAtElo(IReadOnlyList<string> moves, int targetElo, CancellationToken cancellationToken);