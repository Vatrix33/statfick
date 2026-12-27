using System.Security.Cryptography;
using System.Text.Json;
using Brutal.StbApi;
using Statventure.Audio;
using Statventure.Core;
using Statventure.Game.Data.World;
using Statventure.Game.Mods;
using Statventure.Imaging;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The world as data (GM4 step A5; Docs/Assets.md, "The world's records"): the converters' output from the old game's map
/// modules and the new regions' approved files is exactly the committed forms in <c>Assets/World/world/</c> (written with <c>STATVENTURE_WORLD_DATA=write</c>),
/// the land's picture its cells one for one; every region, place, site, road point, river, zone and link of the old world is the
/// old game's, compared apart from the converter (what the new regions change of it: <see cref="NewRegionTests"/>); <c>Assets/Packs/world.pak</c> is exactly what the packer makes of
/// <c>Assets/World</c> (<c>Tools/Scripts/make-world-pack.sh</c>), and the game, mounting its packs, has the world, every
/// record passing its checks.
/// </summary>
public class WorldDataTests
{
    /// <summary>Set to <c>write</c>: the converter's output is written into <c>Assets/World/world/</c>, the weathers', climates', seasons', looks' and map models' files written again in their form.</summary>
    public const string WriteVariable = "STATVENTURE_WORLD_DATA";

    static string WorldPak => Path.Combine(TestPaths.Packs, "world.pak");

    static bool Writing => Environment.GetEnvironmentVariable(WriteVariable) == "write";

    static readonly Lazy<WorldTables> CommittedValue = new(() =>
    {
        using var data = new VirtualFileSystem([Mount.Pack(WorldPak)]);
        return ReadAll(data);
    });

    /// <summary>The world of <paramref name="data"/>, read now, while it is mounted.</summary>
    internal static WorldTables ReadAll(VirtualFileSystem data)
    {
        var world = WorldTables.Load(data);
        _ = (world.Covers, world.Regions, world.Links, world.Weather, world.Seasons, world.Climates, world.Looks, world.Models, world.Guides, world.Land, world.Continent, world.Tiling);
        return world;
    }

    /// <summary>The committed world, from its pack.</summary>
    internal static WorldTables Committed => CommittedValue.Value;

    static readonly Lazy<Continent> Rules = new(() => new Continent(Committed));

    /// <summary>The continent's rules over the committed world.</summary>
    internal static Continent Continent => Rules.Value;

    /// <summary>The old game's world, three of its regions empty, made by the same converter: what the old game's modules are compared with. How the committed world differs from it is <see cref="NewRegionTests"/>' to say.</summary>
    static WorldTables Old => OldWorldConverter.World;

    static readonly string[] Charted =
    [
        "alder-vale", "stoneveil-foothills", "high-stoneveil", "stoneveil-summit", "verdant-reach", "sunward-coast", "cinder-isle", "stormwake-hills", "gloamfen-marsh",
        "verdigris-jungle", "mirrormere-basin", "saffron-expanse", "deep-desert", "crimson-divide", "bloodstone-coast", "ancient-battlefield", "duskpine-forest",
    ];

    // ---------------- The files ----------------

