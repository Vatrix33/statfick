using System.Text.Json;
using Statventure.Game.Data.World;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// The Hollow Tors, the Starpit Plain and the Low City (GM4 step C8; GM4-48 to GM4-52): the committed records say what the
/// approved files of step A6 say (<c>Docs/Game/New-Regions/</c>), read here apart from the converter; A6's rules hold over
/// them (<see cref="Wrong"/>), each shown to notice a copy that breaks it; and nothing else of the old game's world changed.
/// </summary>
public class NewRegionTests
{
    static WorldTables Live => WorldDataTests.Committed;
    static WorldTables Old => OldWorldConverter.World;
    static Continent World => WorldDataTests.Continent;
    static Continent OldContinent => ContinentOracleTests.World;
    static string[] Ids => NewRegionConverter.Ids;

    /// <summary>The four old regions with a road to a new one, which is their last.</summary>
    static readonly string[] Neighbours = ["alder-vale", "sunward-coast", "verdigris-jungle", "duskpine-forest"];

    static string Text(JsonElement e, string name) => e.GetProperty(name).GetString()!;
    static double Number(JsonElement e, string name) => e.GetProperty(name).GetDouble();
    static WorldPoint At(JsonElement e) => new(Number(e, "x"), Number(e, "y"));
    static WorldPoint Pair(JsonElement e) => new(e[0].GetDouble(), e[1].GetDouble());
    static WorldLevels Levels(JsonElement e) => new(e.GetProperty("minimum").GetInt32(), e.GetProperty("maximum").GetInt32());
    static IEnumerable<(JsonElement Draft, ContinentRegion Region)> Regions => NewRegionConverter.Drafts.Select(d => (d.Draft, World.Region(d.Id)));

    // ---------------- The records are the approved files ----------------

    [Fact]
    public void TheNamesTextsLevelsAndPlacesAreTheApprovedOnes()
    {
        var order = 180;
        foreach (var (draft, region) in Regions)
        {
            var record = region.Record;
            Assert.Equal((Text(draft, "id"), Text(draft, "name"), Text(draft, "description"), Text(draft, "title")), (region.Id, record.Name, record.Description, record.Title.Replace(record.TitleEmphasis!, $"<em>{record.TitleEmphasis}</em>", StringComparison.Ordinal)));
            // The header's line, which the window makes of the name and the levels.
            Assert.Equal(Text(draft, "eyebrow"), $"{record.Name.ToUpperInvariant()} · LEVEL {record.Levels!.Minimum}–{record.Levels.Maximum}");
            Assert.Equal((Levels(draft.GetProperty("levelRange")), At(draft.GetProperty("origin")), At(draft.GetProperty("start")), order, false), (record.Levels, record.Origin, record.Start, record.Order, record.Uncharted));
            // The rest as the old regions have it that are nothing special: a beaten hero wakes in the nearer of the two towns, so no retreat.
            Assert.Equal((1600.0, 1000.0, 5.0, 110.0, 16.0, 27.0, "Open Sea"), (record.Width, record.Height, record.Speed, record.NearTown, record.RoadReach, record.RiverReach, record.WaterName));
            Assert.Equal((null, null, null, null), (record.Retreat, record.CarriageBarred, record.Climb, record.WaterRefusal));
            Assert.Equal(draft.GetProperty("settlements").EnumerateArray().Select(s => (Text(s, "id"), Text(s, "name"), Text(s, "kind") == "Castle city" ? "castle-city" : "town", At(s), 32.0)),
                record.Places.Select(p => (p.Id, p.Name, p.Kind, p.At, p.Radius)));
            Assert.All(record.Places, p => Assert.True(p.Access is null && p.Boat is null));
            Assert.Equal(["Castle city", "Town"], draft.GetProperty("settlements").EnumerateArray().Select(s => Text(s, "kind")));
            order += 10;
        }
        Assert.Equal(Ids, World.Regions.TakeLast(3).Select(r => r.Id));
        // A trip to each of the three new castle cities, and Ravenwatch's old way round is no longer the shortest (NewRegionJourneyTests).
        Assert.Equal(["deepgarden", "ironfall", "ebbgate"], World.Regions.SelectMany(r => r.Record.Places).Where(p => p.Kind == WorldNames.CastleCity).Select(p => p.Id).TakeLast(3));
    }

