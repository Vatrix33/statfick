using System.Collections.Concurrent;
using Statventure.Game.Data.World;

namespace Statventure.Game.Tests;

/// <summary>
/// The worlds the bake's tests bake (GM4 step B5): the committed one with the regions' ground from <c>Assets/Ground</c>, read once; and a small one of two flat
/// regions made up here, whose land, ground and waters a test sets as it needs them.
/// </summary>
static class BakeWorld
{
    public static string Sources => Path.Combine(RaceOracle.Engine, "Assets", "Ground");

    static readonly ConcurrentDictionary<string, Lazy<WorldTerrain?>> Terrains = new();

    /// <summary>A region's ground from <c>Assets/Ground</c>.</summary>
    public static WorldTerrain? Terrain(string name) => Terrains.GetOrAdd(name, n => new(() => WorldTerrain.FromFolders([Sources], n))).Value;

    static readonly Lazy<ContinentBake> CommittedValue = new(() => Bake(WorldDataTests.Committed));

    /// <summary>The committed world's bake; a tile of it is baked when it is asked for.</summary>
    public static ContinentBake Committed => CommittedValue.Value;

    static readonly ConcurrentDictionary<TilePlace, Lazy<ContinentBake.Baked>> Tiles = new();

    /// <summary>A tile of the committed world, baked once for all tests.</summary>
    public static ContinentBake.Baked Tile(TilePlace place) => Tiles.GetOrAdd(place, p => new(() => Committed.Tile(p))).Value;

    public static ContinentBake Bake(WorldTables world, Func<string, WorldTerrain?>? terrain = null, int threads = -1) => new(new(world), world.Tiling!, terrain ?? Terrain, threads);

    // ---------------- The small world ----------------

    /// <summary>The small world's land: 16 units a step from (−1600, −1600), 2 units a grey.</summary>
    public const int LandColumns = 321, LandRows = 261;

    /// <summary>
    /// Two regions side by side, west (0, 0) to east (1120, 0) of 800 × 800 units of their own each, on one land: <paramref name="land"/> gives its value at a
    /// place of the continent. Each has its ground from <see cref="Flat"/> by its name.
    /// </summary>
    public static WorldTables Small(ScratchFolder folder, Func<WorldPoint, double> land, Func<WorldRegion, WorldRegion>? west = null, Func<WorldRegion, WorldRegion>? east = null)
    {
        void Write(string path, object record) => BakeWorld.Write(folder, path, record);
        var cells = new byte[LandColumns * LandRows];
        for (var row = 0; row < LandRows; row++)
            for (var column = 0; column < LandColumns; column++)
                cells[row * LandColumns + column] = (byte)Math.Clamp(Math.Round(land(new(-1600 + column * 16, -1600 + row * 16)) / 2) + WorldLand.Shore, 0, 254);
        Write($"{WorldNames.LandFolder}/continent", new WorldLand { X0 = -1600, Y0 = -1600, Step = 16, Unit = 2, Columns = LandColumns, Rows = LandRows, Cells = cells });
        Write(WorldNames.Continent, WorldDataTests.Committed.Continent! with { StartRegion = "west" });
        Write(WorldNames.Tiling, WorldDataTests.Committed.Tiling!);
        WorldRegion Region(string id, int order, double x) => new()
        {
            Name = id, Order = order, Origin = new(x, 0), Width = 800, Height = 800, Start = new(400, 400), Terrain = id, Zones = [new() { Id = "field", Name = "Field" }],
            Ground = new() { Tones = [new() { Name = "grass.0", Colour = "#7a9a52" }, new() { Name = "sand.0", Colour = "#d8c08a" }], RiverWidth = 7 },
        };
        var (first, second) = (Region("west", 10, 0), Region("east", 20, 1120));
        Write(WorldNames.RegionPath("west"), west?.Invoke(first) ?? first);
        Write(WorldNames.RegionPath("east"), east?.Invoke(second) ?? second);
        return Load([Packs.Mount.Folder(folder.Root)]);
    }

    /// <summary>Puts a record into a folder of loose data, in its JSON form.</summary>
    public static void Write(ScratchFolder folder, string path, object record)
    {
        var file = folder[path + ".json"];
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllBytes(file, Records.RecordSerializer.ToJsonUtf8(record.GetType(), record));
    }

    /// <summary>The world of these mounts, all read.</summary>
    public static WorldTables Load(IReadOnlyList<Packs.Mount> mounts)
    {
        using var data = new Packs.VirtualFileSystem(mounts);
        var world = WorldTables.Load(data);
        _ = (world.Regions, world.Links, world.Land, world.Continent, world.Tiling, world.Covers, world.Guides, world.Models);
        return world;
    }

    /// <summary>The committed world with records put over it, as a mod's.</summary>
    public static WorldTables Over(params (string Path, object Record)[] records)
    {
        using var folder = new ScratchFolder();
        foreach (var (path, record) in records)
            Write(folder, path, record);
        return Load([Packs.Mount.Pack(Path.Combine(Statventure.Tests.Infrastructure.TestPaths.Packs, "world.pak")), Packs.Mount.Folder(folder.Root)]);
    }

    /// <summary>A ground for a small region, 600 units past its map on every side: its height, its cover (grass, or sand where <paramref name="sand"/> says so; none where <paramref name="none"/> does) and its own water by the region's units.</summary>
    public static WorldTerrain Ground(Func<double, double, double> height, Func<double, double, bool>? sand = null, Func<double, double, bool>? none = null, Func<double, double, double>? water = null)
    {
        const int Side = 1001;
        var (heights, grounds, wet) = (new float[Side * Side], new byte[Side * Side], new byte[water is null ? 0 : Side * Side]);
        for (var i = 0; i < heights.Length; i++)
        {
            double x = -600 + i % Side * 2, y = -600 + i / Side * 2;
            heights[i] = (float)height(x, y);
            grounds[i] = (byte)(none?.Invoke(x, y) == true ? 0 : sand?.Invoke(x, y) == true ? 2 : 1);
            if (water is not null)
                wet[i] = (byte)Math.Clamp(Math.Round(water(x, y) * 255), 0, 255);
        }
        return new() { X0 = -600, Y0 = -600, Step = 2, Columns = Side, Rows = Side, Heights = heights, Grounds = grounds, Kinds = [new("#7a9a52", "grass", "grass.0"), new("#d8c08a", "sand", "sand.0")], Water = wet };
    }
}
