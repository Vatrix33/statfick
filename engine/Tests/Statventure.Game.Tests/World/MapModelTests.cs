using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using Statventure.Game.Data.World;
using Statventure.Game.Figures;
using Statventure.Graphics;
using Statventure.Packs;
using Statventure.Render3D;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The world map's models in the game's packs (GM4 step C7; Docs/Game/World.md, "How it works", C7): the trees, buildings and
/// landmarks the manager's approved step C6 builders make (Tools/Models/map), each at three levels, in
/// <c>models-map.pak</c> (<c>Tools/Scripts/make-map-models.sh check</c> proves it the scripts' bytes, on the PC), and nothing
/// else there; what each has of triangles and how large it is; its materials slots, each of which the world's looks colour in
/// every region and season exactly as the approved tables say (read here from the builders themselves), by the user's lists
/// of GM4-71 and GM4-72; and the records that name the models, with the ground's openings the approved pictures cut.
/// </summary>
public class MapModelTests
{
    static readonly string[] Levels = ["near", "mid", "far"];

    /// <summary>Every model, its triangles from near to far (C7-COUNTS) and the near one's size, west to east, up and north to south, in a region's units.</summary>
    internal static readonly (string Name, int Near, int Mid, int Far, float Width, float Height, float Depth)[] Table =
    [
        ("buildings/castle", 5541, 2454, 1615, 42.24f, 14.07f, 36.01f),
        ("buildings/church", 618, 448, 121, 16.6f, 17.72f, 14.56f),
        ("buildings/ferry", 243, 155, 52, 5.67f, 6.2f, 2.1f),
        ("buildings/hearth", 507, 363, 89, 16.8f, 14.3f, 11.2f),
        ("buildings/institute", 956, 477, 161, 19.2f, 12.1f, 10.75f),
        ("buildings/town", 1698, 889, 649, 27.02f, 8.1f, 21.6f),
        ("buildings/wagon", 670, 344, 40, 7.52f, 2.97f, 2.54f),
        ("landmarks/belltower", 282, 209, 108, 5.31f, 12.09f, 3.31f),
        ("landmarks/bridge", 436, 284, 134, 14.95f, 3.85f, 5.05f),
        ("landmarks/causeway", 166, 130, 54, 16.42f, 5.63f, 5.9f),
        ("landmarks/crater-fresh", 570, 308, 98, 47.93f, 7.15f, 41.56f),
        ("landmarks/crater-old", 692, 273, 90, 47.93f, 7.24f, 41.56f),
        ("landmarks/drowned", 448, 273, 198, 30f, 4.65f, 30f),
        ("landmarks/firstpit", 2148, 1042, 280, 291.9f, 54.48f, 235.66f),
        ("landmarks/lavalake", 1078, 579, 180, 143.05f, 14.58f, 125.06f),
        ("landmarks/lighthouse", 425, 322, 171, 7.27f, 10.57f, 5.39f),
        ("landmarks/milestone", 60, 40, 30, 1.2f, 2.4f, 1.04f),
        ("landmarks/pyramid", 600, 380, 140, 166f, 66f, 62.84f),
        ("landmarks/rift", 1276, 568, 244, 300f, 39.65f, 111.4f),
        ("landmarks/seagate", 270, 223, 106, 17.4f, 14.7f, 4.53f),
        ("landmarks/sink-garden", 1473, 338, 225, 45.9f, 10.45f, 40.23f),
        ("landmarks/sink-gulp", 806, 386, 147, 46.88f, 14.45f, 45.18f),
        ("landmarks/sink-water", 698, 294, 121, 46.88f, 10.45f, 40.23f),
        ("landmarks/wreck", 598, 415, 88, 8.98f, 4.79f, 4.34f),
        ("trees/broad-1", 284, 87, 26, 4.18f, 4.5f, 3.21f),
        ("trees/broad-2", 292, 88, 26, 3.39f, 5.07f, 2.67f),
        ("trees/broad-3", 362, 88, 26, 5.29f, 4.31f, 3.34f),
        ("trees/crown-broad", 301, 140, 80, 9.03f, 3.59f, 8.66f),
        ("trees/crown-dusk", 336, 70, 20, 9.26f, 4.14f, 8.95f),
        ("trees/crown-jungle", 301, 140, 80, 8.71f, 2.98f, 9.32f),
        ("trees/crown-pine", 336, 70, 20, 9.13f, 4.18f, 9.12f),
        ("trees/dead-1", 128, 60, 24, 3.03f, 3.82f, 1.03f),
        ("trees/dead-2", 108, 60, 24, 3.09f, 3.5f, 1.13f),
        ("trees/dead-3", 108, 60, 24, 2.98f, 2.94f, 1.03f),
        ("trees/dusk-1", 204, 80, 16, 2.73f, 5.2f, 2.73f),
        ("trees/dusk-2", 268, 104, 16, 2.21f, 5.6f, 2.21f),
        ("trees/dusk-3", 140, 56, 16, 2.85f, 3.95f, 2.85f),
        ("trees/ember-1", 168, 92, 48, 3.39f, 4.22f, 1.14f),
        ("trees/ember-2", 140, 92, 48, 3.44f, 3.9f, 1.14f),
        ("trees/ember-3", 140, 92, 48, 3.34f, 3.35f, 1.14f),
        ("trees/frost-1", 252, 116, 26, 3.15f, 5.3f, 3.15f),
        ("trees/frost-2", 332, 152, 26, 2.55f, 5.68f, 2.55f),
        ("trees/frost-3", 172, 80, 26, 3.29f, 4.06f, 3.29f),
        ("trees/jungle-1", 357, 87, 26, 5.14f, 5.33f, 3.72f),
        ("trees/jungle-2", 306, 88, 26, 4.19f, 6.13f, 2.9f),
        ("trees/jungle-3", 269, 84, 26, 5.27f, 4.57f, 3.28f),
        ("trees/palm-1", 140, 52, 36, 3.63f, 4.2f, 3.63f),
        ("trees/palm-2", 140, 52, 36, 3.93f, 4.9f, 3.93f),
        ("trees/palm-3", 140, 52, 36, 4.1f, 3.52f, 4.1f),
        ("trees/pine-1", 204, 80, 16, 3.5f, 5.2f, 3.5f),
        ("trees/pine-2", 268, 104, 16, 2.83f, 5.6f, 2.83f),
        ("trees/pine-3", 140, 56, 16, 3.66f, 3.95f, 3.66f),
        ("trees/scrub-1", 210, 90, 30, 3.34f, 1.72f, 2.11f),
        ("trees/scrub-2", 140, 60, 30, 2.54f, 1.52f, 2.0f),
        ("trees/scrub-3", 210, 90, 30, 3.39f, 1.47f, 2.03f),
    ];

