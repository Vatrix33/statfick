using Statventure.Game.Data.Battles;
using Statventure.Records;

namespace Statventure.Game.Data.World;

/// <summary>
/// A kind of weather (record <c>world.weather</c>, the kind at <c>world/weather</c>; GM4-12, the user, 2026-12-22: a mod can
/// add one or change one): its name, what it eases into, how it drifts, how it slows travel, what it is on the heights, its
/// look, its sound and what it does in a battle. Everything about a kind is in its one file (GM5-202, the user, 2027-01-01): a mod
/// that changes its battle numbers brings the whole weather. Where it comes and how often is the climates'. No weather at a place is the
/// continent's clear sky (<see cref="WorldContinent.Clear"/>). Only what is decided is set in the game's 23; the rest waits at these defaults.
/// Version 2 (GM5 step A7's numbers) adds what it does in a battle.
/// </summary>
[Kind("Weather", WorldNames.WeatherFolder)]
[Help("A kind of weather: what it eases into, how it drifts, how it slows travel, how it looks and sounds, what it does in a battle. Where it comes is said by the regions' climates.")]
[Record("world.weather", 2)]
public sealed record WorldWeather
{
    [Field(1)] [Help("Its name as players see it.")] public required string Name { get; init; }
    [Field(2)] [Help("Where it comes among the weathers: lower numbers first, the same number by the file's name. The game's are 10, 20, …")] public int Order { get; init; }
    [Field(3)] [Help("Which weather shows where two are over one place, however they came (fronts, spells, standing weather): the higher rank.")] public int Rank { get; init; }
    [Field(4)] [Help("What it eases into as it passes or grows old (not set: clear skies).")] [References(typeof(WorldWeather))] public string? EasesTo { get; init; }

    /// <summary>What it is over a region whose climate doesn't have it, tried before it steps down what it eases into; null: only the steps down.</summary>
    [Field(5)] [Help("What it is instead over a region whose climate doesn't have it (not set, or that one isn't had either: the first it eases into that is).")] [References(typeof(WorldWeather))] public string? Elsewhere { get; init; }

    /// <summary>How it drifts over the continent; null: it doesn't (it lies over a region, or is only the edge of another).</summary>
    [Field(6)] [Help("How it drifts over the continent as a front (not set: it doesn't drift).")] public WorldFront? Front { get; init; }

    /// <summary>How long a front's own, heaviest step stays where its middle passes; the front's speed then follows from its size. Null: the front says its speed and life itself.</summary>
    [Field(7)] [Help("How long it stays where the middle of a front of it passes (not set: as the front's speed and life make it).")] public WorldLasts? Lasts { get; init; }
    [Field(8)] [Help("How fast one travels on roads in it, against a clear day (1: as fast).")] [Limits(0, 10, MinExclusive = true)] public double RoadSpeed { get; init; } = 1;
    [Field(9)] [Help("How fast one travels off the roads in it, against a clear day (1: as fast).")] [Limits(0, 10, MinExclusive = true)] public double OffRoadSpeed { get; init; } = 1;
    [Field(10)] [Help("What it is instead on high ground, from the lowest height up (rain is snow on the mountain).")] public IReadOnlyList<WorldWeatherHeight> Heights { get; init; } = [];

    /// <summary>The name of its look on the map (its mark comes with the map's weather, GM4 step D6).</summary>
    [Field(11)] [Help("How it looks on the map (not set: it isn't drawn).")] public string? Look { get; init; }

    /// <summary>The name of its sound (its mark comes with the held sounds, GM4 step E2).</summary>
    [Field(12)] [Help("How it sounds (not set: it is silent).")] public string? Sound { get; init; }

    /// <summary>What it does to everybody in a battle in the open; null: nothing (<see cref="BattleWeathers"/>).</summary>
    [Field(13)] [Help("What it does in a battle in the open, to everybody in it (not set: nothing).")] public WeatherInBattle? InBattle { get; init; }

    /// <summary>Version 1 (GM4 step A5): nothing of what it does in a battle.</summary>
    [Record("world.weather", 1)]
    public sealed record V1
    {
        [Field(1)] public required string Name { get; init; }
        [Field(2)] public int Order { get; init; }
        [Field(3)] public int Rank { get; init; }
        [Field(4)] public string? EasesTo { get; init; }
        [Field(5)] public string? Elsewhere { get; init; }
        [Field(6)] public WorldFront? Front { get; init; }
        [Field(7)] public WorldLasts? Lasts { get; init; }
        [Field(8)] public double RoadSpeed { get; init; } = 1;
        [Field(9)] public double OffRoadSpeed { get; init; } = 1;
        [Field(10)] public IReadOnlyList<WorldWeatherHeight> Heights { get; init; } = [];
        [Field(11)] public string? Look { get; init; }
        [Field(12)] public string? Sound { get; init; }

