namespace BlunderKind.Domain;

public enum ChessEndReason
{
    Checkmate,
    Stalemate,
    DeadPosition,
    ThreefoldRepetition,
    FivefoldRepetition,
    FiftyMoveRule,
    SeventyFiveMoveRule,
    Resignation,
    DrawAgreement,
    Timeout
}

public sealed record ChessOutcome(ChessEndReason Reason, ChessColor? Winner = null);