    static string Pack => Path.Combine(TestPaths.Packs, "models-map.pak");

    static readonly Lazy<IReadOnlyDictionary<string, ModelData>> LazyModels = new(() =>
    {
        using var data = new VirtualFileSystem([Mount.Pack(Pack)]);
        return data.List().ToDictionary(p => p, p => ModelData.Load(data, p), StringComparer.Ordinal);
    });

    /// <summary>The pack's models by path.</summary>
    internal static IReadOnlyDictionary<string, ModelData> Models => LazyModels.Value;

    static ModelData Model(string name, string level) => Models[$"models/map/{name}-{level}"];

    static WorldTables World => WorldDataTests.Committed;

    static int Triangles(ModelData model) => model.Nodes.Where(n => n.Mesh >= 0).Sum(n => model.Meshes[n.Mesh].Primitives.Sum(p => p.Indices.Length / 3));

    static (Vector3 Min, Vector3 Max) Bounds(ModelData model) => model.RestPoints(Matrix4x4.Identity)
        .Aggregate((Min: new Vector3(float.MaxValue), Max: new Vector3(float.MinValue)), (b, p) => (Vector3.Min(b.Min, p), Vector3.Max(b.Max, p)));

    // ---------------- The pack ----------------

    [Fact]
    public void ThePackHoldsEveryModelAtThreeLevelsAndNothingElse()
    {
        using var pack = PackFile.Open(Pack);
        Assert.Empty(pack.Verify());
        Assert.All(pack.Entries, e => Assert.True(e.IsRecord, e.Path));
        Assert.Equal(Table.SelectMany(t => Levels.Select(l => $"models/map/{t.Name}-{l}")).Order(StringComparer.Ordinal), pack.Entries.Select(e => e.Path).Order(StringComparer.Ordinal));
        Assert.Equal((55, 165), (Table.Length, pack.Entries.Count));
        Assert.Equal((31, 7, 17), (Table.Count(t => t.Name.StartsWith("trees/", StringComparison.Ordinal)), Table.Count(t => t.Name.StartsWith("buildings/", StringComparison.Ordinal)),
            Table.Count(t => t.Name.StartsWith("landmarks/", StringComparison.Ordinal))));
    }

