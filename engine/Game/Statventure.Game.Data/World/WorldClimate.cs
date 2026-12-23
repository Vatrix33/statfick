using Statventure.Records;

namespace Statventure.Game.Data.World;

/// <summary>
/// A climate (record <c>world.climate</c>, the kind at <c>world/climates</c>): which weathers a region's sky can have, how many
/// fronts of each are born there over the year and in each season, how much of others' it lets in, what stands or comes over it
/// by itself, and the rules that hold whatever comes. Regions name it (<see cref="WorldRegion.Climate"/>); an empty one is always clear. The game's
/// numbers come from the table of real climates (Tools/Scripts/make-climates.sh); the one rule decided is Stormwake's (WX15).
/// </summary>
[Kind("Climate", WorldNames.ClimatesFolder)]
[Help("A climate: which weathers a region has, how often, and the rules that always hold there.")]
[Record("world.climate", 1)]
public sealed record WorldClimate
{
    /// <summary>The weathers fronts can bring, each with the fronts born there in 30 days; 0: only as the edge of another. A spell's or a standing weather needn't be here.</summary>
    [Field(1)] [Help("The weathers fronts can bring here, each with how many fronts of it are born here in 30 days (0: only as the edge of a heavier one, or from other regions). What a weather eases into has to be listed too; a spell's weather needn't be.")]
    [References(typeof(WorldWeather), Keys = true)] [Limits(0, double.PositiveInfinity)]
    public IReadOnlyDictionary<string, double> Fronts { get; init; } = new Dictionary<string, double>();

    /// <summary>What differs in a season, by the season's id. What a season doesn't list is as in the year; a weather in <see cref="Fronts"/> is the climate's all year, also with 0 in a season.</summary>
    [Field(2)] [Help("What is different in a season, by season (a season that isn't listed is like the rest of the year).")]
    [References(typeof(WorldSeason), Keys = true)]
    public IReadOnlyDictionary<string, WorldClimateSeason> Seasons { get; init; } = new Dictionary<string, WorldClimateSeason>();
    [Field(3)] [Help("How much of the fronts from other regions it lets in, by weather, from 0 (none) to 1 (all; what isn't listed is let in).")]
    [References(typeof(WorldWeather), Keys = true)] [Limits(0, 1)]
    public IReadOnlyDictionary<string, double> LettingIn { get; init; } = new Dictionary<string, double>();
    [Field(4)] [Help("Weather that stands over the region and only grows and lessens (not set: none).")] public WorldStanding? Standing { get; init; }
    [Field(5)] [Help("A rule that holds whatever comes (not set: none).")] public WorldClimateRule? Rule { get; init; }
    [Field(6)] [Help("Weather that comes over the region by itself, without a front: fog by night, a drought, a rare night's sky.")] public IReadOnlyList<WorldSpell> Spells { get; init; } = [];
    [Field(7)] [Help("Places fronts are born at, such as a volcano.")] public IReadOnlyList<WorldWeatherSource> Sources { get; init; } = [];
    [Field(8)] [Help("The wind the fronts born here drift on (not set: the continent's).")] public WorldWind? Wind { get; init; }

    /// <summary>A sky with a step has the ones below it: a storm can't pass without what it eases into.</summary>
    [Check]
    static void HasTheStepsBelow(WorldClimate climate, CheckContext check)
    {
        if (climate.Fronts.Count == 0 || check.Data is not { } data)
            return;
        var world = WorldTables.Read(data);
        foreach (var name in climate.Fronts.Keys)
            if (world.Weather.TryGetValue(name, out var kind) && kind.EasesTo is { } below && below != world.Continent?.Clear && !climate.Fronts.ContainsKey(below))
                check.Report(RecordPath.Root.Field(nameof(Fronts)).Key(name), $"\"{name}\" eases into \"{below}\", which the climate doesn't have: list \"{below}\" too (0 if none are born here)");
    }

    /// <summary>What a season brings is among the climate's own fronts, which say all it ever has.</summary>
    [Check]
    static void ASeasonHasTheClimatesFronts(WorldClimate climate, CheckContext check)
    {
        foreach (var (season, own) in climate.Seasons)
            foreach (var name in own.Fronts.Keys.Where(n => !climate.Fronts.ContainsKey(n)))
                check.Report(RecordPath.Root.Field(nameof(Seasons)).Key(season).Field(nameof(WorldClimateSeason.Fronts)).Key(name), $"\"{name}\" isn't among the climate's own fronts: list it there too (0 if none are born here in the other seasons)");
    }

