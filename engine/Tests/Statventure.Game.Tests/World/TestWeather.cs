using Statventure.Game.Data.World.Weather;

namespace Statventure.Game.Tests;

/// <summary>
/// The weather's tests' data (GM4 step A3; Docs/Game/World.md, "How it works", A3): the 23 approved kinds (WX7) with the
/// draft's easing, freezing and slowdowns (GM4-20 and GM4-23 are open, so the shipped numbers are step B10's), and a small
/// made-up world of seven regions that has every rule in it once. Nothing of it ships.
/// </summary>
static class TestWeather
{
    public const double Units = 40 / 3.0;

    /// <summary>The 23 kinds of <c>Docs/Port-Tasks/15_Weather/weather-list.md</c>, the middle size of fronts of GM4-22.</summary>
    public static readonly IReadOnlyList<WeatherKind> Kinds =
    [
        new() { Id = "clear", Name = "Clear" },
        new() { Id = "overcast", Name = "Overcast", EasesTo = "clear", Ring = 0.4, Front = new(90, 165, 13, 22, 24, 51) },
        new() { Id = "light-rain", Name = "Light Rain", EasesTo = "overcast", Freezes = [new(0.10, "snowfall")], Front = new(90, 165, 13, 22, 24, 51) },
        new() { Id = "heavy-rain", Name = "Heavy Rain", EasesTo = "light-rain", Freezes = [new(0.10, "snowfall")], OffRoadSpeed = 0.85, Front = new(90, 165, 13, 22, 24, 51) },
        new() { Id = "torrential-rain", Name = "Torrential Rain", EasesTo = "heavy-rain", Freezes = [new(0.10, "snowfall"), new(0.25, "blizzard")], OffRoadSpeed = 0.7, Front = new(90, 165, 13, 22, 24, 51) },
        new() { Id = "thunderstorm", Name = "Thunderstorm", EasesTo = "torrential-rain", Freezes = [new(0.10, "snowfall"), new(0.25, "blizzard")], OffRoadSpeed = 0.7, Front = new(60, 110, 20, 34, 12, 24) },
        new() { Id = "fog", Name = "Fog", EasesTo = "clear" },
        new() { Id = "gale", Name = "Gale", EasesTo = "clear", Front = new(80, 150, 40, 65, 8, 20) },
        new() { Id = "snowfall", Name = "Snowfall", EasesTo = "overcast", Thaws = "light-rain", RoadSpeed = 0.85, OffRoadSpeed = 0.75, Front = new(90, 165, 13, 22, 24, 51) },
        new() { Id = "blizzard", Name = "Blizzard", EasesTo = "snowfall", RoadSpeed = 0.6, OffRoadSpeed = 0.5, Front = new(90, 165, 13, 22, 24, 51) },
        new() { Id = "drought", Name = "Drought", EasesTo = "clear" },
        new() { Id = "sandstorm", Name = "Sandstorm", EasesTo = "gale", RoadSpeed = 0.75, OffRoadSpeed = 0.65, Front = new(80, 140, 25, 45, 8, 20) },
        new() { Id = "hail", Name = "Hail", EasesTo = "light-rain", Freezes = [new(0.10, "snowfall")], Front = new(30, 60, 20, 34, 4, 9) },
        new() { Id = "frost", Name = "Frost", EasesTo = "clear" },
        new() { Id = "ashfall", Name = "Ashfall", EasesTo = "clear", Front = new(120, 220, 8, 14, 36, 72) },
        new() { Id = "heavy-ash", Name = "Heavy Ash", EasesTo = "ashfall", Front = new(480, 500, 0, 1, 24, 48) { Spreads = true } },
        new() { Id = "abyssal-gloom", Name = "Abyssal Gloom", EasesTo = "clear" },
        new() { Id = "spore-bloom", Name = "Spore Bloom", EasesTo = "clear" },
        new() { Id = "marsh-miasma", Name = "Marsh Miasma", EasesTo = "fog" },
        new() { Id = "mana-storm", Name = "Mana Storm", EasesTo = "overcast", Front = new(60, 100, 8, 14, 6, 12) },
        new() { Id = "aurora", Name = "Aurora", EasesTo = "clear" },
        new() { Id = "blood-moon", Name = "Blood Moon", EasesTo = "clear" },
        new() { Id = "starfall", Name = "Starfall", EasesTo = "clear" },
    ];

