using BlunderKind.Domain;

namespace BlunderKind.Application;

public sealed record GameSettings(ChessTimeControl TimeControl, bool ComputerOpponent);

public sealed record ChessGameSave(
    Guid Id,
    DateTimeOffset UpdatedAt,
    GameSettings Settings,
    string[] Moves,
    ClockReading? Clock,
    ChessOutcome? Outcome,
    bool Flipped);

public interface IChessGameStore
{
    Task<IReadOnlyList<ChessGameSave>> ReadUnfinishedAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(ChessGameSave game, CancellationToken cancellationToken = default);
}

public delegate Task<string> FindComputerMove(IReadOnlyList<string> moves, CancellationToken cancellationToken);
