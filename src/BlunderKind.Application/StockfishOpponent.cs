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
    int CandidateCount, int ScoreTolerance, int Variation, int? LegacySkillLevel = null)
{
    public const int CurrentVersion = 1;

    public string Description => $"{Difficulty} · {Style}";

    public static IReadOnlyList<StockfishOpponent> All { get; } = Array.AsReadOnly(new StockfishOpponent[]
    {
        new("mira-moss", "Mira Moss", "Gentle", OpponentStyle.Blunderer, 3, 16, 450, 350, LegacySkillLevel: 0),
        new("pippin-thimble", "Pippin Thimble", "Easy", OpponentStyle.Opportunist, 5, 10, 235, 150),
        new("rafe-ember", "Rafe Ember", "Club", OpponentStyle.Gambler, 7, 8, 130, 80),
        new("calder-slate", "Calder Slate", "Challenging", OpponentStyle.Solid, 9, 5, 65, 22, LegacySkillLevel: 10),
        new("iona-flint", "Iona Flint", "Advanced", OpponentStyle.Tactician, 11, 4, 42, 10),
        new("lady-vesper", "Lady Vesper", "Expert", OpponentStyle.Strategist, 13, 3, 20, 5, LegacySkillLevel: 20)
    });

    public static StockfishOpponent? Find(string? id) => All.FirstOrDefault(opponent => opponent.Id == id);

    public override string ToString() => Name;
}