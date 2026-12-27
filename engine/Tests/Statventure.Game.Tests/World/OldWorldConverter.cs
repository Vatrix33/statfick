using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using Statventure.Game.Data.World;
using Statventure.Game.Mods;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The converter of the old game's world (GM4 step A5; Docs/Assets.md, "The world's records"): the oracle module
/// <c>world-sources</c>'s committed results (<c>Reference/old-game/world-sources.json</c>, made by
/// <c>Tools/Scripts/make-old-game-references.sh world-sources</c> from the old map's modules in Node) made into the
/// regions, the links and the continent, each at its entry path; their JSON forms are what <c>Assets/World/world/</c>
/// holds (written with <c>STATVENTURE_WORLD_DATA=write</c>, <c>WorldDataTests</c>), and the land's grid its picture. What
/// stood in the old code by region id (<c>zoneAt</c>, <c>speedAt</c>, the carriage's open zones, the reach of roads, the
/// Stoneveil's heights) is the table <see cref="Rows"/> here, held to the old functions' answers by the tests. What the
/// later steps of GM4 fill in the files themselves is kept from them (<see cref="Kept"/>). The kinds of weather and the
/// climates aren't the old game's: their files are their source.
/// </summary>
static class OldWorldConverter
{
    public const string Module = "world-sources";

    /// <summary>The world pack's source folder and its file of the land's grey picture.</summary>
    public static string SourceFolder => Path.Combine(RaceOracle.Engine, "Assets", "World");
    public static string LandPicture => Path.Combine(SourceFolder, WorldNames.LandFolder, "continent.png");

    /// <summary>The continent's land's entry (its folder is <c>world/land</c>).</summary>
    public const string Land = "continent";

    static readonly Lazy<IReadOnlyList<(JsonElement Input, JsonElement Output)>> Cases = new(() => OldGameReference.Load(Module).Cases);

    /// <summary>The three regions the old game left uncharted, by its working ids: their names since GM4-48 to GM4-50 (the user, 2026-12-22). Their content is <see cref="NewRegionConverter"/>'s.</summary>
    static readonly Dictionary<string, string> Named = new() { ["uncharted-highlands"] = "hollow-tors", ["uncharted-steppe"] = "starpit-plain", ["uncharted-delta"] = "low-city" };

    /// <summary>A region's id now, from the old game's.</summary>
    public static string IdOf(string old) => Named.GetValueOrDefault(old, old);

    /// <summary>Each old region's module under its id now, in the order of <c>WorldRules.regions</c>.</summary>
    public static IReadOnlyList<(string Id, JsonElement Region)> Regions { get; } =
        [.. Cases.Value.Where(c => c.Input.TryGetProperty("region", out _)).Select(c => (IdOf(c.Input.GetProperty("region").GetString()!), c.Output))];

    public static JsonElement Links => One("links");
    public static JsonElement Continent => One("continent");
    static JsonElement Texts => One("texts");
    static JsonElement One(string part) => Cases.Value.Single(c => c.Input.TryGetProperty(part, out _)).Output;

    // ---------------- What stood in code, by region ----------------

    /// <summary>A zone as the old <c>zoneAt</c>, <c>speedAt</c> and <c>OPEN_ZONES</c> have it: its shapes (none: the rest), speed, whether a carriage drives there.</summary>
    sealed record Zone(string Name, WorldShape[]? Shapes, double Speed = 5, bool Open = false, string? PlaceName = null);

    /// <summary>A region's own row: its zones, and what else of it stood in code.</summary>
    sealed record Row(Zone[] Zones)
    {
        public double Speed { get; init; } = 5;
        public double NearTown { get; init; } = 110;
        public double RoadReach { get; init; } = 16;
        public string? Barred { get; init; }
        /// <summary>The C y of its southern and northern edges on the Stoneveil's climb, by its origin; not a mountain: false.</summary>
        public bool Climbs { get; init; }
        public string? WaterName { get; init; }
        public string? WaterRefusal { get; init; }
        public string? Description { get; init; }
    }

