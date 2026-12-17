using BlunderKind.Application;

namespace BlunderKind.Intelligence;

public enum MoveFeedback
{
    Stronger,
    Playable,
    Riskier
}

public static class DestinationFeedback
{
    public static MoveFeedback Compare(ComputerMoveCandidate best, ComputerMoveCandidate candidate)
    {
        if (candidate.Move == best.Move || candidate.MateIn is > 0)
            return MoveFeedback.Stronger;

        if (best.MateIn is > 0 || (candidate.MateIn is <= 0 && best.MateIn is null))
            return MoveFeedback.Riskier;

        if (best.MateIn is <= 0)
        {
            return candidate.MateIn is null || candidate.MateIn <= best.MateIn
                ? MoveFeedback.Stronger : MoveFeedback.Riskier;
        }

        long loss = (long)best.Centipawns - candidate.Centipawns;
        return loss switch
        {
            <= 40 => MoveFeedback.Stronger,
            >= 120 => MoveFeedback.Riskier,
            _ => MoveFeedback.Playable
        };
    }
}
