using Statventure.Records;

namespace Statventure.Game.Data.World;

/// <summary>
/// A settlement of a region (record <c>world.place</c>; the old modules' <c>settlements</c>): a town or a castle city, where it
/// is, who it lets in and where its boat goes. Its id is the world's (a save's caravans and boats name it), so no two places
/// of any regions share one. Its services (guild, shops) are other records' by its id.
/// </summary>
[Record("world.place", 1)]
[Help("A settlement: a town or a castle city.")]
public sealed record WorldPlace
{
    /// <summary>The reach of a place, in local units (the old 32).</summary>
    public const double DefaultRadius = 32;

    [Field(1)] [Help("Its id, which saves and quests name it by: small letters, digits and '-', unlike any other settlement's or site's in the world.")] public required string Id { get; init; }
    [Field(2)] [Help("Its name as players see it.")] public required string Name { get; init; }
    [Field(3)] [Help("What it is. A castle city has a caravan; both are drawn with the game's models for their kind.")]
    [Choices(WorldNames.Town, WorldNames.CastleCity)]
    public string Kind { get; init; } = WorldNames.Town;
    [Field(4)] [Help("Where its middle is, in the region's units.")] public required WorldPoint At { get; init; }
    [Field(5)] [Help("How near its middle counts as being in it, in the region's units.")] [Limits(0, double.PositiveInfinity, MinExclusive = true)]
    public double Radius { get; init; } = DefaultRadius;

    /// <summary>Who may enter and what the place is to the others (Nocturne Keep); null: everyone may.</summary>
    [Field(6)] [Help("Who it lets in, and what the others find there (not set: it lets everyone in).")] public WorldPlaceAccess? Access { get; init; }

    /// <summary>The boat that leaves here; null: none.</summary>
    [Field(7)] [Help("The boat that leaves here (not set: none).")] public WorldBoat? Boat { get; init; }

    /// <summary>The name of a model of its own (its mark comes with the map's models); null: its region's for its kind, else its kind's (<see cref="WorldTables.ModelIn"/>).</summary>
    [Field(8)] [Help("A model of its own on the map (not set: the one its kind has).")] public string? Model { get; init; }

    [Check]
    static void Named(WorldPlace place, CheckContext check)
    {
        WorldNames.CheckId(place.Id, "a settlement", check);
        WorldNames.CheckName(place.Name, check);
    }
}

/// <summary>A place only one class may enter (record <c>world.place-access</c>; the old <c>requiresClass</c> and the zone "Vampire Citadel").</summary>
[Record("world.place-access", 1)]
[Help("A settlement only one class may enter: for everyone else it is a hostile zone.")]
public sealed record WorldPlaceAccess
{
    [Field(1)] [Help("The id of the class it lets in (vampire).")] public required string Class { get; init; }
    [Field(2)] [Help("The id of the zone the others find there.")] public required string Zone { get; init; }
    [Field(3)] [Help("That zone's name as players see it.")] public required string Name { get; init; }
    [Field(4)] [Help("That zone's levels (not set: unrated).")] public WorldLevels? Levels { get; init; }
    [Field(5)] [Help("What the map's location line adds to the settlement's name for the others (Hostile to non-Vampires).")] public string Note { get; init; } = "";

    [Check]
    static void Named(WorldPlaceAccess access, CheckContext check)
    {
        if (string.IsNullOrWhiteSpace(access.Class))
            check.Report(RecordPath.Root.Field(nameof(Class)), "the class it lets in isn't named");
        if (!WorldNames.IsId(access.Zone))
            check.Report(RecordPath.Root.Field(nameof(Zone)), $"\"{access.Zone}\" isn't a zone's id (small letters a–z, digits and '-')");
        WorldNames.CheckName(access.Name, check);
    }
}

/// <summary>A boat's trip (record <c>world.boat</c>; the old <c>boat</c>): to a settlement of a region, in so many minutes.</summary>
[Record("world.boat", 1)]
[Help("A boat's trip to another settlement.")]
public sealed record WorldBoat
{
    [Field(1)] [Help("The region it sails to.")] [References(typeof(WorldRegion))] public required string Region { get; init; }
    [Field(2)] [Help("The id of the settlement it lands at there.")] public required string Place { get; init; }
    [Field(3)] [Help("How long it takes.")] [Unit("min")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public required double Minutes { get; init; }
}

/// <summary>
/// A site of a region that isn't a settlement (record <c>world.site</c>; the old <c>sites</c>): the Church of Talos, the
/// Institute of Magic, Hearth Home. What it offers is other records' by its id.
/// </summary>
[Record("world.site", 1)]
[Help("A single place of note that isn't a settlement: a church, an institute, a forge.")]
public sealed record WorldSite
{
    [Field(1)] [Help("Its id, which saves and quests name it by: small letters, digits and '-', unlike any other settlement's or site's in the world.")] public required string Id { get; init; }
    [Field(2)] [Help("Its name as players see it; its ground is a zone of that name.")] public required string Name { get; init; }
    [Field(3)] [Help("What it is, which its model on the map follows.")] [Choices("church", "institute", "forge")] public required string Kind { get; init; }
    [Field(4)] [Help("Where its middle is, in the region's units.")] public required WorldPoint At { get; init; }
    [Field(5)] [Help("How near its middle counts as being there, in the region's units.")] [Limits(0, double.PositiveInfinity, MinExclusive = true)]
    public double Radius { get; init; } = WorldPlace.DefaultRadius;

    /// <summary>The name of a model of its own (its mark comes with the map's models); null: its kind's.</summary>
    [Field(6)] [Help("A model of its own on the map (not set: the one its kind has).")] public string? Model { get; init; }

    [Check]
    static void Named(WorldSite site, CheckContext check)
    {
        WorldNames.CheckId(site.Id, "a site", check);
        WorldNames.CheckName(site.Name, check);
    }
}