    /// <summary>The triangles the map's budget counts with (step D4), a level never heavier than the one nearer: a change of a builder shows here.</summary>
    [Fact]
    public void EachLevelHasItsTriangles()
    {
        Assert.Equal(Table.Select(t => (t.Name, t.Near, t.Mid, t.Far)),
            Table.Select(t => (t.Name, Triangles(Model(t.Name, "near")), Triangles(Model(t.Name, "mid")), Triangles(Model(t.Name, "far")))));
        Assert.All(Table, t => Assert.True(t.Near > t.Mid && t.Mid > t.Far && t.Far > 0, t.Name));
        Assert.Equal((29155, 13816, 6085), (Table.Sum(t => t.Near), Table.Sum(t => t.Mid), Table.Sum(t => t.Far)));
    }

    /// <summary>
    /// Each model stands upright on the ground at its origin, in a region's units: its size as built, its foot at the ground
    /// (sunk at most half a unit into it; the far wagon, which has no wheels, a third of a unit above it), a closed forest's
    /// crowns on it or up to 1.4 units above, a pit's or a chasm's floor below; each level round the same place.
    /// </summary>
    [Fact]
    public void EachModelStandsOnItsOrigin()
    {
        var open = World.Models.Values.Where(m => m.Opening is not null).SelectMany(m => m.Shapes).SelectMany(s => s.Levels).ToHashSet(StringComparer.Ordinal);
        foreach (var t in Table)
        {
            var (min, max) = Bounds(Model(t.Name, "near"));
            Assert.True(Vector3.Distance(max - min, new(t.Width, t.Height, t.Depth)) < 0.01f, $"{t.Name} is {max - min}");
            foreach (var level in Levels)
            {
                (min, max) = Bounds(Model(t.Name, level));
                var path = $"{t.Name}-{level}";
                Assert.True(min.X < 0 && max.X > 0 && min.Z < 0 && max.Z > 0, $"{path} isn't over its origin ({min} to {max})");
                if (t.Name.StartsWith("trees/crown-", StringComparison.Ordinal))
                    Assert.True(min.Y is > -0.05f and < 1.4f, $"{path} starts at {min.Y}");
                else if (open.Contains($"models/map/{path}"))
                    Assert.True(min.Y < -1.4f && max.Y > 0, $"{path} reaches from {min.Y} to {max.Y}");
                else
                    Assert.True(min.Y > -0.5f && min.Y < (path == "buildings/wagon-far" ? 0.35f : 0.05f), $"{path} stands at {min.Y}");
            }
        }
    }

    /// <summary>The materials are slots, flat colours seen from both sides without hatching, each in the colour of the builders' tables (a settlement's gardens in the woods').</summary>
    [Fact]
    public void EveryMaterialIsASlotInItsBuildersColour()
    {
        var tables = Own();
        foreach (var (path, model) in Models)
        {
            Assert.NotEmpty(model.Materials);
            foreach (var m in model.Materials)
            {
                Assert.True(tables.TryGetValue(m.Slot, out var tone), $"{path}: no colour of the builders is called {m.Slot}");
                Assert.True(m.Name == m.Slot && m.DoubleSided && !m.Hatch && !m.Unlit && m.Emission == Vector3.Zero, $"{path}: {m}");
                Assert.True(Vector4.Distance(m.BaseColor, Colors.LinearFromHex(tone!.Lit)) < 0.002f, $"{path}: {m.Slot} is {m.BaseColor}, not {tone.Lit}");
            }
        }
        // A settlement's gardens are its own slots: a region's look colours them and leaves the woods.
        var slots = Table.ToDictionary(t => t.Name, t => Levels.SelectMany(l => Model(t.Name, l).Materials).Select(m => m.Slot).ToHashSet(StringComparer.Ordinal), StringComparer.Ordinal);
        foreach (var name in new[] { "buildings/castle", "buildings/town" })
        {
            Assert.True(slots[name].IsSupersetOf(["garden1", "garden2", "garden3"]) && slots[name].Contains("lawn") == (name == "buildings/castle"), name);
            Assert.False(slots[name].Overlaps(["leaf1", "leaf2", "leaf3", "green"]), name);
        }
        Assert.All(slots.Where(s => s.Key is not ("buildings/castle" or "buildings/town")), s => Assert.False(s.Value.Overlaps(["garden1", "garden2", "garden3", "lawn"]), s.Key));
    }

