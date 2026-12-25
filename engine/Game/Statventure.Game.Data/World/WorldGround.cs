using Statventure.Game.Data.Races;
using Statventure.Records;

namespace Statventure.Game.Data.World;

// How a region looks from above. The fields are the old painting's (old-game/scripts/map-regions.js, map-terrain.js), filled
// for its 17 regions from what the old painter reads (GM4 step B4; Docs/Assets.md, "The regions' ground"). A name in them may
// be followed by "." and a cover's id (WorldCover): it then holds on that cover alone, and the plain name everywhere else:
// the pattern "plates.salt", the colour "tuft.dunes". A colour's name followed by "." and a number is one of several shades.

/// <summary>A name painted on the map (record <c>world.lettering</c>; the old <c>labels</c>), at a fixed size on the screen.</summary>
[Record("world.lettering", 1)]
[Help("A name painted on the map.")]
public sealed record WorldLettering
{
    [Field(1)] [Help("The name, as it is painted.")] public required string Text { get; init; }
    [Field(2)] [Help("Where its middle is, or where a water's name begins, in the region's units.")] public required WorldPoint At { get; init; }
    [Field(3)] [Help("How far it is turned, clockwise.")] [Unit("°")] public double Angle { get; init; }
    [Field(4)] [Help("Whether it is a water's name, painted in the rivers' and seas' way.")] public bool Water { get; init; }

    [Check]
    static void SaysSomething(WorldLettering lettering, CheckContext check)
    {
        if (string.IsNullOrWhiteSpace(lettering.Text))
            check.Report(RecordPath.Root.Field(nameof(Text)), "the lettering is empty");
    }
}

/// <summary>A region's ground (record <c>world.ground</c>): its named tones, the patterns drawn over them, its relief and lines.</summary>
[Record("world.ground", 1)]
[Help("How the region's ground is drawn: its colours by name, its patterns, its relief, its lines.")]
public sealed record WorldGround
{
    [Field(1)] [Help("The region's colours, each with a name the map's ground knows (water.deep, road, town.roof …).")] public IReadOnlyList<WorldTone> Tones { get; init; } = [];
    [Field(2)] [Help("What is drawn over the colours: crops, lava crust, salt plates, sand ripples …")] public IReadOnlyList<WorldPattern> Patterns { get; init; } = [];
    [Field(3)] [Help("How much the region's heights are drawn up, against the rest of the map (1).")] [Limits(0, double.PositiveInfinity)] public double Relief { get; init; } = 1;
    [Field(4)] [Help("The height between two contour lines (0: none are drawn).")] [Unit("m")] [Limits(0, double.PositiveInfinity)] public double ContourStep { get; init; }
    [Field(5)] [Help("Which contour lines are drawn stronger: every so many.")] [Limits(1, double.PositiveInfinity)] public int ContourMajor { get; init; } = 5;
    [Field(6)] [Help("How wide its roads are drawn, in the region's units.")] [Limits(0, double.PositiveInfinity)] public double RoadWidth { get; init; } = 2.6;
    [Field(7)] [Help("How wide its rivers are drawn, in the region's units.")] [Limits(0, double.PositiveInfinity)] public double RiverWidth { get; init; } = 7;

    [Check]
    static void TonesNamedOnce(WorldGround ground, CheckContext check)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < ground.Tones.Count; i++)
            if (!seen.Add(ground.Tones[i].Name))
                check.Report(RecordPath.Root.Field(nameof(Tones)).Index(i).Field(nameof(WorldTone.Name)), $"the region has another colour \"{ground.Tones[i].Name}\"");
    }

    [Check]
    static void PatternsUseItsTones(WorldGround ground, CheckContext check)
    {
        var tones = ground.Tones.Select(t => t.Name).ToHashSet(StringComparer.Ordinal);
        for (var i = 0; i < ground.Patterns.Count; i++)
            for (var k = 0; k < ground.Patterns[i].Tones.Count; k++)
                if (!tones.Contains(ground.Patterns[i].Tones[k]))
                    check.Report(RecordPath.Root.Field(nameof(Patterns)).Index(i).Field(nameof(WorldPattern.Tones)).Index(k), $"the region has no colour \"{ground.Patterns[i].Tones[k]}\"");
    }
}

