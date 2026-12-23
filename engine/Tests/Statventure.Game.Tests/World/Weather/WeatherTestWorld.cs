using Statventure.Game.Data.World.Weather;

namespace Statventure.Game.Tests.World.Weather;

/// <summary>
/// A small made-up world for the weather's rules: eight regions of 160 × 100 km with a gap of 20 km between them, 10 units a kilometre, y to
/// the south, kinds of weather with names of their own and a year of four seasons that aren't alike. Every number here is made up: the
/// game's come with its records.
/// <code>
///   high    peak
///   wet     plain   ruled
///   marsh   dry                far (200 km of sea to its west)
/// </code>
/// </summary>
sealed class WeatherTestWorld(IReadOnlyList<WeatherRegion> regions) : IWeatherWorld
{
    public const double Unit = 10;

    public static readonly WeatherKind Blank = new("blank");

    public static readonly WeatherKind[] Kinds =
    [
        Blank,
        new("cloud") { Rank = 10, Front = Reaches(60, 110, 45), Lasts = new(6, 14, 30) },
        new("drizzle") { EasesTo = "cloud", Rank = 50, Front = Reaches(60, 110, 45), Lasts = new(4, 9, 16), Heights = [new(0.3, "snow")] },
        new("shower") { EasesTo = "drizzle", Rank = 60, Front = Reaches(60, 110, 45), Lasts = new(3, 7, 12), Heights = [new(0.3, "snow")], OffRoadSpeed = 0.8 },
        new("downpour") { EasesTo = "shower", Rank = 70, Front = Reaches(60, 110, 45), Lasts = new(2, 5, 10), Heights = [new(0.3, "snow"), new(0.6, "whiteout")] },
        new("thunder") { EasesTo = "downpour", Rank = 80, Front = Reaches(60, 90, 30), Lasts = new(1.5, 4, 8), Heights = [new(0.3, "snow"), new(0.6, "whiteout")] },
        new("snow") { EasesTo = "cloud", Rank = 55, Front = Reaches(60, 110, 45), Lasts = new(4, 9, 20), Elsewhere = "drizzle", RoadSpeed = 0.9, OffRoadSpeed = 0.7 },
        new("whiteout") { EasesTo = "snow", Rank = 90, Front = Reaches(60, 90, 45), Lasts = new(3, 6, 14), Elsewhere = "shower" },
        new("wind") { Rank = 40, Front = new(50, 100, 40, 60, 10, 20) },
        new("sand") { EasesTo = "wind", Rank = 75, Front = new(50, 90, 30, 45, 8, 18) },
        new("haze") { Rank = 20, Front = Reaches(15, 40, 12), Lasts = new(2, 5, 10) },
        new("reek") { EasesTo = "haze", Rank = 30 },
        new("gloom") { Rank = 200 },
        new("heat") { Rank = 5 },
        new("rime") { Rank = 6 },
        new("lights") { Rank = 7 },
        new("ash") { Rank = 100, Front = new(60, 100, 10, 20, 20, 40) },
        new("cinders") { EasesTo = "ash", Rank = 110, Front = new(250, 250, 0, 0, 24, 48) },
    ];

    /// <summary>The form of a front whose weather lasts for a time: how large, and how fast at most.</summary>
    static WeatherFrontForm Reaches(double low, double high, double fastest) => new(low, high, SpeedHigh: fastest);

    /// <summary>A year of 110 days, and one of a single season that changes nothing.</summary>
    public static readonly WeatherSeason[] Seasons = [new("bloom", 30, 0.05), new("blaze", 20, 0.4), new("leaf", 24), new("ice", 36, -0.2)], Same = [new("always")];

    static readonly WeatherPlace[] Mountain = [new(new(8000, 2900))];