        public WorldWeather Upgrade() => new()
        {
            Name = Name, Order = Order, Rank = Rank, EasesTo = EasesTo, Elsewhere = Elsewhere, Front = Front, Lasts = Lasts,
            RoadSpeed = RoadSpeed, OffRoadSpeed = OffRoadSpeed, Heights = Heights, Look = Look, Sound = Sound,
        };
    }

    [Check]
    static void Named(WorldWeather weather, CheckContext check) => WorldNames.CheckName(weather.Name, check);

    [Check]
    static void HeightsGoUp(WorldWeather weather, CheckContext check)
    {
        for (var i = 1; i < weather.Heights.Count; i++)
            if (weather.Heights[i].Above <= weather.Heights[i - 1].Above)
                check.Report(RecordPath.Root.Field(nameof(Heights)).Index(i).Field(nameof(WorldWeatherHeight.Above)), "the heights go from the lowest up: this one isn't above the one before it");
    }

    /// <summary>A front goes one of two ways: the weather says how long it lasts, and the front no more than the fastest it may go; or the front says its speed and its life.</summary>
    [Check]
    static void AFrontGoesOneWay(WorldWeather weather, CheckContext check)
    {
        if (weather.Front is not { } front)
            return;
        var at = RecordPath.Root.Field(nameof(Front));
        (double? Value, string Field, string What)[] numbers =
        [
            (front.SpeedLow, nameof(WorldFront.SpeedLow), "least speed"), (front.SpeedHigh, nameof(WorldFront.SpeedHigh), "greatest speed"),
            (front.LifeLow, nameof(WorldFront.LifeLow), "shortest life"), (front.LifeHigh, nameof(WorldFront.LifeHigh), "longest life"),
        ];
        // The greatest speed goes with either: the fastest it may go, or the most it is drawn up to.
        var own = numbers.Where(n => n.Value is not null && n.Field != nameof(WorldFront.SpeedHigh)).ToList();
        if (weather.Lasts is not null)
        {
            foreach (var (_, field, what) in own)
                check.Report(at.Field(field), $"the weather says how long it lasts, which decides the front's speed and life: leave the {what} out, or the weather's \"lasts\"");
            if (front.SpeedHigh is not > 0)
                check.Report(at.Field(nameof(WorldFront.SpeedHigh)), "the weather says how long it lasts, so the front needs the fastest it may go, above 0");
        }
        else if (own.Count == 0)
            check.Report(at, "neither how long the weather lasts nor the front's speed and life is set: set the weather's \"lasts\", or the front's least and greatest speed and its shortest and longest life");
        else
            foreach (var (_, field, what) in numbers.Where(n => n.Value is null))
                check.Report(at.Field(field), $"the front has no {what}: without the weather's \"lasts\" it needs its speed and its life whole");
    }

    /// <summary>What it eases into, step by step, ends at the clear sky: no weather comes twice.</summary>
    [Check]
    static void EasesToAnEnd(WorldWeather weather, CheckContext check)
    {
        if (weather.EasesTo is not { } next || check.Data is not { } data)
            return;
        var world = WorldTables.Read(data);
        var steps = new List<string>();
        for (var at = next; at is not null; at = world.EasesInto(at))
        {
            if (steps.Contains(at, StringComparer.Ordinal))
            {
                check.Report(RecordPath.Root.Field(nameof(EasesTo)), $"it never ends: {string.Join(", then ", steps)}, then {at} again");
                return;
            }
            steps.Add(at);
        }
    }