    /// <summary>What is told of a region beside its map: every settlement's and zone's words, the drawn ways, the free place.</summary>
    [Fact]
    public void TheGuidesAreTheApprovedOnes()
    {
        Assert.Equal(Ids.Order(StringComparer.Ordinal), Live.Guides.Keys);
        foreach (var (draft, region) in Regions)
        {
            var guide = Live.Guides[region.Id];
            Assert.Equal(region.Id, guide.Region);
            Assert.Equal(draft.GetProperty("settlements").EnumerateArray().Select(s => (Text(s, "id"), Text(s, "text"))).Order(), guide.Settlements.Select(s => (s.Key, s.Value)).Order());
            Assert.Equal(draft.GetProperty("zones").EnumerateArray().Select(z => (Text(z, "id"), Text(z, "ground"))).Order(), guide.Ground.Select(z => (z.Key, z.Value)).Order());
            Assert.Equal(draft.GetProperty("openWay").EnumerateArray().Select(w => string.Join(' ', w.EnumerateArray().Select(Pair))), guide.OpenWays.Select(w => string.Join(' ', w.Points())));
        }
        // Local (830, 1185), a circle of 60 (GM4-48; World.md, "The three new regions").
        Assert.Equal([new WorldFreePlace { Id = "featherfall-head", Name = "Featherfall Head", At = new(830, 1185), Radius = 60, ClearOfRoads = 300, ClearOfPlaces = 400 }], Live.Guides["hollow-tors"].FreePlaces);
        Assert.All(Ids[1..], id => Assert.Empty(Live.Guides[id].FreePlaces));
    }

    /// <summary>Every 20 units over the three maps: the first zone of the file whose shape holds the point, with the file's speed, levels, carriage and kind of land.</summary>
    [Fact]
    public void EveryZoneIsWhereTheFileDrawsIt()
    {
        static bool Holds(JsonElement shape, double x, double y) => shape.TryGetProperty("ellipse", out var e)
            ? Math.Pow((x - Number(e, "x")) / Number(e, "rx"), 2) + Math.Pow((y - Number(e, "y")) / Number(e, "ry"), 2) <= 1
            : shape.GetProperty("box") is var b && x >= Number(b, "x0") && x <= Number(b, "x1") && y >= Number(b, "y0") && y <= Number(b, "y1");
        var met = new HashSet<string>();
        foreach (var (draft, region) in Regions)
        {
            var zones = draft.GetProperty("zones").EnumerateArray().ToList();
            Assert.Equal(zones.Select(z => Text(z, "name")), region.Record.Zones.Select(z => z.Name));
            for (var y = 3; y < 1000; y += 20)
                for (var x = 3; x < 1600; x += 20)
                {
                    var zone = zones.SkipLast(1).Cast<JsonElement?>().FirstOrDefault(z => z!.Value.GetProperty("shapes").EnumerateArray().Any(s => Holds(s, x, y))) ?? zones[^1];
                    var wild = region.WildAt(new(x, y));
                    // The coast is water to the classes that read the land (GM8).
                    Assert.Equal((x, y, Text(zone, "name"), Text(zone, "id"), Number(zone, "speed"), Levels(zone.GetProperty("levels")), zone.GetProperty("carriage").GetBoolean(), Text(zone, "landKind") is "coast" ? "water" : Text(zone, "landKind")),
                        (x, y, wild.Name, wild.Id, wild.Speed, wild.Levels, wild.CarriageRefusal is null, wild.Wild!.Land));
                    met.Add($"{region.Id} {wild.Name}");
                }
        }
        Assert.Equal(12, met.Count);
    }

    /// <summary>The roads and rivers point for point by the old game's curves, reckoned here once more, and the roads as long as the files say.</summary>
    [Fact]
    public void TheRoadsAndRiversAreTheDrawnOnes()
    {
        static List<WorldPoint> Walked(JsonElement path)
        {
            List<WorldPoint> all = [];
            foreach (var piece in path.GetProperty("pieces").EnumerateArray())
            {
                var p = piece.GetProperty("points").EnumerateArray().Select(Pair).ToList();
                var steps = piece.TryGetProperty("steps", out var n) ? n.GetInt32() : 1;
                if (all.Count > 0)
                    Assert.Equal(all[^1], p[0]);
                for (var i = all.Count == 0 ? 0 : 1; i <= steps; i++)
                {
                    // Between the points, then between the points between them, down to one (de Casteljau's way).
                    var left = p;
                    while (left.Count > 1)
                        left = [.. left.Zip(left.Skip(1), (a, b) => new WorldPoint(a.X + (b.X - a.X) * i / steps, a.Y + (b.Y - a.Y) * i / steps))];
                    all.Add(left[0]);
                }
            }
            return all;
        }
        static void Same(JsonElement drawn, WorldPath path)
        {
            List<WorldPoint> was = Walked(drawn), now = [.. path.Points()];
            Assert.Equal(was.Count, now.Count);
            Assert.All(was.Zip(now), p => Assert.InRange(p.First.DistanceTo(p.Second), 0, 1e-9));
        }
        static double Km(WorldPath road) => road.Points().Zip(road.Points().Skip(1), (a, b) => a.DistanceTo(b)).Sum() * World.Record.Scale / World.Record.UnitsPerKm;
        var (roads, rivers) = (0, new List<string>());
        foreach (var (draft, region) in Regions)
        {
            Assert.Equal(draft.GetProperty("roads").GetArrayLength(), region.Record.Roads.Count);
            foreach (var (drawn, road) in draft.GetProperty("roads").EnumerateArray().Zip(region.Record.Roads))
            {
                Same(drawn, road);
                Assert.Equal((Number(drawn, "km"), "", 0.0), (Math.Round(Km(road)), road.Name, road.Bridge));
                roads++;
            }
            Assert.Equal(draft.GetProperty("rivers").GetArrayLength(), region.Record.Rivers.Count);
            foreach (var (drawn, river) in draft.GetProperty("rivers").EnumerateArray().Zip(region.Record.Rivers))
            {
                Same(drawn, river);
                Assert.Equal(Text(drawn, "name"), river.Name);
                rivers.Add(river.Name);
            }
            foreach (var added in draft.GetProperty("elsewhere").EnumerateArray())
            {
                var neighbour = World.Region(Text(added, "regionId")).Record;
                Assert.Equal(Old.Regions[Text(added, "regionId")].Roads.Count + 1, neighbour.Roads.Count);
                Same(added.GetProperty("road"), neighbour.Roads[^1]);
                roads++;
            }
        }
        Assert.Equal(11, roads);
        Assert.Equal(["The Lostwater", "The Lostwater", "The Lanternwater", "The Tollwater", "The Kingswater"], rivers);
        // World.md, "How it works", A6: the lengths of the roads the regions add to their neighbours.
        Assert.Equal([24, 55, 65, 55], Neighbours.Select(n => Math.Round(Km(World.Region(n).Record.Roads[^1]))));
    }