/// <summary>A named colour of a region's ground (record <c>world.tone</c>).</summary>
[Record("world.tone", 1)]
[Help("A colour of the region's ground, by name.")]
public sealed record WorldTone
{
    [Field(1)] [Help("The name the map's ground knows it by.")] public required string Name { get; init; }
    [Field(2)] [Help("The colour (#rrggbb).")] [Colour] public required string Colour { get; init; }

    [Check]
    static void IsAColour(WorldTone tone, CheckContext check)
    {
        if (string.IsNullOrWhiteSpace(tone.Name))
            check.Report(RecordPath.Root.Field(nameof(Name)), "the colour's name is empty");
        CheckColour(tone.Colour, RecordPath.Root.Field(nameof(Colour)), check);
    }

    internal static void CheckColour(string colour, RecordPath at, CheckContext check)
    {
        if (!Race.IsColour(colour))
            check.Report(at, $"\"{colour}\" isn't a colour (#rrggbb)");
    }
}

/// <summary>A pattern drawn over a region's ground (record <c>world.pattern</c>): its kind, the tones it uses and its numbers by name.</summary>
[Record("world.pattern", 1)]
[Help("A pattern over the region's ground: its kind, the colours it uses and its numbers.")]
public sealed record WorldPattern
{
    [Field(1)] [Help("The kind of pattern; followed by \".\" and a ground cover's id it is that cover's alone (plates.salt).")] public required string Kind { get; init; }
    [Field(2)] [Help("The names of the region's colours it uses, in the kind's order.")] public IReadOnlyList<string> Tones { get; init; } = [];
    [Field(3)] [Help("Its numbers, by the names its kind knows.")] public IReadOnlyDictionary<string, double> Numbers { get; init; } = new Dictionary<string, double>();
}

