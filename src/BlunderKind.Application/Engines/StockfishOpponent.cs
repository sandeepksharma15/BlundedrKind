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

    public int EstimatedElo { get; init; }
    public string? PortraitId { get; init; }

    public string Description => $"{Difficulty} · {Style}";

    public static IReadOnlyList<StockfishOpponent> All { get; } = Array.AsReadOnly(new StockfishOpponent[]
    {
        new("mira-moss", "Mira Moss", "Gentle", OpponentStyle.Blunderer, 3, 16, 450, 350, LegacySkillLevel: 0, SuggestedElo: "Under 800") { EstimatedElo = 500 },
        new("elara-reed", "Elara Reed", "Gentle", OpponentStyle.Opportunist, 3, 15, 423, 325) { EstimatedElo = 550 },
        new("bram-copper", "Bram Copper", "Gentle", OpponentStyle.Blunderer, 4, 15, 396, 300) { EstimatedElo = 600 },
        new("nia-lantern", "Nia Lantern", "Gentle", OpponentStyle.Gambler, 4, 14, 369, 275) { EstimatedElo = 650 },
        new("garrick-vale", "Garrick Vale", "Gentle", OpponentStyle.Opportunist, 4, 13, 343, 250) { EstimatedElo = 700 },
        new("agnes-quill", "Agnes Quill", "Gentle", OpponentStyle.Solid, 4, 12, 316, 225) { EstimatedElo = 750 },
        new("ren-willow", "Ren Willow", "Gentle", OpponentStyle.Gambler, 5, 12, 289, 200) { EstimatedElo = 800 },
        new("tobin-brass", "Tobin Brass", "Gentle", OpponentStyle.Opportunist, 5, 11, 262, 175) { EstimatedElo = 850 },
        new("pippin-thimble", "Pippin Thimble", "Easy", OpponentStyle.Opportunist, 5, 10, 235, 150, SuggestedElo: "800–1000") { EstimatedElo = 900 },
        new("maeve-briar", "Maeve Briar", "Easy", OpponentStyle.Gambler, 5, 10, 214, 136) { EstimatedElo = 950 },
        new("idris-moon", "Idris Moon", "Easy", OpponentStyle.Tactician, 6, 9, 193, 122) { EstimatedElo = 1000 },
        new("celia-pearl", "Celia Pearl", "Easy", OpponentStyle.Solid, 6, 9, 172, 108) { EstimatedElo = 1050 },
        new("osric-oak", "Osric Oak", "Easy", OpponentStyle.Opportunist, 7, 8, 151, 94) { EstimatedElo = 1100 },
        new("rafe-ember", "Rafe Ember", "Club", OpponentStyle.Gambler, 7, 8, 130, 80, SuggestedElo: "1000–1300") { EstimatedElo = 1150 },
        new("vela-thorn", "Vela Thorn", "Club", OpponentStyle.Gambler, 7, 8, 119, 70) { EstimatedElo = 1200 },
        new("saira-sol", "Saira Sol", "Club", OpponentStyle.Tactician, 8, 7, 108, 61) { EstimatedElo = 1250 },
        new("jin-cedar", "Jin Cedar", "Club", OpponentStyle.Solid, 8, 7, 98, 51) { EstimatedElo = 1300 },
        new("dorian-ash", "Dorian Ash", "Club", OpponentStyle.Gambler, 8, 6, 87, 41) { EstimatedElo = 1350 },
        new("clara-page", "Clara Page", "Club", OpponentStyle.Strategist, 9, 6, 76, 32) { EstimatedElo = 1400 },
        new("calder-slate", "Calder Slate", "Challenging", OpponentStyle.Solid, 9, 5, 65, 22, LegacySkillLevel: 10, SuggestedElo: "1300–1600") { EstimatedElo = 1450 },
        new("alden-star", "Alden Star", "Challenging", OpponentStyle.Solid, 9, 5, 61, 20) { EstimatedElo = 1500 },
        new("lucan-sable", "Lucan Sable", "Challenging", OpponentStyle.Tactician, 10, 5, 57, 18) { EstimatedElo = 1550 },
        new("ravi-dusk", "Ravi Dusk", "Challenging", OpponentStyle.Strategist, 10, 5, 54, 16) { EstimatedElo = 1600 },
        new("sister-wren", "Sister Wren", "Challenging", OpponentStyle.Solid, 10, 4, 50, 14) { EstimatedElo = 1650 },
        new("hugo-hearth", "Hugo Hearth", "Challenging", OpponentStyle.Opportunist, 11, 4, 46, 12) { EstimatedElo = 1700 },
        new("iona-flint", "Iona Flint", "Advanced", OpponentStyle.Tactician, 11, 4, 42, 10, SuggestedElo: "1600–1900") { EstimatedElo = 1750 },
        new("mei-blossom", "Mei Blossom", "Advanced", OpponentStyle.Strategist, 11, 4, 40, 9) { EstimatedElo = 1800 },
        new("nico-rowan", "Nico Rowan", "Advanced", OpponentStyle.Gambler, 11, 4, 37, 9) { EstimatedElo = 1850 },
        new("seren-frost", "Seren Frost", "Advanced", OpponentStyle.Solid, 12, 4, 35, 8) { EstimatedElo = 1900 },
        new("amara-steel", "Amara Steel", "Advanced", OpponentStyle.Tactician, 12, 4, 32, 8) { EstimatedElo = 1950 },
        new("felix-glass", "Felix Glass", "Advanced", OpponentStyle.Strategist, 12, 3, 30, 7) { EstimatedElo = 2000 },
        new("isolde-rose", "Isolde Rose", "Advanced", OpponentStyle.Tactician, 12, 3, 27, 7) { EstimatedElo = 2050 },
        new("yuna-silk", "Yuna Silk", "Advanced", OpponentStyle.Strategist, 13, 3, 25, 6) { EstimatedElo = 2100 },
        new("rowan-winter", "Rowan Winter", "Advanced", OpponentStyle.Solid, 13, 3, 22, 6) { EstimatedElo = 2150 },
        new("lady-vesper", "Lady Vesper", "Expert", OpponentStyle.Strategist, 13, 3, 20, 5, LegacySkillLevel: 20, SuggestedElo: "1900+") { EstimatedElo = 2200 }
    });

    public static StockfishOpponent? Find(string? id) => All.FirstOrDefault(opponent => opponent.Id == id);

    public override string ToString() => Name;
}