    /// <summary>Every exit of the files is a link's end, its way back in where the file has it from both sides, and the numbers the map gives them follow the files' order.</summary>
    [Fact]
    public void TheRoadsOutAreTheDrawnOnes()
    {
        var ends = Live.Links.Values.SelectMany(l => new[] { (End: l.From, Other: l.To), (End: l.To, Other: l.From) }).ToList();
        void Same(string region, JsonElement exit)
        {
            var (end, other) = Assert.Single(ends, e => e.End.Region == region && e.End.Id == Text(exit, "id"));
            Assert.Equal((Text(exit, "name"), At(exit.GetProperty("point")), At(exit.GetProperty("retreat"))), (end.Name, end.At, end.Arrival!.Value));
            Assert.Equal((OldWorldConverter.IdOf(Text(exit, "targetRegionId")), At(exit.GetProperty("targetPoint")), Text(exit, "destinationName")), (other.Region, other.Arrival!.Value, Live.Regions[other.Region].Name));
        }
        foreach (var (draft, region) in Regions)
        {
            Assert.Equal(draft.GetProperty("exits").EnumerateArray().Select(e => Text(e, "id")), ends.Where(e => e.End.Region == region.Id).Select(e => e.End.Id));
            foreach (var exit in draft.GetProperty("exits").EnumerateArray())
                Same(region.Id, exit);
            foreach (var added in draft.GetProperty("elsewhere").EnumerateArray())
                Same(Text(added, "regionId"), added.GetProperty("exit"));
        }
        Assert.Equal([("alder-vale--starpit-plain", 160), ("sunward-coast--hollow-tors", 170), ("verdigris-jungle--low-city", 180), ("duskpine-forest--low-city", 190), ("hollow-tors--starpit-plain", 200)],
            Live.Links.Skip(15).Select(l => (l.Key, l.Value.Order)));
        Assert.Equal(20, Live.Links.Count);
        // World.md, "How it works", A6: the numbered destinations.
        int Numbered(string id) => Live.Regions[id].Places.Count + Live.Regions[id].Sites.Count + ends.Count(e => e.End.Region == id);
        Assert.Equal([4, 4, 4, 7, 5, 3, 3], Ids.Concat(Neighbours).Select(Numbered));
    }