/// <summary>
/// What is strewn over a region (record <c>world.scatter</c>): one thing (<see cref="WorldModel"/>), how thickly by the ground's cover, how large and
/// how far from everything else. How it stands (which way it turns, on which ground, in which seasons, from how near it is seen) is the
/// thing's own (<see cref="WorldStance"/>). The places come out of these rules by <see cref="ThingPlacer"/>. Version 2 (GM4 step D4) adds the distances from
/// water and from the ground's edge, the zones, the ground without a cover, the pieces, and what lets a wood thin out and things lie about others.
/// </summary>
[Record("world.scatter", 2)]
[Help("One kind of thing strewn over the region: trees, rocks, bones …")]
public sealed record WorldScatter
{
    [Field(1)] [Help("What is strewn.")] [References(typeof(WorldModel))] public required string Feature { get; init; }
    [Field(2)] [Help("How thickly, by the ground's cover: the share of places taken, from 0 to 1. A place is 2 by 2 of the region's units; the least distances may leave fewer.")] [References(typeof(WorldCover), Keys = true)] [Limits(0, 1)] public IReadOnlyDictionary<string, double> Density { get; init; } = new Dictionary<string, double>();
    [Field(3)] [Help("The least distance between two of them, in the region's units.")] [Limits(0, 100)] public double Spacing { get; init; }
    [Field(4)] [Help("The smallest one's size, against its model's.")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public double Smallest { get; init; } = 1;
    [Field(5)] [Help("The largest one's size, against its model's.")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public double Largest { get; init; } = 1;
    [Field(6)] [Help("How far they keep from the roads and the rivers' banks, in the region's units.")] [Limits(0, 100)] public double FromRoads { get; init; }
    [Field(7)] [Help("How far they keep from the settlements and sites, in the region's units.")] [Limits(0, 1000)] public double FromPlaces { get; init; }
    [Field(8)] [Help("How far they keep from the water's edge, in the region's units; what is strewn on water keeps as far from the land.")] [Limits(0, 100)] public double FromWater { get; init; }

    /// <summary>For what only stands deep in its own ground: the closed crowns of a wood, which leave its edge to single trees.</summary>
    [Field(9)] [Help("How far they keep from the edge of the ground they are strewn on, in the region's units. All the covers listed together are one ground.")] [Limits(0, 100)] public double FromEdge { get; init; }

    /// <summary>For what grows at the rim of a closed wood only.</summary>
    [Field(10)] [Help("How far from that edge they still stand, in the region's units (0: however far).")] [Limits(0, 1000)] public double WithinEdge { get; init; }

    /// <summary>For a region whose ground no picture has yet, and so no covers (the three new ones until step D9).</summary>
    [Field(11)] [Help("How thickly on ground that has no cover, from 0 to 1.")] [Limits(0, 1)] public double Bare { get; init; }
    [Field(12)] [Help("The region's zones they are strewn in (none: all).")] public IReadOnlyList<string> Zones { get; init; } = [];
    [Field(13)] [Help("For a thing that is laid piece by piece, such as a wall: how many pieces a row has at most.")] [Limits(1, 100)] public int Pieces { get; init; } = 1;

    /// <summary>For a wood's single trees, which stand thinner and thinner out into the meadow, and for two kinds of wood that go over into each other.</summary>
    [Field(14)] [Help("How far over the edge between two of the listed covers they go over into each other, in the region's units: beyond a wood some still stand on a cover that is listed with 0, fewer the farther out.")] [Limits(0, 100)] public double Strays { get; init; }

    /// <summary>For the closed crowns, which would end in a line along a road and along their ground's edge.</summary>
    [Field(15)] [Help("How much more than their distances from roads, settlements, water and the ground's edge they keep here and there, at most, in the region's units: so that they end unevenly.")] [Limits(0, 100)] public double Ragged { get; init; }

    /// <summary>For what lies on the beach at the water, such as a boat.</summary>
    [Field(16)] [Help("How far from the water's edge they still stand, in the region's units (0: however far).")] [Limits(0, 1000)] public double WithinWater { get; init; }

    /// <summary>For what lies about where something was, such as the weapons round a fallen banner.</summary>
    [Field(17)] [Help("Things they lie about, strewn or set in this region (none: they stand anywhere).")] [References(typeof(WorldModel))] public IReadOnlyList<string> Round { get; init; } = [];
    [Field(18)] [Help("How far round those things they lie, fewer the farther off, in the region's units.")] [Limits(0, 1000)] public double WithinRound { get; init; }

    [Check]
    static void RoundWithADistance(WorldScatter scatter, CheckContext check)
    {
        if (scatter.Round.Count > 0 != scatter.WithinRound > 0)
            check.Report(RecordPath.Root.Field(nameof(WithinRound)), scatter.Round.Count > 0 ? "it lies about other things, but it doesn't say how far round them" : "it says how far round other things it lies, but not round which");
    }

    [Check]
    static void SmallestFirst(WorldScatter scatter, CheckContext check)
    {
        if (scatter.Smallest > scatter.Largest)
            check.Report(RecordPath.Root.Field(nameof(Largest)), $"the largest ({scatter.Largest}) is smaller than the smallest ({scatter.Smallest})");
    }

    [Check]
    static void PiecesAreLaid(WorldScatter scatter, CheckContext check) => WorldFeature.CheckPieces(scatter.Feature, scatter.Pieces, check);

    /// <summary>Version 1 (GM4 step A5).</summary>
    [Record("world.scatter", 1)]
    public sealed record V1
    {
        [Field(1)] public required string Feature { get; init; }
        [Field(2)] public IReadOnlyDictionary<string, double> Density { get; init; } = new Dictionary<string, double>();
        [Field(3)] public double Spacing { get; init; }
        [Field(4)] public double Smallest { get; init; } = 1;
        [Field(5)] public double Largest { get; init; } = 1;
        [Field(6)] public double FromRoads { get; init; }
        [Field(7)] public double FromPlaces { get; init; }

        public WorldScatter Upgrade() => new() { Feature = Feature, Density = Density, Spacing = Spacing, Smallest = Smallest, Largest = Largest, FromRoads = FromRoads, FromPlaces = FromPlaces };
    }
}

/// <summary>A single thing set on a region's map (record <c>world.feature</c>): a windmill, a statue, an entrance. Version 2 (GM4 step D4) adds the pieces.</summary>
[Record("world.feature", 2)]
[Help("A single thing on the map: a windmill, a ruin, an entrance.")]
public sealed record WorldFeature
{
    [Field(1)] [Help("What stands there.")] [References(typeof(WorldModel))] public required string Feature { get; init; }
    [Field(2)] [Help("Where, in the region's units.")] public required WorldPoint At { get; init; }
    [Field(3)] [Help("Its size, against its model's.")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public double Size { get; init; } = 1;
    [Field(4)] [Help("How far it is turned, clockwise.")] [Unit("°")] public double Turn { get; init; }
    [Field(5)] [Help("For a thing that is laid piece by piece, such as a pier: how many pieces, the first here, each next one farther along its length.")] [Limits(1, 100)] public int Pieces { get; init; } = 1;

    [Check]
    static void PiecesAreLaid(WorldFeature feature, CheckContext check) => CheckPieces(feature.Feature, feature.Pieces, check);

    internal static void CheckPieces(string thing, int pieces, CheckContext check)
    {
        if (pieces > 1 && check.Data is { } data && WorldTables.Read(data).Models.TryGetValue(thing, out var model) && model.Tile is null)
            check.Report(RecordPath.Root.Field(nameof(Pieces)), $"\"{thing}\" isn't laid piece by piece: its model doesn't say how far apart its copies are (tile)");
    }

    /// <summary>It is turned no farther than such a thing may be (<see cref="WorldStance"/>).</summary>
    [Check]
    static void TurnedAsItMay(WorldFeature feature, CheckContext check)
    {
        if (check.Data is { } data && WorldTables.Read(data).Models.TryGetValue(feature.Feature, out var model) && model.Stance is { } stance && !stance.Allows(feature.Turn))
            check.Report(RecordPath.Root.Field(nameof(Turn)), FormattableString.Invariant($"\"{feature.Feature}\" may be turned {stance.TurnWest}° clockwise and {stance.TurnEast}° the other way at most: farther round its face would lie in shadow"));
    }

    /// <summary>Version 1 (GM4 step A5).</summary>
    [Record("world.feature", 1)]
    public sealed record V1
    {
        [Field(1)] public required string Feature { get; init; }
        [Field(2)] public required WorldPoint At { get; init; }
        [Field(3)] public double Size { get; init; } = 1;
        [Field(4)] public double Turn { get; init; }

        public WorldFeature Upgrade() => new() { Feature = Feature, At = At, Size = Size, Turn = Turn };
    }
}

/// <summary>A bank of mist, cloud or smoke that stands over a region (record <c>world.bank</c>; the old <c>clouds</c>).</summary>
[Record("world.bank", 1)]
[Help("A bank of mist, cloud or smoke that always stands there.")]
public sealed record WorldBank
{
    [Field(1)] [Help("Its middle, in the region's units.")] public required WorldPoint At { get; init; }
    [Field(2)] [Help("How far it reaches, in the region's units.")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public required double Radius { get; init; }
    [Field(3)] [Help("Its colour (#rrggbb).")] [Colour] public string Colour { get; init; } = "#f6f4ec";
    [Field(4)] [Help("How thick it is, from 0 to 1.")] [Limits(0, 1)] public double Strength { get; init; } = 0.55;

    [Check]
    static void IsAColour(WorldBank bank, CheckContext check) => WorldTone.CheckColour(bank.Colour, RecordPath.Root.Field(nameof(Colour)), check);
}
