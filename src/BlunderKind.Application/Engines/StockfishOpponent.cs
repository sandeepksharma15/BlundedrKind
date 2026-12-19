namespace BlunderKind.Application;

public enum OpponentStyle
{
    Blunderer,
    Opportunist,
    Gambler,
    Solid,
    Tactician,
    Strategist
}

public sealed record StockfishOpponent(string Id, string Name, string Difficulty, OpponentStyle Style, int Depth,
    int CandidateCount, int ScoreTolerance, int Variation, int? LegacySkillLevel = null, string SuggestedElo = "")
{
    public const int CurrentVersion = 1;

    public string Description => $"{Difficulty} · {Style}";

    public static IReadOnlyList<StockfishOpponent> All { get; } = Array.AsReadOnly(new StockfishOpponent[]
    {
        new("mira-moss", "Mira Moss", "Gentle", OpponentStyle.Blunderer, 3, 16, 450, 350, LegacySkillLevel: 0, SuggestedElo: "Under 800"),
        new("pippin-thimble", "Pippin Thimble", "Easy", OpponentStyle.Opportunist, 5, 10, 235, 150, SuggestedElo: "800–1000"),
        new("rafe-ember", "Rafe Ember", "Club", OpponentStyle.Gambler, 7, 8, 130, 80, SuggestedElo: "1000–1300"),
        new("calder-slate", "Calder Slate", "Challenging", OpponentStyle.Solid, 9, 5, 65, 22, LegacySkillLevel: 10, SuggestedElo: "1300–1600"),
        new("iona-flint", "Iona Flint", "Advanced", OpponentStyle.Tactician, 11, 4, 42, 10, SuggestedElo: "1600–1900"),
        new("lady-vesper", "Lady Vesper", "Expert", OpponentStyle.Strategist, 13, 3, 20, 5, LegacySkillLevel: 20, SuggestedElo: "1900+")
    });

    public static StockfishOpponent? Find(string? id) => All.FirstOrDefault(opponent => opponent.Id == id);

    public override string ToString() => Name;
}