    /// <summary>The town's mill has its sails as a part of their own at each level, about their hub, so the map can turn them (GM4-37, step D5); nothing else has a part that moves.</summary>
    [Fact]
    public void TheTownsMillHasItsSailsAlone()
    {
        foreach (var (path, model) in Models)
        {
            var parts = model.Nodes.Where(n => n.Mesh >= 0).Select(n => n.Name).Order(StringComparer.Ordinal).ToList();
            if (!path.StartsWith("models/map/buildings/town-", StringComparison.Ordinal))
            {
                Assert.True(parts.Count == 1, $"{path}: {string.Join(", ", parts)}");
                continue;
            }
            Assert.Equal(["sails", "town"], parts);
            var sails = model.Nodes.Single(n => n.Name == "sails");
            Assert.True(Vector3.Distance(sails.Translation, new(9.6f, 3.75f, -4.35f)) < 0.001f, $"{path}: the hub is at {sails.Translation}");
            Assert.Equal((Quaternion.Identity, Vector3.One), (sails.Rotation, sails.Scale));
            string[] Slots(string node) => [.. model.Meshes[model.Nodes.Single(n => n.Name == node).Mesh].Primitives.Select(p => model.Materials[p.Material].Slot)];
            Assert.Equal(["sail"], Slots("sails"));
            Assert.DoesNotContain("sail", Slots("town"));
        }
    }

    // ---------------- The builders' tables ----------------

    static string Builder(string file) => File.ReadAllText(Path.Combine(RaceOracle.Engine, "Tools", "Models", "map", file + ".py"));

    /// <summary>A table of a builder by its name (<c>COL = dict(…)</c>), or of a table in it: what stands between its brackets.</summary>
    static string Between(string text, string name)
    {
        var start = Regex.Match(text, $@"(?m)^\s*{name} ?= ?(dict\(|\{{)");
        Assert.True(start.Success, $"no {name} in the builder");
        var depth = 0;
        for (var i = start.Index + start.Length - 1; i < text.Length; i++)
        {
            depth += text[i] is '(' or '{' ? 1 : text[i] is ')' or '}' ? -1 : 0;
            if (depth == 0)
                return text[(start.Index + start.Length)..i];
        }
        throw new InvalidOperationException($"{name} doesn't end");
    }

    static Dictionary<string, WorldLookTone> Tones(string table)
    {
        var tones = new Dictionary<string, WorldLookTone>(StringComparer.Ordinal);
        foreach (Match m in Regex.Matches(table, @"(\w+)=\(""(#[0-9a-f]{6})"", ""(#[0-9a-f]{6})""(?:, \(""(#[0-9a-f]{6})"", ([0-9.]+)\))?\)"))
            tones.Add(m.Groups[1].Value, new WorldLookTone
            {
                Lit = m.Groups[2].Value, Shadow = m.Groups[3].Value, Glow = m.Groups[4].Success ? m.Groups[4].Value : null,
                Strength = m.Groups[5].Success ? double.Parse(m.Groups[5].Value, CultureInfo.InvariantCulture) : 1,
            });
        // Every colour of the table was read.
        Assert.Equal(Regex.Count(table, "#[0-9a-f]{6}\""), tones.Values.Sum(t => t.Glow is null ? 2 : 3));
        return tones;
    }

    static readonly (string Slot, string Garden)[] Gardens = [("leaf1", "garden1"), ("leaf2", "garden2"), ("leaf3", "garden3"), ("green", "lawn")];

    /// <summary>The slots' own tones: the three builders' tables and what glows, the gardens as the woods and the green.</summary>
    static Dictionary<string, WorldLookTone> Own()
    {
        var own = new Dictionary<string, WorldLookTone>(StringComparer.Ordinal);
        foreach (var file in new[] { "maptrees", "mapplaces", "maplandmarks" })
            foreach (var table in new[] { "COL", "GLOW" })
                foreach (var (slot, tone) in Tones(Between(Builder(file), table)))
                    own.Add(slot, tone);
        foreach (var (slot, garden) in Gardens)
            own.Add(garden, own[slot]);
        return own;
    }

    // ---------------- The looks ----------------

