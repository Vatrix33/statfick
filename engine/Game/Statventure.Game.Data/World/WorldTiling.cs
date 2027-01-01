using Statventure.Records;

namespace Statventure.Game.Data.World;

/// <summary>
/// The bake's numbers (record <c>world.tiling</c>, the one entry <c>world/tiling</c>; GM4 step B5): how the regions' heights meet, and
/// how the ground comes down to its waters. The tiles in the pack were baked with them: a change shows after the next bake.
/// How the grounds themselves meet is <see cref="WorldBorders"/>'.
/// </summary>
[Kind("Map tiling")]
[Help("How the map's ground is baked: how the regions' heights meet and how the ground comes down to water. A change shows when the map is baked again.")]
[Record("world.tiling", 1)]
public sealed record WorldTiling
{
    [Field(1)] [Help("How wide the heights of two regions blend, as the borders' blend counts it, in the continent's units.")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public required double HeightBlend { get; init; }
    [Field(2)] [Help("How far from the sea or a lake the ground comes down to it at least, in the continent's units.")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public required double Shore { get; init; }
    [Field(3)] [Help("How far from a river the ground comes down to it at least, in the continent's units.")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public required double Bank { get; init; }
    [Field(4)] [Help("How many metres it comes down over one of the continent's units, where it lies high above the water.")] [Unit("m")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public required double Fall { get; init; }
    [Field(5)] [Help("How deep a river lies in its bed.")] [Unit("m")] [Limits(0, double.PositiveInfinity)] public required double RiverDepth { get; init; }
    [Field(6)] [Help("How far a region's ground goes on under water, in the continent's units.")] [Limits(0, double.PositiveInfinity)] public required double UnderWater { get; init; }
    [Field(7)] [Help("How high a region without ground of its own lies.")] [Unit("m")] public required double BareHeight { get; init; }
    [Field(8)] [Help("How far round a settlement, a site or a region's starting point the lakes and pools of the region's own picture leave dry ground at least, in the continent's units (here and there up to 20 more).")] [Limits(0, double.PositiveInfinity)] public required double DryRound { get; init; }
    [Field(9)] [Help("How far to each side of a road without a bridge they do at least, in the continent's units (here and there up to 8 more).")] [Limits(0, double.PositiveInfinity)] public required double DryRoad { get; init; }
}