    static readonly Dictionary<string, (int Column, int Row, WeatherClimate Climate)> Drawn = new()
    {
        ["high"] = (0, 0, new()
        {
            Fronts = Counts(("cloud", 1), ("snow", 4), ("whiteout", 3), ("wind", 1)),
            Seasons = By(("blaze", Counts(("cloud", 4), ("snow", 1), ("whiteout", 0))), ("ice", Counts(("snow", 9), ("whiteout", 6)))),
            Spells = [Sky("rime", 12, 20, 8, 10), Sky("lights", 5, 20, 6, 8)],
        }),
        ["peak"] = (1, 0, new() { Fronts = Counts(("cloud", 1), ("drizzle", 1), ("snow", 3), ("whiteout", 1), ("wind", 1)), Spells = [Sky("rime", 8, 20, 8, 10)] }),
        ["wet"] = (0, 1, new()
        {
            Fronts = Counts(("cloud", 2), ("drizzle", 3), ("shower", 3), ("downpour", 2), ("thunder", 3)),
            Seasons = By(("blaze", Counts(("cloud", 0), ("thunder", 9))), ("ice", Counts(("thunder", 0)))),
            Spells = [new("haze") { Per30Days = 9, From = 20, Lasts = new(5, 8.5, 12) }],
        }),
        ["plain"] = (1, 1, new()
        {
            Fronts = Counts(("cloud", 2), ("drizzle", 1), ("shower", 1), ("downpour", 0), ("thunder", 1), ("wind", 2)),
            LettingIn = Counts(("drizzle", 0.6), ("shower", 0.6), ("downpour", 0.6), ("thunder", 0.6)),
            Spells = [Sky("lights", 2, 20, 6, 8)],
        }),
        ["ruled"] = (2, 1, new()
        {
            Fronts = Counts(("cloud", 0), ("drizzle", 0), ("shower", 1), ("downpour", 0), ("thunder", 2)),
            Standing = new(Counts(("drizzle", 40), ("shower", 30), ("downpour", 20), ("thunder", 10))),
            Rule = new("drizzle", "thunder", 1),
        }),
        ["marsh"] = (0, 2, new()
        {
            Fronts = Counts(("cloud", 2), ("drizzle", 2), ("shower", 1), ("haze", 0)),
            Sources = [new("haze", [new(new(800, 2900)), new(new(0, 2900), new(270, 40)), new(new(0, 3300), new(225, 20))], 6) { Seasons = Counts(("leaf", 20), ("ice", 30)), From = 18, Until = 6 }],
            Spells =
            [
                new("haze") { Per30Days = 9, From = 20, Lasts = new(5, 8.5, 12) },
                new("reek") { Per30Days = 15, Seasons = Counts(("blaze", 25), ("ice", 5)), From = 20, Lasts = new(10, 12, 14), Zones = ["fen"] },
                new("gloom") { Always = true, Zones = ["pit"] },
            ],
        }),
        ["dry"] = (1, 2, new()
        {
            Fronts = Counts(("cloud", 0), ("wind", 1), ("sand", 5)),
            Seasons = By(("bloom", Counts(("wind", 4), ("sand", 8)))),
            LettingIn = Counts(("cloud", 0.2), ("drizzle", 0), ("shower", 0), ("downpour", 0), ("thunder", 0.2)),
            Spells = [new("heat") { Per30Days = 4, Seasons = Counts(("blaze", 9), ("ice", 0)), Lasts = new(48, 64, 80), ClearSkyOnly = true }],
        }),
        ["far"] = (4, 2, new()
        {
            Fronts = Counts(("cloud", 2), ("wind", 1), ("ash", 0), ("cinders", 0)),
            Sources = [new("ash", Mountain, 5), new("ash", Mountain, 2) { Wind = new(90, 30) }, new("cinders", Mountain, 1)],
        }),
    };

    /// <summary>Every region as it is drawn above.</summary>
    public static readonly WeatherRegion[] Regions = [.. Drawn.Select(region => Region(region.Key, region.Value.Column, region.Value.Row, region.Value.Climate))];

    public static readonly WeatherWind West = new(270, 30);

    public static WeatherRegion Region(string id, int column, int row, WeatherClimate? climate) =>
        new(id, column * 1800, row * 1200, column * 1800 + 1600, row * 1200 + 1000, climate);

    /// <summary>The rules on these regions, all of them unless given.</summary>
    public static WeatherRules Rules(IReadOnlyList<WeatherRegion>? regions = null, IReadOnlyList<WeatherKind>? kinds = null, WeatherWind? wind = null, IReadOnlyList<WeatherSeason>? seasons = null)
    {
        regions ??= Regions;
        return new(kinds ?? Kinds, "blank", seasons ?? Seasons, regions, wind ?? West, Unit, new WeatherTestWorld(regions));
    }