    /// <summary>GM4-71 (the user, 2026-12-23, "by the kind of land"): the look of each region's castle cities and towns, by the builders' name for it.</summary>
    static readonly (string Look, string Table, string[] Regions)[] LookOf =
    [
        ("lowlands", "vale", ["alder-vale", "stormwake-hills", "mirrormere-basin", "starpit-plain"]),
        ("mountains", "mountain", ["stoneveil-foothills", "high-stoneveil", "stoneveil-summit", "hollow-tors"]),
        ("forests", "forest", ["verdant-reach", "verdigris-jungle"]),
        ("deserts", "desert", ["saffron-expanse", "deep-desert", "crimson-divide"]),
        ("coasts", "coast", ["sunward-coast", "low-city"]),
        ("dark", "dark", ["gloamfen-marsh", "bloodstone-coast", "ancient-battlefield", "duskpine-forest", "cinder-isle"]),
    ];

    /// <summary>GM4-72 (the user, 2026-12-23, "where it really snows"): the regions winter turns white.</summary>
    static readonly string[] White =
    [
        "stoneveil-summit", "duskpine-forest", "high-stoneveil", "starpit-plain", "stoneveil-foothills", "mirrormere-basin", "low-city", "verdant-reach", "alder-vale", "ancient-battlefield",
    ];

    /// <summary>GM4-72: the regions no season changes.</summary>
    static readonly string[] AllYear = ["saffron-expanse", "deep-desert", "crimson-divide", "bloodstone-coast", "verdigris-jungle", "cinder-isle"];

    static readonly string[] Seasons = ["spring", "summer", "autumn", "winter"];

    /// <summary>
    /// What every slot looks like in every region and season, against the approved tables laid over each other as the approved
    /// pictures laid them (GM4-58: the season over the region's look): the slot's own, the region's, the season's where the
    /// user's list has it, winter with the snow on the roofs. Every slot of every model has its colour.
    /// </summary>
    [Fact]
    public void EverySlotHasItsApprovedColourInEveryRegionAndSeason()
    {
        var own = Own();
        var looks = LookOf.ToDictionary(l => l.Table, l => Tones(Between(Between(Builder("mapplaces"), "LOOKS"), l.Table)), StringComparer.Ordinal);
        var seasons = Seasons.ToDictionary(s => s, s => Tones(Between(Between(Builder("maptrees"), "SEASONS"), s)), StringComparer.Ordinal);
        foreach (var (slot, tone) in Tones(Between(Builder("mapplaces"), "SNOW")))
            seasons["winter"].Add(slot, tone);
        Assert.Equal((0, 14, 0, 20), (looks["vale"].Count, looks["dark"].Count, seasons["summer"].Count, seasons["winter"].Count));
        Assert.Equal(World.Regions.Keys.Order(StringComparer.Ordinal), LookOf.SelectMany(l => l.Regions).Order(StringComparer.Ordinal));
        Assert.Equal(20, White.Length + AllYear.Length + 4);
        Assert.Equal(Seasons, World.Seasons.Keys);
        var used = Models.Values.SelectMany(m => m.Materials).Select(m => m.Slot).ToHashSet(StringComparer.Ordinal);
        var worldLooks = new WorldLooks(World.Looks);
        foreach (var (_, table, regions) in LookOf)
            foreach (var region in regions)
                foreach (var season in Seasons)
                {
                    var expected = new SortedDictionary<string, WorldLookTone>(own, StringComparer.Ordinal);
                    // A region's look colours the gardens of its settlements, not the woods.
                    foreach (var (slot, tone) in looks[table])
                        expected[Gardens.FirstOrDefault(g => g.Slot == slot) is { Garden: { } garden } ? garden : slot] = tone;
                    if (!AllYear.Contains(region) && (season != "winter" || White.Contains(region)))
                        foreach (var (slot, tone) in seasons[season])
                        {
                            expected[slot] = tone;
                            if (Gardens.FirstOrDefault(g => g.Slot == slot) is { Garden: { } garden })
                                expected[garden] = tone;
                        }
                    var colours = worldLooks.In(region, season);
                    Assert.Equal(expected.AsEnumerable(), colours.Tones);
                    Assert.All(used, slot => Assert.True(colours.Tones.ContainsKey(slot), $"{slot} has no colour in {region} in {season}"));
                    // Spring's blossom, one broadleaf tree in seven (GM4-60), where the region has a spring.
                    if (season == "spring" && !AllYear.Contains(region))
                    {
                        var (model, some) = Assert.Single(colours.Some);
                        Assert.Equal(("tree-broad", 7), (model, some.OneIn));
                        foreach (var (slot, tone) in Tones(Between(Builder("maptrees"), "BLOSSOM")))
                            expected[slot] = tone;
                        Assert.Equal(expected.AsEnumerable(), some.Tones);
                    }
                    else
                        Assert.Empty(colours.Some);
                }
        // No slot is coloured that no model has: a misspelt one would show nowhere.
        Assert.Empty(World.Looks.Values.SelectMany(l => l.Tones.Keys).Except(used, StringComparer.Ordinal));
    }

