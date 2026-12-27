using Statventure.Records;

namespace Statventure.Game.Data.World;

/// <summary>
/// What belongs to a region beside its map (record <c>world.guide</c>, the kind at <c>world/guides</c>, the game's named as their
/// regions; GM4 step C8): its settlements and its ground in words, the ways a carriage is to have without a road, and the
/// places kept free. An entry of its own, so the region's stays as it is and a region without one lacks nothing. It says
/// what is meant, not what is: whether a way is open the ground says, and the game's own are held to it by the tests, so
/// a mod may change the ground under them.
/// </summary>
[Kind("Region guide", WorldNames.GuidesFolder)]
[Help("What belongs to a region beside its map: its settlements and its ground in words, the ways a carriage is to have without a road, and the places kept free. A region needs none.")]
[Record("world.guide", 1)]
public sealed record WorldGuide
{
    [Field(1)] [Help("The region it is about.")] [References(typeof(WorldRegion))] public required string Region { get; init; }
    [Field(2)] [Help("Its settlements in a sentence or two each, by the settlement's id. The map shows none of it.")] public IReadOnlyDictionary<string, string> Settlements { get; init; } = new Dictionary<string, string>();
    [Field(3)] [Help("Its ground in a sentence or two, by the zone's id. The map shows none of it.")] public IReadOnlyDictionary<string, string> Ground { get; init; } = new Dictionary<string, string>();

    /// <summary>Lines from one neighbour's border to another's that a carriage can follow without a road (GM4-18), in the region's units.</summary>
    [Field(4)] [Help("Ways through the region that the horse carriage is to have without a road. They show whoever changes its zones what should stay open; the game reads only the zones.")]
    public IReadOnlyList<WorldPath> OpenWays { get; init; } = [];
    [Field(5)] [Help("Its places kept free for something later: nothing is strewn or built there, and the map doesn't name them.")] public IReadOnlyList<WorldFreePlace> FreePlaces { get; init; } = [];

    [Check]
    static void SaysSomething(WorldGuide guide, CheckContext check)
    {
        foreach (var (texts, field, what) in new[] { (guide.Settlements, nameof(Settlements), "a settlement"), (guide.Ground, nameof(Ground), "a zone") })
            foreach (var (id, text) in texts)
            {
                if (!WorldNames.IsId(id))
                    check.Report(RecordPath.Root.Field(field), $"\"{id}\" isn't {what}'s id (small letters a–z, digits and '-')");
                else if (string.IsNullOrWhiteSpace(text))
                    check.Report(RecordPath.Root.Field(field), $"\"{id}\" has no words");
            }
    }
}

/// <summary>A place where nothing stands until something is made for it (record <c>world.free-place</c>): Featherfall Head, for GM16.</summary>
[Record("world.free-place", 1)]
[Help("A place kept free for something later: a circle, and how far from roads and settlements it is meant to lie.")]
public sealed record WorldFreePlace
{
    [Field(1)] [Help("Its id, unlike the region's other free places': small letters, digits and '-'.")] public required string Id { get; init; }
    [Field(2)] [Help("Its name. The map doesn't show it.")] public required string Name { get; init; }
    [Field(3)] [Help("Its middle, in the region's units (it may lie past the map's edge, on the region's land).")] public required WorldPoint At { get; init; }
    [Field(4)] [Help("How far round its middle nothing is put.")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public required double Radius { get; init; }
    [Field(5)] [Help("How far from any road it is meant to lie, in the region's units (0: anywhere).")] [Limits(0, double.PositiveInfinity)] public double ClearOfRoads { get; init; }
    [Field(6)] [Help("How far from any settlement or site it is meant to lie, in the region's units (0: anywhere).")] [Limits(0, double.PositiveInfinity)] public double ClearOfPlaces { get; init; }

    [Check]
    static void Named(WorldFreePlace place, CheckContext check)
    {
        WorldNames.CheckId(place.Id, "a free place", check);
        WorldNames.CheckName(place.Name, check);
    }
}
