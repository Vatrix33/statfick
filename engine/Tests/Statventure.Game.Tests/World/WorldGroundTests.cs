using System.Security.Cryptography;
using System.Text.Json;
using Brutal.StbApi;
using Statventure.Game.Data.World;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The ground of the old game's 17 regions as sources (GM4 step B4; Docs/Assets.md, "The regions' ground"): every cell the old
/// map drew has its height, cover and water there, the borders' cells among them; the covers follow the rules written
/// here again; the tones are as near as said; and everything the old painter read of a region has its place in the sources.
/// </summary>
public class WorldGroundTests
{
    static WorldTables Game => WorldDataTests.Committed;

    public static TheoryData<string> Regions => new(OldGround.Regions.Keys);

    // ---------------- The cells ----------------

    /// <summary>A cell of the old finished grid: what it held (the names of <c>map-terrain.js</c>'s channels), its land and its place.</summary>
    sealed record Cell(int Column, int Row, double Land, double Area, double R, double G, double B, double H, double Water, double Forest, double Pine, double Rock, double Wet, double Sand, double Snow, double Farm, double Glow, double Mask);

    static List<Cell> Samples(JsonElement old)
    {
        Assert.Equal(["r", "g", "b", "h", "water", "forest", "pine", "rock", "wet", "sand", "snow", "farm", "glow", "mask"], old.GetProperty("channels").EnumerateArray().Select(c => c.GetString()));
        return [.. old.GetProperty("samples").EnumerateArray().Select(s =>
        {
            double[] v = [.. s.EnumerateArray().Select(x => x.GetDouble())];
            return new Cell((int)v[0], (int)v[1], v[2], v[3], v[4], v[5], v[6], v[7], v[8], v[9], v[10], v[11], v[12], v[13], v[14], v[15], v[16], v[17]);
        })];
    }

    /// <summary>An old grid and where its cells lie in the sources' wider one.</summary>
    sealed class Grid
    {
        public readonly WorldTerrain Ground;
        public readonly int Columns, Rows;
        readonly int _right, _down;
        public readonly bool[] Pictured, Owned, Dry;

        public Grid(string region)
        {
            var old = OldGround.Regions[region];
            var grid = old.GetProperty("grid");
            Ground = OldGround.Load(region);
            (Columns, Rows) = (grid.GetProperty("columns").GetInt32(), grid.GetProperty("rows").GetInt32());
            double right = (grid.GetProperty("x0").GetDouble() - Ground.X0) / Ground.Step, down = (grid.GetProperty("y0").GetDouble() - Ground.Y0) / Ground.Step;
            (_right, _down) = ((int)right, (int)down);
            Assert.Equal((right, down), (_right, _down));
            Assert.True(_right >= 0 && _down >= 0 && _right + Columns <= Ground.Columns && _down + Rows <= Ground.Rows, "the old grid reaches past the sources'");
            (Pictured, Owned, Dry) = (Runs("pictured"), Runs("owned"), Runs("dry"));

            bool[] Runs(string name)
            {
                var cells = new bool[Columns * Rows];
                var lines = old.GetProperty(name).GetString()!.Split(';');
                Assert.Equal(Rows + 1, lines.Length);
                for (var row = 0; row < Rows; row++)
                {
                    var at = row * Columns;
                    var runs = lines[row].Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    for (var i = 0; i < runs.Length; i += 2)
                    {
                        at += int.Parse(runs[i]);
                        var count = int.Parse(runs[i + 1]);
                        cells.AsSpan(at, count).Fill(true);
                        at += count;
                    }
                }
                return cells;
            }
        }

        /// <summary>The place in the sources of an old cell.</summary>
        public int At(int cell) => (cell / Columns + _down) * Ground.Columns + cell % Columns + _right;

        /// <summary>Whether a cell is at the picture's rim, beside one without ground: the old slopes ran into nothing there, and three regions' colours with them.</summary>
        public bool Rim(int cell)
        {
            int x = cell % Columns, y = cell / Columns;
            return x == 0 || y == 0 || x == Columns - 1 || y == Rows - 1 || !Pictured[cell - 1] || !Pictured[cell + 1] || !Pictured[cell - Columns] || !Pictured[cell + Columns];
        }

        public string CoverAt(int cell) => Ground.Kinds[Ground.Grounds[At(cell)] - 1].Cover;
    }

