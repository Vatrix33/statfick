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
/// landmarks of step C6 and step C7's relics, rocks, ground, houses and regions' towns, as their approved builders make them (Tools/Models/map), each at three levels, in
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
        ("buildings/boat", 122, 74, 47, 3.9f, 3.88f, 1.44f),
        ("buildings/camp", 109, 48, 10, 6.23f, 2.42f, 3.7f),
        ("buildings/castle", 5541, 2454, 1615, 42.24f, 14.07f, 36.01f),
        ("buildings/church", 618, 448, 121, 16.6f, 17.72f, 14.56f),
        ("buildings/claim", 134, 88, 58, 4.85f, 2.58f, 1.24f),
        ("buildings/ferry", 243, 155, 52, 5.67f, 6.2f, 2.1f),
        ("buildings/field-1", 148, 48, 28, 8.5f, 0.58f, 5.0f),
        ("buildings/field-2", 88, 68, 38, 8.5f, 0.3f, 5.0f),
        ("buildings/hearth", 507, 363, 89, 16.8f, 14.3f, 11.2f),
        ("buildings/institute", 956, 477, 161, 19.2f, 12.1f, 10.75f),
        ("buildings/pier", 58, 40, 34, 4f, 1f, 2.34f),
        ("buildings/ruin-1", 169, 100, 40, 3.72f, 3.02f, 3.35f),
        ("buildings/ruin-2", 340, 149, 55, 5.8f, 3.44f, 3.74f),
        ("buildings/stone-wall", 148, 28, 16, 8f, 0.81f, 1.44f),
        ("buildings/town", 1698, 889, 649, 27.02f, 8.1f, 21.6f),
        ("buildings/wagon", 670, 344, 40, 7.52f, 2.97f, 2.54f),
        ("buildings/watchtower", 63, 45, 22, 2.9f, 7.4f, 2.9f),
        ("buildings/watchtower-empty", 167, 98, 56, 4.22f, 4.46f, 2.96f),
        ("buildings/windmill", 197, 91, 36, 6.47f, 8.28f, 3.84f),
        ("ground/dune", 60, 44, 20, 11.07f, 1.67f, 8.21f),
        ("ground/flowers-1", 135, 16, 8, 2.33f, 0.91f, 1.66f),
        ("ground/flowers-2", 124, 18, 6, 1.8f, 2.02f, 1.13f),
        ("ground/pool", 172, 104, 33, 5.98f, 0.59f, 3.86f),
        ("ground/reeds-1", 111, 41, 22, 2.43f, 3.28f, 0.91f),
        ("ground/reeds-2", 114, 39, 24, 2.97f, 3.15f, 1.12f),
        ("ground/snowdrift-1", 24, 16, 8, 4.87f, 0.72f, 3.47f),
        ("ground/snowdrift-2", 36, 20, 12, 4.95f, 0.56f, 3.26f),
        ("ground/tuft-1", 45, 9, 9, 1.58f, 1.43f, 0.61f),
        ("ground/tuft-2", 85, 12, 12, 2.2f, 2.22f, 1.1f),
        ("houses/alder-vale", 73, 57, 33, 4.94f, 2.65f, 3.02f),
        ("houses/bloodstone-coast", 77, 37, 12, 3.27f, 5.1f, 2.47f),
        ("houses/cinder-isle", 150, 135, 37, 4.56f, 3.16f, 3.64f),
        ("houses/duskpine-forest", 100, 44, 6, 4.31f, 3.36f, 3.45f),
        ("houses/gloamfen-marsh", 120, 82, 38, 2.78f, 4.27f, 3.49f),
        ("houses/high-stoneveil", 161, 136, 30, 4.49f, 3.08f, 3.46f),
        ("houses/hollow-tors", 203, 82, 48, 3.64f, 3.43f, 2.7f),
        ("houses/low-city", 134, 104, 51, 3.88f, 3.77f, 2.16f),
        ("houses/mirrormere-basin", 80, 53, 14, 5.06f, 3.25f, 3.2f),
        ("houses/starpit-plain", 159, 54, 22, 4.8f, 3.41f, 3.68f),
        ("houses/stoneveil-foothills", 108, 78, 22, 4f, 3.15f, 3.05f),
        ("houses/stormwake-hills", 121, 60, 34, 4.94f, 3f, 2.32f),
        ("houses/sunward-coast", 104, 50, 40, 4.32f, 2.8f, 2.79f),
        ("houses/tent-crimson-divide", 92, 66, 13, 2.85f, 3.47f, 2.97f),
        ("houses/tent-deep-desert", 86, 78, 30, 6.28f, 1.75f, 4.17f),
        ("houses/tent-saffron-expanse", 83, 67, 30, 4.35f, 3.4f, 2.6f),
        ("houses/verdant-reach", 68, 68, 30, 4.3f, 3.35f, 3.65f),
        ("houses/verdigris-jungle", 162, 132, 50, 5.3f, 4.2f, 4.91f),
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
        ("relics/banner", 273, 100, 26, 4.7f, 5.13f, 1.6f),
        ("relics/bones-1", 576, 126, 28, 3.06f, 0.7f, 2.36f),
        ("relics/bones-2", 742, 226, 52, 3.47f, 1.25f, 2.47f),
        ("relics/cart", 793, 253, 42, 6.18f, 2.29f, 4.42f),
        ("relics/column-1", 540, 163, 38, 3.17f, 4.83f, 2.09f),
        ("relics/column-2", 360, 153, 57, 4.39f, 2.44f, 3.13f),
        ("relics/grave-1", 338, 103, 40, 2.87f, 2.35f, 2.19f),
        ("relics/grave-2", 328, 102, 43, 3.34f, 1.85f, 2.54f),
        ("relics/mound", 794, 245, 51, 6.62f, 4.01f, 4.21f),
        ("relics/obelisk", 361, 106, 27, 3.72f, 6.0f, 2.57f),
        ("relics/ribcage", 1395, 513, 60, 9.82f, 3.18f, 5.85f),
        ("relics/statue-bowl", 706, 288, 54, 3.97f, 4.28f, 2.66f),
        ("relics/statue-seated", 593, 330, 57, 4.63f, 4.18f, 3.57f),
        ("relics/stones", 504, 232, 59, 6.82f, 2.86f, 6.0f),
        ("relics/weapon-1", 441, 138, 39, 2.97f, 3.61f, 1.22f),
        ("relics/weapon-2", 451, 123, 35, 2.81f, 4.28f, 1.46f),
        ("relics/weapon-3", 270, 113, 44, 3.36f, 4.49f, 3.05f),
        ("rocks/cliff-1", 276, 76, 35, 12.32f, 3.17f, 4.5f),
        ("rocks/cliff-2", 244, 68, 36, 10.82f, 3.67f, 4.77f),
        ("rocks/crater", 298, 81, 33, 6.33f, 0.84f, 5.03f),
        ("rocks/crevasse", 108, 78, 48, 10.85f, 0.44f, 6.24f),
        ("rocks/crystal-1", 131, 82, 40, 3.11f, 2.86f, 2.05f),
        ("rocks/crystal-2", 108, 74, 32, 3.04f, 1.49f, 2.56f),
        ("rocks/rock-1", 165, 41, 13, 4.12f, 1.87f, 2.75f),
        ("rocks/rock-2", 124, 57, 20, 4.05f, 1.8f, 2.56f),
        ("rocks/rock-3", 182, 64, 23, 3.68f, 2.99f, 2.6f),
        ("rocks/sea-arch", 951, 390, 46, 13.44f, 6.53f, 5.14f),
        ("rocks/shard-1", 84, 22, 12, 3.37f, 3.54f, 2.15f),
        ("rocks/shard-2", 93, 26, 16, 4.65f, 2.28f, 2.59f),
        ("rocks/spire-1", 208, 90, 33, 5.04f, 8.6f, 3.22f),
        ("rocks/spire-2", 214, 99, 20, 4.94f, 6.95f, 3.51f),
        ("rocks/split-ground", 296, 208, 60, 9.92f, 0.61f, 8.14f),
        ("rocks/tor-1", 632, 252, 33, 6.89f, 6.18f, 4.15f),
        ("rocks/tor-2", 492, 173, 42, 6.56f, 4.53f, 3.78f),
        ("towns/castle-city-alder-vale", 5539, 2362, 1543, 42.24f, 14.07f, 36.01f),
        ("towns/castle-city-bloodstone-coast", 5515, 2422, 1477, 42.24f, 14.07f, 36.01f),
        ("towns/castle-city-duskpine-forest", 5268, 2289, 1282, 42.24f, 14.1f, 36.01f),
        ("towns/castle-city-gloamfen-marsh", 5501, 2440, 1537, 42.24f, 14.07f, 36.01f),
        ("towns/castle-city-hollow-tors", 5535, 2186, 1401, 42.24f, 14.07f, 36.01f),
        ("towns/castle-city-low-city", 5454, 2434, 1577, 42.24f, 14.07f, 36.01f),
        ("towns/castle-city-mirrormere-basin", 5361, 2378, 1593, 42.24f, 14.07f, 36.01f),
        ("towns/castle-city-saffron-expanse", 5540, 2243, 1373, 42.24f, 14.08f, 36.01f),
        ("towns/castle-city-starpit-plain", 5512, 2243, 1365, 42.24f, 14.07f, 36.01f),
        ("towns/castle-city-stoneveil-foothills", 5509, 2280, 1403, 42.24f, 14.07f, 36.01f),
        ("towns/castle-city-stormwake-hills", 5485, 2448, 1403, 42.24f, 14.07f, 36.01f),
        ("towns/castle-city-sunward-coast", 5415, 2454, 1599, 42.24f, 14.07f, 36.01f),
        ("towns/castle-city-verdant-reach", 5540, 2454, 1443, 42.24f, 14.07f, 36.01f),
        ("towns/castle-city-verdigris-jungle", 5528, 2453, 1336, 42.24f, 14.07f, 36.01f),
        ("towns/town-alder-vale", 1654, 844, 606, 27.02f, 8.1f, 21.6f),
        ("towns/town-cinder-isle", 1659, 883, 635, 27.02f, 8.1f, 21.6f),
        ("towns/town-crimson-divide", 1697, 849, 597, 27.02f, 8.1f, 21.6f),
        ("towns/town-deep-desert", 1353, 704, 463, 27.02f, 8.1f, 21.6f),
        ("towns/town-gloamfen-marsh", 1626, 871, 589, 27.02f, 8.1f, 21.63f),
        ("towns/town-high-stoneveil", 1698, 887, 635, 27.02f, 8.1f, 21.6f),
        ("towns/town-hollow-tors", 1643, 760, 541, 27.02f, 8.1f, 21.6f),
        ("towns/town-low-city", 1615, 872, 618, 27.02f, 8.1f, 21.6f),
        ("towns/town-saffron-expanse", 1670, 798, 547, 27.02f, 8.11f, 21.6f),
        ("towns/town-starpit-plain", 1662, 784, 527, 27.02f, 8.1f, 21.6f),
        ("towns/town-stoneveil-foothills", 1630, 805, 543, 27.02f, 8.1f, 21.77f),
        ("towns/town-stormwake-hills", 1600, 875, 543, 27.02f, 8.1f, 21.6f),
        ("towns/town-sunward-coast", 1584, 881, 629, 27.02f, 8.1f, 21.6f),
        ("towns/town-verdant-reach", 1639, 881, 561, 27.02f, 8.1f, 21.6f),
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

    /// <summary>Step C7's own models, the small ones; the others are step C6's.</summary>
    static readonly IReadOnlySet<string> Small = Table.Select(t => t.Name).Where(n => n.Split('/')[0] is "relics" or "rocks" or "ground" or "houses"
        || n is "buildings/field-1" or "buildings/field-2" or "buildings/stone-wall" or "buildings/camp" or "buildings/ruin-1" or "buildings/ruin-2" or "buildings/watchtower"
            or "buildings/watchtower-empty" or "buildings/windmill" or "buildings/pier" or "buildings/boat" or "buildings/claim").ToHashSet(StringComparer.Ordinal);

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
        Assert.Equal((157, 471), (Table.Length, pack.Entries.Count));
        Assert.Equal([("buildings", 19), ("ground", 10), ("houses", 18), ("landmarks", 17), ("relics", 17), ("rocks", 17), ("towns", 28), ("trees", 31)],
            Table.GroupBy(t => t.Name.Split('/')[0]).Select(g => (g.Key, g.Count())).Order());
    }

    /// <summary>
    /// The triangles the map's budget counts with (step D4), each level lighter than the one nearer (but for the three the user
    /// saw with two levels alike): a change of a builder shows here. What is strewn by the thousand has at most 60 from afar;
    /// a region's own town or castle city no more than the approved one had whose place it takes (GM4-65).
    /// </summary>
    [Fact]
    public void EachLevelHasItsTriangles()
    {
        Assert.Equal(Table.Select(t => (t.Name, t.Near, t.Mid, t.Far)),
            Table.Select(t => (t.Name, Triangles(Model(t.Name, "near")), Triangles(Model(t.Name, "mid")), Triangles(Model(t.Name, "far")))));
        Assert.Equal(["ground/tuft-1", "ground/tuft-2", "houses/verdant-reach"], Table.Where(t => t.Near <= t.Mid || t.Mid <= t.Far).Select(t => t.Name));
        Assert.All(Table, t => Assert.True(t.Near >= t.Mid && t.Mid >= t.Far && t.Far > 0, t.Name));
        Assert.All(Table.Where(t => Small.Contains(t.Name)), t => Assert.True(t.Far <= 60, $"{t.Name} has {t.Far} triangles from afar"));
        foreach (var (own, plain) in new[] { ("towns/town-", "buildings/town"), ("towns/castle-city-", "buildings/castle") })
        {
            var most = Table.Single(t => t.Name == plain);
            Assert.All(Table.Where(t => t.Name.StartsWith(own, StringComparison.Ordinal)), t => Assert.True(t.Near <= most.Near && t.Mid <= most.Mid && t.Far <= most.Far, $"{t.Name} has more triangles than {plain}"));
        }
        Assert.Equal((47956 + 99432, 21590 + 44780, 8513 + 28366), (Table.Sum(t => t.Near), Table.Sum(t => t.Mid), Table.Sum(t => t.Far)));
    }

    /// <summary>
    /// Each model stands upright on the ground at its origin, in a region's units: its size as built, its foot at the ground
    /// (sunk at most half a unit into it; the far wagon, which has no wheels, a third of a unit above it; the far flowers,
    /// petals alone, up to a half), a closed forest's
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
                    Assert.True(min.Y > -0.5f && min.Y < (path is "buildings/wagon-far" ? 0.35f : path is "ground/flowers-1-far" or "ground/flowers-2-far" ? 0.5f : 0.05f), $"{path} stands at {min.Y}");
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
        static bool IsSettlement(string name) => name is "buildings/castle" or "buildings/town" || name.StartsWith("towns/", StringComparison.Ordinal);
        foreach (var (name, has) in slots.Where(s => IsSettlement(s.Key)))
        {
            Assert.True(has.IsSupersetOf(["garden1", "garden2", "garden3"]) && has.Contains("lawn") == name.Contains("castle", StringComparison.Ordinal), name);
            Assert.False(has.Overlaps(["leaf1", "leaf2", "leaf3", "green"]), name);
        }
        Assert.All(slots.Where(s => !IsSettlement(s.Key)), s => Assert.False(s.Value.Overlaps(["garden1", "garden2", "garden3", "lawn"]), s.Key));
    }

    /// <summary>
    /// A mill has its sails as a part of their own at each level, about their hub, so the map can turn them (GM4-37, step D5):
    /// the towns' and the windmill; nothing else has a part that moves, least of all the five towns with something else at their edge. What the approved pictures drew without ink lines
    /// has none, by its slot (<c>PLAIN</c> of the builders): a whole model or a part, <c>plain</c>; everything else has them.
    /// </summary>
    [Fact]
    public void AMillHasItsSailsAloneAndWhatIsDrawnWithoutInkIsAPart()
    {
        var plain = new[] { "mapground", "mapbuildings" }.SelectMany(f => Regex.Matches(Between(Builder(f), "PLAIN"), @"""(\w+)""").Select(m => m.Groups[1].Value)).ToHashSet(StringComparer.Ordinal);
        Assert.Equal(27, plain.Count);
        var inkless = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var (path, model) in Models)
        {
            var name = path["models/map/".Length..path.LastIndexOf('-')];
            var body = name.Split('/')[1];
            var nodes = model.Nodes.Where(n => n.Mesh >= 0).ToDictionary(n => n.Name, StringComparer.Ordinal);
            string[] Slots(string node) => [.. model.Meshes[nodes[node].Mesh].Primitives.Select(p => model.Materials[p.Material].Slot).Order(StringComparer.Ordinal)];
            Assert.True(nodes.ContainsKey(body) && nodes.Keys.All(n => n == body || n is "sails" or "plain"), $"{path}: {string.Join(", ", nodes.Keys)}");
            foreach (var (node, n) in nodes)
            {
                Assert.True(Slots(node).All(slot => plain.Contains(slot) == !n.Ink), $"{path}, {node}: {string.Join(", ", Slots(node))} with ink {n.Ink}");
                Assert.Equal((Quaternion.Identity, Vector3.One), (n.Rotation, n.Scale));
                Assert.True(node == "sails" || n.Translation == Vector3.Zero, $"{path}, {node} stands at {n.Translation}");
                if (!n.Ink)
                    inkless.Add(name);
            }
            Assert.Equal(nodes.ContainsKey("plain"), nodes[body].Ink && !nodes.Values.All(n => n.Ink));
            (string[] Sails, Vector3 Hub)? mill = name switch
            {
                "buildings/town" => (["sail"], new(9.6f, 3.75f, -4.35f)),
                _ when name.StartsWith("towns/town-", StringComparison.Ordinal) && !OwnEdges.Contains(name["towns/town-".Length..]) => (["sail"], new(9.6f, 3.75f, -4.35f)),
                "buildings/windmill" => (["lattice", "millspar"], new(0, 5.05f, 1.55f)),
                _ => null,
            };
            Assert.Equal(mill is not null, nodes.ContainsKey("sails"));
            if (mill is not { } m)
                continue;
            Assert.True(Vector3.Distance(nodes["sails"].Translation, m.Hub) < 0.001f, $"{path}: the hub is at {nodes["sails"].Translation}");
            Assert.Equal(m.Sails, Slots("sails"));
            Assert.Empty(Slots(body).Intersect(m.Sails));
        }
        Assert.Equal(["buildings/claim", "buildings/field-1", "buildings/field-2", "buildings/pier", "buildings/ruin-1", "ground/dune", "ground/flowers-1", "ground/flowers-2", "ground/pool", "ground/reeds-1", "ground/reeds-2",
            "ground/snowdrift-1", "ground/snowdrift-2", "ground/tuft-1", "ground/tuft-2", "houses/hollow-tors", "houses/stormwake-hills", "houses/sunward-coast", "houses/tent-deep-desert", "towns/castle-city-hollow-tors", "towns/town-hollow-tors"], inkless);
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

    /// <summary>The builders' files with their colours, and which have a table of what glows too.</summary>
    static readonly (string File, bool Glows)[] Builders =
        [("maptrees", true), ("mapplaces", true), ("maplandmarks", true), ("maprelics", false), ("maprocks", false), ("mapground", false), ("mapbuildings", false), ("maptowns", false)];

    /// <summary>The slots' own tones: the builders' tables and what glows, the gardens as the woods and the green.</summary>
    static Dictionary<string, WorldLookTone> Own()
    {
        var own = new Dictionary<string, WorldLookTone>(StringComparer.Ordinal);
        foreach (var (file, glows) in Builders)
            foreach (var table in glows ? new[] { "COL", "GLOW" } : ["COL"])
                foreach (var (slot, tone) in Tones(Between(Builder(file), table)))
                {
                    // A slot's name is its colour for every model there is, so it is one builder's alone (build.py's check_slots stops the build).
                    Assert.True(own.TryAdd(slot, tone), $"the slot {slot} is {file}'s and another builder's: a look that colours one would colour both");
                }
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

    /// <summary>A table of tones the small models' approved pictures had (<c>maptones.py</c>).</summary>
    static Dictionary<string, WorldLookTone> ToneTable(string table, string? key = null) => Tones(key is null ? Between(Builder("maptones"), table) : Between(Between(Builder("maptones"), table), key));

    /// <summary>The grounds of <c>maptones.py</c>: the look each is a record of, its regions, its tones with those of the one it is like under them.</summary>
    static readonly Lazy<IReadOnlyList<(string Look, string[] Regions, Dictionary<string, WorldLookTone> Tones)>> LazyGrounds = new(() =>
    {
        var like = Regex.Matches(Between(Builder("maptones"), "LIKE"), @"(\w+)=""(\w+)""").ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value, StringComparer.Ordinal);
        return [.. Regex.Matches(Between(Builder("maptones"), "REGIONS"), @"(\w+)=\(([^)]*)\)").Select(m =>
        {
            var tones = like.TryGetValue(m.Groups[1].Value, out var under) ? ToneTable("GROUNDS", under) : new(StringComparer.Ordinal);
            foreach (var (slot, tone) in ToneTable("GROUNDS", m.Groups[1].Value))
                tones[slot] = tone;
            return (m.Groups[1].Value.Replace('_', '-'), Regex.Matches(m.Groups[2].Value, @"""([\w-]+)""").Select(r => r.Groups[1].Value).ToArray(), tones);
        })];
    });

    /// <summary>
    /// What every slot looks like in every region and season, against the approved tables laid over each other as the approved
    /// pictures laid them (GM4-58: the season over the region's look): the slot's own, the region's (its kind of land's and its
    /// ground's), the season's where the user's list has it, winter with the snow on the roofs. Every slot of every model has its
    /// colour. And what only some of a thing's places have: spring's blossom, the other army's banner, the Stone Pavement's slabs.
    /// </summary>
    [Fact]
    public void EverySlotHasItsApprovedColourInEveryRegionAndSeason()
    {
        var own = Own();
        static void Lay(IDictionary<string, WorldLookTone> over, IEnumerable<KeyValuePair<string, WorldLookTone>> tones)
        {
            foreach (var (slot, tone) in tones)
                over[slot] = tone;
        }
        var looks = LookOf.ToDictionary(l => l.Table, l => Tones(Between(Between(Builder("mapplaces"), "LOOKS"), l.Table)), StringComparer.Ordinal);
        foreach (var table in new[] { "mountain", "forest", "desert", "dark" })
            foreach (var (slot, tone) in ToneTable("LOOKS", table))
                looks[table].Add(slot, tone);
        var seasons = Seasons.ToDictionary(s => s, s => Tones(Between(Between(Builder("maptrees"), "SEASONS"), s)), StringComparer.Ordinal);
        foreach (var (slot, tone) in Tones(Between(Builder("mapplaces"), "SNOW")).Concat(ToneTable("SEASONS", "winter")))
            seasons["winter"].Add(slot, tone);
        // Spring's and autumn's tables have the fields too (GM4-104).
        foreach (var season in new[] { "spring", "autumn" })
            foreach (var (slot, tone) in ToneTable("SEASONS", season))
                seasons[season].Add(slot, tone);
        Assert.Equal((0, 14 + 5), (looks["vale"].Count, looks["dark"].Count));
        Assert.Equal((6 + 7, 0, 6 + 3 + 7, 20 + 34 + 9), (seasons["spring"].Count, seasons["summer"].Count, seasons["autumn"].Count, seasons["winter"].Count));
        Assert.Equal(World.Regions.Keys.Order(StringComparer.Ordinal), LookOf.SelectMany(l => l.Regions).Order(StringComparer.Ordinal));
        Assert.Equal(15, LazyGrounds.Value.Count);
        Assert.Empty(LazyGrounds.Value.SelectMany(g => g.Regions).Except(World.Regions.Keys));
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
                    Lay(expected, looks[table].Select(t => KeyValuePair.Create(Gardens.FirstOrDefault(g => g.Slot == t.Key) is { Garden: { } garden } ? garden : t.Key, t.Value)));
                    foreach (var ground in LazyGrounds.Value.Where(g => g.Regions.Contains(region)))
                        Lay(expected, ground.Tones);
                    // GM4-89: one banner in two flies the other army's colours. The Hollow Tors' split ground is the Stone Pavement's.
                    var some = new SortedDictionary<string, (int OneIn, SortedDictionary<string, WorldLookTone> Tones)>(StringComparer.Ordinal) { ["banner"] = (2, new(expected, StringComparer.Ordinal)) };
                    Lay(some["banner"].Tones, ToneTable("BLUE"));
                    if (region == "hollow-tors")
                    {
                        some["split-ground"] = (1, new(expected, StringComparer.Ordinal));
                        Lay(some["split-ground"].Tones, ToneTable("PAVEMENT"));
                    }
                    var turned = !AllYear.Contains(region) && (season != "winter" || White.Contains(region));
                    if (turned)
                    {
                        var over = seasons[season].Concat(Gardens.Where(g => seasons[season].ContainsKey(g.Slot)).Select(g => KeyValuePair.Create(g.Garden, seasons[season][g.Slot]))).ToList();
                        foreach (var tones in some.Values.Select(s => s.Tones).Prepend(expected))
                            Lay(tones, over);
                        // Spring's blossom, one broadleaf tree in seven (GM4-60), where the region has a spring.
                        if (season == "spring")
                        {
                            some["tree-broad"] = (7, new(expected, StringComparer.Ordinal));
                            Lay(some["tree-broad"].Tones, Tones(Between(Builder("maptrees"), "BLOSSOM")));
                        }
                    }
                    // The deepest part of a wood (GM4-137): its crowns' own colours, as the season has them, darker; but where winter turns the crowns white, these are as white as the others (GM4-135).
                    foreach (var (crown, slot) in Deep)
                    {
                        some[crown] = (1, new(expected, StringComparer.Ordinal));
                        if (turned && seasons["winter"].ContainsKey(slot + "1") && season == "winter")
                            continue;
                        Lay(some[crown].Tones, Enumerable.Range(1, 3).Select(i => KeyValuePair.Create($"{slot}{i}", expected[$"{slot}{i}"] with { Lit = Deeper(expected[$"{slot}{i}"].Lit, slot == "leaf" && turned && season == "autumn"), Shadow = Deeper(expected[$"{slot}{i}"].Shadow!, slot == "leaf" && turned && season == "autumn") })));
                    }
                    var colours = worldLooks.In(region, season);
                    Assert.Equal(expected.AsEnumerable(), colours.Tones);
                    Assert.All(used, slot => Assert.True(colours.Tones.ContainsKey(slot), $"{slot} has no colour in {region} in {season}"));
                    Assert.Equal(some.Select(s => (s.Key, s.Value.OneIn)), colours.Some.OrderBy(s => s.Key, StringComparer.Ordinal).Select(s => (s.Key, s.Value.OneIn)));
                    foreach (var (model, (_, tones)) in some)
                        Assert.Equal(tones.AsEnumerable(), colours.Some[model].Tones);
                }
        // No slot is coloured that no model has: a misspelt one would show nowhere.
        Assert.Empty(World.Looks.Values.SelectMany(l => l.Tones.Keys.Concat(l.Some.SelectMany(s => s.Tones.Keys))).Except(used, StringComparer.Ordinal));
    }

    /// <summary>The crowns of a wood's deepest part (step D4), and the slots of their leaves.</summary>
    static readonly (string Crown, string Slot)[] Deep = [("crown-broad-deep", "leaf"), ("crown-pine-deep", "pine"), ("crown-dusk-deep", "dusk"), ("crown-jungle-deep", "jungle")];

    // (Greens a little cooler; the broadleaf's autumn redder, or its yellows would go olive.)
    static string Deeper(string colour, bool red) => "#" + string.Concat((red ? new[] { 84, 74, 72 } : [72, 84, 86]).Select((share, i) => (Convert.ToInt32(colour.Substring(1 + 2 * i, 2), 16) * share / 100).ToString("x2")));

    /// <summary>The regions' looks are the user's lists word for word, a record each, and which regions stay green in winter is data of its own.</summary>
    [Fact]
    public void TheRegionsLooksAreTheUsersLists()
    {
        // The kinds of land are the user's lists; the grounds (which stone, grass and sand a region has) are the approved pictures' (maptones.py).
        Assert.Equal(LookOf.Select(l => (l.Look, string.Join(" ", l.Regions.Order(StringComparer.Ordinal)))).Concat(LazyGrounds.Value.Select(g => (g.Look, string.Join(" ", g.Regions.Order(StringComparer.Ordinal))))).Order(),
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
        .. new[] { "broad", "dusk", "jungle", "pine" }.SelectMany(k => new[] { "", "-deep" }.Select(deep => ($"crown-{k}{deep}", new[] { $"trees/crown-{k}" }))),
        ("castle-city", ["buildings/castle"]), ("town", ["buildings/town"]), ("church", ["buildings/church"]), ("institute", ["buildings/institute"]), ("forge", ["buildings/hearth"]),
        ("ferry", ["buildings/ferry"]), ("wagon", ["buildings/wagon"]), ("lighthouse", ["landmarks/lighthouse"]), ("pyramid", ["landmarks/pyramid"]), ("wreck", ["landmarks/wreck"]),
        ("bridge", ["landmarks/bridge"]), ("causeway", ["landmarks/causeway"]), ("bell-tower", ["landmarks/belltower"]), ("sea-gate", ["landmarks/seagate"]), ("milestone", ["landmarks/milestone"]),
        ("drowned-quarter", ["landmarks/drowned"]), ("sinkhole-garden", ["landmarks/sink-garden"]), ("sinkhole-water", ["landmarks/sink-water"]), ("sinkhole-gulp", ["landmarks/sink-gulp"]),
        ("crater-fresh", ["landmarks/crater-fresh"]), ("crater-old", ["landmarks/crater-old"]), ("first-pit", ["landmarks/firstpit"]), ("abyssal-rift", ["landmarks/rift"]),
        ("lake-of-fire", ["landmarks/lavalake"]),
        .. new[] { ("weapon", 3), ("bones", 2), ("grave", 2), ("column", 2) }.Select(t => (t.Item1, Enumerable.Range(1, t.Item2).Select(i => $"relics/{t.Item1}-{i}").ToArray())),
        .. new[] { "ribcage", "banner", "mound", "cart", "obelisk", "statue-bowl", "statue-seated" }.Select(n => (n, new[] { $"relics/{n}" })), ("standing-stones", ["relics/stones"]),
        .. new[] { ("rock", 3), ("shard", 2), ("crystal", 2), ("spire", 2), ("cliff", 2), ("tor", 2) }.Select(t => (t.Item1, Enumerable.Range(1, t.Item2).Select(i => $"rocks/{t.Item1}-{i}").ToArray())),
        .. new[] { "crevasse", "split-ground", "sea-arch" }.Select(n => (n, new[] { $"rocks/{n}" })), ("crater-small", ["rocks/crater"]),
        .. new[] { "tuft", "flowers", "reeds", "snowdrift" }.Select(n => (n, new[] { $"ground/{n}-1", $"ground/{n}-2" })), ("dune", ["ground/dune"]), ("pool", ["ground/pool"]),
        .. HousesOf.Select(r => ($"house-{r}", new[] { $"houses/{r}" })), .. TentsOf.Select(r => ($"tent-{r}", new[] { $"houses/tent-{r}" })),
        .. TownsOf.Select(r => ($"town-{r}", new[] { $"towns/town-{r}" })), .. CastlesOf.Select(r => ($"castle-city-{r}", new[] { $"towns/castle-city-{r}" })),
        ("farmfield", ["buildings/field-1", "buildings/field-2"]), ("ruin", ["buildings/ruin-1", "buildings/ruin-2"]),
        .. new[] { "stone-wall", "camp", "watchtower", "watchtower-empty", "windmill", "pier", "boat", "claim" }.Select(n => (n, new[] { $"buildings/{n}" })),
    ];

    /// <summary>The regions with a house of their own: the eight the old map had houses in, and seven more (GM4-96, the user, 2026-12-24).</summary>
    static string[] HousesOf =>
    [
        "alder-vale", "stoneveil-foothills", "verdant-reach", "sunward-coast", "stormwake-hills", "gloamfen-marsh", "mirrormere-basin", "duskpine-forest",
        "high-stoneveil", "hollow-tors", "starpit-plain", "low-city", "verdigris-jungle", "bloodstone-coast", "cinder-isle",
    ];

    /// <summary>The deserts, which have tents.</summary>
    static string[] TentsOf => ["saffron-expanse", "deep-desert", "crimson-divide"];

    /// <summary>The regions with a town, each built of its own houses (GM4-95, GM4-105, GM4-121, the user, 2026-12-24).</summary>
    static string[] TownsOf =>
    [
        "alder-vale", "stoneveil-foothills", "stormwake-hills", "sunward-coast", "verdant-reach", "gloamfen-marsh", "saffron-expanse", "high-stoneveil", "cinder-isle", "crimson-divide", "deep-desert",
        "hollow-tors", "starpit-plain", "low-city",
    ];

    /// <summary>The regions with a castle city, the same.</summary>
    static string[] CastlesOf =>
    [
        "alder-vale", "stoneveil-foothills", "stormwake-hills", "sunward-coast", "verdant-reach", "gloamfen-marsh", "saffron-expanse", "mirrormere-basin", "duskpine-forest", "bloodstone-coast",
        "verdigris-jungle", "hollow-tors", "starpit-plain", "low-city",
    ];

    /// <summary>The towns without the windmill: a kiln (GM4-106), a great tent (GM4-107), a wind tower (GM4-122), a council's tent (GM4-123), a beacon (GM4-124).</summary>
    static string[] OwnEdges => ["cinder-isle", "deep-desert", "saffron-expanse", "crimson-divide", "high-stoneveil"];

    /// <summary>
    /// GM4-95 ("own houses inside"): every town and castle city of the records stands on the map as its region's own, built of
    /// the slots its lone house has, and no region has one it has no place for. A region without its own (a mod's) has the
    /// plain one, and what only one region has isn't another's.
    /// </summary>
    [Fact]
    public void EveryTownIsItsRegionsOwn()
    {
        var places = World.Regions.SelectMany(r => r.Value.Places.Select(p => (Region: r.Key, p.Kind))).Distinct().ToList();
        foreach (var (region, kind) in places)
            Assert.Same(World.Models[$"{kind}-{region}"], World.ModelIn(region, kind));
        // The three regions step C8 fills have both (GM4-96); every other has what its places need and nothing more.
        Assert.Equal(places.Select(p => $"{p.Kind}-{p.Region}").Concat(World.Regions.Where(r => r.Value.Uncharted).SelectMany(r => new[] { $"town-{r.Key}", $"castle-city-{r.Key}" })).Order(StringComparer.Ordinal),
            World.Models.Keys.Where(k => k.StartsWith("town-", StringComparison.Ordinal) || k.StartsWith("castle-city-", StringComparison.Ordinal)).Order(StringComparer.Ordinal));
        HashSet<string> Slots(string thing) => World.Models[thing].Shapes.SelectMany(s => s.Levels).SelectMany(l => Models[l].Materials).Select(m => m.Slot).ToHashSet(StringComparer.Ordinal);
        // What a lone house has and its region's town may lack: what is too small for a house 25 pixels wide, or stands beside the house.
        var small = new Dictionary<string, string[]>
        {
            ["alder-vale"] = ["hay", "log2"], ["hollow-tors"] = ["leaf1"], ["low-city"] = ["gold"], ["stormwake-hills"] = ["floor"], ["sunward-coast"] = ["herbs"],
            ["verdigris-jungle"] = ["crown1", "crown2", "log2"], ["deep-desert"] = ["guy", "rug"], ["saffron-expanse"] = ["beam"],
        };
        foreach (var (region, kind) in TownsOf.Select(r => (r, "town")).Concat(CastlesOf.Select(r => (r, "castle-city"))))
        {
            var lacks = Slots(TentsOf.Contains(region) ? $"tent-{region}" : $"house-{region}").Except(small.GetValueOrDefault(region, [])).Except(Slots($"{kind}-{region}"));
            Assert.True(!lacks.Any(), $"{kind}-{region} lacks {string.Join(", ", lacks)}");
        }
        // The user's own choices for a square: no fountain where fire, a cairn, the amber post or the great lantern stands, dark red water on the Bloodstone Coast (GM4-106, GM4-122 to GM4-126).
        foreach (var (thing, water) in new[]
        {
            ("town-alder-vale", "pool"), ("town-cinder-isle", ""), ("town-crimson-divide", ""), ("town-high-stoneveil", ""), ("town-gloamfen-marsh", ""), ("castle-city-gloamfen-marsh", ""),
            ("town-saffron-expanse", "pool"), ("castle-city-saffron-expanse", "pool"), ("castle-city-bloodstone-coast", "pool2"),
        })
            Assert.Equal((thing, water), (thing, string.Join(" ", Slots(thing).Where(s => s is "pool" or "pool2"))));
        Assert.All(["town-saffron-expanse", "castle-city-saffron-expanse"], t => Assert.Contains("palm1", Slots(t)));
        Assert.All(["town-cinder-isle", "town-high-stoneveil"], t => Assert.Contains("fire", Slots(t)));
        var red = new WorldLooks(World.Looks).In("bloodstone-coast", "summer").Tones["pool2"];
        Assert.Equal(("#b8434c", "#84303a"), (red.Lit, red.Shadow));
        Assert.Same(World.Models["town"], World.ModelIn("a-mods-region", "town"));
        Assert.Same(World.Models["castle-city"], World.ModelIn("cinder-isle", "castle-city"));
        Assert.Same(World.Models["church"], World.ModelIn("alder-vale", "church"));
        Assert.Same(World.Models["house-low-city"], World.ModelIn("low-city", "house"));
        Assert.Null(World.ModelIn("deep-desert", "house"));
        Assert.Null(World.ModelIn("alder-vale", "no-such-thing"));
    }

    /// <summary>GM4-95 and GM4-96: every region with a town or a castle city has houses (or tents) of its own; only the Summit and the Battlefield, where nobody lives, have none.</summary>
    [Fact]
    public void EveryRegionPeopleLiveInHasItsOwnHouse()
    {
        var housed = HousesOf.Concat(TentsOf).ToHashSet(StringComparer.Ordinal);
        Assert.Equal(["ancient-battlefield", "stoneveil-summit"], World.Regions.Keys.Except(housed).Order(StringComparer.Ordinal));
        Assert.All(HousesOf, r => Assert.True(World.Models.ContainsKey("house-" + r) && !World.Models.ContainsKey("tent-" + r), r));
        Assert.All(TentsOf, r => Assert.True(World.Models.ContainsKey("tent-" + r) && !World.Models.ContainsKey("house-" + r), r));
        // The three new regions have no places in the records before step C8: the lists name them.
        Assert.All(World.Regions.Where(r => r.Value.Places.Any(p => p.Kind is "town" or "castle-city")), r => Assert.Contains(r.Key, housed));
    }

    [Fact]
    public void TheRecordsNameEachModelOnceFromNearToFar()
    {
        Assert.Equal(37 + 56 + 28 + 4, Things.Length);
        Assert.Equal(Things.Select(t => t.Id).Order(StringComparer.Ordinal), World.Models.Keys.Order(StringComparer.Ordinal));
        foreach (var (id, shapes) in Things)
            Assert.Equal(shapes.Select(s => string.Join(" ", Levels.Select(l => $"models/map/{s}-{l}"))), World.Models[id].Shapes.Select(s => string.Join(" ", s.Levels)));
        Assert.Equal(Table.Select(t => t.Name).Order(StringComparer.Ordinal), Things.SelectMany(t => t.Shapes).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)); // (a deep crown has its light one's shape)
        Assert.Equal(37 + 56 + 28 + 4, World.Models.Values.Select(m => m.Name).Distinct(StringComparer.Ordinal).Count());
        // Past the last level the last holds on.
        var shape = World.Models["town"].Shapes.Single();
        Assert.Equal(["near", "mid", "far", "far"], new[] { 0, 1, 2, 3 }.Select(l => shape.At(l).Split('-')[^1]));
        // The pieces laid again and again: the causeway's stretch, 16 long, the drowned quarter's 30 by 30, a wall's 8 and a pier's 4.
        Assert.Equal(["causeway", "drowned-quarter", "pier", "stone-wall"], World.Models.Where(m => m.Value.Tile is not null).Select(m => m.Key).Order(StringComparer.Ordinal));
        Assert.Equal((16.0, null), (World.Models["causeway"].Tile!.Across, World.Models["causeway"].Tile!.Down));
        Assert.Equal((30.0, 30.0), (World.Models["drowned-quarter"].Tile!.Across, World.Models["drowned-quarter"].Tile!.Down));
        foreach (var (id, across) in new[] { ("stone-wall", 8.0), ("pier", 4.0) })
        {
            Assert.Equal((across, null), (World.Models[id].Tile!.Across, World.Models[id].Tile!.Down));
            // A copy ends where the next begins.
            Assert.All(Levels, level => Assert.True(Bounds(Model($"buildings/{id}", level)) is var (min, max) && MathF.Abs(min.X + (float)across / 2) < 0.001f && MathF.Abs(max.X - (float)across / 2) < 0.001f, $"{id}-{level}"));
        }
    }

    /// <summary>
    /// How each thing stands (step D4), as its model was found right in the pictures ("What the next steps need" of step C7 in Docs/Game/World.md): how far it may be turned before its lit side is lost or
    /// its shadow falls the wrong way, when it is there, what lies on the ground, how high it is and how much room a settlement's oval takes. The ferry and the wagon move and are never set down.
    /// </summary>
    [Fact]
    public void EachThingStandsAsItsModelAllows()
    {
        var stands = World.Models.Where(m => m.Value.Stance is not null).OrderBy(m => m.Key, StringComparer.Ordinal).ToDictionary(m => m.Key, m => m.Value.Stance!);
        string[] Those(Func<WorldStance, bool> that) => [.. stands.Where(s => that(s.Value)).Select(s => s.Key)];
        Assert.Equal(["ferry", "wagon"], World.Models.Keys.Except(stands.Keys).Order(StringComparer.Ordinal));
        Assert.Equal([("dune", 15.0, 15.0), ("grave", 180, 10), ("reeds", 60, 60), ("snowdrift", 20, 20), ("tuft", 20, 20)], stands.Where(s => s.Value.TurnWest + s.Value.TurnEast < 360).Select(s => (s.Key, s.Value.TurnWest, s.Value.TurnEast)));
        Assert.Equal(["flowers"], Those(s => s.Seasons.Count > 0));
        Assert.Equal(["spring", "summer"], stands["flowers"].Seasons);
        Assert.Equal(["flowers", "tuft"], Those(s => !s.Shadow));
        Assert.Equal(["crater-small", "crevasse", "dune", "farmfield", "pool", "snowdrift", "split-ground", "stone-wall"], Those(s => s.Lies));
        // (The crevasses' two regions have hardly any level ground: they lie on the slope, but on none that is steep.)
        Assert.Equal([("crevasse", 90.0), ("pool", 8), ("split-ground", 8)], stands.Where(s => s.Value.Even is not null).Select(s => (s.Key, s.Value.Even!.Value)));
        Assert.Equal(Deep.SelectMany(d => new[] { d.Crown[..^"-deep".Length], d.Crown }).Order(StringComparer.Ordinal), Those(s => s.Covers));
        var heights = new List<string>();
        foreach (var (thing, stance) in stands)
        {
            var (town, castle) = (thing == "town" || thing.StartsWith("town-", StringComparison.Ordinal), thing.StartsWith("castle-city", StringComparison.Ordinal));
            Assert.Equal((thing, castle ? 24.6 : town ? 15 : null, castle ? 21.2 : town ? 13.7 : (double?)null), (thing, stance.Behind, stance.Before));
            Assert.True(castle ? stance.Room == 24 : town ? stance.Room == 16.4 : stance.Room > 0 || thing == "abyssal-rift", $"{thing}: {stance.Room}");
            var tall = World.Models[thing].Shapes.Max(s => Bounds(Models[s.At(0)]).Max.Y);
            if (Math.Abs(stance.Tall - (town || castle || stance.Lies ? 0 : tall)) > 0.06)
                heights.Add($"{thing}: {stance.Tall}, its model {tall:0.0}");
        }
        Assert.True(heights.Count == 0, string.Join("; ", heights));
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