    /// <summary>The regions' looks are the user's lists word for word, a record each, and which regions stay green in winter is data of its own.</summary>
    [Fact]
    public void TheRegionsLooksAreTheUsersLists()
    {
        Assert.Equal(LookOf.Select(l => (l.Look, string.Join(" ", l.Regions.Order(StringComparer.Ordinal)))).Order(),
            World.Looks.Where(l => l.Value is { Step: 1, Follows: null }).Select(l => (l.Key, string.Join(" ", l.Value.Regions.Order(StringComparer.Ordinal)))).Order());
        Assert.Equal(["without-seasons", "without-snow"], World.Looks.Where(l => l.Value.Follows is not null).Select(l => l.Key));
        Assert.Equal(AllYear.Order(StringComparer.Ordinal), World.Looks["without-seasons"].Regions.Order(StringComparer.Ordinal));
        Assert.Empty(World.Looks["without-seasons"].Follows!);
        Assert.Equal(["gloamfen-marsh", "hollow-tors", "stormwake-hills", "sunward-coast"], World.Looks["without-snow"].Regions.Order(StringComparer.Ordinal));
        Assert.Equal(["spring", "summer", "autumn"], World.Looks["without-snow"].Follows);
        Assert.Equal(World.Regions.Keys.Except(AllYear).Except(World.Looks["without-snow"].Regions).Order(StringComparer.Ordinal), White.Order(StringComparer.Ordinal));
    }

    /// <summary>
    /// Which regions winter turns white is the user's list, never worked out from the climates (GM4-72): with every climate
    /// changed and gone the colours are the same.
    /// </summary>
    [Fact]
    public void AChangedClimateDoesNotChangeTheLand()
    {
        using var world = new TestWorld();
        var before = new WorldLooks(WorldTables.Load(world.Data).Looks);
        foreach (var id in World.Climates.Keys)
            world.Write(WorldNames.ClimatesFolder + "/" + id, new WorldClimate { Fronts = new Dictionary<string, double> { ["overcast"] = 1 } });
        foreach (var (id, region) in World.Regions)
            world.Write(WorldNames.RegionPath(id), region with { Climate = null });
        var after = WorldTables.Load(world.Data);
        Assert.All(after.Climates.Values, c => Assert.Equal(["overcast"], c.Fronts.Keys));
        var looks = new WorldLooks(after.Looks);
        foreach (var region in World.Regions.Keys)
            Assert.Equal(before.In(region, "winter").Tones, looks.In(region, "winter").Tones);
        Assert.Equal(White.Order(StringComparer.Ordinal), World.Regions.Keys.Where(r => looks.In(r, "winter").Tones["roof1"].Lit == "#ffffff").Order(StringComparer.Ordinal));
    }

    /// <summary>The palettes the renderer takes: new-style, each slot's lit and shadow colour, the pictures' band, its glow by its strength; a slot without a shadow or a glow without one.</summary>
    [Fact]
    public void ThePalettesAreTheTones()
    {
        var tones = new WorldLooks(World.Looks).In("cinder-isle", "summer").Tones;
        var palette = MapPalettes.Of(tones);
        Assert.True(palette.NewStyle);
        Assert.Equal(tones.Keys.Order(StringComparer.Ordinal), palette.Slots.Keys.Order(StringComparer.Ordinal));
        foreach (var (slot, tone) in palette.Slots)
        {
            Assert.Equal((Colors.LinearFromHex(tones[slot].Lit), Colors.LinearFromHex(tones[slot].Shadow!), 0.30f), (tone.Lit, tone.Shadow!.Value, tone.Band));
            Assert.Null(tone.Shine);
            Assert.Equal(tones[slot].Glow is null, tone.Glow is null);
        }
        var glow = Colors.LinearFromHex("#ff7a20");
        Assert.True(Vector3.Distance(new Vector3(glow.X, glow.Y, glow.Z) * 1.6f, palette.Slots["ember"].Glow!.Value) < 1e-6f);
        Assert.Null(MapPalettes.Of(new Dictionary<string, WorldLookTone> { ["cap"] = new() { Lit = "#102030" } }).Slots["cap"].Shadow);
    }