    /// <summary>The rule's least weather is reached from its most by easing: the two are of one chain.</summary>
    [Check]
    static void RuleIsOneChain(WorldClimate climate, CheckContext check)
    {
        if (climate.Rule is not { } rule || check.Data is not { } data)
            return;
        var world = WorldTables.Read(data);
        if (!world.Weather.ContainsKey(rule.AtLeast) || !world.Weather.ContainsKey(rule.AtMost))
            return;
        var passed = new HashSet<string>(StringComparer.Ordinal);
        for (var at = rule.AtMost; at is not null && passed.Add(at); at = world.EasesInto(at))
            if (at == rule.AtLeast)
                return;
        check.Report(RecordPath.Root.Field(nameof(Rule)).Field(nameof(WorldClimateRule.AtLeast)), $"\"{rule.AtMost}\" never eases into \"{rule.AtLeast}\": the least and the most have to be steps of one weather");
    }
}

/// <summary>What a climate has otherwise in a season (record <c>world.climate-season</c>): plain numbers in the place of the year's, no factors.</summary>
[Record("world.climate-season", 1)]
[Help("What is different in the season. What isn't listed is as in the rest of the year.")]
public sealed record WorldClimateSeason
{
    [Field(1)] [Help("How many fronts of a weather are born here in 30 days of this season, instead of the climate's own number. Only weathers the climate's own fronts list.")]
    [References(typeof(WorldWeather), Keys = true)] [Limits(0, double.PositiveInfinity)]
    public IReadOnlyDictionary<string, double> Fronts { get; init; } = new Dictionary<string, double>();
}

/// <summary>Weather that stands over a region (record <c>world.standing</c>): its strength wanders between values drawn every so many hours.</summary>
[Record("world.standing", 1)]
[Help("Weather that stands over the region: its strength wanders, and each step has its share of the time.")]
public sealed record WorldStanding
{
    [Field(1)] [Help("Each step's share of the time, by weather.")] [References(typeof(WorldWeather), Keys = true)] [Limits(0, double.PositiveInfinity)]
    public required IReadOnlyDictionary<string, double> Shares { get; init; }
    [Field(2)] [Help("How often a new strength is drawn.")] [Unit("h")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public double Hours { get; init; } = 8;
}

/// <summary>A rule of a climate that holds whatever comes (record <c>world.climate-rule</c>; WX15's: Stormwake always rains, heavier at night).</summary>
[Record("world.climate-rule", 1)]
[Help("The region always has one of these weathers, from the least to the most, and heavier ones by night.")]
public sealed record WorldClimateRule
{
    [Field(1)] [Help("The least it ever has.")] [References(typeof(WorldWeather))] public required string AtLeast { get; init; }
    [Field(2)] [Help("The most it ever has.")] [References(typeof(WorldWeather))] public required string AtMost { get; init; }
    [Field(3)] [Help("How many steps heavier it is by night.")] [Limits(0, 10)] public int NightSteps { get; init; }

    /// <summary>When the rule's night begins (20:00 to 05:00: GM4-24, the user, 2026-12-22).</summary>
    [Field(4)] [Help("The hour its night begins.")] [Unit("h")] [Limits(0, 24)] public double NightFrom { get; init; } = 20;
    [Field(5)] [Help("The hour its night ends.")] [Unit("h")] [Limits(0, 24)] public double NightUntil { get; init; } = 5;
}

/// <summary>Weather that comes over a region by itself (record <c>world.spell</c>): fog by night, a drought of days, the Rift's gloom, a night's sky.</summary>
[Record("world.spell", 1)]
[Help("Weather that comes over the region by itself, without a front.")]
public sealed record WorldSpell
{
    [Field(1)] [Help("The weather.")] [References(typeof(WorldWeather))] public required string Weather { get; init; }
    [Field(2)] [Help("How often it comes in 30 days.")] [Limits(0, double.PositiveInfinity)] public double Per30Days { get; init; }