    /// <summary>The painted names where the approved maps have them: by their middle, but for four that begin at their point there; the rivers' as waters' are painted.</summary>
    [Fact]
    public void ThePaintedNamesAreWhereTheMapsHaveThem()
    {
        var names = 0;
        foreach (var (draft, region) in Regions)
        {
            var labels = draft.GetProperty("labels").EnumerateArray().ToList();
            Assert.Equal(labels.Select(l => Text(l, "text")), region.Record.Lettering.Select(l => l.Text));
            var page = File.ReadAllText(Path.Combine(RaceOracle.Engine, "Docs", "Game", "New-Regions", region.Id + ".html"));
            foreach (var (label, name) in labels.Zip(region.Record.Lettering))
            {
                var drawn = System.Text.RegularExpressions.Regex.Matches(page, "<text ([^>]*)>").Select(m => m.Groups[1].Value).Single(a => a.StartsWith(FormattableString.Invariant($"x=\"{Number(label, "x")}\" y=\"{Number(label, "y")}\" "), StringComparison.Ordinal));
                var size = double.Parse(System.Text.RegularExpressions.Regex.Match(drawn, "font-size=\"(\\d+)\"").Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
                if (drawn.Contains("text-anchor=\"start\"", StringComparison.Ordinal))
                    // Half as wide as such letters are: between .2 and .3 of their size each.
                    Assert.InRange(name.At.X - Number(label, "x"), name.Text.Length * size * 0.2, name.Text.Length * size * 0.3);
                else
                    Assert.Equal(Number(label, "x"), name.At.X);
                Assert.Equal((Number(label, "y"), 0.0, name.Text.EndsWith("water", StringComparison.Ordinal)), (name.At.Y, name.Angle, name.Water));
                names++;
            }
        }
        Assert.Equal(20, names);
    }

    // ---------------- What stayed as it was ----------------

    /// <summary>Of the old game's 17 regions with content and 15 links nothing is changed but a road more in four of them.</summary>
    [Fact]
    public void TheOldRegionsAndLinksAreWhatTheyWere()
    {
        Assert.Equal(Old.Regions.Keys, Live.Regions.Keys);
        foreach (var (id, was) in Old.Regions.Where(r => !Ids.Contains(r.Key)))
        {
            var now = Live.Regions[id];
            Assert.Equal((id, was.Roads.Count + (Neighbours.Contains(id) ? 1 : 0)), (id, now.Roads.Count));
            Assert.Equal(RecordSerializer.ToJson(was), RecordSerializer.ToJson(now with { Roads = [.. now.Roads.Take(was.Roads.Count)] }));
        }
        Assert.Equal(15, Old.Links.Count);
        Assert.Equal(Old.Links.Keys, Live.Links.Keys.Take(15));
        Assert.All(Old.Links, l => Assert.Equal(RecordSerializer.ToJson(l.Value), RecordSerializer.ToJson(Live.Links[l.Key])));
        // Where the three stand on the continent, their size and what they are beside each other is the old game's too.
        Assert.All(Ids, id => Assert.Equal((Old.Regions[id].Origin, Old.Regions[id].Width, Old.Regions[id].Height, Old.Regions[id].Order), (Live.Regions[id].Origin, Live.Regions[id].Width, Live.Regions[id].Height, Live.Regions[id].Order)));
    }

    /// <summary>Every 40 units over the continent: the ground is another only in the three regions and along the new roads; the coast is where it was, for the new places and roads needed no ground.</summary>
    [Fact]
    public void TheGroundIsAnotherOnlyInTheRegionsAndAlongTheirRoads()
    {
        var added = Neighbours.Select(id => (IReadOnlyList<WorldPoint>)[.. World.Region(id).Record.Roads[^1].Points().Select(World.Region(id).ToContinent)])
            .Concat(Live.Links.Values.Skip(15).Select(l => l.Ends.Select(e => World.Region(e.Region).ToContinent(e.At)).ToArray())).ToList();
        var (points, roads, regions) = (0, 0, 0);
        for (var y = -6100; y < 11000; y += 40)
            for (var x = -7200; x < 11200; x += 40)
            {
                WorldPoint at = new(x + 0.5, y + 0.5);
                double land = OldContinent.LandAt(at), now = World.LandAt(at);
                Assert.True(now >= land && now > 0 == land > 0, $"{at}: {land} was {now}");
                ContinentGround was = OldContinent.GroundAt(at), its = World.GroundAt(at);
                Assert.Equal((at, was.Region.Id), (at, its.Region.Id));
                points++;
                if (Ids.Contains(its.Region.Id))
                    regions++;
                else if ((was.Terrain, was.Zone.Name, was.Speed, was.Place?.Id, was.CarriageRefusal) != (its.Terrain, its.Zone.Name, its.Speed, its.Place?.Id, its.CarriageRefusal))
                {
                    Assert.Equal((at, ContinentTerrain.Road), (at, its.Terrain));
                    Assert.True(added.Min(r => WorldFooting.Distance(r, at)) <= 16 * World.Record.Scale + 1e-6, $"{at} in {its.Region.Id}");
                    roads++;
                }
            }
        Assert.True(points == 460 * 428 && regions > 15_000 && roads > 50, $"{points} points, {regions} in the regions, {roads} on roads");
    }

    // ---------------- A6's rules ----------------

    /// <summary>Between which neighbours the carriage has its way through each region without a road (GM4-18), and how wide it is at the narrowest, in km (World.md, "How it works", A6).</summary>
    static readonly (string Region, string From, string To, double Km)[] Ways =
    [
        ("hollow-tors", "sunward-coast", "starpit-plain", 21.6),
        ("starpit-plain", "alder-vale", "deep-desert", 76.8), ("starpit-plain", "alder-vale", "hollow-tors", 28.8), ("starpit-plain", "hollow-tors", "deep-desert", 28.8),
        ("low-city", "saffron-expanse", "verdigris-jungle", 136.8), ("low-city", "saffron-expanse", "duskpine-forest", 38.4),
    ];

    /// <summary>
    /// What is wrong with the three regions by the rules their drafts were held to, a line each: nothing is left out of a list for lying
    /// where it shouldn't, and a way that isn't there is as wrong as one that is shut.
    /// </summary>
    static List<string> Wrong(WorldTables tables, Dictionary<(string, string, string), double>? widths = null)
    {
        var wrong = new List<string>();
        var world = new Continent(tables);
        // On land as it is without these regions' roads and towns, which would keep ground for themselves: none may need it.
        void Stands(ContinentRegion region, WorldPoint local, string what)
        {
            var at = region.ToContinent(local);
            if (!(OldContinent.LandAt(at) > 0))
                wrong.Add($"{region.Id}: {what} is in the water at {local}");
            if (world.RegionAt(at) != region)
                wrong.Add($"{region.Id}: {what} is on {world.RegionAt(at).Id}'s ground at {local}");
            if (region.Outside(at) > 840)
                wrong.Add($"{region.Id}: {what} is {region.Outside(at):0} past the map at {local}");
        }
        // Every 5 units along a road, as it is walked.
        void Walked(ContinentRegion region, IReadOnlyList<WorldPoint> road, string what)
        {
            for (var i = 1; i < road.Count; i++)
                for (var (k, steps) = (0, Math.Max(1, (int)Math.Ceiling(road[i - 1].DistanceTo(road[i]) / 5))); k <= steps; k++)
                    Stands(region, new(road[i - 1].X + (road[i].X - road[i - 1].X) * k / steps, road[i - 1].Y + (road[i].Y - road[i - 1].Y) * k / steps), what);
        }
        var ends = tables.Links.Values.SelectMany(l => l.Ends).ToLookup(e => e.Region);
        var roads = new WorldRoutesRoads(world);
        var byRoad = ByRoad(world, roads);
        foreach (var region in Ids.Select(world.Region))
        {
            var record = region.Record;
            foreach (var place in record.Places)
                Stands(region, place.At, place.Name);
            for (var i = 0; i < record.Roads.Count; i++)
                Walked(region, record.Roads[i].Points(), $"road {i + 1}");
            foreach (var end in ends[region.Id])
            {
                Stands(region, end.At, end.Id);
                Stands(region, end.Arrival!.Value, $"the way in by {end.Id}");
            }
            Stands(region, record.Start, "the start");
            foreach (var free in tables.Guides[region.Id].FreePlaces)
            {
                Stands(region, free.At, free.Name);
                for (var k = 0; k < 16; k++)
                    Stands(region, new(free.At.X + Math.Cos(k * Math.PI / 8) * free.Radius, free.At.Y + Math.Sin(k * Math.PI / 8) * free.Radius), $"{free.Name}'s edge");
                var at = region.ToContinent(free.At);
                double road = world.Regions.Min(r => r.Roads.Min(path => WorldFooting.Distance([.. path.Select(r.ToContinent)], at))) / world.Record.Scale;
                double place = world.Regions.SelectMany(r => r.Record.Places.Select(p => p.At).Concat(r.Record.Sites.Select(s => s.At)).Select(r.ToContinent)).Min(p => p.DistanceTo(at)) / world.Record.Scale;
                if (road < free.ClearOfRoads)
                    wrong.Add($"{region.Id}: a road comes within {road:0} of {free.Name}");
                if (place < free.ClearOfPlaces)
                    wrong.Add($"{region.Id}: a settlement lies within {place:0} of {free.Name}");
            }

            // The zones: land in each and in each of their shapes; their levels fill the region's.
            var cells = Land(world, region);
            foreach (var zone in record.Zones)
            {
                if (!cells.Any(c => region.WildAt(c).Id == zone.Id))
                    wrong.Add($"{region.Id}: no land in {zone.Name}");
                foreach (var shape in zone.Shapes)
                    if (!cells.Any(c => region.WildAt(c).Id == zone.Id && shape.Holds(new(Math.Clamp(c.X, 0, record.Width), Math.Clamp(c.Y, 0, record.Height)), false)))
                        wrong.Add($"{region.Id}: no land in {shape} of {zone.Name}");
                if (zone.Levels is not { } levels || levels.Minimum < record.Levels!.Minimum || levels.Maximum > record.Levels.Maximum || levels.Minimum >= levels.Maximum)
                    wrong.Add($"{region.Id}: {zone.Name}'s levels {zone.Levels} aren't within {record.Levels}");
                if (zone.Shapes.Count == 0 != (zone == record.Zones[^1]))
                    wrong.Add($"{region.Id}: {zone.Name} has {zone.Shapes.Count} shapes");
            }
            if (record.Zones.Min(z => z.Levels?.Minimum) != record.Levels!.Minimum || record.Zones.Max(z => z.Levels?.Maximum) != record.Levels.Maximum)
                wrong.Add($"{region.Id}: the zones' levels don't fill {record.Levels}");

            foreach (var place in record.Places)
                if (!byRoad.Contains(region.ToContinent(place.At)))
                    wrong.Add($"{region.Id}: no road from Alderkeep to {place.Name}");

            // The drawn ways, and that there are some; then as wide as the ground leaves them, wherever they lie.
            if (tables.Guides[region.Id].OpenWays.Count == 0)
                wrong.Add($"{region.Id}: no way for the carriage is drawn");
            foreach (var way in tables.Guides[region.Id].OpenWays)
            {
                var points = way.Points();
                for (var i = 1; i < points.Count; i++)
                    for (var (k, steps) = (0, Math.Max(1, (int)Math.Ceiling(points[i - 1].DistanceTo(points[i]) / 4))); k <= steps; k++)
                    {
                        // Its ends lie on the neighbours' ground, whose own rules hold there.
                        var at = region.ToContinent(new(points[i - 1].X + (points[i].X - points[i - 1].X) * k / steps, points[i - 1].Y + (points[i].Y - points[i - 1].Y) * k / steps));
                        if (!Open(world, world.RegionAt(at), at))
                            wrong.Add($"{region.Id}: the drawn way is shut at {region.ToLocal(at)} ({world.GroundAt(at).Zone.Name})");
                    }
            }
            foreach (var (_, from, to, _) in Ways.Where(w => w.Region == region.Id))
            {
                var km = Width(world, region, world.Region(from), world.Region(to));
                widths?.Add((region.Id, from, to), km);
                if (km == 0)
                    wrong.Add($"{region.Id}: no way for the carriage from {from} to {to}");
            }
        }
        // What they add to their neighbours, and the ground between the maps: on land too.
        foreach (var region in Neighbours.Select(world.Region))
            Walked(region, region.Record.Roads[^1].Points(), "the new road");
        foreach (var link in tables.Links.Values.Where(l => l.Ends.Any(e => Ids.Contains(e.Region))))
        {
            WorldPoint a = world.Region(link.From.Region).ToContinent(link.From.At), b = world.Region(link.To.Region).ToContinent(link.To.At);
            for (var k = 0; k <= 100; k++)
                if (new WorldPoint(a.X + (b.X - a.X) * k / 100, a.Y + (b.Y - a.Y) * k / 100) is var at && !(OldContinent.LandAt(at) > 0))
                    wrong.Add($"{link.From.Region}: the road to {link.To.Region} is in the water at {at}");
        }
        return wrong;
    }

    /// <summary>Whether a carriage can go over a point without leaning on a road or a settlement: their ground counts as the zone they lie in.</summary>
    static bool Open(Continent world, ContinentRegion region, WorldPoint at)
    {
        var local = region.ToLocal(at);
        var ground = world.GroundAt(region, local);
        return ground.Passable && (ground.Terrain == ContinentTerrain.Road || ground.Place is not null ? region.WildAt(local).CarriageRefusal is null : ground.CarriageRefusal is null);
    }

    /// <summary>The region's land, a point every 16 units of the continent, in its own units.</summary>
    static List<WorldPoint> Land(Continent world, ContinentRegion region)
    {
        var land = new List<WorldPoint>();
        for (var y = region.Y0 - 840; y <= region.Y1 + 840; y += 16)
            for (var x = region.X0 - 840; x <= region.X1 + 840; x += 16)
                if (new WorldPoint(x, y) is var at && world.LandAt(at) > 0 && world.RegionAt(at) == region)
                    land.Add(region.ToLocal(at));
        return land;
    }

    /// <summary>Every settlement one comes to from Alderkeep on the roads' points and lines alone, nowhere off them.</summary>
    static HashSet<WorldPoint> ByRoad(Continent world, WorldRoutesRoads roads)
    {
        static (double, double) Key(WorldPoint at) => (Math.Round(at.X, 3), Math.Round(at.Y, 3));
        var numbers = roads.Points.Select((p, i) => (p, i)).ToDictionary(p => Key(p.p), p => p.i);
        var home = world.Region("alder-vale");
        var first = numbers[Key(home.ToContinent(home.Record.Places.Single(p => p.Id == "alderkeep").At))];
        var (seen, open) = (new HashSet<int> { first }, new Stack<int>([first]));
        while (open.TryPop(out var from))
            foreach (var to in roads.Edges[from])
            {
                WorldPoint a = roads.Points[from], b = roads.Points[to];
                // (The old roads have gaps one walks across; the line there isn't a road.)
                if (world.GroundAt(new((a.X + b.X) / 2, (a.Y + b.Y) / 2)) is { Terrain: ContinentTerrain.Road } or { Place: not null } && seen.Add(to))
                    open.Push(to);
            }
        return [.. world.Regions.SelectMany(r => r.Record.Places.Select(p => r.ToContinent(p.At))).Where(p => numbers.TryGetValue(Key(p), out var i) && seen.Contains(i))];
    }

    /// <summary>How wide the carriage's way through a region from one neighbour's ground to another's is at its narrowest, in km, by cells of 16 units as A6 measured it; 0: there is none.</summary>
    static double Width(Continent world, ContinentRegion region, ContinentRegion from, ContinentRegion to)
    {
        const int size = 16;
        double x0 = region.X0 - 840, y0 = region.Y0 - 840;
        int columns = (int)Math.Ceiling((region.X1 - region.X0 + 1680) / size), rows = (int)Math.Ceiling((region.Y1 - region.Y0 + 1680) / size);
        var owner = new ContinentRegion?[columns * rows];
        var open = new bool[columns * rows];
        var room = new double[columns * rows];
        for (var k = 0; k < open.Length; k++)
        {
            WorldPoint at = new(x0 + k % columns * size, y0 + k / columns * size);
            owner[k] = world.LandAt(at) > 0 ? world.RegionAt(at) : null;
            open[k] = owner[k] == region && Open(world, region, at);
            // A neighbour's ground is no wall; the sea and the region's own shut ground are.
            room[k] = open[k] || owner[k] is { } other && other != region ? 1e9 : 0;
        }
        const double aslant = 1.414;
        for (var j = 1; j < rows; j++)
            for (var i = 1; i < columns - 1; i++)
                if (j * columns + i is var k)
                    room[k] = new[] { room[k], room[k - 1] + 1, room[k - columns] + 1, room[k - columns - 1] + aslant, room[k - columns + 1] + aslant }.Min();
        for (var j = rows - 2; j >= 0; j--)
            for (var i = columns - 2; i > 0; i--)
                if (j * columns + i is var k)
                    room[k] = new[] { room[k], room[k + 1] + 1, room[k + columns] + 1, room[k + columns + 1] + aslant, room[k + columns - 1] + aslant }.Min();
        int[] Beside(int k) => [k - 1, k + 1, k - columns, k + columns];
        List<int> Border(ContinentRegion other) => [.. Enumerable.Range(0, open.Length).Where(k => open[k] && k % columns is var i && i > 0 && i < columns - 1 && k / columns is var j && j > 0 && j < rows - 1 && Beside(k).Any(q => owner[q] == other))];
        List<int> starts = Border(from), ends = Border(to);
        var best = 0;
        for (var need = 1; need < 80; need++)
        {
            var seen = new bool[open.Length];
            var next = new Stack<int>(starts.Where(k => room[k] >= need));
            foreach (var k in next)
                seen[k] = true;
            while (next.TryPop(out var k))
                foreach (var q in Beside(k))
                    if (q >= 0 && q < open.Length && open[q] && !seen[q] && room[q] >= need)
                    {
                        seen[q] = true;
                        next.Push(q);
                    }
            if (!ends.Any(k => seen[k]))
                break;
            best = need;
        }
        return best * 2 * size / world.Record.UnitsPerKm;
    }

    [Fact]
    public void ThreeRegionsKeepTheRulesTheyWereDrawnBy()
    {
        var widths = new Dictionary<(string, string, string), double>();
        Assert.Empty(Wrong(Live, widths));
        Assert.Equal(Ways.Select(w => (w.Region, w.From, w.To, w.Km)), widths.Select(w => (w.Key.Item1, w.Key.Item2, w.Key.Item3, Math.Round(w.Value, 1))));
    }

    /// <summary>The committed world with a region, its guide or a link to it changed, as a mod's files would.</summary>
    static WorldTables Broken(string id, Func<WorldRegion, WorldRegion>? region = null, Func<WorldGuide, WorldGuide>? guide = null, (string Id, Func<WorldLink, WorldLink> Change)? link = null)
    {
        using var world = new TestWorld();
        if (region is not null)
            world.Write(WorldNames.RegionPath(id), region(Live.Regions[id]));
        if (guide is not null)
            world.Write($"{WorldNames.GuidesFolder}/{id}", guide(Live.Guides[id]));
        if (link is var (name, change))
            world.Write($"{WorldNames.LinksFolder}/{name}", change(Live.Links[name]));
        return WorldDataTests.ReadAll(world.Data);
    }

    static T[] Changed<T>(IReadOnlyList<T> list, int index, Func<T, T> change) => [.. list.Select((item, i) => i == index ? change(item) : item)];

    /// <summary>The Low City's road from the north by Saltstair to Ebbgate.</summary>
    const int SaltstairsRoad = 0;

    static WorldPath Curve(double x0, double y0, double x1, double y1, double x2, double y2, double x3, double y3) => new() { Start = new(x0, y0), Pieces = [new WorldPathPiece.Cubic { First = new(x1, y1), Second = new(x2, y2), To = new(x3, y3) }] };

    /// <summary>Copies of the regions that each break a rule, A6's own among them, and what must be said of each.</summary>
    public static TheoryData<string, string> Copies() => new()
    {
        { "a town in the sea", "hollow-tors: Skywell is in the water at" },
        { "a road into the neighbour's ground, past the map", "starpit-plain: road 2 is on stormwake-hills's ground at" },
        { "a road through the sea", "hollow-tors: road 2 is in the water at" },
        { "a road far past the map", "past the map at" },
        { "an exit in the sea", "hollow-tors: south-road is in the water at" },
        { "a start on the neighbour's ground", "low-city: the start is on verdigris-jungle's ground at" },
        { "a neighbour's road through the sea", "sunward-coast: the new road is in the water at" },
        { "a zone's levels past the region's", "low-city: The Sea Gate's levels" },
        { "a region's lowest levels in no zone", "starpit-plain: the zones' levels don't fill" },
        { "a zone wholly under the one before it", "hollow-tors: no land in The Swallows" },
        { "one shape of a zone under the one before it", "starpit-plain: no land in Ellipse" },
        { "no road to a town", "hollow-tors: no road from Alderkeep to Skywell" },
        { "a road that ends short of its town", "low-city: no road from Alderkeep to Saltstair" },
        { "no open way", "hollow-tors: no way for the carriage from sunward-coast to starpit-plain" },
        { "an open way along the road alone", "hollow-tors: no way for the carriage from sunward-coast to starpit-plain" },
        { "no way drawn", "low-city: no way for the carriage is drawn" },
        { "the drawn way through the pits", "starpit-plain: the drawn way is shut at" },
        { "the free place by the road", "hollow-tors: a road comes within" },
        { "a town by the free place", "hollow-tors: a settlement lies within" },
        { "the free place's edge in the sea", "hollow-tors: Featherfall Head's edge is in the water at" },
    };

    static WorldTables Copy(string what) => what switch
    {
        "a town in the sea" => Broken("hollow-tors", r => r with { Places = Changed(r.Places, 1, p => p with { At = new(1500, 1330) }) }),
        "a road into the neighbour's ground, past the map" => Broken("starpit-plain", r => r with { Roads = Changed(r.Roads, 1, _ => Curve(955, 625, 600, 500, 100, 500, -400, 500)) }),
        "a road through the sea" => Broken("hollow-tors", r => r with { Roads = Changed(r.Roads, 1, _ => Curve(700, 560, 900, 1500, 1500, 1500, 1230, 470)) }),
        "a road far past the map" => Broken("low-city", r => r with { Roads = [.. r.Roads, new() { Start = new(650, 560), Pieces = [new WorldPathPiece.Line { To = new(-700, 560) }] }] }),
        "an exit in the sea" => Broken("hollow-tors", link: ("hollow-tors--starpit-plain", l => l with { From = l.From with { At = new(1500, 1330) } })),
        "a start on the neighbour's ground" => Broken("low-city", r => r with { Start = new(742, -150) }),
        "a neighbour's road through the sea" => Broken("sunward-coast", r => r with { Roads = Changed(r.Roads, r.Roads.Count - 1, _ => Curve(560, 500, 3000, 500, 3000, 900, 600, 1020)) }),
        "a zone's levels past the region's" => Broken("low-city", r => r with { Zones = Changed(r.Zones, 0, z => z with { Levels = new(82, 88) }) }),
        "a region's lowest levels in no zone" => Broken("starpit-plain", r => r with { Zones = Changed(r.Zones, r.Zones.Count - 1, z => z with { Levels = new(21, 25) }) }),
        "a zone wholly under the one before it" => Broken("hollow-tors", r => r with { Zones = Changed(r.Zones, 1, z => z with { Shapes = [r.Zones[0].Shapes[0]] }) }),
        "one shape of a zone under the one before it" => Broken("starpit-plain", r => r with { Zones = Changed(r.Zones, 1, z => z with { Shapes = [.. z.Shapes, new WorldShape.Ellipse { At = new(1065, 705), Rx = 40, Ry = 40 }] }) }),
        "no road to a town" => Broken("hollow-tors", r => r with { Roads = [r.Roads[0], r.Roads[2]] }),
"a road that ends short of its town" => Broken("low-city", r => r with { Roads = Changed(r.Roads, SaltstairsRoad, _ => new() { Start = r.Roads[SaltstairsRoad].Start, Pieces = [new WorldPathPiece.Line { To = r.Roads[SaltstairsRoad].Points()[2] }] }) }),
        "no open way" => Broken("hollow-tors", r => r with { Zones = Changed(r.Zones, r.Zones.Count - 1, z => z with { Carriage = false }) }),
        "an open way along the road alone" => Broken("hollow-tors", r => r with { Zones = [new() { Id = "the-belt", Name = "The Belt", Shapes = [new WorldShape.Box { Top = 300, Bottom = 360 }], Speed = 3, Levels = new(15, 20) }, .. r.Zones] }),
        "no way drawn" => Broken("low-city", guide: g => g with { OpenWays = [] }),
        "the drawn way through the pits" => Broken("starpit-plain", guide: g => g with { OpenWays = Changed(g.OpenWays, 0, w => w with { Pieces = [new WorldPathPiece.Through { Points = Changed([.. w.Points().Skip(1)], 6, _ => new(600, 600)) }] }) }),
        "the free place by the road" => Broken("hollow-tors", guide: g => g with { FreePlaces = Changed(g.FreePlaces, 0, f => f with { At = new(420, 800) }) }),
        "a town by the free place" => Broken("hollow-tors", r => r with { Places = [.. r.Places, new() { Id = "gullrest", Name = "Gullrest", At = new(830, 1000) }] }),
        "the free place's edge in the sea" => Broken("hollow-tors", guide: g => g with { FreePlaces = Changed(g.FreePlaces, 0, f => f with { Radius = 400 }) }),
        _ => throw new ArgumentException(what),
    };

    [Theory]
    [MemberData(nameof(Copies))]
    public void ACopyThatBreaksARuleIsFound(string what, string says) => Assert.Contains(Wrong(Copy(what)), w => w.Contains(says, StringComparison.Ordinal));
}
