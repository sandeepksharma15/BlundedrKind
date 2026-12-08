namespace BlunderKind.Application;

public sealed record ComputerMoveCandidate(string Move, int Centipawns, int? MateIn);

public sealed record ComputerMoveCandidates(string BestMove, IReadOnlyList<ComputerMoveCandidate> Candidates);

public delegate Task<ComputerMoveCandidates> FindComputerCandidates(IReadOnlyList<string> moves,
    int depth, int candidateCount, CancellationToken cancellationToken);