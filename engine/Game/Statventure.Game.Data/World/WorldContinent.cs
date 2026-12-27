using Statventure.Audio;
using Statventure.Records;

namespace Statventure.Game.Data.World;

/// <summary>
/// The continent's numbers (record <c>world.continent</c>, the one entry <c>world/continent</c>): the old constants of
/// <c>continent-engine.js</c> and <c>world-engine.js</c> that hold for every region, and where a new hero starts.
/// </summary>
[Kind("Continent")]
[Help("What holds for the whole continent: its land and scale, the speeds of roads, rivers, carriage and caravan, and where a new hero starts.")]
[Record("world.continent", 1)]
public sealed record WorldContinent
{
    [Field(1)] [Help("The continent's land.")] [References(typeof(WorldLand))] public required string Land { get; init; }
    [Field(2)] [Help("How many of the continent's units one unit of a region's own map is.")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public required double Scale { get; init; }
    [Field(3)] [Help("How many of the continent's units a kilometre is.")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public required double UnitsPerKm { get; init; }
    [Field(4)] [Help("How far a region's ground reaches past its own map, in the region's units.")] [Limits(0, double.PositiveInfinity)] public required double Reach { get; init; }
    [Field(5)] [Help("The ground kept round roads and places, whatever the land's picture says.")] public required WorldKeep Keep { get; init; }
    [Field(6)] [Help("How far apart the ends of two roads can be and still be walked across as one, in the continent's units.")] [Limits(0, double.PositiveInfinity)] public required double RoadGap { get; init; }
    [Field(7)] [Help("How fast one walks on a road.")] [Unit("km/h")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public required double RoadSpeed { get; init; }
    [Field(8)] [Help("How fast one crosses a river.")] [Unit("km/h")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public required double RiverSpeed { get; init; }
    [Field(9)] [Help("How many times faster the horse carriage is on a road.")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public required double CarriageRoad { get; init; }
    [Field(10)] [Help("How many times faster the horse carriage is on open ground.")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public required double CarriageOffRoad { get; init; }
    [Field(11)] [Help("How fast the caravan goes.")] [Unit("km/h")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public required double CaravanSpeed { get; init; }
    [Field(12)] [Help("What the caravan costs a kilometre of road, in silver.")] [Limits(0, double.PositiveInfinity)] public required double CaravanFare { get; init; }
    [Field(13)] [Help("The region a new hero starts in, at its starting point.")] [References(typeof(WorldRegion))] public required string StartRegion { get; init; }
    [Field(14)] [Help("When a new hero starts, in minutes from the first midnight (480: 08:00 on day 1).")] [Unit("min")] [Limits(0, double.PositiveInfinity)] public required double StartMinute { get; init; }
    [Field(15)] [Help("The theme of a region without one of its own.")] [References(typeof(ThemeSpec))] public required string FallbackTheme { get; init; }
    [Field(16)] [Help("The battle theme of a region without one of its own.")] [References(typeof(ThemeSpec))] public required string FallbackBattleTheme { get; init; }

    /// <summary>The weather that is the clear sky: what every other eases into in the end, and what a place without weather has.</summary>
    [Field(17)] [Help("The weather that is the clear sky: what is there when no other is, and what every other eases into in the end.")] [References(typeof(WorldWeather))] public required string Clear { get; init; }

    /// <summary>How the painted regions meet (the bake's: GM4 step B5).</summary>
    [Field(18)] [Help("How the painted regions grow into each other (not set: as the map's ground does it).")] public WorldBorders? Borders { get; init; }

    /// <summary>The prevailing wind, which every climate without one of its own has. From the west (GM4 step A3): what drifts comes over the Sunward Coast and leaves by the Bloodstone Coast.</summary>
    [Field(19)] [Help("The wind the weather drifts on (not set: it stands still).")] public WorldWind? Wind { get; init; }

    [Check]
    static void StartsInAChartedRegion(WorldContinent continent, CheckContext check)
    {
        if (check.Data is { } data && WorldTables.Read(data).Regions.TryGetValue(continent.StartRegion, out var region) && region.Uncharted)
            check.Report(RecordPath.Root.Field(nameof(StartRegion)), $"{continent.StartRegion} is uncharted: a new hero needs a region with content to start in");
    }
}

/// <summary>The ground kept round roads and places (record <c>world.keep</c>; the old <c>KEEP</c>), in the continent's units.</summary>
[Record("world.keep", 1)]
[Help("How much ground is kept as land round roads and places, in the continent's units.")]
public sealed record WorldKeep
{
    [Field(1)] [Help("To each side of a road.")] [Limits(0, double.PositiveInfinity)] public required double Road { get; init; }
    [Field(2)] [Help("Round a castle city's middle.")] [Limits(0, double.PositiveInfinity)] public required double CastleCity { get; init; }
    [Field(3)] [Help("Round a town's middle.")] [Limits(0, double.PositiveInfinity)] public required double Town { get; init; }
    [Field(4)] [Help("Round a site, past its own radius.")] [Limits(0, double.PositiveInfinity)] public required double Site { get; init; }
    [Field(5)] [Help("Round the end of a road between two regions.")] [Limits(0, double.PositiveInfinity)] public required double Exit { get; init; }
    [Field(6)] [Help("Round a region's starting point.")] [Limits(0, double.PositiveInfinity)] public required double Start { get; init; }
}

/// <summary>How the painted regions meet (record <c>world.borders</c>; the old <c>BLEND</c>, <c>BEND</c>, <c>INSIDE</c>, <c>CORRIDOR</c>), in the continent's units.</summary>
[Record("world.borders", 1)]
[Help("How the painted regions grow into each other, in the continent's units. The rules' borders are straight and don't follow it.")]
public sealed record WorldBorders
{
    [Field(1)] [Help("How wide two regions' colours blend, to each side of the line they meet at.")] [Limits(0, double.PositiveInfinity)] public required double Blend { get; init; }
    [Field(2)] [Help("How far that line wanders from the straight border.")] [Limits(0, double.PositiveInfinity)] public required double Bend { get; init; }
    [Field(3)] [Help("How far into a region's own map a neighbour's ground can reach.")] [Limits(0, double.PositiveInfinity)] public required double Inside { get; init; }
    [Field(4)] [Help("How far round its roads, rivers and places a region's ground stays its own.")] [Limits(0, double.PositiveInfinity)] public required double Corridor { get; init; }
}

/// <summary>A wind (record <c>world.wind</c>): where it comes from and how far it turns either way.</summary>
[Record("world.wind", 1)]
[Help("A wind: where it blows from, and how far it turns.")]
public sealed record WorldWind
{
    [Field(1)] [Help("Where it blows from: 0 the north, 90 the east, 180 the south, 270 the west.")] [Unit("°")] [Limits(0, 360)] public required double From { get; init; }
    [Field(2)] [Help("How far it turns to either side.")] [Unit("°")] [Limits(0, 180)] public double Spread { get; init; }
}
