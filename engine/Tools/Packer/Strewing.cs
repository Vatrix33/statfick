using Statventure.Core;
using Statventure.Game.Data.World;
using Statventure.Packs;
using Statventure.Records;

namespace Statventure.Tools.Packer;

/// <summary>
/// Where the things of the map stand (GM4 step D4; Docs/Assets.md, "Where things stand"): out of the regions' rules and the baked ground in the game's packs. A mod
/// needs none of it: the game works the regions it changes out while it loads.
/// </summary>
static class Strewing
{
    /// <summary>All the regions' things into a pack of their own.</summary>
    public static int Strew(string packs, string pak)
    {
        using var data = new VirtualFileSystem(GroundBake.GameMounts(packs));
        var writer = new PackWriter();
        foreach (var (path, placed) in Placed(data))
            writer.AddRecord(path, placed);
        return GroundBake.Written(writer, pak);
    }

    /// <summary>Whether the packs' places are what the rules give now; the regions where they aren't.</summary>
    public static int Check(string packs)
    {
        using var data = new VirtualFileSystem(GroundBake.GameMounts(packs));
        var placed = Placed(data);
        var wrong = placed.Where(p => !Holds(data, p.Path, p.Placed)).Select(p => p.Path)
            .Concat(data.List(WorldNames.PlacedFolder).Except(placed.Select(p => p.Path)).Select(p => p + " (not a region)")).Select(p => p[(WorldNames.PlacedFolder.Length + 1)..]).ToArray();
        if (wrong.Length > 0)
        {
            Console.Error.WriteLine($"the things of {string.Join(", ", wrong)} don't stand where the rules put them now: run Tools/Scripts/make-scatter-pack.sh");
            return 1;
        }
        Console.WriteLine($"the things of all {placed.Count} regions stand where the rules put them");
        return 0;
    }

    static IReadOnlyList<(string Path, WorldPlaced Placed)> Placed(VirtualFileSystem data)
    {
        var tables = WorldTables.Load(data);
        var continent = new Continent(tables);
        var placer = new ThingPlacer(tables, continent, ContinentTiles.Load(data, continent, tables.Tiling!));
        return [.. continent.Regions.AsParallel().AsOrdered().Select(r => (WorldNames.PlacedPath(r.Id), placer.Place(r.Id)))];
    }

    static bool Holds(VirtualFileSystem data, string path, WorldPlaced placed) =>
        data.Exists(path) && RecordSerializer.ToBinary(typeof(WorldPlaced), data.Load<WorldPlaced>(path)).AsSpan().SequenceEqual(RecordSerializer.ToBinary(typeof(WorldPlaced), placed));
}