    [Fact]
    public void TheCommittedWorldIsWhatTheConvertersMake()
    {
        var forms = OldWorldConverter.Forms();
        var folder = OldWorldConverter.SourceFolder;
        string[] own = [WorldNames.WeatherFolder, WorldNames.ClimatesFolder, WorldNames.SeasonsFolder, WorldNames.CoversFolder, WorldNames.LooksFolder, WorldNames.ModelsFolder];
        if (Writing)
        {
            foreach (var (path, bytes) in forms)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(folder, path))!);
                File.WriteAllBytes(Path.Combine(folder, path), bytes);
            }
        }
        var committed = Directory.GetFiles(Path.Combine(folder, WorldNames.Folder), "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(folder, f).Replace('\\', '/')).Where(f => f != WorldNames.Tiling + ".json" && !own.Any(o => f.StartsWith(o + "/", StringComparison.Ordinal))).Order(StringComparer.Ordinal);
        Assert.Equal(forms.Keys.Append($"{WorldNames.LandFolder}/{OldWorldConverter.Land}.png").Order(StringComparer.Ordinal), committed);
        foreach (var (path, bytes) in forms)
            Assert.True(bytes.AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(folder, path))),
                $"Assets/World/{path} isn't the converters' output from the old map's modules and Docs/Game/New-Regions: run the game's tests with {WriteVariable}=write, then Tools/Scripts/make-world-pack.sh");
    }

    /// <summary>The weathers', climates', seasons', covers', looks' and map models' (GM4 step C7) files and the bake's numbers are their own source; they are in the records' form, so a tool that writes one changes only what it means to.</summary>
    [Fact]
    public void TheFilesThatAreTheirOwnSourceAreInTheRecordsForm()
    {
        foreach (var (folder, type, count) in new[] { (WorldNames.WeatherFolder, typeof(WorldWeather), 23), (WorldNames.ClimatesFolder, typeof(WorldClimate), 20), (WorldNames.SeasonsFolder, typeof(WorldSeason), 4), (WorldNames.CoversFolder, typeof(WorldCover), 58), (WorldNames.LooksFolder, typeof(WorldLook), 34), (WorldNames.ModelsFolder, typeof(WorldModel), 125) })
        {
            var files = Directory.GetFiles(Path.Combine(OldWorldConverter.SourceFolder, folder));
            Assert.Equal(count, files.Length);
            foreach (var file in files)
            {
                var bytes = File.ReadAllBytes(file);
                var form = RecordSerializer.ToJsonUtf8(type, RecordSerializer.FromJson(type, bytes));
                if (Writing)
                    File.WriteAllBytes(file, form);
                else
                    Assert.True(form.AsSpan().SequenceEqual(bytes), $"{file} isn't in its record's form");
            }
        }
        var tiling = File.ReadAllBytes(Path.Combine(OldWorldConverter.SourceFolder, WorldNames.Tiling + ".json"));
        Assert.True(RecordSerializer.ToJsonUtf8(typeof(WorldTiling), RecordSerializer.FromJson(typeof(WorldTiling), tiling)).AsSpan().SequenceEqual(tiling));
    }

    /// <summary>The land's picture holds the old land's cells, each a pixel, and the old cells are those the oracle read.</summary>
    [Fact]
    public void TheLandsPictureIsTheOldLandCellForCell()
    {
        var old = OldWorldConverter.OldLandCells();
        var land = OldWorldConverter.Continent.GetProperty("land");
        int columns = land.GetProperty("columns").GetInt32(), rows = land.GetProperty("rows").GetInt32();
        Assert.Equal((1150, 1069, 1150 * 1069), (columns, rows, old.Length));
        Assert.Equal(land.GetProperty("sha256").GetString(), Convert.ToHexStringLower(SHA256.HashData(old)));
        if (Writing)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(OldWorldConverter.LandPicture)!);
            Stb.WritePng(OldWorldConverter.LandPicture, columns, rows, 1, old);
        }
        var image = Stb.LoadFromMemory(File.ReadAllBytes(OldWorldConverter.LandPicture), 1);
        Assert.False(image.IsNull());
        Assert.Equal((columns, rows), (image.Width, image.Height));
        Assert.True(image.AsSpan().SequenceEqual(old), "the picture isn't the old land");
        image.Dispose();
        var record = Committed.Land[OldWorldConverter.Land];
        Assert.Equal((-7200.0, -6100.0, 16.0, 1150, 1069, 2.0), (record.X0, record.Y0, record.Step, record.Columns, record.Rows, record.Unit));
        Assert.True(record.Cells.AsSpan().SequenceEqual(old));
        // The old values: (byte − 127) × 2, land above 0.
        Assert.Equal((old[0] - 127) * 2.0, record.At(0, 0));
        Assert.Equal((old[500 * 1150 + 400] - 127) * 2.0, record.At(400, 500));
    }

    // ---------------- The old game's world, compared apart from the converter ----------------

    [Fact]
    public void TheRegionsAreTheOldGamesInItsOrder()
    {
        var world = Old;
        Assert.Equal(20, world.Regions.Count);
        Assert.Equal(OldWorldConverter.Regions.Select(r => r.Id), world.Regions.Keys);
        Assert.Equal(Charted, world.Regions.Where(r => !r.Value.Uncharted).Select(r => r.Key));
        Assert.Equal(Enumerable.Range(1, 20).Select(i => i * 10), world.Regions.Values.Select(r => r.Order));
        foreach (var (id, old) in OldWorldConverter.Regions)
        {
            var region = world.Regions[id];
            string? Old(string key) => old.TryGetProperty(key, out var value) ? value.GetString() : null;
            Assert.Equal(Old("name"), region.Name);
            // The old title's markup, from the title and its part in italics.
            Assert.Equal(Old("title"), region.TitleEmphasis is { } part ? region.Title.Replace(part, $"<em>{part}</em>", StringComparison.Ordinal) : region.Title);
            Assert.Equal((old.GetProperty("origin").GetProperty("x").GetDouble(), old.GetProperty("origin").GetProperty("y").GetDouble()), (region.Origin.X, region.Origin.Y));
            Assert.Equal((old.GetProperty("start").GetProperty("x").GetDouble(), old.GetProperty("start").GetProperty("y").GetDouble()), (region.Start.X, region.Start.Y));
            Assert.Equal((1600.0, 1000.0), (region.Width, region.Height));
            Assert.Equal(Old("safeRetreatRegionId"), region.Retreat);
            if (Old("description") is { } description)
                Assert.Equal(description, region.Description);
            Assert.NotEqual("", region.Description);
            var levels = old.TryGetProperty("levelRange", out var range) && range.ValueKind == JsonValueKind.Object
                ? new WorldLevels(range.GetProperty("minimum").GetInt32(), range.GetProperty("maximum").GetInt32()) : null;
            // The old Alder Vale had no levels; the new one shows them like the others (W23).
            Assert.Equal(id == "alder-vale" ? new WorldLevels(1, 15) : levels, region.Levels);
            // The header's line, which the screen makes from the name and the levels: the old one but for the Alder Vale's.
            Assert.Equal(id == "alder-vale" ? "THE ALDER VALE · REGIONAL MAP" : Screens.Map.MapTexts.Region(region), Old("eyebrow"));
        }
        Assert.Equal("Grassy plains, two forests, the River Aster, and four settlements.", world.Regions["alder-vale"].Description);
        Assert.StartsWith("Hill-ridden plains at the foot of the Stoneveil Range", world.Regions["stoneveil-foothills"].Description);
    }

    /// <summary>
    /// A point of the continent belongs to the region whose map is nearest, the first in the records' order where two are as
    /// near: at every point of step A1's grid and round the borders the old game's answer. The old game had an order of its own
    /// for that (the Verdant Reach after the Sunward Coast and Cinder Isle, not before them); no point lies between two regions
    /// whose order differs, a third is always far nearer, so the records' one order says both.
    /// </summary>
    [Fact]
    public void TheNearestRegionIsTheOldGames()
    {
        var scale = Old.Continent!.Scale;
        var maps = Old.Regions.Select(r => (Id: r.Key, Map: r.Value)).ToList();
        double Away(WorldRegion map, OldWorld.Point p)
        {
            double dx = Math.Max(0, Math.Max(map.Origin.X - p.X, p.X - map.Origin.X - map.Width * scale)), dy = Math.Max(0, Math.Max(map.Origin.Y - p.Y, p.Y - map.Origin.Y - map.Height * scale));
            return dx * dx + dy * dy;
        }
        var grid = WorldOracle.Territory().Select(t => (t.At, t.Region)).ToList();
        var borders = WorldOracle.Cases("world-land", "border").SelectMany(c => c.Input.GetProperty("points").EnumerateArray().Zip(c.Output.EnumerateArray(), (at, region) => (At: OldWorld.PointOf(at), Region: region.GetString()!))).ToList();
        Assert.Equal((78300, 276), (grid.Count, borders.Count));
        var wrong = grid.Concat(borders).Where(p => maps.MinBy(m => Away(m.Map, p.At)).Id != OldWorldConverter.IdOf(p.Region)).ToList();
        Assert.True(wrong.Count == 0, $"{wrong.Count} points, the first {wrong.FirstOrDefault()}");

        List<string> now = [.. maps.Select(m => m.Id)], ties = [.. OldWorld.Constants.TieOrder.Select(OldWorldConverter.IdOf)];
        var turned = now.SelectMany(a => now.Where(b => now.IndexOf(a) < now.IndexOf(b) && ties.IndexOf(a) > ties.IndexOf(b)).Select(b => (a, b))).ToList();
        Assert.Equal([("verdant-reach", "sunward-coast"), ("verdant-reach", "cinder-isle")], turned);
        // (The grid's points are 64 apart, and a distance changes by no more than the way between two points: 200 is room enough for all between them.)
        foreach (var (a, b) in turned)
            Assert.All(grid, p => Assert.True(Math.Sqrt(maps.Where(m => m.Id != a && m.Id != b).Min(m => Away(m.Map, p.At))) + 200 < Math.Sqrt(Math.Max(Away(Old.Regions[a], p.At), Away(Old.Regions[b], p.At))), $"{a} and {b} meet at {p.At}"));
    }

    [Fact]
    public void ThePlacesAndSitesAreTheOldGames()
    {
        var places = 0;
        var sites = 0;
        foreach (var (id, old) in OldWorldConverter.Regions)
        {
            var region = Old.Regions[id];
            var oldPlaces = old.GetProperty("settlements").EnumerateArray().ToList();
            Assert.Equal(oldPlaces.Count, region.Places.Count);
            foreach (var (was, place) in oldPlaces.Zip(region.Places))
            {
                Assert.Equal((was.GetProperty("id").GetString(), was.GetProperty("name").GetString(), was.GetProperty("x").GetDouble(), was.GetProperty("y").GetDouble(), 32.0),
                    (place.Id, place.Name, place.At.X, place.At.Y, place.Radius));
                Assert.Equal(was.GetProperty("kind").GetString(), place.Kind switch { WorldNames.CastleCity => "Castle city", WorldNames.Town => "Town", var kind => kind });
                Assert.Equal(was.TryGetProperty("requiresClass", out var access) ? access.GetString() : null, place.Access?.Class);
                Assert.Equal(was.TryGetProperty("boat", out var boat) ? (boat.GetProperty("regionId").GetString(), boat.GetProperty("settlementId").GetString(), boat.GetProperty("minutes").GetDouble()) : default,
                    place.Boat is { } trip ? ((string?)trip.Region, (string?)trip.Place, trip.Minutes) : default);
                places++;
            }
            var oldSites = old.GetProperty("sites").EnumerateArray().ToList();
            Assert.Equal(oldSites.Count, region.Sites.Count);
            foreach (var (was, site) in oldSites.Zip(region.Sites))
            {
                Assert.Equal((was.GetProperty("id").GetString(), was.GetProperty("name").GetString(), was.GetProperty("x").GetDouble(), was.GetProperty("y").GetDouble(), was.GetProperty("radius").GetDouble(),
                    was.GetProperty("kind").GetString()!.ToLowerInvariant()), (site.Id, site.Name, site.At.X, site.At.Y, site.Radius, site.Kind));
                sites++;
            }
        }
        Assert.Equal((27, 3), (places, sites));
        var keep = Old.Regions["bloodstone-coast"].Places.Single();
        Assert.Equal(("vampire", "vampire-citadel", "Vampire Citadel", new WorldLevels(67, 70), "Hostile to non-Vampires"), (keep.Access!.Class, keep.Access.Zone, keep.Access.Name, keep.Access.Levels, keep.Access.Note));
    }

    /// <summary>Every point of every road and river as the old game has it, to the last bit, though only its pieces are stored.</summary>
    [Fact]
    public void EveryRoadAndRiverPointIsTheOldGamesToTheLastBit()
    {
        int roads = 0, rivers = 0, points = 0;
        void Same(JsonElement old, WorldPath path, string what)
        {
            WorldPoint[] was = OldWorldConverter.OldPoints(old), now = [.. path.Points()];
            Assert.True(old.GetProperty("count").GetInt32() == now.Length && was.Length == now.Length, $"{what}: {now.Length} points for {was.Length}");
            for (var i = 0; i < was.Length; i++)
                Assert.True(BitConverter.DoubleToInt64Bits(was[i].X) == BitConverter.DoubleToInt64Bits(now[i].X) && BitConverter.DoubleToInt64Bits(was[i].Y) == BitConverter.DoubleToInt64Bits(now[i].Y),
                    $"{what}, point {i}: {now[i]} for {was[i]}");
            points += was.Length;
        }
        foreach (var (id, old) in OldWorldConverter.Regions)
        {
            var region = Old.Regions[id];
            var oldRoads = old.GetProperty("roads").EnumerateArray().ToList();
            Assert.Equal(oldRoads.Count, region.Roads.Count);
            foreach (var (was, road) in oldRoads.Zip(region.Roads))
            {
                Same(was, road, $"{id}'s road {roads++}");
                Assert.Equal(was.GetProperty("bridge").GetBoolean() ? 12 : 0, road.Bridge);
            }
            var hasRiver = old.GetProperty("river").ValueKind == JsonValueKind.Object;
            Assert.Equal(hasRiver ? 1 : 0, region.Rivers.Count);
            if (hasRiver)
            {
                Same(old.GetProperty("river"), region.Rivers[0], $"{id}'s river");
                Assert.Equal("River Aster", region.Rivers[0].Name);
                rivers++;
            }
        }
        Assert.Equal((36, 2, 2070), (roads, rivers, points));
        // Mirrormere's ring comes as its points: its sines needn't be .NET's.
        Assert.IsType<WorldPathPiece.Through>(Assert.Single(Old.Regions["mirrormere-basin"].Roads[0].Pieces));
    }

    /// <summary>
    /// The zones over a grid of every region's own ground, off its roads, places and water: the first zone with a shape there
    /// has the name (with " - near Town" where it differs near one), the speed and the carriage's answer of the old
    /// <c>zoneAt</c>, <c>speedAt</c> and <c>carriageGround</c>.
    /// </summary>
    [Fact]
    public void TheZonesAnswerAsTheOldGamesDid()
    {
        var continent = Old.Continent!;
        var asked = 0;
        foreach (var (id, old) in OldWorldConverter.Regions)
        {
            var region = Old.Regions[id];
            var grid = old.GetProperty("grid");
            double step = grid.GetProperty("step").GetDouble(), offset = grid.GetProperty("offset").GetDouble();
            var answers = grid.GetProperty("answers");
            var rows = grid.GetProperty("rows").EnumerateArray().Select(r => r.GetString()!).ToList();
            Assert.Equal((25, 40), (rows.Count, rows[0].Length));
            for (var row = 0; row < rows.Count; row++)
                for (var column = 0; column < rows[row].Length; column++)
                {
                    if (rows[row][column] == '.')
                        continue;
                    var was = answers[rows[row][column] - 'A'];
                    var river = was[3].GetBoolean();
                    var point = new WorldPoint(column * step + offset, row * step + offset);
                    var zone = region.Zones.First(z => z.Shapes.Count == 0 || z.Shapes.Any(s => s.Holds(point, river)));
                    var near = zone.NearTown is not null && region.Places.Any(p => Math.Sqrt(Math.Pow(p.At.X - point.X, 2) + Math.Pow(p.At.Y - point.Y, 2)) <= region.NearTown);
                    Assert.Equal((id, point, was[0].GetString(), was[1].GetDouble(), was[2].GetBoolean()),
                        (id, point, zone.Name + (near ? " - near Town" : ""), river ? continent.RiverSpeed : zone.Speed, region.CarriageBarred is null && zone.Carriage));
                    asked++;
                }
        }
        Assert.InRange(asked, 15000, 20000);
    }

    /// <summary>
    /// The same at step A1's points: its grid, 20 units apart and 200 past each edge (asked at the nearest point of the map), and
    /// its pairs of points a thousandth of a unit apart on either side of every line between two zones.
    /// </summary>
    [Fact]
    public void TheZonesAnswerAsStepA1Measured()
    {
        var continent = Old.Continent!;
        var ends = Old.Links.Values.SelectMany(l => l.Ends).ToLookup(e => e.Region, e => e.At);
        int Asked(IEnumerable<(string Region, OldWorld.Point At, WorldOracle.Spot Spot)> points)
        {
            var asked = 0;
            foreach (var (old, at, was) in points)
            {
                var id = OldWorldConverter.IdOf(old);
                var region = Old.Regions[id];
                var point = new WorldPoint(Math.Clamp(at.X, 0, region.Width), Math.Clamp(at.Y, 0, region.Height));
                bool Within(WorldPoint middle, double reach) => Math.Sqrt(Math.Pow(middle.X - point.X, 2) + Math.Pow(middle.Y - point.Y, 2)) <= reach;
                // Roads, water, places, sites and the roads' ends come before the zones (the rules of step B1).
                if (was.Terrain is not ("land" or "river") || region.Places.Any(p => Within(p.At, 32)) || region.Sites.Any(s => Within(s.At, s.Radius)) || ends[id].Any(e => Within(e, 34)))
                    continue;
                var river = was.Terrain == "river";
                var zone = region.Zones.First(z => z.Shapes.Count == 0 || z.Shapes.Any(s => s.Holds(point, river)));
                var near = zone.NearTown is not null && region.Places.Any(p => Within(p.At, region.NearTown));
                Assert.Equal((id, at, was.Zone, was.Speed, was.Carriage),
                    (id, at, zone.Name + (near ? " - near Town" : ""), river ? continent.RiverSpeed : zone.Speed, region.CarriageBarred is null && zone.Carriage));
                asked++;
            }
            return asked;
        }
        Assert.Equal((111634, 2811), (Asked(WorldOracle.Grids()), Asked(WorldOracle.Lines())));
    }

    /// <summary>Each zone's levels, near towns too, are its encounter profile's; every hostile profile of a region is one of its zones' or its closed place's.</summary>
    [Fact]
    public void TheZonesLevelsAreTheOldProfiles()
    {
        foreach (var (id, old) in OldWorldConverter.Regions)
        {
            var region = Old.Regions[id];
            var now = region.Zones.Where(z => z.Levels is not null).Select(z => (z.Name, Levels: z.Levels!))
                .Concat(region.Zones.Where(z => z.NearTown is not null).Select(z => (Name: z.Name + " - near Town", Levels: z.NearTown!.Levels!)))
                .Concat(region.Places.Where(p => p.Access is not null).Select(p => (p.Access!.Name, Levels: p.Access.Levels!)));
            var was = region.Uncharted ? [] : old.GetProperty("levels").EnumerateObject().Where(l => !l.Value.GetProperty("safe").GetBoolean())
                .Select(l => (l.Name, Levels: new WorldLevels(l.Value.GetProperty("minimum").GetInt32(), l.Value.GetProperty("maximum").GetInt32())));
            Assert.Equal(was.OrderBy(l => l.Name, StringComparer.Ordinal), now.OrderBy(l => l.Name, StringComparer.Ordinal));
        }
    }

    [Fact]
    public void TheLinksAreTheOldGamesExitsInItsOrder()
    {
        var old = OldWorldConverter.Links.EnumerateArray().ToList();
        var regions = OldWorldConverter.Regions.ToDictionary(r => r.Id, r => r.Region);
        Assert.Equal(15, old.Count);
        Assert.Equal(old.Select(l => $"{l.GetProperty("regions")[0].GetString()}--{l.GetProperty("regions")[1].GetString()}"), Old.Links.Keys);
        var exits = 0;
        foreach (var (was, link) in old.Zip(Old.Links.Values))
        {
            foreach (var (end, other, i) in new[] { (link.From, link.To, 0), (link.To, link.From, 1) })
            {
                Assert.Equal(was.GetProperty("regions")[i].GetString(), end.Region);
                var exit = regions[end.Region].GetProperty("exits").EnumerateArray().Single(e => e.GetProperty("id").GetString() == end.Id);
                Assert.Equal((exit.GetProperty("name").GetString(), exit.GetProperty("point").GetProperty("x").GetDouble(), exit.GetProperty("point").GetProperty("y").GetDouble(), exit.GetProperty("targetRegionId").GetString()),
                    (end.Name, end.At.X, end.At.Y, other.Region));
                Assert.Equal((exit.GetProperty("targetPoint").GetProperty("x").GetDouble(), exit.GetProperty("targetPoint").GetProperty("y").GetDouble()), (other.Arrival!.Value.X, other.Arrival.Value.Y));
                exits++;
            }
        }
        Assert.Equal(regions.Values.Sum(r => r.GetProperty("exits").GetArrayLength()), exits);
    }

    [Fact]
    public void ThePaintedNamesAreTheOldGames()
    {
        var names = 0;
        foreach (var (id, old) in OldWorldConverter.Regions)
        {
            Assert.Equal(old.GetProperty("labels").EnumerateArray().Select(l => (l.GetProperty("text").GetString()!, l.GetProperty("x").GetDouble(), l.GetProperty("y").GetDouble(),
                    l.TryGetProperty("angle", out var angle) ? angle.GetDouble() : 0, l.TryGetProperty("kind", out _))),
                Old.Regions[id].Lettering.Select(l => (l.Text, l.At.X, l.At.Y, l.Angle, l.Water)));
            names += Old.Regions[id].Lettering.Count;
        }
        Assert.Equal(86, names);
    }

    [Fact]
    public void TheContinentsNumbersAreTheOldGames()
    {
        var c = Old.Continent!;
        var old = OldWorldConverter.Continent;
        double N(params string[] keys) => keys.Aggregate(old, (at, key) => at.GetProperty(key)).GetDouble();
        Assert.Equal((N("scale"), N("unitsPerKm"), N("reach"), N("roadGap")), (c.Scale, c.UnitsPerKm, c.Reach, c.RoadGap));
        Assert.Equal((1.4, 40 / 3.0, 600.0, 280.0), (c.Scale, c.UnitsPerKm, c.Reach, c.RoadGap), (a, b) => a.Item1 == b.Item1 && Math.Abs(a.Item2 - b.Item2) < 1e-12 && a.Item3 == b.Item3 && Math.Abs(a.Item4 - b.Item4) < 1e-9);
        Assert.Equal((55.0, 150.0, 110.0, 60.0, 80.0, 80.0), (c.Keep.Road, c.Keep.CastleCity, c.Keep.Town, c.Keep.Site, c.Keep.Exit, c.Keep.Start));
        Assert.Equal((N("keep", "road"), N("keep", "castle"), N("keep", "town"), N("keep", "site"), N("keep", "exit"), N("keep", "start")),
            (c.Keep.Road, c.Keep.CastleCity, c.Keep.Town, c.Keep.Site, c.Keep.Exit, c.Keep.Start));
        Assert.Equal((7.0, 2.0, 2.0, 1.5, 21.0, 2.0), (c.RoadSpeed, c.RiverSpeed, c.CarriageRoad, c.CarriageOffRoad, c.CaravanSpeed, c.CaravanFare));
        Assert.Equal((N("carriage", "road"), N("carriage", "offRoad"), N("caravan", "kmPerHour"), N("caravan", "silverPerKm")), (c.CarriageRoad, c.CarriageOffRoad, c.CaravanSpeed, c.CaravanFare));
        Assert.Equal((old.GetProperty("start").GetProperty("region").GetString(), N("start", "minutes")), (c.StartRegion, c.StartMinute));
        var start = Old.Regions[c.StartRegion].Start;
        Assert.Equal((N("start", "position", "x"), N("start", "position", "y")), (start.X, start.Y));
        Assert.Equal((N("borders", "blend"), N("borders", "bend"), N("borders", "inside"), N("borders", "corridor")), (c.Borders!.Blend, c.Borders.Bend, c.Borders.Inside, c.Borders.Corridor));
        Assert.Equal(("continent", "alder-vale", "combat"), (c.Land, c.FallbackTheme, c.FallbackBattleTheme));
    }

    /// <summary>
    /// The Stoneveil's heights (W32): the smooth step of the climb between a region's southern and northern edge is the old
    /// formula over the continent's y, 0 at the Foothills' foot, 1 at the Summit's top; no other region climbs.
    /// </summary>
    [Fact]
    public void TheClimbIsTheOldMountains()
    {
        foreach (var (id, region) in Old.Regions)
        {
            Assert.Equal(id is "stoneveil-foothills" or "high-stoneveil" or "stoneveil-summit", region.Climb is not null);
            if (region.Climb is not { } climb)
                continue;
            for (var y = 0; y <= 1000; y += 50)
            {
                var share = climb.South + (climb.North - climb.South) * (1000 - y) / 1000;
                var old = Math.Clamp((-300 - (region.Origin.Y + y * 1.4)) / 4800, 0, 1);
                Assert.Equal(old, share, 1e-12);
            }
        }
        Assert.Equal((0.0, 1.0), (Old.Regions["stoneveil-foothills"].Climb!.South, Old.Regions["stoneveil-summit"].Climb!.North));
    }

    /// <summary>What stood in the old code by a region's id is its record's: the reach of roads, what is near a town, the carriage, the lake.</summary>
    [Fact]
    public void WhatWasCodeByRegionIsInTheRecords()
    {
        foreach (var (id, region) in Old.Regions)
        {
            Assert.Equal(id == "alder-vale" ? 13 : 16, region.RoadReach);
            Assert.Equal(27, region.RiverReach);
            Assert.Equal(id == "stoneveil-foothills" ? 120 : 110, region.NearTown);
            Assert.Equal(id switch
            {
                "high-stoneveil" or "stoneveil-summit" => "The carriage cannot climb the Stoneveil's steep mountain roads.",
                "cinder-isle" => "The carriage stays on the mainland.",
                _ => null,
            }, region.CarriageBarred);
            Assert.Equal(id switch { "stoneveil-summit" => 3, "high-stoneveil" or "verdigris-jungle" => 4, "gloamfen-marsh" => 3, _ => 5 }, region.Speed);
            Assert.Equal(id == "mirrormere-basin" ? ("Open Water", "The lake is impassable on foot. Follow the shore road.") : ("Open Sea", null), (region.WaterName, region.WaterRefusal));
            Assert.Equal(region.Uncharted ? (null, null, id) : (id, "combat@" + id, id), (region.Theme, region.BattleTheme, region.Climate));
        }
        var lake = Assert.Single(Old.Regions["mirrormere-basin"].Lakes);
        Assert.Equal((740.0, 420.0, 480.0, 310.0), (lake.At.X, lake.At.Y, lake.Rx, lake.Ry));
        Assert.Equal((740.0, 420.0, 70.0, 52.0), (lake.Islands.Single().At.X, lake.Islands.Single().At.Y, lake.Islands.Single().Rx, lake.Islands.Single().Ry));
        Assert.Equal(1, Old.Regions.Values.Sum(r => r.Lakes.Count));
        // The places the map's line names their own way.
        Assert.Equal(["Great Alderwood", "Great Alderwood", "Foxglove Copse"], Old.Regions["alder-vale"].Zones.SelectMany(z => z.Shapes).Select(s => s.PlaceName).OfType<string>());
        Assert.Equal(["Grassy plains"], Old.Regions.Values.SelectMany(r => r.Zones).Select(z => z.PlaceName).OfType<string>());
    }

    // ---------------- The weathers and climates ----------------

    /// <summary>The 23 approved events in their list's order (<c>Docs/Port-Tasks/15_Weather/weather-list.md</c>), easing as decided (WX2–WX14; the rest in A3, <c>Docs/Game/World.md</c>, "The 23 events").</summary>
    [Fact]
    public void TheWeathersAreTheApprovedList()
    {
        var list = File.ReadLines(Path.Combine(RaceOracle.Engine, "Docs", "Port-Tasks", "15_Weather", "weather-list.md"))
            .Select(l => System.Text.RegularExpressions.Regex.Match(l, @"^### \d+\. ([A-Za-z ]+?)(?: \(.*\)| \*\(.*\)\*)?$")).Where(m => m.Success).Select(m => m.Groups[1].Value).ToList();
        Assert.Equal(23, list.Count);
        Assert.Equal(list, Committed.Weather.Values.Select(w => w.Name));
        Assert.Equal(list.Select(n => n.ToLowerInvariant().Replace(' ', '-')), Committed.Weather.Keys);
        Assert.Equal(Enumerable.Range(1, 23).Select(i => i * 10), Committed.Weather.Values.Select(w => w.Order));
        Assert.Equal(new Dictionary<string, string>
        {
            ["thunderstorm"] = "torrential-rain", ["torrential-rain"] = "heavy-rain", ["heavy-rain"] = "light-rain", ["light-rain"] = "overcast", ["blizzard"] = "snowfall", ["heavy-ash"] = "ashfall",
            ["snowfall"] = "overcast", ["hail"] = "light-rain", ["sandstorm"] = "gale", ["marsh-miasma"] = "fog", ["mana-storm"] = "overcast",
        }.OrderBy(e => e.Key, StringComparer.Ordinal), Committed.Weather.Where(w => w.Value.EasesTo is not null).Select(w => KeyValuePair.Create(w.Key, w.Value.EasesTo!)).OrderBy(e => e.Key, StringComparer.Ordinal));
        // The clear sky is one of them, named by the continent, not by code; snow that leaves the cold regions is rain.
        Assert.Equal("clear", Committed.Continent!.Clear);
        Assert.Equal("Clear", Committed.Weather[Committed.Continent.Clear].Name);
        Assert.Equal([("snowfall", "light-rain"), ("blizzard", "heavy-rain")], Committed.Weather.Where(w => w.Value.Elsewhere is not null).Select(w => (w.Key, w.Value.Elsewhere!)));
    }

    /// <summary>A climate for each region, those without content too; the one rule decided is Stormwake's (WX15).</summary>
    [Fact]
    public void EveryRegionHasAClimateAndOnlyStormwakesHasARule()
    {
        Assert.Equal(Committed.Regions.Keys.Order(StringComparer.Ordinal), Committed.Climates.Keys);
        Assert.Equal(new WorldClimateRule { AtLeast = "light-rain", AtMost = "thunderstorm", NightSteps = 1, NightFrom = 20, NightUntil = 5 }, Committed.Climates["stormwake-hills"].Rule);
        Assert.All(Committed.Climates.Where(c => c.Key != "stormwake-hills"), c => Assert.Null(c.Value.Rule));
    }

    /// <summary>The four seasons of 30 days, spring first (GM4-55, GM4-57), with the snow lines that bring the climates' winters down to the Foothills' northern half (GM4 step A3).</summary>
    [Fact]
    public void TheYearIsTheFourSeasonsOf30Days()
    {
        Assert.Equal([("spring", "Spring", 10, 30, -0.10), ("summer", "Summer", 20, 30, 0.40), ("autumn", "Autumn", 30, 30, -0.02), ("winter", "Winter", 40, 30, -0.33)],
            Committed.Seasons.Select(s => (s.Key, s.Value.Name, s.Value.Order, s.Value.Days, s.Value.SnowLine)));
        // every sky but the Hills' own rain changes with them
        Assert.All(Committed.Climates, c => Assert.True(c.Value.Seasons.Count > 0 || c.Key == "stormwake-hills", c.Key));
    }

    // ---------------- The pack and the game ----------------

    [Fact]
    public void WorldPakIsWhatThePackerMakesOfAssetsWorld()
    {
        using var folder = new ScratchFolder();
        var writer = new PackWriter();
        writer.AddFolder(OldWorldConverter.SourceFolder, GameMods.GameKinds, Importers.Find(typeof(RecordTypes).Assembly, typeof(WorldRegion).Assembly));
        writer.Write(folder["world.pak"]);
        Assert.True(File.ReadAllBytes(folder["world.pak"]).AsSpan().SequenceEqual(File.ReadAllBytes(WorldPak)),
            "Assets/Packs/world.pak isn't what the packer makes of Assets/World: run Tools/Scripts/make-world-pack.sh");
        using var pack = PackFile.Open(WorldPak);
        Assert.Empty(pack.Verify());
        Assert.All(pack.Entries, e => Assert.True(e.IsRecord, e.Path));
        Assert.Equal(20 + 20 + 23 + 20 + 4 + 58 + 3 + 1 + 1 + 34 + 125 + 1, pack.Entries.Count);
    }

    /// <summary>The game's packs mounted as the game mounts them: the world is world.pak's, and every record of it passes its checks, its references among them.</summary>
    [Fact]
    public void TheGameHasTheWorldAndEveryRecordPassesItsChecks()
    {
        using var folder = new ScratchFolder();
        Directory.CreateDirectory(folder["game/packs"]);
        foreach (var pack in Directory.GetFiles(TestPaths.Packs, "*.pak"))
            File.Copy(pack, Path.Combine(folder["game/packs"], Path.GetFileName(pack)));
        using var data = new VirtualFileSystem(Application.DataMounts(new ApplicationOptions(), folder["game"], _ => null));
        Assert.Equal(folder["game/packs/world.pak"], data.Origin(WorldNames.Continent));
        var world = WorldTables.Load(data);
        Assert.Equal((20, 20, 23, 20, 4, 58, 3, 1), (world.Regions.Count, world.Links.Count, world.Weather.Count, world.Climates.Count, world.Seasons.Count, world.Covers.Count, world.Guides.Count, world.Land.Count));
        Assert.Equal((34, 125), (world.Looks.Count, world.Models.Count));
        // The kinds of what the world's records name: its own, the music's themes and the map's models.
        var lookup = new ModCheck.KindLookup(data.List(WorldNames.Folder).Concat(data.List(MusicNames.Themes)).Concat(data.List("models/map")).ToDictionary(p => p, p => RecordTypes.NameOf(data.Load(GameMods.GameKinds, p).GetType()), StringComparer.Ordinal));
        foreach (var path in data.List(WorldNames.Folder))
            Assert.Equal((path, ""), (path, string.Join("; ", RecordChecks.Check(data.Load(GameMods.GameKinds, path), data, lookup))));
    }

    /// <summary>No region of the game is without content any more, and the working ids the three had in the old game stand in no source of the world and in no code; nor does any code name the three.</summary>
    [Fact]
    public void NoUnchartedIdIsLeft()
    {
        Assert.DoesNotContain(Committed.Regions, r => r.Value.Uncharted);
        var files = Directory.GetFiles(OldWorldConverter.SourceFolder, "*.json", SearchOption.AllDirectories);
        Assert.True(files.Length > 100);
        Assert.All(files, f => Assert.DoesNotContain("uncharted-", File.ReadAllText(f), StringComparison.Ordinal));
        foreach (var file in Directory.GetFiles(Path.Combine(RaceOracle.Engine, "Game"), "*.cs", SearchOption.AllDirectories).Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)))
            Assert.All(NewRegionConverter.Ids.Append("uncharted-"), id => Assert.DoesNotContain(id, File.ReadAllText(file), StringComparison.Ordinal));
    }
}