    static readonly ClimateSky BloodMoon = new("blood-moon", 1 / 60.0), Starfall = new("starfall", 1 / 30.0);

    /// <summary>A temperate land: every rain, gales, hail, fog at night, rare skies.</summary>
    public static readonly WeatherClimate Vale = new()
    {
        Kinds = ["overcast", "light-rain", "heavy-rain", "torrential-rain", "thunderstorm", "hail", "gale", "fog", "mana-storm", "blood-moon", "starfall"],
        Fronts = [new("overcast", 3), new("light-rain", 4), new("heavy-rain", 3), new("torrential-rain", 1), new("thunderstorm", 1.5), new("gale", 4), new("hail", 3), new("mana-storm", 1)],
        Spells = [new("fog") { FromHour = 20, SpreadHours = 4, Chance = 0.3, MinHours = 5, MaxHours = 10, EaseHours = 2 }],
        Skies = [BloodMoon, Starfall],
        LettingIn = new Dictionary<string, double> { ["light-rain"] = 0.8 },
    };

    /// <summary>High ground: snow, blizzards, frost and auroras; a rain that comes in is snow (the world's height).</summary>
    public static readonly WeatherClimate Peaks = new()
    {
        Kinds = ["overcast", "snowfall", "blizzard", "gale", "frost", "aurora", "blood-moon", "starfall"],
        Fronts = [new("snowfall", 5), new("blizzard", 4), new("gale", 4)],
        Spells = [new("frost") { FromHour = 21, SpreadHours = 2, Chance = 0.4, MinHours = 5, MaxHours = 8, EaseHours = 1 }],
        Skies = [new("aurora", 1 / 6.0), BloodMoon, Starfall],
    };

    /// <summary>The land where it always rains (WX15), its storms standing over it.</summary>
    public static readonly WeatherClimate Rainlands = new()
    {
        Kinds = ["overcast", "light-rain", "heavy-rain", "torrential-rain", "thunderstorm"],
        Fronts = [new("thunderstorm", 1)],
        Standing = new(8, [new("light-rain", 40), new("heavy-rain", 30), new("torrential-rain", 22), new("thunderstorm", 8)]),
        Rule = new("light-rain", "thunderstorm") { HeavierFromHour = 18, HeavierToHour = 6 },
        LettingIn = new Dictionary<string, double> { ["light-rain"] = 0 },
    };

    /// <summary>A marsh: miasma that thins to fog, sea mist, rain.</summary>
    public static readonly WeatherClimate Fen = new()
    {
        Kinds = ["overcast", "light-rain", "heavy-rain", "fog", "marsh-miasma", "blood-moon", "starfall"],
        Fronts = [new("light-rain", 5), new("heavy-rain", 3)],
        Spells =
        [
            new("marsh-miasma") { FromHour = 20, SpreadHours = 2, Chance = 0.4, MinHours = 8, MaxHours = 13, EaseHours = 4 },
            new("fog") { FromHour = 20, SpreadHours = 3, Chance = 0.4, MinHours = 6, MaxHours = 12, EaseHours = 2, AtSea = true },
        ],
        Skies = [BloodMoon, Starfall],
    };

    /// <summary>A desert behind a rain shadow: it has no rain and lets half of the sand in.</summary>
    public static readonly WeatherClimate Dunes = new()
    {
        Kinds = ["overcast", "gale", "sandstorm", "drought", "blood-moon", "starfall"],
        Fronts = [new("sandstorm", 8), new("gale", 3)],
        Spells = [new("drought") { EveryHours = 120, SpreadHours = 48, Chance = 0.7, MinHours = 48, MaxHours = 96, EaseHours = 6 }],
        Skies = [new("blood-moon", 1 / 12.0), new("starfall", 1 / 6.0)],
        LettingIn = new Dictionary<string, double> { ["overcast"] = 0.4, ["gale"] = 0.5 },
    };