    /// <summary>The rules on one region alone, as large as the others, at column and row 0.</summary>
    public static WeatherRules Alone(WeatherClimate climate, string id = "plain", WeatherWind? wind = null, IReadOnlyList<WeatherKind>? kinds = null, IReadOnlyList<WeatherSeason>? seasons = null) =>
        Rules([Region(id, 0, 0, climate)], kinds, wind, seasons);

    public static Dictionary<string, double> Counts(params (string Id, double Count)[] counts) => counts.ToDictionary(count => count.Id, count => count.Count);

    /// <summary>What single seasons have in place of the year's counts.</summary>
    public static Dictionary<string, IReadOnlyDictionary<string, double>> By(params (string Season, IReadOnlyDictionary<string, double> Counts)[] seasons) => seasons.ToDictionary(season => season.Season, season => season.Counts);

    static WeatherSpell Sky(string id, double count, double from, double low, double high) =>
        new(id) { Per30Days = count, From = from, Lasts = new(low, (low + high) / 2, high), ClearSkyOnly = true };

    /// <summary>How many steps lie between two weathers: down from the one to the last they share, and up to the other.</summary>
    public static int Apart(string from, string to, IReadOnlyList<WeatherKind>? kinds = null)
    {
        List<string> a = Chain(from, kinds), b = Chain(to, kinds);
        return a.Count + b.Count - 2 * a.Zip(b).TakeWhile(pair => pair.First == pair.Second).Count();
    }

    public static bool Skips(string from, string to) => Apart(from, to) > 1;

    /// <summary>A kind's steps from the lightest to itself; none for the clear sky.</summary>
    public static List<string> Chain(string id, IReadOnlyList<WeatherKind>? kinds = null)
    {
        var chain = new List<string>();
        for (string? at = id == "blank" ? null : id; at is not null; at = (kinds ?? Kinds).Single(kind => kind.Id == at).EasesTo)
            chain.Insert(0, at);
        return chain;
    }

    /// <summary>A place in a region, by the parts of its width and height.</summary>
    public WeatherPoint At(string id, double x, double y)
    {
        var region = regions.Single(region => region.Id == id);
        return new(region.X0 + x * (region.X1 - region.X0), region.Y0 + y * (region.Y1 - region.Y0));
    }

    public string Name(WeatherPoint place) => regions[RegionAt(place)].Id;

    public int RegionAt(WeatherPoint place)
    {
        var best = 0;
        for (var i = 1; i < regions.Count; i++)
            if (Outside(regions[i], place) < Outside(regions[best], place))
                best = i;
        return best;
    }

    /// <summary>The way to the line halfway between the two rectangles.</summary>
    public double DistanceTo(int region, int home, WeatherPoint place)
    {
        double own = Outside(regions[home], place), its = Outside(regions[region], place);
        return Math.Min(its - own, Math.Max(0, (its - Inside(regions[region], place) - own + Inside(regions[home], place)) / 2)) / Unit;
    }

    /// <summary>The first row climbs to the north, from 0 at its south edge to 1; the rest is low.</summary>
    public double HeightAt(int region, WeatherPoint place) => regions[region].Id is "high" or "peak" ? Math.Clamp((1000 - place.Y) / 1000, 0, 1) : 0;

    /// <summary>The marsh has a fen in its western half and in it a pit; there is water north of the fen, and the eastern half is heath.</summary>
    public double InsideZone(int region, string zone, WeatherPoint place)
    {
        if (regions[region].Id != "marsh")
            return double.NegativeInfinity;
        var (x, y) = (place.X - regions[region].X0, place.Y - regions[region].Y0);
        var pit = Math.Min(Math.Min(x - 200, 400 - x), Math.Min(y - 400, 600 - y));
        return zone switch { "pit" => pit, "heath" => x - 800, "fen" => Math.Min(Math.Min(800 - x, y - 100), -pit), _ => double.NegativeInfinity } / Unit;
    }

    static double Outside(WeatherRegion region, WeatherPoint place)
    {
        double x = Math.Max(Math.Max(region.X0 - place.X, 0), place.X - region.X1), y = Math.Max(Math.Max(region.Y0 - place.Y, 0), place.Y - region.Y1);
        return Math.Sqrt(x * x + y * y);
    }

    static double Inside(WeatherRegion region, WeatherPoint place) =>
        Math.Max(0, Math.Min(Math.Min(place.X - region.X0, region.X1 - place.X), Math.Min(place.Y - region.Y0, region.Y1 - place.Y)));
}
