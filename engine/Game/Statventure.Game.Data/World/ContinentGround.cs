namespace Statventure.Game.Data.World;

/// <summary>What the ground is at a point (the old <c>terrainAt</c>).</summary>
public enum ContinentTerrain : byte { Water, Land, River, Road }

/// <summary>What helps a traveller along (the old <c>speedBonus</c>): km/h more everywhere, km/h more on rivers, and whether the horse carriage is driven. Bonuses below 0 count as none.</summary>
public readonly record struct TravelBonus(double All = 0, double River = 0, bool Carriage = false);

/// <summary>Where a zone comes from.</summary>
public enum ContinentZoneKind : byte
{
    /// <summary>A zone of the region's list.</summary>
    Wild,
    Road,

    /// <summary>In a settlement that lets the traveller in.</summary>
    Town,

    /// <summary>At a settlement that doesn't: hostile ground.</summary>
    Closed,

    /// <summary>At a site: a zone of its name.</summary>
    Site,

    /// <summary>Water, the region's sea or lake.</summary>
    Water,
}

/// <summary>A zone as a traveller meets it (the old <c>zoneAt</c>'s answer with all that hangs on it), made once for a region: asking for it takes no memory.</summary>
public sealed class ContinentZone
{
    internal ContinentZone() { }

    public required ContinentZoneKind Kind { get; init; }

    /// <summary>The id the region's list or the closed settlement gives it, which encounters and forage are found by; null on roads, water, in towns and at sites.</summary>
    public string? Id { get; init; }

    /// <summary>Its name as players see it ("Plains - near Town").</summary>
    public required string Name { get; init; }

    /// <summary>The levels of its enemies; null: safe (<see cref="Safe"/>) or unrated.</summary>
    public WorldLevels? Levels { get; init; }

    /// <summary>Whether it is no enemies' ground: roads, water, towns and sites.</summary>
    public bool Safe => Kind is not (ContinentZoneKind.Wild or ContinentZoneKind.Closed);

    /// <summary>How fast one walks there off roads and rivers, in km/h.</summary>
    public required double Speed { get; init; }

    /// <summary>Why the horse carriage can't drive there off the roads, as the map says it; null: it can.</summary>
    public string? CarriageRefusal { get; init; }

    /// <summary>The region's own zone, for a <see cref="ContinentZoneKind.Wild"/> one.</summary>
    public WorldZone? Wild { get; init; }

    public override string ToString() => Name;
}

/// <summary>All the rules say of a point of the continent (<see cref="Continent.GroundAt(WorldPoint, TravelBonus, IReadOnlySet{string}?)"/>).</summary>
/// <param name="Region">The region whose rules hold there.</param>
/// <param name="Local">The point in the region's own units (past its map's edge on the ground between regions).</param>
/// <param name="Terrain">Water, land, a river or a road.</param>
/// <param name="Zone">Its zone.</param>
/// <param name="Place">The settlement there, one that doesn't let the traveller in too; null: none.</param>
/// <param name="Site">The site there, when no settlement is; null: none.</param>
/// <param name="Shape">The part of the zone's ground the point is in, which may have a name of its own (Foxglove Copse); null: none.</param>
/// <param name="River">The river there, by its name; null: none.</param>
/// <param name="Speed">How fast one goes there with the bonus asked with, in km/h.</param>
/// <param name="CarriageRefusal">Why the horse carriage can't go there, as the map says it; null: it can.</param>
public readonly record struct ContinentGround(ContinentRegion Region, WorldPoint Local, ContinentTerrain Terrain, ContinentZone Zone, WorldPlace? Place, WorldSite? Site, WorldShape? Shape,
    string? River, double Speed, string? CarriageRefusal)
{
    /// <summary>Whether one can stand there: everywhere but in water.</summary>
    public bool Passable => Terrain != ContinentTerrain.Water;
}