    // ---------------- The records that name the models ----------------

    /// <summary>The things of the map by the names a region's scatter, features and places give them, with the pack's models their shapes are.</summary>
    static readonly (string Id, string[] Shapes)[] Things =
    [
        .. new[] { "broad", "dead", "dusk", "ember", "frost", "jungle", "palm", "pine", "scrub" }.Select(k => ($"tree-{k}", new[] { $"trees/{k}-1", $"trees/{k}-2", $"trees/{k}-3" })),
        .. new[] { "broad", "dusk", "jungle", "pine" }.Select(k => ($"crown-{k}", new[] { $"trees/crown-{k}" })),
        ("castle-city", ["buildings/castle"]), ("town", ["buildings/town"]), ("church", ["buildings/church"]), ("institute", ["buildings/institute"]), ("forge", ["buildings/hearth"]),
        ("ferry", ["buildings/ferry"]), ("wagon", ["buildings/wagon"]), ("lighthouse", ["landmarks/lighthouse"]), ("pyramid", ["landmarks/pyramid"]), ("wreck", ["landmarks/wreck"]),
        ("bridge", ["landmarks/bridge"]), ("causeway", ["landmarks/causeway"]), ("bell-tower", ["landmarks/belltower"]), ("sea-gate", ["landmarks/seagate"]), ("milestone", ["landmarks/milestone"]),
        ("drowned-quarter", ["landmarks/drowned"]), ("sinkhole-garden", ["landmarks/sink-garden"]), ("sinkhole-water", ["landmarks/sink-water"]), ("sinkhole-gulp", ["landmarks/sink-gulp"]),
        ("crater-fresh", ["landmarks/crater-fresh"]), ("crater-old", ["landmarks/crater-old"]), ("first-pit", ["landmarks/firstpit"]), ("abyssal-rift", ["landmarks/rift"]),
        ("lake-of-fire", ["landmarks/lavalake"]),
    ];

    [Fact]
    public void TheRecordsNameEachModelOnceFromNearToFar()
    {
        Assert.Equal(37, Things.Length);
        Assert.Equal(Things.Select(t => t.Id).Order(StringComparer.Ordinal), World.Models.Keys.Order(StringComparer.Ordinal));
        foreach (var (id, shapes) in Things)
            Assert.Equal(shapes.Select(s => string.Join(" ", Levels.Select(l => $"models/map/{s}-{l}"))), World.Models[id].Shapes.Select(s => string.Join(" ", s.Levels)));
        Assert.Equal(Table.Select(t => t.Name).Order(StringComparer.Ordinal), Things.SelectMany(t => t.Shapes).Order(StringComparer.Ordinal));
        Assert.Equal(37, World.Models.Values.Select(m => m.Name).Distinct(StringComparer.Ordinal).Count());
        // Past the last level the last holds on.
        var shape = World.Models["town"].Shapes.Single();
        Assert.Equal(["near", "mid", "far", "far"], new[] { 0, 1, 2, 3 }.Select(l => shape.At(l).Split('-')[^1]));
        // The two pieces laid again and again: the causeway's stretch, 16 long, and the drowned quarter's 30 by 30.
        Assert.Equal(["causeway", "drowned-quarter"], World.Models.Where(m => m.Value.Tile is not null).Select(m => m.Key).Order(StringComparer.Ordinal));
        Assert.Equal((16.0, null), (World.Models["causeway"].Tile!.Across, World.Models["causeway"].Tile!.Down));
        Assert.Equal((30.0, 30.0), (World.Models["drowned-quarter"].Tile!.Across, World.Models["drowned-quarter"].Tile!.Down));
    }