    /// <summary>A volcano's island: ash from its crater, one front in three against the wind, and rare eruption clouds.</summary>
    public static readonly WeatherClimate Isle = new()
    {
        Kinds = ["overcast", "light-rain", "gale", "ashfall", "heavy-ash", "starfall"],
        Fronts =
        [
            new("light-rain", 3), new("gale", 2),
            new("ashfall", 6) { From = Crater, Against = 1 / 3.0 },
            new("heavy-ash", 0.5) { From = Crater },
        ],
        Skies = [Starfall],
    };

    /// <summary>A forest with a rift no front reaches into, blooming half a day at a time; it lets the ash in.</summary>
    public static readonly WeatherClimate Wood = new()
    {
        Kinds = ["overcast", "light-rain", "heavy-rain", "spore-bloom", "abyssal-gloom", "ashfall", "starfall"],
        Fronts = [new("light-rain", 4), new("heavy-rain", 2)],
        Spells =
        [
            new("spore-bloom") { FromHour = 6, SpreadHours = 6, Chance = 0.25, MinHours = 10, MaxHours = 14, EaseHours = 1.5 },
            new("abyssal-gloom") { EveryHours = 0, Within = Rift, OverFronts = true },
        ],
        Skies = [Starfall],
    };

    public static WeatherPlace Crater => new(9000, 700, 5);

    public static WeatherPlace Rift => new(3700, 2400, 20);

    /// <summary>
    /// Seven regions of the continent's own size (2240 × 1400 units, 168 × 105 km) with gaps like its own, in three rows:
    /// the peaks over the vale; the rainlands, the vale and the isle far to the east; the fen, the dunes and the wood. The
    /// height rises northwards over the peaks from 0 to 0.7. The sea lies past x = 6300 but for the isle, and in a bay of
    /// the fen.
    /// </summary>
    public static readonly WeatherTestWorld World = new(
    [
        new("vale", Vale, 0, 0, 2240, 1400),
        new("peaks", Peaks, 0, -1700, 2240, -300),
        new("rainlands", Rainlands, -2484, 0, -244, 1400),
        new("fen", Fen, -2484, 1700, -244, 3100),
        new("dunes", Dunes, 0, 1700, 2240, 3100),
        new("wood", Wood, 2484, 1700, 4724, 3100),
        new("isle", Isle, 7900, 0, 10140, 1400),
    ])
    {
        Height = (_, y) => Math.Max(0, Math.Min(0.7, (-300 - y) / 2000)),
        Land = (x, y) => x < 6300 ? !(x < -2000 && y > 2700) : x is > 7900 and < 10140 && y is > 0 and < 1400,
    };

    /// <summary>The rules over <see cref="World"/>.</summary>
    public static readonly WeatherRules Rules = new(World, Kinds);

    public static WeatherKind Kind(string id) => Kinds.Single(kind => kind.Id == id);

    /// <summary>The steps from a kind down to the clear sky, itself first.</summary>
    public static List<string> Down(string id)
    {
        var steps = new List<string>();
        for (string? step = id; step is not null; step = Kind(step).EasesTo)
            steps.Add(step);
        return steps;
    }

    /// <summary>How many steps lie between two kinds: from the one down to what both ease to, and up to the other.</summary>
    public static int StepsBetween(string a, string b)
    {
        var (from, to) = (Down(a), Down(b));
        var common = from.First(to.Contains);
        return from.IndexOf(common) + to.IndexOf(common);
    }
}

/// <summary>A made-up world: its rectangles, how high it is (0 unless given) and where it is land (everywhere unless given).</summary>
sealed record WeatherTestWorld(IReadOnlyList<WeatherRegion> Regions) : IWeatherWorld
{
    public Func<double, double, double> Height { get; init; } = (_, _) => 0;

    public Func<double, double, bool> Land { get; init; } = (_, _) => true;

    public double UnitsPerKilometre { get; init; } = TestWeather.Units;

    public double HeightAt(double x, double y) => Height(x, y);

    public bool LandAt(double x, double y) => Land(x, y);
}
