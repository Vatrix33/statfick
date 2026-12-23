namespace Statventure.Game.Data.World.Weather;

// The weather's rules (GM4 step A3; Docs/Game/World.md, "The weather" and "How it works", A3). What this folder reads is
// plain data (these types), not records: the records world.weather and world.climate are step A5's, their numbers step
// B10's, and both are turned into these types. Nothing here names a kind of weather or a region (GM4-11, GM4-12).

/// <summary>
/// A kind of weather: its name, the step it eases to, what the cold and the warmth make of it, how it slows travel and,
/// when it moves over the land, how large, fast and lasting its fronts are. The one kind that eases to nothing is the
/// clear sky.
/// </summary>
public sealed record WeatherKind
{
    /// <summary>The id everything names it by ("heavy-rain"); the draws hash it, so renaming a kind changes its weather.</summary>
    public required string Id { get; init; }

    /// <summary>Its name as players see it.</summary>
    public required string Name { get; init; }

    /// <summary>The next lighter kind, which it eases to (WX8, WX9); null for the clear sky alone.</summary>
    public string? EasesTo { get; init; }

    /// <summary>What it is instead in a region that doesn't have it, when that region has the other: snow is rain where it never snows. Null: it just eases.</summary>
    public string? Thaws { get; init; }

    /// <summary>
    /// What it is on high ground, by height: rain is snow above the snow line. The highest one reached holds. A climate without
    /// the cold form keeps the kind as it is. The line is sharp: who crosses it walks from rain into snow.
    /// </summary>
    public IReadOnlyList<WeatherFreeze> Freezes { get; init; } = [];

    /// <summary>How wide its ring round a heavier front is against the other steps' (1), from 0.1 to 10.</summary>
    public double Ring { get; init; } = 1;

    /// <summary>The speed on roads under it, a share of the usual one (1: not slowed; WX5, WX14).</summary>
    public double RoadSpeed { get; init; } = 1;

    /// <summary>The speed off the roads under it, a share of the usual one.</summary>
    public double OffRoadSpeed { get; init; } = 1;

    /// <summary>Its fronts' size, speed and life; null for a kind that doesn't move (fog, frost, the night's skies).</summary>
    public WeatherFrontShape? Front { get; init; }
}

/// <summary>From the height <paramref name="FromHeight"/> up a kind is <paramref name="Kind"/> instead.</summary>
public sealed record WeatherFreeze(double FromHeight, string Kind);

/// <summary>
/// The ranges a kind's fronts are drawn from, evenly: the radius in kilometres, the speed in km/h and the life in hours.
/// </summary>
public sealed record WeatherFrontShape(double MinRadius, double MaxRadius, double MinSpeed, double MaxSpeed, double MinHours, double MaxHours)
{
    /// <summary>
    /// How much of the front's strength the lighter steps round its middle take, between 0 and 1; the rest is the kind
    /// itself. The steps share it by their <see cref="WeatherKind.Ring"/>. A kind that eases straight to the clear sky has none.
    /// </summary>
    public double Edge { get; init; } = 0.4;

    /// <summary>Whether it is born small and grows to its radius (an eruption's cloud).</summary>
    public bool Spreads { get; init; }
}
