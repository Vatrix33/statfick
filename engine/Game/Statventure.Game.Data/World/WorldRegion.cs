using Statventure.Audio;
using Statventure.Records;

namespace Statventure.Game.Data.World;

/// <summary>
/// A region of the continent (record <c>world.region</c>, the kind at <c>world/regions</c>, its id the entry's name): everything
/// the old game's modules say of one, the Alder Vale's and what stood in code by region id included (GM4-11: no code names a
/// region). Points are in the region's own units unless a field says otherwise; a point of the continent belongs to the
/// nearest region, the first in the regions' order where two are as near. The header's eyebrow is made from the name and
/// the levels.
/// </summary>
[Kind("Region", WorldNames.RegionsFolder)]
[Help("A region of the continent: where it lies, its settlements, sites, roads, rivers and zones, its texts, music and climate. Points are in the region's own units, from its north-western corner, x to the east and y to the south.")]
[Record("world.region", 1)]
public sealed record WorldRegion
{
    [Field(1)] [Help("The region's name as players see it.")] public required string Name { get; init; }
    [Field(2)] [Help("Where it comes among the regions: lower numbers first, the same number by the file's name. Ground as near to two regions is the first one's. The game's regions are 10, 20, …")] public int Order { get; init; }

    /// <summary>A region without content: blank parchment marked "Uncharted", its one zone unrated, the last charted region's music.</summary>
    [Field(3)] [Help("Whether it has no content yet: the map shows blank parchment there.")] public bool Uncharted { get; init; }
    [Field(4)] [Help("Where its north-western corner lies on the continent, in the continent's units.")] public required WorldPoint Origin { get; init; }
    [Field(5)] [Help("How wide its map is, in its own units.")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public double Width { get; init; } = 1600;
    [Field(6)] [Help("How high its map is, in its own units.")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public double Height { get; init; } = 1000;
    [Field(7)] [Help("The line over the map (Where the plains rise).")] public string Title { get; init; } = "";
    [Field(8)] [Help("The part of the title that is set in italics (rise; not set: none).")] public string? TitleEmphasis { get; init; }
    [Field(9)] [Help("What a screen reader says of the region.")] public string Description { get; init; } = "";
    [Field(10)] [Help("The levels the header gives the region (not set: none).")] public WorldLevels? Levels { get; init; }
    [Field(11)] [Help("Where a hero is put who comes into the region without a road.")] public required WorldPoint Start { get; init; }

    /// <summary>The region a beaten hero is brought to when this one has no settlement for them (the old <c>safeRetreatRegionId</c>).</summary>
    [Field(12)] [Help("The region a beaten hero is brought to when no settlement here takes them in (not set: this one).")] [References(typeof(WorldRegion))] public string? Retreat { get; init; }
    [Field(13)] [Help("How fast one walks where no zone says otherwise: in settlements and at sites.")] [Unit("km/h")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public double Speed { get; init; } = 5;
    [Field(14)] [Help("How near a settlement's middle a zone is \"near Town\", for the zones that differ there.")] [Limits(0, double.PositiveInfinity)] public double NearTown { get; init; } = 110;
    [Field(15)] [Help("How near a road's middle one is on the road.")] [Limits(0, double.PositiveInfinity)] public double RoadReach { get; init; } = 16;
    [Field(16)] [Help("How near a river's middle one is in the river.")] [Limits(0, double.PositiveInfinity)] public double RiverReach { get; init; } = 27;

    /// <summary>Why the carriage can't come here, in the words the map says; null: it can. A boat here leaves it at the port.</summary>
    [Field(17)] [Help("Why the horse carriage can't come into the region, as players read it (not set: it can). A boat to such a region leaves it at the port.")] public string? CarriageBarred { get; init; }
    [Field(18)] [Help("How high it lies, for the mountain's fog and the snow line (not set: in the lowland).")] public WorldClimb? Climb { get; init; }
    [Field(19)] [Help("The name of the zone its water is.")] public string WaterName { get; init; } = "Open Sea";
    [Field(20)] [Help("What the map says when one tries to walk into its water (not set: what it says of the sea).")] public string? WaterRefusal { get; init; }
    [Field(21)] [Help("Its lakes.")] public IReadOnlyList<WorldLake> Lakes { get; init; } = [];
    [Field(22)] [Help("Its settlements, in the order the map lists them.")] public IReadOnlyList<WorldPlace> Places { get; init; } = [];
    [Field(23)] [Help("Its other places of note, in the order the map lists them.")] public IReadOnlyList<WorldSite> Sites { get; init; } = [];
    [Field(24)] [Help("Its roads. The roads into other regions go on from a link's end.")] public IReadOnlyList<WorldPath> Roads { get; init; } = [];
    [Field(25)] [Help("Its rivers.")] public IReadOnlyList<WorldPath> Rivers { get; init; } = [];
    [Field(26)] [Help("Its zones, in the order they are looked through: a point is in the first that has it, and the last, without shapes, takes the rest.")] public IReadOnlyList<WorldZone> Zones { get; init; } = [];
    [Field(27)] [Help("Where the middle of its name is painted on the whole continent (not set: in its middle).")] public WorldPoint? NameAt { get; init; }
    [Field(28)] [Help("The names painted on its map.")] public IReadOnlyList<WorldLettering> Lettering { get; init; } = [];
    [Field(29)] [Help("Its music (not set: the continent's).")] [References(typeof(ThemeSpec))] public string? Theme { get; init; }
    [Field(30)] [Help("Its music in battle (not set: the continent's).")] [References(typeof(ThemeSpec))] public string? BattleTheme { get; init; }
    [Field(31)] [Help("Its climate (not set: always clear).")] [References(typeof(WorldClimate))] public string? Climate { get; init; }

    /// <summary>Land of its own, for a region past the continent's picture: where two lands overlap, the higher value holds.</summary>
    [Field(32)] [Help("Land of its own, for a region where the continent's land has none (not set: the continent's).")] [References(typeof(WorldLand))] public string? Land { get; init; }

    /// <summary>The name of its own heights and covers (its mark comes with the ground's bake, GM4 step B5).</summary>
    [Field(33)] [Help("The heights and covers of its ground (not set: none of its own).")] public string? Terrain { get; init; }
    [Field(34)] [Help("How its ground is drawn (not set: plainly).")] public WorldGround? Ground { get; init; }
    [Field(35)] [Help("What is strewn over it.")] public IReadOnlyList<WorldScatter> Scatter { get; init; } = [];
    [Field(36)] [Help("Single things on its map.")] public IReadOnlyList<WorldFeature> Features { get; init; } = [];
    [Field(37)] [Help("The banks of mist, cloud or smoke that always stand over it.")] public IReadOnlyList<WorldBank> Banks { get; init; } = [];

    /// <summary>A point of the region on the continent.</summary>
    public WorldPoint ToContinent(WorldPoint local, double scale) => new(Origin.X + local.X * scale, Origin.Y + local.Y * scale);

    /// <summary>Whether <paramref name="local"/> lies on the region's own map (its edges included).</summary>
    internal bool Maps(WorldPoint local) => local.X >= 0 && local.Y >= 0 && local.X <= Width && local.Y <= Height;

    /// <summary>Whether <paramref name="local"/> is in one of its lakes, not on an island nor a bridge.</summary>
    internal bool InLake(WorldPoint local) =>
        Lakes.Any(l => l.Holds(local)) && !Roads.Any(r => r.Bridge > 0 && WorldFooting.Distance(r.Points(), local) <= r.Bridge);

    [Check]
    static void Named(WorldRegion region, CheckContext check)
    {
        WorldNames.CheckName(region.Name, check);
        if (region.TitleEmphasis is { } part && (part.Length == 0 || !region.Title.Contains(part, StringComparison.Ordinal)))
            check.Report(RecordPath.Root.Field(nameof(TitleEmphasis)), $"\"{part}\" isn't a part of the title \"{region.Title}\"");
        for (var i = 0; i < region.Rivers.Count; i++)
            if (string.IsNullOrWhiteSpace(region.Rivers[i].Name))
                check.Report(RecordPath.Root.Field(nameof(Rivers)).Index(i).Field(nameof(WorldPath.Name)), "the river has no name: the map says \"Crossing …\" there");
    }

    /// <summary>The zones take the whole region: each but the last with shapes, the last without, each id once.</summary>
    [Check]
    static void ZonesTakeTheRegion(WorldRegion region, CheckContext check)
    {
        var at = RecordPath.Root.Field(nameof(Zones));
        if (region.Zones.Count == 0)
        {
            check.Report(at, "the region has no zones: it needs at least one, without shapes, for all its ground");
            return;
        }
        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < region.Zones.Count; i++)
        {
            var zone = region.Zones[i];
            var last = i == region.Zones.Count - 1;
            if (last && zone.Shapes.Count > 0)
                check.Report(at.Index(i).Field(nameof(WorldZone.Shapes)), $"the last zone, \"{zone.Name}\", has shapes: ground outside every zone's shapes would be in none, so the last takes the rest and has none");
            else if (!last && zone.Shapes.Count == 0)
                check.Report(at.Index(i).Field(nameof(WorldZone.Shapes)), $"\"{zone.Name}\" has no shapes and isn't the last zone: it takes everything, so the zones after it are never met");
            if (!ids.Add(zone.Id))
                check.Report(at.Index(i).Field(nameof(WorldZone.Id)), $"the region has another zone \"{zone.Id}\"");
            if (region.Rivers.Count == 0 && zone.Shapes.Any(s => s is WorldShape.River))
                check.Report(at.Index(i).Field(nameof(WorldZone.Shapes)), $"\"{zone.Name}\" lies on the region's rivers, and it has none");
        }
    }

    /// <summary>Each settlement and site has a key of its own beside the map; with the roads out, which are numbered after them, each link looks.</summary>
    [Check]
    static void DestinationsHaveAKey(WorldRegion region, CheckContext check)
    {
        if (region.Places.Count + region.Sites.Count is var count and > WorldNames.MostDestinations)
            check.Report(RecordPath.Root.Field(nameof(Places)), $"{count} settlements and sites, at most {WorldNames.MostDestinations}: the map numbers a region's destinations for the keys 1 to 9");
    }

    /// <summary>What is strewn in some zones only names zones the region has: in one it hasn't nothing would ever stand.</summary>
    [Check]
    static void StrewnInItsOwnZones(WorldRegion region, CheckContext check)
    {
        for (var i = 0; i < region.Scatter.Count; i++)
            for (var j = 0; j < region.Scatter[i].Zones.Count; j++)
                if (region.Zones.All(z => z.Id != region.Scatter[i].Zones[j]))
                    check.Report(RecordPath.Root.Field(nameof(Scatter)).Index(i).Field(nameof(WorldScatter.Zones)).Index(j), $"the region has no zone \"{region.Scatter[i].Zones[j]}\"");
    }

    /// <summary>An uncharted region is shown as blank parchment, so it holds nothing that would be hidden there.</summary>
    [Check]
    static void UnchartedIsEmpty(WorldRegion region, CheckContext check)
    {
        if (region.Uncharted && (region.Places.Count > 0 || region.Sites.Count > 0 || region.Roads.Count > 0))
            check.Report(RecordPath.Root.Field(nameof(Uncharted)), "the region is uncharted and has settlements, sites or roads: the map would show none of them");
    }

    /// <summary>The start, the settlements, the sites and the roads on ground that can be stood on.</summary>
    [Check]
    static void Stand(WorldRegion region, CheckContext check)
    {
        var world = check.Data is { } data ? WorldTables.Read(data) : null;
        void At(WorldPoint point, RecordPath path, string what)
        {
            if (WorldFooting.Problem(world, region, point) is { } problem)
                check.Report(path, $"{what} {problem}");
        }
        At(region.Start, RecordPath.Root.Field(nameof(Start)), "the start");
        for (var i = 0; i < region.Places.Count; i++)
            At(region.Places[i].At, RecordPath.Root.Field(nameof(Places)).Index(i).Field(nameof(WorldPlace.At)), $"\"{region.Places[i].Name}\"");
        for (var i = 0; i < region.Sites.Count; i++)
            At(region.Sites[i].At, RecordPath.Root.Field(nameof(Sites)).Index(i).Field(nameof(WorldSite.At)), $"\"{region.Sites[i].Name}\"");
        for (var i = 0; i < region.Roads.Count; i++)
            foreach (var point in region.Roads[i].Points())
                if (WorldFooting.Problem(world, region, point, road: true) is { } problem)
                {
                    check.Report(RecordPath.Root.Field(nameof(Roads)).Index(i), $"the road {problem}");
                    break;
                }
    }

    /// <summary>No settlement or site of any region with another's id, and each boat's harbour there.</summary>
    [Check]
    static void PlacesAreTheWorldsOwn(WorldRegion region, CheckContext check)
    {
        var world = check.Data is { } data ? WorldTables.Read(data) : null;
        // Checked alone the region is the world; in the data it is one of the regions there.
        var regions = world?.Regions ?? new Dictionary<string, WorldRegion> { [""] = region };
        void Once(string id, RecordPath path)
        {
            var holders = regions.SelectMany(r => r.Value.Places.Select(p => p.Id).Concat(r.Value.Sites.Select(s => s.Id)).Where(i => i == id).Select(_ => r.Key)).ToList();
            if (holders.Count > 1)
                check.Report(path, $"{holders.Count} settlements or sites have the id \"{id}\"{(holders.Any(h => h.Length > 0) ? $" ({string.Join(", ", holders)})" : "")}: saves name them by it, so each needs its own");
        }
        for (var i = 0; i < region.Places.Count; i++)
        {
            var place = region.Places[i];
            var at = RecordPath.Root.Field(nameof(Places)).Index(i);
            Once(place.Id, at.Field(nameof(WorldPlace.Id)));
            if (place.Boat is { } boat && world is not null && world.Regions.TryGetValue(boat.Region, out var other) && other.Places.All(p => p.Id != boat.Place))
                check.Report(at.Field(nameof(WorldPlace.Boat)).Field(nameof(WorldBoat.Place)), $"{boat.Region} has no settlement \"{boat.Place}\"");
        }
        for (var i = 0; i < region.Sites.Count; i++)
            Once(region.Sites[i].Id, RecordPath.Root.Field(nameof(Sites)).Index(i).Field(nameof(WorldSite.Id)));
    }

    /// <summary>No other region's map over this one's.</summary>
    [Check]
    static void OverNoOther(WorldRegion region, CheckContext check)
    {
        if (check.Data is not { } data || WorldTables.Read(data) is not { Continent: { } continent } world)
            return;
        var own = WorldBox.Of(region, continent.Scale);
        var over = world.Regions.Where(r => WorldBox.Of(r.Value, continent.Scale).Overlaps(own)).Select(r => r.Key).ToList();
        if (over.Count > 1)
            check.Report(RecordPath.Root.Field(nameof(Origin)), $"{over.Count} regions' maps lie over each other here ({string.Join(", ", over)}): move one, or make it smaller");
    }

    /// <summary>A beaten hero finds a settlement: here, or following the regions' retreats.</summary>
    [Check]
    static void RetreatsToASettlement(WorldRegion region, CheckContext check)
    {
        if (TakesIn(region))
            return;
        var at = RecordPath.Root.Field(nameof(Retreat));
        if (region.Retreat is not { } next)
        {
            check.Report(at, "no settlement here takes everyone in, so the region needs a retreat: the region a beaten hero is brought to");
            return;
        }
        if (check.Data is not { } data)
            return;
        var regions = WorldTables.Read(data).Regions;
        var passed = new List<string>();
        for (var to = next; ; to = regions[to].Retreat!)
        {
            if (passed.Contains(to))
            {
                check.Report(at, $"the retreats lead round without a settlement: {string.Join(", then ", passed)}, then {to} again");
                return;
            }
            passed.Add(to);
            // (A region that isn't there, or has no retreat, is reported by its reference or in its own file.)
            if (!regions.TryGetValue(to, out var there) || TakesIn(there) || there.Retreat is null)
                return;
        }
    }

    static bool TakesIn(WorldRegion region) => region.Places.Any(p => p.Access is null);

    /// <summary>Its climate's spells lie over zones it has.</summary>
    [Check]
    static void ClimateFits(WorldRegion region, CheckContext check)
    {
        if (region.Climate is not { } name || check.Data is not { } data || !WorldTables.Read(data).Climates.TryGetValue(name, out var climate))
            return;
        foreach (var zone in climate.Spells.SelectMany(s => s.Zones).Distinct().Where(z => region.Zones.All(own => own.Id != z)))
            check.Report(RecordPath.Root.Field(nameof(Climate)), $"the climate \"{name}\" has weather over a zone \"{zone}\", which the region doesn't have");
    }

    /// <summary>Every settlement and site can be reached from where a new hero starts, on foot or by boat.</summary>
    [Check]
    static void CanBeReached(WorldRegion region, CheckContext check)
    {
        if (region.Places.Count + region.Sites.Count == 0 || check.Data is not { } data || WorldReach.Unreachable(WorldTables.Read(data)) is not { Count: > 0 } lost)
            return;
        const string why = "can't be reached from where a new hero starts, neither on foot nor by boat: it needs a road, a link to another region or a boat";
        for (var i = 0; i < region.Places.Count; i++)
            if (lost.Contains(region.Places[i].Id))
                check.Report(RecordPath.Root.Field(nameof(Places)).Index(i), $"\"{region.Places[i].Name}\" {why}");
        for (var i = 0; i < region.Sites.Count; i++)
            if (lost.Contains(region.Sites[i].Id))
                check.Report(RecordPath.Root.Field(nameof(Sites)).Index(i), $"\"{region.Sites[i].Name}\" {why}");
    }
}

/// <summary>
/// How high a region lies (record <c>world.climb</c>): the share of the climb from the lowland (0) to the highest ground (1) at
/// its southern and northern edges, even between them. The height the rules use is its smooth step, t²(3 − 2t), as the
/// old map's (W32).
/// </summary>
[Record("world.climb", 1)]
[Help("How far up the climb from the lowland to the highest ground the region lies: its southern and its northern edge, and evenly between them.")]
public sealed record WorldClimb
{
    [Field(1)] [Help("How far up its southern edge is, from 0 (the lowland) to 1 (the highest ground).")] [Limits(0, 1)] public double South { get; init; }
    [Field(2)] [Help("How far up its northern edge is, from 0 to 1.")] [Limits(0, 1)] public double North { get; init; }
}

/// <summary>A lake (record <c>world.lake</c>; the old <c>lake</c> and <c>island</c>): an oval of water that can't be walked, with islands that can.</summary>
[Record("world.lake", 1)]
[Help("A lake: an oval of water, with its islands. Only a bridge crosses it.")]
public sealed record WorldLake
{
    [Field(1)] [Help("The lake's middle.")] public required WorldPoint At { get; init; }
    [Field(2)] [Help("How far it reaches east and west of its middle.")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public required double Rx { get; init; }
    [Field(3)] [Help("How far it reaches north and south of its middle.")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public required double Ry { get; init; }
    [Field(4)] [Help("Its islands.")] public IReadOnlyList<WorldOval> Islands { get; init; } = [];

    /// <summary>Whether <paramref name="point"/> is in its water (not on an island; bridges are the roads').</summary>
    public bool Holds(WorldPoint point) => WorldOval.Holds(point, At, Rx, Ry) && !Islands.Any(i => i.Holds(point));
}
