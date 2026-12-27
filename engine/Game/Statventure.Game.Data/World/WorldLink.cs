using Statventure.Records;

namespace Statventure.Game.Data.World;

/// <summary>
/// A road between two regions (record <c>world.link</c>, the kind at <c>world/links</c>; the old modules' <c>exits</c>, which
/// told each one twice): its two ends, joined straight across the ground between the regions. An entry of its own, so a new
/// region joins an old one without the old one's file. The order numbers the crossings in the road graph.
/// </summary>
[Kind("Region link", WorldNames.LinksFolder)]
[Help("A road from one region into another: its end in each. The road goes on straight across the ground between them.")]
[Record("world.link", 1)]
public sealed record WorldLink
{
    [Field(1)] [Help("Where it comes among the links: lower numbers first, the same number by the file's name. The game's links are 10, 20, …")] public int Order { get; init; }
    [Field(2)] [Help("Its end in one region.")] public required WorldLinkEnd From { get; init; }
    [Field(3)] [Help("Its end in the other region.")] public required WorldLinkEnd To { get; init; }

    /// <summary>Both ends.</summary>
    public IEnumerable<WorldLinkEnd> Ends => [From, To];

    [Check]
    static void JoinsTwoRegions(WorldLink link, CheckContext check)
    {
        if (link.From.Region == link.To.Region)
            check.Report(RecordPath.Root.Field(nameof(To)).Field(nameof(WorldLinkEnd.Region)), $"both ends are in {link.To.Region}: a link joins two regions");
    }

    /// <summary>Each end on ground that can be stood on, and no two links' ends in a region of one id.</summary>
    [Check]
    static void EndsStand(WorldLink link, CheckContext check)
    {
        if (check.Data is not { } data)
            return;
        var world = WorldTables.Read(data);
        foreach (var (end, field) in new[] { (link.From, nameof(From)), (link.To, nameof(To)) })
        {
            if (!world.Regions.TryGetValue(end.Region, out var region))
                continue;
            var at = RecordPath.Root.Field(field);
            if (WorldFooting.Problem(world, region, end.At) is { } problem)
                check.Report(at.Field(nameof(WorldLinkEnd.At)), $"the road's end in {end.Region} {problem}");
            var same = world.Links.Where(l => l.Value.Ends.Any(e => e.Region == end.Region && e.Id == end.Id)).Select(l => l.Key).ToList();
            if (same.Count > 1)
                check.Report(at.Field(nameof(WorldLinkEnd.Id)), $"{same.Count} roads out of {end.Region} have the id \"{end.Id}\" ({string.Join(", ", same)}): each needs its own");
            // (More settlements and sites than keys is the region's own problem.)
            int places = region.Places.Count + region.Sites.Count, roads = world.Links.Values.Sum(l => l.Ends.Count(e => e.Region == end.Region));
            if (places <= WorldNames.MostDestinations && places + roads > WorldNames.MostDestinations)
                check.Report(at.Field(nameof(WorldLinkEnd.Region)), $"{end.Region} has {places + roads} destinations ({places} settlements and sites, {roads} roads out), at most {WorldNames.MostDestinations}: the map numbers them for the keys 1 to 9");
        }
    }
}

/// <summary>One end of a road between two regions (record <c>world.link-end</c>; one of the old <c>exits</c>).</summary>
[Record("world.link-end", 1)]
[Help("One end of a road between two regions.")]
public sealed record WorldLinkEnd
{
    [Field(1)] [Help("The region this end is in.")] [References(typeof(WorldRegion))] public required string Region { get; init; }
    [Field(2)] [Help("The road's id in this region, unlike its other roads out (north-road).")] public required string Id { get; init; }
    [Field(3)] [Help("What the road is called here (Road to the Verdant Reach).")] public required string Name { get; init; }
    [Field(4)] [Help("Where it ends here, near the region's border, in its units.")] public required WorldPoint At { get; init; }

    /// <summary>Where a traveller from the other end arrives here (the other exit's old <c>targetPoint</c>, which the guild's quests measure from: GM11).</summary>
    [Field(5)] [Help("Where a traveller from the other end arrives, in this region's units (not set: at the road's end).")] public WorldPoint? Arrival { get; init; }

    [Check]
    static void Named(WorldLinkEnd end, CheckContext check)
    {
        WorldNames.CheckId(end.Id, "a road", check);
        WorldNames.CheckName(end.Name, check);
    }
}
