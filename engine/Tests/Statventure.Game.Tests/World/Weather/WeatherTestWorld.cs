using Statventure.Game.Data.World.Weather;

namespace Statventure.Game.Tests.World.Weather;

/// <summary>
/// A small made-up world for the weather's rules: eight regions of 160 × 100 km with a gap of 20 km between them, 10 units a kilometre, y to
/// the south, kinds of weather with names of their own. Every number here is made up: the game's come with its records.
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
        new("cloud") { Rank = 10, Front = new(60, 110, 15, 25, 20, 40) },
        new("drizzle") { EasesTo = "cloud", Rank = 50, Front = new(60, 110, 15, 25, 20, 40), Heights = [new(0.3, "snow")] },
        new("shower") { EasesTo = "drizzle", Rank = 60, Front = new(60, 110, 15, 25, 20, 40), Heights = [new(0.3, "snow")], OffRoadSpeed = 0.8 },
        new("downpour") { EasesTo = "shower", Rank = 70, Front = new(60, 110, 15, 25, 20, 40), Heights = [new(0.3, "snow"), new(0.6, "whiteout")] },
        new("thunder") { EasesTo = "downpour", Rank = 80, Front = new(60, 90, 20, 35, 12, 24), Heights = [new(0.3, "snow"), new(0.6, "whiteout")] },
        new("snow") { EasesTo = "cloud", Rank = 55, Front = new(60, 110, 15, 25, 20, 40), Elsewhere = "drizzle", RoadSpeed = 0.9, OffRoadSpeed = 0.7 },
        new("whiteout") { EasesTo = "snow", Rank = 90, Front = new(60, 90, 15, 25, 15, 30), Elsewhere = "shower" },
        new("wind") { Rank = 40, Front = new(50, 100, 40, 60, 10, 20) },
        new("sand") { EasesTo = "wind", Rank = 75, Front = new(50, 90, 30, 45, 8, 18) },
        new("haze") { Rank = 20 },
        new("reek") { EasesTo = "haze", Rank = 30 },
        new("gloom") { Rank = 200 },
        new("heat") { Rank = 5 },
        new("rime") { Rank = 6 },
        new("lights") { Rank = 7 },
        new("ash") { Rank = 100, Front = new(60, 100, 10, 20, 20, 40) },
        new("cinders") { EasesTo = "ash", Rank = 110, Front = new(250, 250, 0, 0, 24, 48) },
    ];

    static readonly Dictionary<string, (int Column, int Row, WeatherClimate Climate)> Drawn = new()
    {
        ["high"] = (0, 0, new()
        {
            Fronts = Counts(("cloud", 1), ("snow", 4), ("whiteout", 3), ("wind", 1)),
            Spells = [Sky("rime", 12, 20, 8, 10), Sky("lights", 5, 20, 6, 8)],
        }),
        ["peak"] = (1, 0, new() { Fronts = Counts(("cloud", 1), ("drizzle", 1), ("snow", 3), ("whiteout", 1), ("wind", 1)), Spells = [Sky("rime", 8, 20, 8, 10)] }),
        ["wet"] = (0, 1, new()
        {
            Fronts = Counts(("cloud", 2), ("drizzle", 3), ("shower", 3), ("downpour", 2), ("thunder", 3)),
            Spells = [new("haze") { Per30Days = 9, From = 20, HoursLow = 5, HoursHigh = 12 }],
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
            Fronts = Counts(("cloud", 2), ("drizzle", 2), ("shower", 1)),
            Spells =
            [
                new("haze") { Per30Days = 9, From = 20, HoursLow = 5, HoursHigh = 12 },
                new("reek") { Per30Days = 15, From = 20, HoursLow = 10, HoursHigh = 14, Zones = ["fen"] },
                new("gloom") { Always = true, Zones = ["pit"] },
            ],
        }),
        ["dry"] = (1, 2, new()
        {
            Fronts = Counts(("cloud", 0), ("wind", 1), ("sand", 5)),
            LettingIn = Counts(("cloud", 0.2), ("drizzle", 0), ("shower", 0), ("downpour", 0), ("thunder", 0.2)),
            Spells = [new("heat") { Per30Days = 4, HoursLow = 48, HoursHigh = 80, ClearSkyOnly = true }],
        }),
        ["far"] = (4, 2, new()
        {
            Fronts = Counts(("cloud", 2), ("wind", 1), ("ash", 0), ("cinders", 0)),
            Sources = [new("ash", new(8000, 2900), 5), new("ash", new(8000, 2900), 2) { Wind = new(90, 30) }, new("cinders", new(8000, 2900), 1)],
        }),
    };

    /// <summary>Every region as it is drawn above.</summary>
    public static readonly WeatherRegion[] Regions = [.. Drawn.Select(region => Region(region.Key, region.Value.Column, region.Value.Row, region.Value.Climate))];

    public static readonly WeatherWind West = new(270, 30);

    public static WeatherRegion Region(string id, int column, int row, WeatherClimate? climate) =>
        new(id, column * 1800, row * 1200, column * 1800 + 1600, row * 1200 + 1000, climate);

    /// <summary>The rules on these regions, all of them unless given.</summary>
    public static WeatherRules Rules(IReadOnlyList<WeatherRegion>? regions = null, IReadOnlyList<WeatherKind>? kinds = null, WeatherWind? wind = null)
    {
        regions ??= Regions;
        return new(kinds ?? Kinds, "blank", regions, wind ?? West, Unit, new WeatherTestWorld(regions));
    }

    /// <summary>The rules on one region alone, as large as the others, at column and row 0.</summary>
    public static WeatherRules Alone(WeatherClimate climate, string id = "plain", WeatherWind? wind = null, IReadOnlyList<WeatherKind>? kinds = null) =>
        Rules([Region(id, 0, 0, climate)], kinds, wind);

    public static Dictionary<string, double> Counts(params (string Id, double Count)[] counts) => counts.ToDictionary(count => count.Id, count => count.Count);

    static WeatherSpell Sky(string id, double count, double from, double low, double high) =>
        new(id) { Per30Days = count, From = from, HoursLow = low, HoursHigh = high, ClearSkyOnly = true };

    /// <summary>How far apart two weathers are: the steps down from each to where their chains part. A change by single steps, or from one chain's lowest step of its own to another's, has at most 1 and 1.</summary>
    public static (int Down, int Up) Apart(string from, string to, IReadOnlyList<WeatherKind>? kinds = null)
    {
        List<string> a = Chain(from, kinds), b = Chain(to, kinds);
        var shared = a.Zip(b).TakeWhile(pair => pair.First == pair.Second).Count();
        return (a.Count - shared, b.Count - shared);
    }

    public static bool Skips(string from, string to) => Apart(from, to) is var (down, up) && (down > 1 || up > 1);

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

    /// <summary>The marsh has a fen in its western half and in it a pit; there is water north of the fen.</summary>
    public string? ZoneAt(int region, WeatherPoint place)
    {
        if (regions[region].Id != "marsh")
            return "land";
        var (x, y) = (place.X - regions[region].X0, place.Y - regions[region].Y0);
        return x >= 800 ? "heath" : y < 100 ? null : x is >= 200 and < 400 && y is >= 400 and < 600 ? "pit" : "fen";
    }

    static double Outside(WeatherRegion region, WeatherPoint place)
    {
        double x = Math.Max(Math.Max(region.X0 - place.X, 0), place.X - region.X1), y = Math.Max(Math.Max(region.Y0 - place.Y, 0), place.Y - region.Y1);
        return Math.Sqrt(x * x + y * y);
    }

    static double Inside(WeatherRegion region, WeatherPoint place) =>
        Math.Max(0, Math.Min(Math.Min(place.X - region.X0, region.X1 - place.X), Math.Min(place.Y - region.Y0, region.Y1 - place.Y)));
}