    static WorldShape Oval(JsonElement e, string? placeName = null, double? rx = null, double? ry = null) =>
        new WorldShape.Ellipse { At = PointOf(e), Rx = rx ?? e.GetProperty("rx").GetDouble(), Ry = ry ?? e.GetProperty("ry").GetDouble(), PlaceName = placeName };
    static WorldShape Oval(double x, double y, double rx, double ry) => new WorldShape.Ellipse { At = new(x, y), Rx = rx, Ry = ry };
    static WorldShape Box(double? left = null, double? top = null, double? right = null, double? bottom = null) =>
        new WorldShape.Box { Left = left, Top = top, Right = right, Bottom = bottom };
    static WorldShape[] Ovals(JsonElement list) => [.. list.EnumerateArray().Select(e => Oval(e))];
    static readonly WorldShape River = new WorldShape.River();

    static Row RowOf(string id, JsonElement r)
    {
        JsonElement A(string name) => r.GetProperty(name);
        switch (id)
        {
            case "alder-vale":
                var forests = A("forests");
                string great = Text(Texts.GetProperty("forests")[0]), copse = Text(Texts.GetProperty("forests")[1]);
                return new([
                    new("River", [River], 2),
                    new("Deep Forest", [Oval(forests[0], great, forests[0].GetProperty("deep").GetProperty("rx").GetDouble(), forests[0].GetProperty("deep").GetProperty("ry").GetDouble())]),
                    new("Forest", [Oval(forests[0], great), Oval(forests[1], copse)]),
                    new("Plains", null, 5, true, Text(Texts.GetProperty("plains")))])
                { RoadReach = 13, Description = Text(Texts.GetProperty("alderVale")) };
            case "stoneveil-foothills":
                return new([
                    new("River", [River], 2),
                    new("Mountainfoot", [Box(bottom: A("mountainfoot").GetProperty("y").GetDouble())]),
                    new("Hill-Plains", Ovals(A("hillAreas")), 5, true),
                    new("Plains", null, 5, true)])
                { NearTown = 120, Climbs = true, Description = Text(Texts.GetProperty("foothills")) };
            case "high-stoneveil":
                return new([
                    new("Lower Slopes", [Box(top: 745)], 4),
                    new("Dragonspine", [Box(left: 1190, bottom: 335)], 4),
                    new("Cliffside", [Box(right: 430), Box(left: 1190)], 4),
                    new("Frozen Heights", [Box(bottom: 295)], 4),
                    new("High Pass", null, 4)])
                { Speed = 4, Climbs = true, Barred = Text(Texts.GetProperty("mountainRoads")) };
            case "stoneveil-summit":
                return new([
                    new("Windcut Ascent", [Box(top: 735)], 3),
                    new("Giant Steps", [Box(right: 440)], 3),
                    new("Dragon Eyries", [Box(left: 1160)], 3),
                    new("Frozen Crown", [Box(bottom: 330)], 3),
                    new("Cloudbreak Ridge", null, 3)])
                { Speed = 3, Climbs = true, Barred = Text(Texts.GetProperty("mountainRoads")) };
            case "verdant-reach":
                var layers = A("forestLayers");
                return new([
                    new("Deep Forest", [Oval(layers.GetProperty("deep"))]),
                    new("Forest", [Oval(layers.GetProperty("forest"))]),
                    new("Outer Forest", [Oval(layers.GetProperty("outer"))]),
                    new("Plains", null, 5, true)]);
            case "sunward-coast":
                return new([
                    new("Salt Marsh", [Oval(A("saltMarsh"))], 3),
                    new("Beach", [Box(left: 1150)], 4, true),
                    new("Dunes", [Box(left: 950)], 4),
                    new("Windswept Plains", [Box(left: 590)], 5, true),
                    new("Coastal Plains", null, 5, true)]);
            case "cinder-isle":
                // Ember Scrub is where the island's oval holds .65 of its radii's squares.
                var isle = A("landShape");
                return new([
                    new("Caldera", [Oval(A("volcano"), rx: 100, ry: 85)], 2),
                    new("Lava Fields", [Oval(A("volcano"), rx: 225, ry: 180)], 3),
                    new("Ashen Slope", [Oval(A("volcano"))], 4),
                    new("Ember Scrub", [Oval(isle, rx: isle.GetProperty("rx").GetDouble() * Math.Sqrt(.65), ry: isle.GetProperty("ry").GetDouble() * Math.Sqrt(.65))]),
                    new("Black Sand Shore", null)])
                { Barred = Text(Texts.GetProperty("islands")) };
            case "stormwake-hills":
                return new([
                    new("Floodplain", [Oval(1160, 680, 230, 145)], 3),
                    new("Stormcrest", [Oval(A("stormcrest"))], 3),
                    new("Thunder Hills", Ovals(A("hillAreas")), 4, true),
                    new("Rainwashed Downs", null, 5, true)]);
            case "gloamfen-marsh":
                return new([
                    new("Abyssal Rift", [Oval(A("abyssalRift"))], 3),
                    new("Rocky Rise", [Oval(A("rockyRise"))], 4),
                    new("Deep Mire", [Oval(A("deepMire"))], 2),
                    new("Reedwater", [Oval(A("reedwater"))], 2),
                    new("Open Mire", null, 3)])
                { Speed = 3 };
            case "verdigris-jungle":
                return new([
                    new("Old Growth", [Oval(A("oldGrowth"))], 2),
                    new("High Canopy", [Oval(A("highCanopy"))], 3),
                    new("Dense Jungle", [Oval(A("denseCanopy"))], 3),
                    new("Outer Jungle", [Oval(A("outerCanopy"))], 4),
                    new("Jungle Verge", null, 4)])
                { Speed = 4 };
            case "mirrormere-basin":
                return new([
                    new("Desert Fringe", [Box(top: 820)], 4),
                    new("Reed Marsh", [Oval(A("marsh"))], 3),
                    new("Dry Steppe", [Box(top: 680)], 4, true),
                    new("Windcut Bluffs", [Box(right: 425)], 4),
                    new("Lake Shore", null, 5, true)])
                { WaterName = "Open Water", WaterRefusal = Text(Texts.GetProperty("lake")) };
            case "saffron-expanse":
                return new([
                    new("Oasis Grove", [Oval(A("oasis"))]),
                    new("Salt Pans", [Oval(A("saltPans"))], 3, true),
                    new("Glass Dunes", [Oval(A("glassDunes"))], 4),
                    new("Shifting Dunes", [Box(top: 590), Box(left: 1080)], 4),
                    new("Sunburnt Flats", null, 5, true)]);
            case "deep-desert":
                return new([
                    new("Pyramid Sanctum", [Oval(A("pyramid"))], 3),
                    new("Buried Necropolis", [Oval(A("necropolis"))], 4),
                    new("Obsidian Flats", [Oval(A("obsidianFlats"))], 3, true),
                    new("Howling Dunes", [Box(left: 600), Box(top: 630)], 4),
                    new("Outer Wastes", null, 5, true)]);
            case "crimson-divide":
                // North of the red line's 500 the escarpment, the dunes and the open desert; the bloodglass only south of it
                // (its oval stays there), the escarpment only north.
                return new([
                    new("Sunscorched Escarpment", [Oval(A("escarpment"))], 3),
                    new("Bloodglass Flats", [Oval(A("bloodglass"))], 3, true),
                    new("Caravan Dunes", [Box(bottom: 250)], 4),
                    new("Open Desert", [Box(bottom: A("crimsonBoundary").GetDouble())], 5, true),
                    new("Heart of the Red Waste", [Box(top: 820)], 4),
                    new("Crimson Dunes", null, 4)]);
            case "bloodstone-coast":
                return new([
                    new("Blood Coast", [Oval(A("bloodShore"))], 5, true),
                    new("Western Crags", [Oval(A("rockFields")[0])], 3),
                    new("Giant Rock Spires", [Oval(A("rockFields")[1])], 3),
                    new("Redwind Dunes", [Box(bottom: 430)]),
                    new("Sanguine Wastes", null, 5, true)]);
            case "ancient-battlefield":
                return new([
                    new("Bloodied Trenches", [Oval(A("trenches"))], 3),
                    new("Bone Pits", [Oval(A("bonePits"))], 4),
                    new("Mass Graves", [Oval(A("massGraves"))], 4),
                    new("Scavenger Verge", [Box(left: 1170)]),
                    new("Silent Westfield", [Box(right: 420)]),
                    new("Shattered Causeway", null)]);
            case "duskpine-forest":
                return new([
                    new("Frostbound Bog", [Oval(A("frostBog"))], 3),
                    new("Shadowroot Hollow", [Oval(A("shadowHollow"))], 4),
                    new("Deep Boreal", [Oval(A("deepBoreal"))], 4),
                    new("Frostpine Fringe", [Box(left: 1130)]),
                    new("Blackpine Woods", null)]);
            default:
                // The regions without content: their files' names are the only place their ids stand (working names).
                return r.TryGetProperty("uncharted", out var uncharted) && uncharted.GetBoolean()
                    ? new([new("Uncharted land", null, 5, true)])
                    : throw new InvalidDataException($"the converter has no row for the region {id}");
        }
    }

