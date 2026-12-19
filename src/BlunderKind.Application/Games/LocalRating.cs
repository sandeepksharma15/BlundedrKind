namespace BlunderKind.Application;

public sealed record LocalRatedMatch(int OpponentElo, int Version = LocalRating.Version);

public sealed record LocalEloRating(double Elo, int Games)
{
    public int DisplayElo => (int)Math.Round(Elo, MidpointRounding.AwayFromZero);
    public bool IsProvisional => Games < 10;
}

public sealed record LocalRatingChange(int Before, LocalEloRating After)
{
    public int Delta => After.DisplayElo - Before;
}

public static class LocalRating
{
    public const int Version = 1;
    public const ChessTimeControl TimeControl = ChessTimeControl.RapidWithIncrement;
    private const int _startingElo = 1200;
    private const int _step = 32;
    private const int _challengeGap = 50;

    public static LocalRatedMatch? ForOpponent(StockfishOpponent? opponent)
        => opponent is { PortraitId: null, EstimatedElo: > 0 }
            && StockfishOpponent.Find(opponent.Id) == opponent ? new(opponent.EstimatedElo) : null;

    public static StockfishOpponent? RecommendOpponent(LocalEloRating rating)
    {
        StockfishOpponent? highestStronger = null;
        foreach (StockfishOpponent opponent in StockfishOpponent.All)
        {
            if (opponent.EstimatedElo <= rating.DisplayElo)
                continue;

            if (opponent.EstimatedElo >= rating.DisplayElo + _challengeGap)
                return opponent;

            highestStronger = opponent;
        }

        return highestStronger;
    }

    public static LocalEloRating Apply(LocalEloRating? current, int opponentElo, int halfPoints)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(halfPoints);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(halfPoints, 2);
        double playerElo = current?.Elo ?? _startingElo;
        double expected = 1 / (1 + Math.Pow(10, (opponentElo - playerElo) / 400));
        return new(playerElo + _step * (halfPoints / 2d - expected), (current?.Games ?? 0) + 1);
    }

    public static LocalRatingChange CalculateChange(LocalEloRating? current, int opponentElo, int halfPoints)
        => new(current?.DisplayElo ?? _startingElo, Apply(current, opponentElo, halfPoints));

    public static int? Score(ChessGameSave game)
    {
        GameSettings settings = game.Settings;
        if (game.Outcome is not { } outcome || game.Moves.Length < 2 || settings.Rules != PlayRules.Rated
            || settings.RatedMatch is not { Version: Version, OpponentElo: >= 500 and <= 2200 }
            || !settings.ComputerOpponent || settings.EngineMatch is not null
            || settings.ComputerEngineId is not (null or ComputerEngine.StockfishId)
            || settings.CustomOpponent is not null || settings.StockfishElo is not null || StockfishOpponent.Find(settings.OpponentId) is null
            || settings.StartingFen is not null || settings.OpeningId is not null || settings.Chess960Index is not null || settings.Odds is not null
            || settings.TimeControl != TimeControl || settings.CustomClock is not null || settings.ComputerClock is not null
            || settings.ComputerThinkSeconds is not null || settings.OpponentVersion != StockfishOpponent.CurrentVersion)
            return null;

        return outcome.Winner is null ? 1 : outcome.Winner == settings.PlayerColor ? 2 : 0;
    }
}