    /// <summary>
    /// The ground opens where the approved pictures cut it: a round one 1.04 times the builder's radius (<c>HOLES</c>;
    /// placesheet.py's cut), flattened as it is; the Rift's as wide as its rim (<c>rift</c>'s 1.22 and 1.05 of its half
    /// width), each level's by the points its model keeps. Under the opening's edge the model's rim lies: no gap shows.
    /// </summary>
    [Fact]
    public void TheGroundOpensWhereTheApprovedPicturesCutIt()
    {
        var holes = Regex.Matches(Between(Builder("maplandmarks"), "HOLES"), @"""([\w-]+)"": \((\d+), ([0-9.]+)\)").ToDictionary(m => m.Groups[1].Value,
            m => (Radius: double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture), Squash: double.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture)), StringComparer.Ordinal);
        Assert.Equal(7, holes.Count);
        Assert.Equal(holes.Keys.Append("rift").Order(StringComparer.Ordinal),
            World.Models.Where(m => m.Value.Opening is not null).Select(m => Things.Single(t => t.Id == m.Key).Shapes.Single()["landmarks/".Length..]).Order(StringComparer.Ordinal));
        foreach (var (name, (radius, squash)) in holes)
        {
            var opening = Assert.IsType<WorldOpening.Round>(World.Models[Things.Single(t => t.Shapes[0] == $"landmarks/{name}").Id].Opening);
            Assert.Equal((radius * 1.04, squash), (opening.Radius, opening.Squash));
            Assert.True(opening.Holds(new(opening.Radius, 0)) && opening.Holds(new(0, -opening.Radius * squash)), name);
            Assert.False(opening.Holds(new(opening.Radius + 0.01, 0)) || opening.Holds(new(0, opening.Radius * squash + 0.01)), name);
            // All round its edge the model reaches past it on the ground, at every level; the far sinkholes' rim, a polygon of few
            // sides, falls a fifth of a unit short of it in two places, as in the approved pictures: under a pixel where that level is seen.
            foreach (var level in Levels)
                for (var a = 0; a < 72; a++)
                {
                    var (sin, cos) = Math.SinCos(a * Math.PI / 36);
                    var edge = opening.Radius - (level == "far" && name.StartsWith("sink-", StringComparison.Ordinal) ? 0.21 : 0);
                    Assert.True(Covers($"landmarks/{name}", level, (float)(edge * cos), (float)(edge * squash * sin)), $"{name}-{level}: a gap at the opening's edge, {a * 5} degrees");
                }
        }
        var chasm = Assert.IsType<WorldOpening.Chasm>(World.Models["abyssal-rift"].Opening);
        Assert.Equal((37, "1 2 4"), (chasm.Points.Count, string.Join(" ", chasm.Every)));
        Assert.Equal((-150.0, 150.0, 0.0, 0.0), (chasm.Points[0].At.X, chasm.Points[^1].At.X, chasm.Points[0].North, chasm.Points[^1].South));
        foreach (var (level, l) in Levels.Select((level, l) => (level, l)))
            for (var x = -145.0; x <= 145; x += 2.5)
            {
                // The widest the ground is open here, north and south of the line; the model reaches past both (by the near one's
                // eastern tip an eighth of a unit is missing, as in the approved picture).
                var open = Enumerable.Range(-600, 1201).Select(i => i / 10.0).Where(y => chasm.Holds(new(x, y), l)).ToList();
                Assert.NotEmpty(open);
                Assert.True(Covers("landmarks/rift", level, (float)x, (float)open[0] + 0.125f) && Covers("landmarks/rift", level, (float)x, (float)open[^1] - 0.125f), $"rift-{level}: a gap at x {x}, from {open[0]} to {open[^1]}");
            }
    }

    static readonly Dictionary<string, (Vector3 A, Vector3 B, Vector3 C)[]> Faces = new(StringComparer.Ordinal);

    /// <summary>Whether a model has a face over a point of the ground seen from above.</summary>
    static bool Covers(string name, string level, float x, float z)
    {
        var key = $"{name}-{level}";
        if (!Faces.TryGetValue(key, out var faces))
        {
            var model = Model(name, level);
            Faces[key] = faces = [.. model.Nodes.Where(n => n.Mesh >= 0).SelectMany(n => model.Meshes[n.Mesh].Primitives.SelectMany(p =>
                p.Indices.Chunk(3).Select(t => (p.Positions[t[0]] + n.Translation, p.Positions[t[1]] + n.Translation, p.Positions[t[2]] + n.Translation))))];
        }
        static float Side(Vector3 a, Vector3 b, float x, float z) => (b.X - a.X) * (z - a.Z) - (b.Z - a.Z) * (x - a.X);
        return faces.Any(f =>
        {
            float p = Side(f.A, f.B, x, z), q = Side(f.B, f.C, x, z), r = Side(f.C, f.A, x, z);
            return (p >= 0 && q >= 0 && r >= 0 || p <= 0 && q <= 0 && r <= 0) && MathF.Abs(p + q + r) > 1e-6f;
        });
    }
}