    /// <summary>What it is elsewhere leads on: neither that way nor by easing does a weather come twice.</summary>
    [Check]
    static void ElsewhereLeadsOn(WorldWeather weather, CheckContext check)
    {
        if (weather.Elsewhere is not { } next || check.Data is not { } data)
            return;
        var kinds = WorldTables.Read(data).Weather;
        var steps = new List<string>();
        var ended = new HashSet<string>(StringComparer.Ordinal);
        if (Again(next) is { } again)
            check.Report(RecordPath.Root.Field(nameof(Elsewhere)), $"it leads in a circle: {string.Join(", then ", steps)}, then {again} again");

        // The weather met twice on the way on from here, or null.
        string? Again(string at)
        {
            if (steps.Contains(at, StringComparer.Ordinal))
                return at;
            if (ended.Contains(at) || !kinds.TryGetValue(at, out var kind))
                return null;
            steps.Add(at);
            foreach (var to in new[] { kind.Elsewhere, kind.EasesTo })
                if (to is not null && Again(to) is { } met)
                    return met;
            steps.RemoveAt(steps.Count - 1);
            ended.Add(at);
            return null;
        }
    }
}

/// <summary>How long a weather stays (record <c>world.lasts</c>), in hours: each time's length is drawn, most often near the usual and seldom near the ends (GM4-22 and GM4-56, the user, 2026-12-22).</summary>
[Record("world.lasts", 1)]
[Help("How long it lasts: most often about the usual time, seldom near the shortest or the longest.")]
public sealed record WorldLasts
{
    [Field(1)] [Help("The shortest.")] [Unit("h")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public required double Least { get; init; }
    [Field(2)] [Help("The usual.")] [Unit("h")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public required double Usual { get; init; }
    [Field(3)] [Help("The longest (more than 24: days).")] [Unit("h")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public required double Most { get; init; }

    [Check]
    static void InOrder(WorldLasts lasts, CheckContext check)
    {
        if (lasts.Usual < lasts.Least)
            check.Report(RecordPath.Root.Field(nameof(Usual)), "the usual time is below the shortest");
        if (lasts.Most < lasts.Usual)
            check.Report(RecordPath.Root.Field(nameof(Most)), "the longest time is below the usual one");
    }
}

/// <summary>
/// How a weather drifts (record <c>world.front</c>): each front's radius, speed and life are drawn between the two numbers of
/// each. Of a weather that says how long it lasts (<see cref="WorldWeather.Lasts"/>) a front has only its radius and the
/// fastest it may go (<see cref="SpeedHigh"/>).
/// </summary>
[Record("world.front", 1)]
[Help("How large, how fast and how long a front of this weather is: each front's are drawn between the least and the most. When the weather says how long it lasts, only the size and the greatest speed are set.")]
public sealed record WorldFront
{
    [Field(1)] [Help("The least radius.")] [Unit("km")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public required double RadiusLow { get; init; }
    [Field(2)] [Help("The greatest radius.")] [Unit("km")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public required double RadiusHigh { get; init; }
    [Field(3)] [Help("The least speed (0: it stands still; not set with the weather's \"lasts\").")] [Unit("km/h")] [Limits(0, double.PositiveInfinity)] public double? SpeedLow { get; init; }
    [Field(4)] [Help("The greatest speed; with the weather's \"lasts\" the fastest it may go.")] [Unit("km/h")] [Limits(0, double.PositiveInfinity)] public double? SpeedHigh { get; init; }
    [Field(5)] [Help("The shortest life (not set with the weather's \"lasts\").")] [Unit("h")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public double? LifeLow { get; init; }
    [Field(6)] [Help("The longest life (not set with the weather's \"lasts\").")] [Unit("h")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public double? LifeHigh { get; init; }

    [Check]
    static void InOrder(WorldFront front, CheckContext check)
    {
        foreach (var (low, high, field, what) in new[]
        {
            (front.RadiusLow, front.RadiusHigh, nameof(RadiusHigh), "radius"),
            (front.SpeedLow, front.SpeedHigh, nameof(SpeedHigh), "speed"),
            (front.LifeLow, front.LifeHigh, nameof(LifeHigh), "life"),
        })
            if (high < low)
                check.Report(RecordPath.Root.Field(field), $"the most {what} is below the least");
    }
}

/// <summary>What a weather is from a height up (record <c>world.weather-height</c>); a season moves the height (<see cref="WorldSeason.SnowLine"/>).</summary>
[Record("world.weather-height", 1)]
[Help("What the weather is instead from a height up.")]
public sealed record WorldWeatherHeight
{
    [Field(1)] [Help("The height, from 0 (the lowland) to 1 (the highest ground).")] [Limits(0, 1)] public required double Above { get; init; }
    [Field(2)] [Help("What it is from there up.")] [References(typeof(WorldWeather))] public required string Becomes { get; init; }
}
