using Statventure.Records;

namespace Statventure.Game.Data.World;

/// <summary>
/// A zone of a region (record <c>world.zone</c>; the old <c>zoneAt</c>, <c>speedAt</c> and the encounter profiles' levels): the
/// first of the region's zones with a shape at a point holds it, and the last, with no shape, takes the rest. Roads,
/// settlements and sites come before every zone. Encounters and forage are other records' by the region's and zone's ids.
/// </summary>
[Record("world.zone", 1)]
[Help("A zone of the region: its name, where it is, how fast one walks there and the levels of its enemies. A point is in the first zone that has it; the last zone has no shapes and takes the rest.")]
public sealed record WorldZone
{
    [Field(1)] [Help("Its id, unlike the region's other zones': small letters, digits and '-'.")] public required string Id { get; init; }
    [Field(2)] [Help("Its name as players see it.")] public required string Name { get; init; }
    [Field(3)] [Help("Where it is: any of these shapes (none: everything the zones before it leave, only for the last zone).")] public IReadOnlyList<WorldShape> Shapes { get; init; } = [];
    [Field(4)] [Help("How fast one walks there.")] [Unit("km/h")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public double Speed { get; init; } = 5;
    [Field(5)] [Help("Whether the horse carriage can drive there off the roads.")] public bool Carriage { get; init; }
    [Field(6)] [Help("The levels of its enemies (not set: unrated).")] public WorldLevels? Levels { get; init; }

    /// <summary>The zone within the region's <see cref="WorldRegion.NearTown"/> of a settlement ("Plains - near Town"); null: the same there.</summary>
    [Field(7)] [Help("What differs near a settlement, where the zone is called \"… - near Town\" (not set: nothing does).")] public WorldNearTown? NearTown { get; init; }

    /// <summary>What the land is to the classes that read it (Ley Lines, Plunder); null until those classes are ported (GM8).</summary>
    [Field(8)] [Help("What the land counts as for the classes that read it (not set: nothing).")]
    [Choices("forest", "water", "mountains", "plains", "marsh", "volcanic", "snow", "storm", "rift", "holy")]
    public string? Land { get; init; }
    [Field(9)] [Help("What the map's location line says instead of the zone's name (Grassy plains; not set: the name). A shape's own name comes before it.")] public string? PlaceName { get; init; }

    [Check]
    static void Named(WorldZone zone, CheckContext check)
    {
        WorldNames.CheckId(zone.Id, "a zone", check);
        WorldNames.CheckName(zone.Name, check);
    }
}

/// <summary>What differs in a zone near a settlement (record <c>world.near-town</c>).</summary>
[Record("world.near-town", 1)]
[Help("What differs in the zone near a settlement.")]
public sealed record WorldNearTown
{
    [Field(1)] [Help("The levels of its enemies there (not set: unrated).")] public WorldLevels? Levels { get; init; }
}
