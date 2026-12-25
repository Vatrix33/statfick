using Statventure.Core;
using Statventure.Game.Data.World;
using Statventure.Packs;
using Statventure.Records;

namespace Statventure.Tools.Packer;

/// <summary>
/// The map's ground baked into tiles (GM4 step B5; Docs/Assets.md, "The map's tiles"): out of the game's packs, or a mod's over them, and the
/// regions' ground (<c>Assets/Ground</c>, a mod's folder of the same form before it).
/// </summary>
static class GroundBake
{
    /// <summary>All the game's tiles into a pack of their own.</summary>
    public static int Bake(string packs, string ground, string pak)
    {
        using var data = new VirtualFileSystem(GameMounts(packs));
        var writer = new PackWriter();
        foreach (var (path, tile) in Tiles(data, [ground], []))
            writer.AddRecord(path, tile);
        return Written(writer, pak);
    }

    /// <summary>Whether the packs' tiles are what the bake makes now; the names of those that aren't.</summary>
    public static int Check(string packs, string ground)
    {
        using var data = new VirtualFileSystem(GameMounts(packs));
        var tiles = Tiles(data, [ground], []);
        var wrong = tiles.Where(t => !Holds(data, t.Path, t.Tile)).Select(t => t.Path[(WorldNames.TilesFolder.Length + 1)..])
            .Concat(TilesOf(data).Select(p => WorldNames.TilePath(p)).Except(tiles.Select(t => t.Path)).Select(p => p + " (not one of them)")).ToArray();
        if (wrong.Length > 0)
        {
            Console.Error.WriteLine($"{wrong.Length} of {tiles.Count} tiles aren't what the bake makes now: {string.Join(", ", wrong.Take(20))}{(wrong.Length > 20 ? ", …" : "")}: run Tools/Scripts/make-ground-pack.sh");
            return 1;
        }
        Console.WriteLine($"all {tiles.Count} tiles are what the bake makes now");
        return 0;
    }

    /// <summary>A mod's own tiles into its pack: those that differ from the game's; the ones it had and no longer needs go.</summary>
    public static int BakeMod(string mod, string modGround, string packs, string ground)
    {
        var game = GameMounts(packs);
        var writer = new PackWriter();
        List<(string Path, WorldTile Tile)> own;
        using (var pack = PackFile.Open(mod))
        {
            // The mod without the tiles it has, over the game: what the game has there is what counts.
            writer.AddFrom(pack, e => !e.Path.StartsWith(WorldNames.TilesFolder + "/", StringComparison.Ordinal));
            using var before = new VirtualFileSystem(game);
            using var data = new VirtualFileSystem([.. game, Mount.Pack(mod)]);
            // (Where the game has a tile and the mod leaves no land, a tile of sea.)
            own = [.. Tiles(data, [modGround, ground], TilesOf(before)).Where(t => !Holds(before, t.Path, t.Tile))];
        }
        foreach (var (path, tile) in own)
            writer.AddRecord(path, tile);
        Console.WriteLine($"{own.Count} tiles are the mod's own{(own.Count > 0 ? ": " + string.Join(", ", own.Select(t => t.Path[(WorldNames.TilesFolder.Length + 1)..])) : "")}");
        return Written(writer, mod);
    }

    /// <summary>The game's packs in a folder as the game mounts them (<see cref="Application.GamePackFiles"/>).</summary>
    public static List<Mount> GameMounts(string folder)
    {
        var files = Application.GamePackFiles(Path.GetFullPath(folder));
        if (files.Count == 0)
            throw new ArgumentException($"no game packs in {Path.GetFullPath(folder)}");
        return [.. files.Select(Mount.Pack)];
    }

    static IReadOnlyList<(string Path, WorldTile Tile)> Tiles(VirtualFileSystem data, IReadOnlyList<string> folders, IEnumerable<TilePlace> besides)
    {
        var tables = WorldTables.Load(data);
        var bake = new ContinentBake(new(tables), tables.Tiling!, name => WorldTerrain.FromFolders(folders, name), besides: besides);
        var baked = bake.All();
        foreach (var line in ContinentBake.Tell(baked.SelectMany(b => b.Baked.Bare)))
            Console.WriteLine(line);
        return [.. baked.Select(b => (WorldNames.TilePath(b.Place), b.Baked.Tile))];
    }

    static IEnumerable<TilePlace> TilesOf(VirtualFileSystem data) =>
        data.List(WorldNames.TilesFolder).Select(p => TileNameRule.Instance.NameOf(WorldNames.TilesFolder, p)).OfType<string>().Select(n => TilePlace.Of(n)!.Value);

    static bool Holds(VirtualFileSystem data, string path, WorldTile tile) =>
        data.Exists(path) && RecordSerializer.ToBinary(typeof(WorldTile), data.Load<WorldTile>(path)).AsSpan().SequenceEqual(RecordSerializer.ToBinary(typeof(WorldTile), tile));

    internal static int Written(PackWriter writer, string pak)
    {
        var result = writer.Write(pak);
        Console.WriteLine($"{Path.GetFullPath(pak)}: {result.Entries} entries, {new FileInfo(pak).Length:N0} bytes, {result.Reused} kept from the old pack");
        return 0;
    }
}