    /// <summary>The site's kinds.</summary>
    static string Lower(string kind) => kind.ToLowerInvariant().Replace(' ', '-');

    // ---------------- The records ----------------

    static readonly Lazy<IReadOnlyList<(string Path, object Record)>> All = new(() =>
    [
        .. Regions.Select((r, i) => (WorldNames.RegionPath(r.Id), (object)Grounded(r.Id, Kept<WorldRegion>(WorldNames.RegionPath(r.Id), Region(r.Id, r.Region, OrderAt(i)), KeepOf)))),
        .. LinkRecords().Select(l => (WorldNames.LinksFolder + "/" + l.Name, (object)l.Link)),
        (WorldNames.Continent, Kept(WorldNames.Continent, ContinentRecord(), (c, f) => c with { Borders = f.Borders, Wind = f.Wind })),
    ]);

    /// <summary>Every record of the old game's world, at its entry path (the land comes from its picture's importer): three of its regions empty.</summary>
    public static IReadOnlyList<(string Path, object Record)> Records => All.Value;

    static readonly Lazy<WorldTables> Tables = new(() =>
    {
        // The committed world's pack made again with the old game's records in the place of today's: the frozen world its answers are of (GM4-P28).
        using var folder = new ScratchFolder();
        foreach (var file in Directory.GetFiles(SourceFolder, "*", SearchOption.AllDirectories))
        {
            var path = Path.GetRelativePath(SourceFolder, file).Replace('\\', '/');
            if (path.StartsWith(WorldNames.RegionsFolder + "/", StringComparison.Ordinal) || path.StartsWith(WorldNames.LinksFolder + "/", StringComparison.Ordinal) || path.StartsWith(WorldNames.GuidesFolder + "/", StringComparison.Ordinal))
                continue;
            Directory.CreateDirectory(Path.GetDirectoryName(folder["world-sources/" + path])!);
            File.Copy(file, folder["world-sources/" + path]);
        }
        foreach (var (path, record) in Records)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(folder[$"world-sources/{path}.json"])!);
            File.WriteAllBytes(folder[$"world-sources/{path}.json"], RecordSerializer.ToJsonUtf8(record.GetType(), record));
        }
        var writer = new PackWriter();
        writer.AddFolder(folder["world-sources"], GameMods.GameKinds, Importers.Find(typeof(RecordTypes).Assembly, typeof(WorldRegion).Assembly));
        writer.Write(folder["old-world.pak"]);
        using var data = new VirtualFileSystem([Mount.Pack(folder["old-world.pak"])]);
        return WorldDataTests.ReadAll(data);
    });

    /// <summary>The old game's world by today's kinds: what its own answers are asked of, since the live one has grown (GM4-P28).</summary>
    public static WorldTables World => Tables.Value;

    /// <summary>Each converted record's JSON form by its file's path below <see cref="SourceFolder"/> (<c>world/regions/alder-vale.json</c>), the land's description among them.</summary>
    public static IReadOnlyDictionary<string, byte[]> Forms()
    {
        var forms = NewRegionConverter.Records.ToDictionary(r => r.Path + ".json", r => RecordSerializer.ToJsonUtf8(r.Record.GetType(), r.Record), StringComparer.Ordinal);
        var land = Continent.GetProperty("land");
        string N(string key) => land.GetProperty(key).GetRawText();
        forms.Add($"{WorldNames.LandFolder}/{Land}.land.json", System.Text.Encoding.UTF8.GetBytes(
            $"{{\n  \"x0\": {N("x0")},\n  \"y0\": {N("y0")},\n  \"step\": {N("step")},\n  \"unit\": {N("unit")},\n  \"picture\": \"{Land}.png\"\n}}\n"));
        return forms;
    }

    static int OrderAt(int index) => (index + 1) * 10;

    /// <summary>A converted record with what the later steps put into its committed file.</summary>
    static T Kept<T>(string path, T converted, Func<T, T, T> keep) where T : class => InTheFile<T>(path) is { } file ? keep(converted, file) : converted;

    /// <summary>The committed file's record, or null when there is none.</summary>
    internal static T? InTheFile<T>(string path) where T : class
    {
        var file = Path.Combine(SourceFolder, path + ".json");
        return File.Exists(file) ? RecordSerializer.FromJson<T>(File.ReadAllBytes(file)) : null;
    }

    /// <summary>The region with the old map's ground and what stands on it (GM4 step B4), where its file has none yet.</summary>
    static WorldRegion Grounded(string id, WorldRegion region) => region.Ground is null ? OldGround.On(id, region) : region;

    /// <summary>What a region's file keeps: where its name is painted, its land's kinds, its ground and what stands on it.</summary>
    internal static WorldRegion KeepOf(WorldRegion made, WorldRegion file) => made with
    {
        NameAt = file.NameAt, Land = file.Land, Terrain = file.Terrain, Ground = file.Ground, Scatter = file.Scatter, Features = file.Features, Banks = file.Banks,
        Zones = [.. made.Zones.Select(z => z with { Land = file.Zones.FirstOrDefault(f => f.Id == z.Id)?.Land })],
        Places = [.. made.Places.Select(p => p with { Model = file.Places.FirstOrDefault(f => f.Id == p.Id)?.Model })],
        Sites = [.. made.Sites.Select(s => s with { Model = file.Sites.FirstOrDefault(f => f.Id == s.Id)?.Model })],
    };

    static WorldRegion Region(string id, JsonElement r, int order)
    {
        var row = RowOf(id, r);
        var uncharted = r.TryGetProperty("uncharted", out var empty) && empty.GetBoolean();
        var levels = r.GetProperty("levels");
        WorldLevels? LevelsOf(string zone) => levels.TryGetProperty(zone, out var l) && !l.GetProperty("safe").GetBoolean() ? Levels(l) : null;
        var (title, emphasis) = Title(Text(r.GetProperty("title")));
        var origin = PointOf(r.GetProperty("origin"));
        return new()
        {
            Name = Text(r.GetProperty("name")), Order = order, Uncharted = uncharted, Origin = origin, Title = title, TitleEmphasis = emphasis,
            Description = row.Description ?? Text(r.GetProperty("description")),
            // The Alder Vale had no levels in its header; it shows them now like the others (W23).
            Levels = r.TryGetProperty("levelRange", out var range) && range.ValueKind == JsonValueKind.Object ? Levels(range) : id == "alder-vale" ? new(1, 15) : null,
            Start = PointOf(r.GetProperty("start")), Retreat = r.TryGetProperty("safeRetreatRegionId", out var retreat) ? retreat.GetString() : null,
            Speed = row.Speed, NearTown = row.NearTown, RoadReach = row.RoadReach, CarriageBarred = row.Barred, Climb = row.Climbs ? Climb(origin) : null,
            WaterName = row.WaterName ?? "Open Sea", WaterRefusal = row.WaterRefusal,
            Lakes = r.TryGetProperty("lake", out var lake)
                ? [new() { At = PointOf(lake), Rx = lake.GetProperty("rx").GetDouble(), Ry = lake.GetProperty("ry").GetDouble(), Islands = r.TryGetProperty("island", out var island) ? [OvalOf(island)] : [] }]
                : [],
            Places = [.. r.GetProperty("settlements").EnumerateArray().Select(p => Place(p, LevelsOf))],
            Sites = [.. r.GetProperty("sites").EnumerateArray().Select(s => new WorldSite
            {
                Id = Text(s.GetProperty("id")), Name = Text(s.GetProperty("name")), Kind = Lower(Text(s.GetProperty("kind"))), At = PointOf(s),
                Radius = s.GetProperty("radius").GetDouble(),
            })],
            Roads = [.. r.GetProperty("roads").EnumerateArray().Select(p => PathOf(p, "", p.GetProperty("bridge").GetBoolean() ? BridgeHalfWidth : 0))],
            Rivers = r.GetProperty("river") is { ValueKind: JsonValueKind.Object } river ? [PathOf(river, Text(Texts.GetProperty("river"))["Crossing ".Length..], 0)] : [],
            Zones = [.. row.Zones.Select(z => new WorldZone
            {
                Id = Lower(z.Name), Name = z.Name, Shapes = z.Shapes ?? [], Speed = z.Speed, Carriage = z.Open, Levels = LevelsOf(z.Name), PlaceName = z.PlaceName,
                NearTown = LevelsOf(z.Name + " - near Town") is { } near ? new() { Levels = near } : null,
            })],
            Lettering = [.. r.GetProperty("labels").EnumerateArray().Select(l => new WorldLettering
            {
                Text = Text(l.GetProperty("text")), At = PointOf(l), Angle = l.TryGetProperty("angle", out var angle) ? angle.GetDouble() : 0,
                Water = l.TryGetProperty("kind", out var kind) && (kind.GetString() == "river" ? true : throw new InvalidDataException($"a painted name of the kind {kind}")),
            })],
            Theme = uncharted ? null : id, BattleTheme = uncharted ? null : "combat@" + id,
            // A climate of its own by the same name (its numbers are its file's: GM4 step A3), the regions without content too: weather drifts over them.
            Climate = id,
        };
    }

    /// <summary>The old <c>onBridge</c>'s 12: how far to each side of its middle a bridge carries.</summary>
    const double BridgeHalfWidth = 12;

    static WorldPlace Place(JsonElement p, Func<string, WorldLevels?> levelsOf) => new()
    {
        Id = Text(p.GetProperty("id")), Name = Text(p.GetProperty("name")), Kind = Lower(Text(p.GetProperty("kind"))), At = PointOf(p),
        // Whom a class's place keeps out finds the old zone "Vampire Citadel" there, for the one such place.
        Access = p.TryGetProperty("requiresClass", out var access)
            ? new() { Class = Text(access), Zone = "vampire-citadel", Name = "Vampire Citadel", Levels = levelsOf("Vampire Citadel"), Note = Text(Texts.GetProperty("hostile")) }
            : null,
        Boat = p.TryGetProperty("boat", out var boat)
            ? new() { Region = Text(boat.GetProperty("regionId")), Place = Text(boat.GetProperty("settlementId")), Minutes = boat.GetProperty("minutes").GetDouble() }
            : null,
    };

    /// <summary>
    /// The Stoneveil's climb (W32): from the continent's y −300, the Foothills' southern edge, to −5100, the Summit's northern
    /// one, even before its smooth step.
    /// </summary>
    static WorldClimb Climb(WorldPoint origin)
    {
        const double foot = -300, top = -5100;
        double Share(double y) => (foot - y) / (foot - top);
        return new() { South = Share(origin.Y + 1000 * Continent.GetProperty("scale").GetDouble()), North = Share(origin.Y) };
    }

    static WorldPath PathOf(JsonElement path, string name, double bridge)
    {
        if (path.TryGetProperty("points", out var points))
        {
            var all = points.EnumerateArray().Select(PointOf).ToList();
            return new() { Name = name, Start = all[0], Pieces = [new WorldPathPiece.Through { Points = all[1..] }], Bridge = bridge };
        }
        return new()
        {
            Name = name, Start = PointOf(path.GetProperty("start")), Bridge = bridge,
            Pieces = [.. path.GetProperty("pieces").EnumerateArray().Select(piece =>
            {
                var through = piece.GetProperty("through").EnumerateArray().Select(PointOf).ToArray();
                var steps = piece.GetProperty("steps").GetInt32();
                return (WorldPathPiece)(piece.GetProperty("kind").GetString() switch
                {
                    "line" => new WorldPathPiece.Line { To = through[0], Steps = steps },
                    "quadratic" => new WorldPathPiece.Quadratic { Control = through[0], To = through[1], Steps = steps },
                    "cubic" => new WorldPathPiece.Cubic { First = through[0], Second = through[1], To = through[2], Steps = steps },
                    var kind => throw new InvalidDataException($"a path's piece of the kind {kind}"),
                });
            })],
        };
    }

    /// <summary>The links between regions in the old order (<c>ContinentRules.build</c>): each end its region's exit, arriving where the other end's exit put the hero.</summary>
    static IEnumerable<(string Name, WorldLink Link)> LinkRecords()
    {
        var regions = Regions.ToDictionary(r => r.Id, r => r.Region);
        var i = 0;
        foreach (var link in Links.EnumerateArray())
        {
            string from = Text(link.GetProperty("regions")[0]), to = Text(link.GetProperty("regions")[1]);
            JsonElement Exit(string region, int end) => regions[region].GetProperty("exits").EnumerateArray().Single(e => Text(e.GetProperty("id")) == Text(link.GetProperty("exits")[end]));
            JsonElement here = Exit(from, 0), there = Exit(to, 1);
            WorldLinkEnd End(string region, JsonElement exit, JsonElement other) => new()
            {
                Region = region, Id = Text(exit.GetProperty("id")), Name = Text(exit.GetProperty("name")), At = PointOf(exit.GetProperty("point")), Arrival = PointOf(other.GetProperty("targetPoint")),
            };
            yield return ($"{from}--{to}", new() { Order = OrderAt(i++), From = End(from, here, there), To = End(to, there, here) });
        }
    }

    static WorldContinent ContinentRecord()
    {
        JsonElement c = Continent, keep = c.GetProperty("keep"), start = c.GetProperty("start");
        double K(string key) => keep.GetProperty(key).GetDouble();
        return new()
        {
            Land = Land, Scale = c.GetProperty("scale").GetDouble(), UnitsPerKm = c.GetProperty("unitsPerKm").GetDouble(), Reach = c.GetProperty("reach").GetDouble(),
            Keep = new() { Road = K("road"), CastleCity = K("castle"), Town = K("town"), Site = K("site"), Exit = K("exit"), Start = K("start") },
            RoadGap = c.GetProperty("roadGap").GetDouble(), RoadSpeed = 7, RiverSpeed = 2,
            CarriageRoad = c.GetProperty("carriage").GetProperty("road").GetDouble(), CarriageOffRoad = c.GetProperty("carriage").GetProperty("offRoad").GetDouble(),
            CaravanSpeed = c.GetProperty("caravan").GetProperty("kmPerHour").GetDouble(), CaravanFare = c.GetProperty("caravan").GetProperty("silverPerKm").GetDouble(),
            StartRegion = Text(start.GetProperty("region")), StartMinute = start.GetProperty("minutes").GetDouble(),
            FallbackTheme = "alder-vale", FallbackBattleTheme = "combat", Clear = "clear",
            Borders = Borders(c.GetProperty("borders")),
        };
    }

    static WorldBorders Borders(JsonElement b) => new()
    {
        Blend = b.GetProperty("blend").GetDouble(), Bend = b.GetProperty("bend").GetDouble(), Inside = b.GetProperty("inside").GetDouble(), Corridor = b.GetProperty("corridor").GetDouble(),
    };

    // ---------------- The land ----------------

    /// <summary>The land's cells from the old <c>continent-shape.js</c> itself (255, a value and a count for a run; any other byte a cell).</summary>
    public static byte[] OldLandCells()
    {
        var source = File.ReadAllText(Path.Combine(TestPaths.OldGame, "scripts", "continent-shape.js"));
        var coded = Convert.FromBase64String(Regex.Match(source, "DATA: \"([A-Za-z0-9+/=]+)\"").Groups[1].Value);
        var land = Continent.GetProperty("land");
        var cells = new List<byte>(land.GetProperty("columns").GetInt32() * land.GetProperty("rows").GetInt32());
        for (var i = 0; i < coded.Length && cells.Count < cells.Capacity;)
        {
            if (coded[i] == 255)
            {
                cells.AddRange(Enumerable.Repeat(coded[i + 1], coded[i + 2]));
                i += 3;
            }
            else
                cells.Add(coded[i++]);
        }
        return [.. cells];
    }

    // ---------------- The forms' small parts ----------------

    static string Text(JsonElement value) => value.GetString() ?? throw new InvalidDataException("no text");
    static WorldPoint PointOf(JsonElement p) => new(p.GetProperty("x").GetDouble(), p.GetProperty("y").GetDouble());
    static WorldOval OvalOf(JsonElement e) => new() { At = PointOf(e), Rx = e.GetProperty("rx").GetDouble(), Ry = e.GetProperty("ry").GetDouble() };
    static WorldLevels Levels(JsonElement l) => new(l.GetProperty("minimum").GetInt32(), l.GetProperty("maximum").GetInt32());

    /// <summary>A title and the part of it the old page set in italics (<c>&lt;em&gt;</c>).</summary>
    static (string Title, string? Emphasis) Title(string markup)
    {
        var parts = Regex.Match(markup, "^([^<]*)<em>([^<]+)</em>([^<]*)$");
        if (!parts.Success)
            return markup.Contains('<') ? throw new InvalidDataException($"a title with other markup: {markup}") : (markup, null);
        return (parts.Groups[1].Value + parts.Groups[2].Value + parts.Groups[3].Value, parts.Groups[2].Value);
    }

    /// <summary>A path's points as the old game made them, from their doubles' bytes.</summary>
    public static WorldPoint[] OldPoints(JsonElement path)
    {
        var numbers = MemoryMarshal.Cast<byte, double>(Convert.FromBase64String(Text(path.GetProperty("bytes")))).ToArray();
        return [.. Enumerable.Range(0, numbers.Length / 2).Select(i => new WorldPoint(numbers[2 * i], numbers[2 * i + 1]))];
    }
}
