using BlunderKind.Domain;

namespace BlunderKind.Application;

public sealed record LegalDestinationScores(ComputerMoveCandidate Best, IReadOnlyList<ComputerMoveCandidate> Destinations);

public delegate Task<LegalDestinationScores> AnalyzeLegalDestinations(IReadOnlyList<string> moves,
    IReadOnlyList<ChessMove> candidates, CancellationToken cancellationToken);