    /// <summary>How often in 30 days of a season, by the season's id, instead of <see cref="Per30Days"/>; 0: not in it.</summary>
    [Field(3)] [Help("How often it comes in 30 days of a season, by season (0: not in it; a season that isn't listed: as often as above).")]
    [References(typeof(WorldSeason), Keys = true)] [Limits(0, double.PositiveInfinity)]
    public IReadOnlyDictionary<string, double> Seasons { get; init; } = new Dictionary<string, double>();
    [Field(4)] [Help("Whether it is always there.")] public bool Always { get; init; }
    [Field(5)] [Help("The hour it comes at (not set: any).")] [Unit("h")] [Limits(0, 24)] public double? From { get; init; }
    [Field(6)] [Help("How long it lasts each time (not set only when it is always there).")] public WorldLasts? Lasts { get; init; }
    [Field(7)] [Help("The ids of the region's zones it lies over (none: the whole region).")] public IReadOnlyList<string> Zones { get; init; } = [];
    [Field(8)] [Help("Whether it shows only where the sky would be clear.")] public bool ClearSkyOnly { get; init; }
    [Field(9)] [Help("Whether it comes at the same times in every region that has it (a blood moon).")] public bool SameEverywhere { get; init; }

    [Check]
    static void Ends(WorldSpell spell, CheckContext check)
    {
        if (!spell.Always && spell.Lasts is null)
            check.Report(RecordPath.Root.Field(nameof(Lasts)), "how long it lasts isn't set: set it, or that it is always there");
    }
}

/// <summary>
/// Places fronts are born at (record <c>world.weather-source</c>): Cinder Isle's volcano, or a coast fog drifts in from
/// (GM4-20, the user, 2026-12-22). Each front is born at one of the places, drawn for it.
/// </summary>
[Record("world.weather-source", 1)]
[Help("Where fronts of a weather are born: a volcano, a stretch of coast.")]
public sealed record WorldWeatherSource
{
    [Field(1)] [Help("The weather.")] [References(typeof(WorldWeather))] public required string Weather { get; init; }
    [Field(2)] [Help("The places. Each front is born at one of them, drawn for it.")] public required IReadOnlyList<WorldSourcePlace> Places { get; init; }
    [Field(3)] [Help("How many fronts are born there in 30 days, at all the places together.")] [Limits(0, double.PositiveInfinity)] public double Per30Days { get; init; }

    /// <summary>How many in 30 days of a season, by the season's id, instead of <see cref="Per30Days"/>; 0: none in it.</summary>
    [Field(4)] [Help("How many are born there in 30 days of a season, by season (0: none in it; a season that isn't listed: as many as above).")]
    [References(typeof(WorldSeason), Keys = true)] [Limits(0, double.PositiveInfinity)]
    public IReadOnlyDictionary<string, double> Seasons { get; init; } = new Dictionary<string, double>();
    [Field(5)] [Help("The hour of the day they begin to be born at (not set: any time).")] [Unit("h")] [Limits(0, 24)] public double? From { get; init; }
    [Field(6)] [Help("The hour of the day they are born until; before the first one: until that hour of the next day (not set: any time).")] [Unit("h")] [Limits(0, 24)] public double? Until { get; init; }
    [Field(7)] [Help("The wind they drift on (not set: the climate's).")] public WorldWind? Wind { get; init; }

    [Check]
    static void HasPlaces(WorldWeatherSource source, CheckContext check)
    {
        if (source.Places.Count == 0)
            check.Report(RecordPath.Root.Field(nameof(Places)), "there is no place: fronts need at least one to be born at");
    }

    /// <summary>The hours are a part of the day: both, or neither for all of it.</summary>
    [Check]
    static void HasBothHours(WorldWeatherSource source, CheckContext check)
    {
        if (source.From is null != source.Until is null)
            check.Report(RecordPath.Root.Field(source.From is null ? nameof(From) : nameof(Until)), "only one of the two hours is set: set both, or neither for any time of the day");
        else if (source.From % 24 == source.Until % 24 && source.From is not null)
            check.Report(RecordPath.Root.Field(nameof(Until)), "the two are the same hour of the day: set neither for any time");
    }
}

/// <summary>A place of a source (record <c>world.source-place</c>): where, and the wind that blows from there.</summary>
[Record("world.source-place", 1)]
[Help("A place fronts are born at.")]
public sealed record WorldSourcePlace
{
    [Field(1)] [Help("Where, in the region's units.")] public required WorldPoint At { get; init; }
    [Field(2)] [Help("The wind that takes fronts from here (not set: the source's).")] public WorldWind? Wind { get; init; }
}