    /// <summary>
    /// Every cell of the old picture, its borders' and all: the height to a seventh of a metre, the region's own water, and,
    /// but for the picture's rim, the cover. By digests of the old grid's cells; the samples below say where one is wrong.
    /// </summary>
    [Theory]
    [MemberData(nameof(Regions))]
    public void EveryCellOfTheOldPictureIsInTheSources(string region)
    {
        var old = OldGround.Regions[region];
        var grid = new Grid(region);
        var ground = grid.Ground;
        string[] names = ["", .. old.GetProperty("covers").EnumerateArray().Select(c => c.GetProperty("name").GetString()!)];
        var number = new byte[ground.Kinds.Count + 1];
        for (var i = 0; i < ground.Kinds.Count; i++)
            number[i + 1] = (byte)Array.IndexOf(names, ground.Kinds[i].Cover);
        var heights = new List<int>();
        var covers = new List<byte>();
        var water = new List<byte>();
        for (var cell = 0; cell < grid.Pictured.Length; cell++)
        {
            if (!grid.Pictured[cell])
                continue;
            var at = grid.At(cell);
            Assert.True(ground.Grounds[at] > 0, $"no ground at {cell % grid.Columns}, {cell / grid.Columns}");
            heights.Add((int)Math.Round(ground.Heights[at] * 7.0));
            water.Add(ground.Water.Length > 0 ? ground.Water[at] : (byte)0);
            if (!grid.Rim(cell))
                covers.Add(number[ground.Grounds[at]]);
        }
        Assert.Equal(old.GetProperty("cells").GetInt32(), heights.Count);
        var digests = old.GetProperty("sha256");
        Assert.Equal(digests.GetProperty("heights").GetString(), Convert.ToHexStringLower(SHA256.HashData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(heights.ToArray().AsSpan()))));
        Assert.Equal(digests.GetProperty("covers").GetString(), Convert.ToHexStringLower(SHA256.HashData(covers.ToArray())));
        Assert.Equal(digests.GetProperty("water").GetString(), Convert.ToHexStringLower(SHA256.HashData(water.ToArray())));
    }

    /// <summary>
    /// The ground goes on past the old picture wherever land does, for heights that are blended over about 300 units of the
    /// continent (step B5), and black lies round it. Round Cinder Isle is only the sea, and its picture reached to where that ends.
    /// </summary>
    [Theory]
    [MemberData(nameof(Regions))]
    public void TheGroundGoesOnPastTheBorder(string region)
    {
        var grid = new Grid(region);
        var more = grid.Ground.Grounds.Count(g => g > 0) - grid.Pictured.Count(p => p);
        var overLand = Samples(OldGround.Regions[region]).Any(s => s.Mask < 0.5 && s.Land > 0);
        Assert.Equal(region != "cinder-isle", overLand);
        Assert.True(overLand ? more > 0.05 * grid.Pictured.Count(p => p) : more == 0, $"{more} cells more");
        Assert.Contains((byte)0, grid.Ground.Grounds);
    }

    // ---------------- The covers' rules ----------------

    static bool Trees(Cell c) => c.Forest > 0.04;
    static bool Wood(Cell c) => c.Forest > 0.3;
    /// <summary>(The old grid's 0.55 is a little more than that, and the samples have seven digits.)</summary>
    static bool Thick(Cell c) => c.Forest >= 0.55;
    static string Pines(Cell c) => Thick(c) ? "pine-forest" : Wood(c) ? "pine-woodland" : "open-pine-woodland";
    static bool Field(Cell c) => c.Farm > 0.525;

    /// <summary>The Stoneveil's: ice is the bluest snow; past the rock and the pines the height decides.</summary>
    static string Mountain(Cell c, Func<Cell, string?> between) =>
        c.Snow > 0.9 && c.B - c.R > 4 ? "ice" : c.Snow > 0.6 ? "snow" : c.Rock > 0.45 ? "rock" : between(c) ?? (c.H > 2750 ? "scree" : c.H > 1700 ? "alpine-meadow" : "grass");

    static string Dry(Cell c, Func<string> rest) => Wood(c) ? "woodland" : Trees(c) ? "open-woodland" : rest();

    /// <summary>Which cover a cell of the old grid is, region by region, written here a second time from Docs/Assets.md's table.</summary>
    static readonly Dictionary<string, Func<Cell, string>> Rules = new()
    {
        ["alder-vale"] = c => c.Forest > 0.7 ? c.Pine > 0.5 ? "old-forest" : "forest" : Field(c) ? "farmland" : Dry(c, () => c.Wet > 0.5 ? "riverbank" : "grass"),
        ["stoneveil-foothills"] = c => Mountain(c, c => Trees(c) && c.Pine > 0.5 ? Pines(c) : Field(c) ? "farmland" : Thick(c) ? "forest" : Wood(c) ? "woodland" : Trees(c) ? "open-woodland" : c.Wet > 0.5 ? "riverbank" : null),
        ["high-stoneveil"] = c => Mountain(c, c => Trees(c) ? Pines(c) : null),
        ["stoneveil-summit"] = c => Mountain(c, c => Trees(c) ? Pines(c) : null),
        ["verdant-reach"] = c => c.Forest > 0.64 ? c.Pine > 0.5 ? "old-forest" : "forest" : Field(c) ? "farmland" : Dry(c, () => "grass"),
        ["sunward-coast"] = c => c.Wet > 0.5 ? "salt-marsh" : c.Sand > 0.95 && c.B > 160 ? "beach" : c.Sand > 0.3 ? "dunes" : Field(c) ? "farmland" : Dry(c, () => "grass"),
        ["cinder-isle"] = c => c.Glow > 0.86 ? "lava-lake" : c.Glow > 0.5 ? "lava" : c.Rock > 0.6 ? "lava-field" : c.Sand > 0.5 ? "black-sand" : c.Rock > 0.25 ? "ash" : Dry(c, () => "scrub"),
        ["stormwake-hills"] = c => c.Rock > 0.4 ? "rock" : c.Wet > 0.4 ? "marsh" : Field(c) ? "farmland" : Thick(c) ? "forest" : Dry(c, () => c.R > c.G ? "bracken" : "grass"),
        ["gloamfen-marsh"] = c => c.Area > 0.5 ? "rift" : c.Rock > 0.4 ? "rock" : c.Wet < 0.15 ? "heath" : c.Wet > 0.6 ? "reedbed" : c.Pine > 0.4 ? "mire" : Dry(c, () => "peat"),
        ["verdigris-jungle"] = c => c.Forest > 0.6 ? c.Pine > 0.5 ? "old-jungle" : c.Rock > 0.5 ? "high-jungle" : "jungle" : Dry(c, () => "grass"),
        ["mirrormere-basin"] = c => c.Wet > 0.5 ? "marsh" : c.Rock > 0.4 ? "rock" : c.Sand > 0.5 ? "sand" : Field(c) ? "farmland" : Dry(c, () => c.R - c.G > 12 ? "steppe" : c.R > c.G ? "stony-ground" : "grass"),
        ["saffron-expanse"] = c => c.Snow > 0.5 ? "salt" : c.Pine > 0.5 ? "glass-sand" : Dry(c, () => c.Area > 0.5 ? "grass" : c.Rock > 0.4 ? "hardpan" : "sand"),
        ["deep-desert"] = c => c.Pine > 0.5 ? "obsidian" : c.Wet > 0.5 ? "paving" : c.Rock > 0.35 ? "gravel" : c.Sand > 0.5 ? "sand" : "buried-ground",
        ["crimson-divide"] = c => c.Pine > 0.5 ? "bloodglass" : c.Rock > 0.5 ? "rock" : c.Sand < 0.5 ? "mesa" : c.Snow > 0.5 ? "red-sand" : "sand",
        ["bloodstone-coast"] = c => c.Rock > 0.4 ? "rock" : c.Wet > 0.5 ? "red-shore" : c.Sand < 0.5 ? "stony-ground" : "red-sand",
        ["ancient-battlefield"] = c => c.Pine > 0.4 ? "bone-pit" : c.Wet > 0.5 ? "trenches" : c.Snow > 0.5 ? "graves" : Dry(c, () => c.Rock > 0.175 ? "battleground" : "grass"),
        ["duskpine-forest"] = c => c.Wet > 0.5 ? "frozen-bog" : c.Forest > 0.6 ? c.Snow > 0.5 ? "frosted-forest" : c.Pine > 0.5 ? "old-forest" : "forest" : c.Rock > 0.5 ? "hollow" :
            c.Snow > 0.5 ? "frosted-woodland" : Dry(c, () => "grass"),
    };

    /// <summary>The region's own water of an old cell: none where the land's sea is, nor what only darkened toward its shore.</summary>
    /// <remarks>The samples have seven digits: a cell exactly on the line, as the old water beside every shore is, lies up to half of the last above it here.</remarks>
    static double OwnWater(Cell c) => c.Land > 0 && c.Water > 0.5 - c.Land / 48 + 1e-6 ? c.Water : 0;

    /// <summary>Cells spread over the region, more at its borders and some of each cover: height, cover, water and tone, each from what the old grid held there.</summary>
    [Theory]
    [MemberData(nameof(Regions))]
    public void TheSamplesHaveTheirHeightCoverWaterAndTone(string region)
    {
        var old = OldGround.Regions[region];
        var grid = new Grid(region);
        var ground = grid.Ground;
        var tones = ground.Kinds.GroupBy(k => k.Cover).ToDictionary(g => g.Key, g => g.Select(k => k.Colour).ToList());
        var samples = Samples(old);
        Assert.True(samples.Count > 400 && samples.Count(s => s.Mask < 0.5) >= 80, $"{samples.Count} samples, {samples.Count(s => s.Mask < 0.5)} past the border's middle");
        double sum = 0, worst = 0;
        var shown = 0;
        foreach (var cell in samples)
        {
            var at = grid.At(cell.Row * grid.Columns + cell.Column);
            var kind = ground.At(at % ground.Columns, at / ground.Columns)!.Value;
            var where = $"{region} {cell.Column}, {cell.Row}";
            Assert.True(Math.Abs(ground.Heights[at] - cell.H) <= 1.0 / 14 + 0.002, $"{where}: {ground.Heights[at]} m, not {cell.H}");
            var own = OwnWater(cell);
            Assert.Equal((where, own > 0.5), (where, ground.Water.Length > 0 && ground.Water[at] >= WorldTerrain.Wet));
            if (own > 0 && ground.Water.Length > 0)
                Assert.True(Math.Abs(ground.Water[at] / 255.0 - own) <= 1 / 255.0, $"{where}: water {ground.Water[at]}, not {own * 255}");
            Assert.Equal((where, own > 0.5 ? "water" : Rules[region](cell)), (where, kind.Cover));
            if (kind.Cover == "water")
                continue;
            // The nearest of its cover's tones to the colour the cell had.
            double Off(string colour) => Enumerable.Range(0, 3).Sum(k => Math.Pow(Part(colour, k) - (k == 0 ? cell.R : k == 1 ? cell.G : cell.B), 2));
            Assert.True(Off(kind.Colour) <= tones[kind.Cover].Min(Off) + 0.01, $"{where}: {kind.Tone} isn't the nearest tone");
            if (!(cell.Land > 0) || cell.Mask < 0.5)
                continue;
            var off = Enumerable.Range(0, 3).Average(k => Math.Abs(Part(kind.Colour, k) - (k == 0 ? cell.R : k == 1 ? cell.G : cell.B)));
            (sum, worst, shown) = (sum + off, Math.Max(worst, off), shown + 1);
        }
        // Measured over every cell of land: 0.47 to 1.44 of 255 a region, at worst 31.8.
        Assert.True(sum / shown < 2 && worst < 32, $"{region}: the tones are off by {sum / shown:0.00} on average, {worst:0.0} at most");
    }

    /// <summary>At most 32 tones a region, each cover's together as light and warm as its cells were.</summary>
    [Theory]
    [MemberData(nameof(Regions))]
    public void ACoversTonesKeepItsColour(string region)
    {
        var grid = new Grid(region);
        var ground = grid.Ground;
        Assert.InRange(ground.Kinds.Count(k => k.Cover != "water"), 1, 32);
        var counts = new Dictionary<string, (int Count, double[] Sum)>();
        for (var cell = 0; cell < grid.Dry.Length; cell++)
        {
            if (!grid.Dry[cell] || grid.Rim(cell))
                continue;
            var kind = ground.Kinds[ground.Grounds[grid.At(cell)] - 1];
            var (count, sum) = counts.GetValueOrDefault(kind.Cover, (0, new double[3]));
            for (var k = 0; k < 3; k++)
                sum[k] += Part(kind.Colour, k);
            counts[kind.Cover] = (count + 1, sum);
        }
        foreach (var cover in OldGround.Regions[region].GetProperty("covers").EnumerateArray())
        {
            var name = cover.GetProperty("name").GetString()!;
            var (count, sum) = counts.GetValueOrDefault(name, (0, new double[3]));
            Assert.Equal((name, cover.GetProperty("cells").GetInt32()), (name, count));
            if (cover.GetProperty("colour") is not { ValueKind: JsonValueKind.Array } colour)
                continue;
            for (var k = 0; k < 3; k++)
                Assert.True(Math.Abs(sum[k] / count - colour[k].GetDouble()) < 1.5, $"{region}, {name}: {sum[k] / count:0.0} for {colour[k].GetDouble():0.0}");
        }
    }

    static int Part(string colour, int k) => Convert.ToInt32(colour.Substring(1 + k * 2, 2), 16);

    /// <summary>What the sources name is there: each ground's cover an entry of the world, its tone in the region's record; nothing else lies in the folder.</summary>
    [Fact]
    public void TheSourcesNameCoversAndTonesThatExist()
    {
        Assert.Equal(58, Game.Covers.Count);
        var used = new HashSet<string> { "sea" };
        foreach (var region in OldGround.Regions.Keys)
        {
            var record = Game.Regions[region];
            Assert.Equal(region, record.Terrain);
            var ground = OldGround.Load(region);
            foreach (var kind in ground.Kinds)
            {
                Assert.True(Game.Covers.ContainsKey(kind.Cover), $"{region}: no cover {kind.Cover}");
                Assert.Contains(record.Ground!.Tones, t => t.Name == kind.Tone);
                used.Add(kind.Cover);
            }
            Assert.Equal(ground.Kinds.Any(k => k.Cover == "water"), ground.Water.Length > 0);
        }
        // Every cover is some region's ground: none is listed for nothing.
        Assert.Equal(Game.Covers.Keys.Order(StringComparer.Ordinal), used.Order(StringComparer.Ordinal));
        Assert.Equal(["sea", "water"], Game.Covers.Where(c => c.Value.Water).Select(c => c.Key));
        // The three new regions' ground pictures are step D9's.
        Assert.Equal(NewRegionConverter.Ids, Game.Regions.Where(r => r.Value.Terrain is null).Select(r => r.Key));
        Assert.Equal(OldGround.Regions.Keys.SelectMany(r => (string[])[r + ".ground.json", r + ".ground.png", r + ".heights.png", .. OldGround.Load(r).Water.Length > 0 ? (string[])[r + ".water.png"] : []]).Order(StringComparer.Ordinal),
            Directory.GetFiles(OldGround.Folder).Select(f => Path.GetFileName(f)).Order(StringComparer.Ordinal));
    }

    // ---------------- The look ----------------

    /// <summary>
    /// What the old painter read of a region (a spec's names in <c>map-regions.js</c>) and where it is now: a test that it is there
    /// for the region, or null for what the user's word left out (GM4-33, 2026-12-22, "Bright and clear": no height lines, no grain).
    /// </summary>
    static readonly Dictionary<string, Func<string, WorldRegion, bool>?> Places = new()
    {
        ["field"] = (id, r) => r.Terrain == id && r.Ground!.Tones.Count(t => t.Name.Contains('.')) >= 5,
        ["prepare"] = (id, _) => OldGround.Load(id).Heights.Distinct().Skip(100).Any(),
        ["colorize"] = (_, r) => r.Ground!.Tones.Any(t => t.Name.StartsWith("snow.", StringComparison.Ordinal)) && r.Ground.Tones.Any(t => t.Name.StartsWith("rock.", StringComparison.Ordinal)),
        ["relief"] = (_, r) => Pattern(r, "hillshade").Numbers["low"] > 0,
        ["fields"] = (_, r) => Pattern(r, "crops") is { Tones.Count: > 1 } p && p.Tones[^1] == "crops.hedge",
        ["paint"] = (_, r) => r.Ground!.Patterns.Any(p => p.Kind is not ("hillshade" or "crops")),
        ["canopyFrom"] = (_, r) => r.Ground!.Patterns.Any(p => p.Kind.StartsWith("crowns.", StringComparison.Ordinal)),
        ["treeKind"] = (_, r) => r.Scatter.Any(s => s.Feature.StartsWith("tree-", StringComparison.Ordinal)),
        ["cover"] = (_, r) => r.Scatter.Any(s => !s.Feature.StartsWith("tree-", StringComparison.Ordinal)),
        ["decorate"] = (_, r) => r.Features.Count + r.Scatter.Count > 3,
        ["labels"] = (_, r) => r.Lettering.Count > 0,
        ["water"] = (_, r) => new[] { "water.shallow", "water.deep", "water.foam" }.All(n => r.Ground!.Tones.Any(t => t.Name == n)),
        ["river"] = (_, r) => r.Rivers.Count > 0 && r.Ground!.Tones.Any(t => t.Name == "river") && r.Ground.Tones.Any(t => t.Name == "river.light"),
        ["road"] = (_, r) => r.Ground!.Tones.Any(t => t.Name == "road") && r.Ground.Tones.Any(t => t.Name == "road.casing"),
        ["over"] = (_, r) => r.Banks.Count > 0,
        ["contours"] = null,
        ["micro"] = null,
    };

    static WorldPattern Pattern(WorldRegion region, string kind) => region.Ground!.Patterns.Single(p => p.Kind == kind);

    [Fact]
    public void EverythingTheOldPainterReadsHasItsPlace()
    {
        var reads = OldGround.Regions.ToDictionary(r => r.Key, r => r.Value.GetProperty("reads").EnumerateArray().Select(k => k.GetString()!).ToList());
        Assert.Equal(Places.Keys.Order(StringComparer.Ordinal), reads.Values.SelectMany(k => k).Distinct().Order(StringComparer.Ordinal));
        foreach (var (region, keys) in reads)
            foreach (var key in keys)
                if (Places[key] is { } place)
                    Assert.True(place(region, Game.Regions[region]), $"{region}: {key} is nowhere");
        // Each region's own reading, not only that something is there: the look below. What is left out is left out.
        Assert.All(Game.Regions.Values, r => Assert.Equal(0, r.Ground?.ContourStep ?? 0));
    }

    /// <summary>The tones, patterns with their numbers, banks, roads' and rivers' widths and single things are the old painter's, region by region.</summary>
    [Theory]
    [MemberData(nameof(Regions))]
    public void TheLookIsTheOldPainters(string region)
    {
        var old = OldGround.Regions[region];
        var look = old.GetProperty("look");
        var record = Game.Regions[region];
        var ground = record.Ground!;
        List<(string, string)> Tones(JsonElement tones) => [.. tones.EnumerateArray().Select(t => (t.GetProperty("name").GetString()!, t.GetProperty("colour").GetString()!))];
        List<(string, string)> expected = [.. Tones(look.GetProperty("tones")), .. OldGround.Load(region).Kinds.Where(k => k.Cover != "water").Select(k => (k.Tone, k.Colour)), .. Tones(old.GetProperty("featureTones"))];
        Assert.Equal(expected, ground.Tones.Select(t => (t.Name, t.Colour)));
        Assert.Equal(look.GetProperty("patterns").EnumerateArray().Select(p => p.GetProperty("kind").GetString()), ground.Patterns.Select(p => p.Kind));
        foreach (var (was, pattern) in look.GetProperty("patterns").EnumerateArray().Zip(ground.Patterns))
        {
            Assert.Equal(was.GetProperty("tones").EnumerateArray().Select(t => t.GetString()), pattern.Tones);
            Assert.Equal(was.GetProperty("numbers").EnumerateObject().Select(n => (n.Name, n.Value.GetDouble())).Order(), pattern.Numbers.Select(n => (n.Key, n.Value)).Order());
        }
        Assert.Equal((look.GetProperty("roadWidth").GetDouble(), look.GetProperty("riverWidth").GetDouble(), 1.0), (ground.RoadWidth, ground.RiverWidth, ground.Relief));
        Assert.Equal(look.GetProperty("banks").EnumerateArray().Select(b => (b.GetProperty("x").GetDouble(), b.GetProperty("y").GetDouble(), b.GetProperty("radius").GetDouble(), b.GetProperty("colour").GetString()!, b.GetProperty("strength").GetDouble())),
            record.Banks.Select(b => (b.At.X, b.At.Y, b.Radius, b.Colour, b.Strength)));
        // The single things stand where the old map had them, by the names of their models, the pyramid and the piers by their own sizes; the ones this map adds come after them.
        var single = old.GetProperty("single").EnumerateArray().ToList();
        var now = record.Features.Take(single.Count).ToList();
        Assert.Equal(single.Select(f => (OldThings.NameOf(f.GetProperty("feature").GetString()!, region), OldThings.PlaceOf(region, f.GetProperty("feature").GetString()!, new(f.GetProperty("x").GetDouble(), f.GetProperty("y").GetDouble())))),
            now.Select(f => (f.Feature, f.At)));
        foreach (var (was, feature) in single.Zip(now))
        {
            var size = was.GetProperty("size").GetDouble();
            Assert.Equal(feature.Feature == "pier" ? (int)Math.Round(size * 2) : 1, feature.Pieces);
            Assert.True(Math.Abs((feature.Feature is "pier" or "pyramid" ? 1 : size) - feature.Size) < 0.006 && Math.Abs(was.GetProperty("turn").GetDouble() - feature.Turn) < 0.006, $"{region}: {feature}");
        }
        Assert.Equal(OldThings.Added.GetValueOrDefault(region) ?? [], record.Features.Skip(single.Count).Select(f => f.Feature));
    }

    /// <summary>What tells the regions' ground apart, read by hand in the old files: the numbers and colours a mistake in reading them out would change with the oracle's.</summary>
    [Fact]
    public void TheLookIsWhatTheOldFilesSay()
    {
        WorldRegion R(string id) => Game.Regions[id];
        double N(string id, string kind, string number) => Pattern(R(id), kind).Numbers[number];
        // map-regions.js: the lava's cells of 5 with seams of .45; the hardpan's of 3.4; the salt's plates of 6; the craters' places of 12.
        Assert.Equal((5.0, 0.45, 3.4, 6.0, 12.0), (N("cinder-isle", "lava-crust", "size"), N("cinder-isle", "lava-crust", "seam"), N("saffron-expanse", "cracks.hardpan", "size"), N("saffron-expanse", "plates.salt", "size"), N("ancient-battlefield", "craters", "size")));
        Assert.Equal((2.1, 26.0, 0.08), (N("deep-desert", "ripples", "x"), N("ancient-battlefield", "trenches", "apart"), N("deep-desert", "paving", "joint")));
        // The mountain's shade eases from 4.5 to 0.8 between 900 and 2,300 m, the volcano's from 5.3 to 1.3 between 300 and 1,800.
        Assert.Equal((4.5, 0.8, 900.0, 2300.0), (N("high-stoneveil", "hillshade", "low"), N("high-stoneveil", "hillshade", "high"), N("high-stoneveil", "hillshade", "from"), N("high-stoneveil", "hillshade", "to")));
        Assert.Equal((5.3, 1.3, 300.0, 1800.0), (N("cinder-isle", "hillshade", "low"), N("cinder-isle", "hillshade", "high"), N("cinder-isle", "hillshade", "from"), N("cinder-isle", "hillshade", "to")));
        // Six regions have banks; the Alder Vale two windmills and two bridges, the Deep Desert its avenue to the pyramid.
        Assert.Equal(["high-stoneveil", "stoneveil-summit", "cinder-isle", "gloamfen-marsh", "ancient-battlefield", "duskpine-forest"], Game.Regions.Where(r => r.Value.Banks.Count > 0).Select(r => r.Key));
        Assert.Equal([new(1158, 262), new(330, 905)], R("alder-vale").Features.Where(f => f.Feature == "windmill").Select(f => f.At));
        Assert.Equal(2, R("alder-vale").Features.Count(f => f.Feature == "bridge"));
        // (The model is as large as the old map drew it at 2.4 times its size.)
        Assert.Equal((new WorldPoint(820, 530), 1), R("deep-desert").Features.Where(f => f.Feature == "pyramid").Select(f => (f.At, f.Size)).Single());
        // Lava glows, and nothing else does.
        Assert.Equal(["lava", "lava-lake"], Game.Covers.Where(c => c.Value.Glow > 0).Select(c => c.Key));
    }

    /// <summary>A pattern lies on the covers that name its kind, and each region's patterns have such a cover in its ground; one of a cover's own is named after it.</summary>
    [Fact]
    public void EveryPatternHasItsCoversAndTones()
    {
        foreach (var region in OldGround.Regions.Keys)
        {
            var covers = OldGround.Load(region).Kinds.Select(k => k.Cover).ToHashSet();
            var ground = Game.Regions[region].Ground!;
            foreach (var pattern in ground.Patterns.Where(p => p.Kind != "hillshade"))
            {
                var dot = pattern.Kind.IndexOf('.');
                var kind = dot < 0 ? pattern.Kind : pattern.Kind[..dot];
                Assert.True(dot < 0 ? covers.Any(c => Game.Covers[c].Patterns.Contains(kind)) : covers.Contains(pattern.Kind[(dot + 1)..]) && Game.Covers[pattern.Kind[(dot + 1)..]].Patterns.Contains(kind), $"{region}: no ground for {pattern.Kind}");
                Assert.All(pattern.Tones, t => Assert.Contains(ground.Tones, tone => tone.Name == t));
            }
        }
        Assert.All(Game.Covers.Values.SelectMany(c => c.Patterns).Distinct(), kind => Assert.Contains(Game.Regions.Values, r => r.Ground?.Patterns.Any(p => p.Kind.Split('.')[0] == kind) == true));
    }

    // ---------------- What stands on it ----------------

    /// <summary>
    /// The densities give the old map's numbers: over the cells of each cover that are the region's and free of roads, rivers,
    /// settlements and sites by the record's distances, counted here from the sources, as many of each thing as the old map had. But for what
    /// <see cref="OldThings"/> names: where a wood is closed now (GM4-35) single trees only fill what its crowns leave free, and rules for the crowns follow the old ones.
    /// </summary>
    [Theory]
    [MemberData(nameof(Regions))]
    public void TheScatterGivesTheOldNumbers(string region)
    {
        var old = OldGround.Regions[region].GetProperty("scatter").EnumerateArray().Where(o => !OldThings.IsLeftOut(o.GetProperty("feature").GetString()!, region)).ToList();
        // Today's densities on the old game's roads: four regions have one more now, and so a little less strewn (step C8).
        var record = Game.Regions[region] with { Roads = OldWorldConverter.World.Regions[region].Roads };
        var grid = new Grid(region);
        var rules = record.Scatter.Take(old.Count).ToList();
        Assert.Equal(old.Select(o => OldThings.NameOf(o.GetProperty("feature").GetString()!, region)), rules.Select(s => s.Feature));
        var (closed, added) = OldThings.Woods.GetValueOrDefault(region, ([], []));
        Assert.Equal(added, record.Scatter.Skip(old.Count).Select(s => s.Feature));
        Assert.Equal(closed.Order(), record.Scatter.Where(s => s.Feature.StartsWith("crown-", StringComparison.Ordinal)).SelectMany(s => s.Density).Where(d => d.Value == 1).Select(d => d.Key).Order());
        var free = new Dictionary<(double, double), (Dictionary<string, int> Inside, Dictionary<string, int> All)>();
        double all = 0, expected = 0;
        foreach (var (was, now) in old.Zip(rules))
        {
            if (OldThings.IsLaidOtherwise(region, now.Feature))
                continue;
            if (!free.TryGetValue((now.FromRoads, now.FromPlaces), out var counted))
                free[(now.FromRoads, now.FromPlaces)] = counted = Free(grid, record, now.FromRoads, now.FromPlaces);
            var (inside, cells) = counted;
            // Cover by cover, for what the old map had there.
            double count = 0, on = was.GetProperty("on").EnumerateArray().Sum(o => o.GetProperty("count").GetDouble());
            foreach (var part in was.GetProperty("on").EnumerateArray())
            {
                var cover = part.GetProperty("cover").GetString()!;
                Assert.Equal((cover, part.GetProperty("cells").GetInt32()), (cover, inside.GetValueOrDefault(cover)));
                if (OldThings.IsInClosedWood(region, now.Feature, cover))
                    continue;
                if (now.Density.ContainsKey(cover))
                    count += part.GetProperty("count").GetDouble() * was.GetProperty("count").GetDouble() / on;
                else
                    Assert.True(closed.Contains(cover) && now.Feature == "tuft", $"{region}: no {now.Feature} on {cover}");
            }
            double Given(Dictionary<string, int> on) => now.Density.Where(d => !OldThings.IsInClosedWood(region, now.Feature, d.Key)).Sum(d => d.Value * on.GetValueOrDefault(d.Key));
            // Where the old map's covers count, the old number to the densities' four digits; with the rim's cells too, whose ground the
            // old map had wrong at the mountains' foot, within 2 % or, of few things, within what chance alone makes of so many.
            Assert.True(Math.Abs(Given(inside) - count) <= 0.001 * count, $"{region}: {Given(inside):0.0} of {now.Feature} inside, not {count}");
            var given = Given(cells);
            Assert.True(Math.Abs(given - count) <= Math.Max(0.02 * count, Math.Sqrt(count)), $"{region}: {given:0.0} of {now.Feature}, not {count}");
            Assert.True(Math.Abs(now.Smallest - was.GetProperty("smallest").GetDouble()) < 0.006 && Math.Abs(now.Largest - was.GetProperty("largest").GetDouble()) < 0.006, $"{region}: {now.Feature} from {now.Smallest} to {now.Largest}");
            (all, expected) = (all + given, expected + count);
        }
        Assert.InRange(all, 0.98 * expected, 1.02 * expected);
    }

    /// <summary>
    /// The region's own cells by cover that are at least so far from its roads (from a river half its width more) and its
    /// places; where the land is sea, the sea's. Once without the old picture's rim, as the old map's are counted, and once all.
    /// </summary>
    static (Dictionary<string, int> Inside, Dictionary<string, int> All) Free(Grid grid, WorldRegion region, double fromRoads, double fromPlaces)
    {
        var ground = grid.Ground;
        var taken = new bool[grid.Owned.Length];
        double x0 = ground.X0 + (grid.At(0) % ground.Columns) * ground.Step, y0 = ground.Y0 + (grid.At(0) / ground.Columns) * ground.Step;
        void Take(WorldPoint from, WorldPoint to, double radius)
        {
            double dx = to.X - from.X, dy = to.Y - from.Y, length = dx * dx + dy * dy;
            for (var row = Math.Max(0, (int)((Math.Min(from.Y, to.Y) - radius - y0) / 2)); row < grid.Rows && y0 + row * 2 <= Math.Max(from.Y, to.Y) + radius; row++)
                for (var column = Math.Max(0, (int)((Math.Min(from.X, to.X) - radius - x0) / 2)); column < grid.Columns && x0 + column * 2 <= Math.Max(from.X, to.X) + radius; column++)
                {
                    double x = x0 + column * 2 - from.X, y = y0 + row * 2 - from.Y, t = length > 0 ? Math.Clamp((x * dx + y * dy) / length, 0, 1) : 0;
                    if ((x - dx * t) * (x - dx * t) + (y - dy * t) * (y - dy * t) < radius * radius)
                        taken[row * grid.Columns + column] = true;
                }
        }
        void Along(WorldPath path, double radius)
        {
            var points = path.Points();
            for (var i = 1; i < points.Count; i++)
                Take(points[i - 1], points[i], radius);
        }
        foreach (var road in region.Roads)
            Along(road, fromRoads);
        foreach (var river in region.Rivers)
            Along(river, fromRoads + region.Ground!.RiverWidth / 2);
        foreach (var at in region.Places.Select(p => p.At).Concat(region.Sites.Select(s => s.At)))
            Take(at, at, fromPlaces);
        Dictionary<string, int> inside = [], all = [];
        for (var cell = 0; cell < taken.Length; cell++)
            if (grid.Owned[cell] && !taken[cell])
            {
                var cover = grid.Dry[cell] ? grid.CoverAt(cell) : "sea";
                all[cover] = all.GetValueOrDefault(cover) + 1;
                if (!grid.Rim(cell))
                    inside[cover] = inside.GetValueOrDefault(cover) + 1;
            }
        return (inside, all);
    }

    // ---------------- The sources' form ----------------

    /// <summary>A description that can't be used says what is wrong, and where in the picture.</summary>
    [Fact]
    public void ADescriptionSaysWhatIsWrong()
    {
        using var folder = new ScratchFolder();
        byte[] Picture(int width, int height, int channels, params byte[] cells)
        {
            var file = folder["p.png"];
            Stb.WritePng(file, width, height, channels, cells);
            return File.ReadAllBytes(file);
        }
        var pictures = new Dictionary<string, byte[]>
        {
            ["h.png"] = Picture(2, 1, 1, 0, 255), ["g.png"] = Picture(2, 1, 3, 0, 0, 0, 0x70, 0x90, 0x50), ["odd.png"] = Picture(2, 1, 3, 0, 0, 0, 1, 2, 3), ["w.png"] = Picture(2, 1, 1, 0, 200), ["small.png"] = Picture(1, 1, 3, 0x70, 0x90, 0x50),
            ["text.png"] = "no picture"u8.ToArray(),
        };
        const string whole = """{ "x0": -4, "y0": 6, "step": 2, "heights": "h.png", "perMetre": 7, "lowest": -10, "water": "w.png", "ground": "g.png", "grounds": [{ "colour": "#709050", "cover": "grass", "tone": "grass.1" }] }""";
        WorldTerrain Load(string text) => WorldTerrain.FromDescription(System.Text.Encoding.UTF8.GetBytes(text), name => pictures[name]);
        var ground = Load(whole);
        Assert.Equal((-4.0, 6.0, 2.0, 2, 1), (ground.X0, ground.Y0, ground.Step, ground.Columns, ground.Rows));
        Assert.Equal((null, new WorldTerrain.Kind("#709050", "grass", "grass.1")), (ground.At(0, 0), ground.At(1, 0)));
        // stb widens an 8-bit grey to 16 bits: 255 is 65,535.
        Assert.Equal([-10f, (float)(65535 / 7.0 - 10)], ground.Heights);
        Assert.Equal([0, 200], ground.Water);
        Assert.Empty(Load(whole.Replace("\"water\": \"w.png\", ", "")).Water);
        void Wrong(string problem, string from, string to)
        {
            Assert.Contains(from, whole);
            Assert.Equal(problem, Assert.Throws<InvalidDataException>(() => Load(whole.Replace(from, to))).Message);
        }
        Assert.Equal("the description isn't a JSON object", Assert.Throws<InvalidDataException>(() => Load("[]")).Message);
        Assert.ThrowsAny<JsonException>(() => Load("ground"));
        // The pictures' frame: a place of the map and the pictures' place there, twice, from north to south in both.
        Assert.Equal((new(-20, 5), new(700, 700.5)), Load(whole.Replace("\"step\": 2", "\"step\": 2, \"lies\": [[-20, 5], [700, 700.5]]")).Lies);
        Assert.Null(ground.Lies);
        foreach (var lies in new[] { "[[700, 5], [-20, 700]]", "[[-20, 700], [700, 5]]", "[[-20, 5], [-20, 700]]" })
            Wrong("\"lies\" must go down the map and the pictures both, the northern place first", "\"step\": 2", $"\"step\": 2, \"lies\": {lies}");
        foreach (var lies in new[] { "7", "[[1, 2]]", "[[1, 2], [3]]", "[[1, 2], [3, \"4\"]]" })
            Wrong("\"lies\" isn't two pairs of numbers, [[map, picture], [map, picture]]", "\"step\": 2", $"\"step\": 2, \"lies\": {lies}");
        Wrong("the description has no number \"x0\"", "\"x0\": -4", "\"x0\": \"-4\"");
        Wrong("the description has no string \"heights\"", "\"heights\"", "\"height\"");
        Wrong("the description has no list \"grounds\"", "\"grounds\"", "\"covers\"");
        Wrong("the description has no string \"tone\"", ", \"tone\": \"grass.1\"", "");
        Wrong("\"step\" must be above 0", "\"step\": 2", "\"step\": 0");
        Wrong("\"perMetre\" must be above 0", "\"perMetre\": 7", "\"perMetre\": -7");
        Wrong("\"709050\" isn't a colour (#rrggbb)", "#709050", "709050");
        Wrong("black is where there is no ground: a ground can't have it", "#709050", "#000000");
        Wrong("two grounds have the colour #709050", "[{", "[{ \"colour\": \"#709050\", \"cover\": \"dunes\", \"tone\": \"dunes.1\" }, {");
        Wrong("the picture odd.png has the colour #010203 at 1, 0, which is none of the grounds'", "g.png", "odd.png");
        Wrong("the picture small.png is 1 × 1, the heights' 2 × 1", "g.png", "small.png");
        Wrong("the picture text.png isn't an image stb_image reads", "h.png", "text.png");
        Wrong("the picture text.png isn't an image stb_image reads", "w.png", "text.png");
    }
}
