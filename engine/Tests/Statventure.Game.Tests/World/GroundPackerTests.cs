using System.Diagnostics;
using System.Runtime.InteropServices;
using Brutal.StbApi;
using Statventure.Core;
using Statventure.Game.Data.World;
using Statventure.Packs;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// The packer's commands for the map's ground (GM4 step B5; Docs/Assets.md, "The map's tiles"), run as the scripts run them, over a small world: <c>bake</c>, <c>bake --check</c> and
/// <c>bake --mod</c>, <c>land</c> and <c>land --mod</c>. What they make is what the library makes, byte for byte.
/// </summary>
public class GroundPackerTests
{
    internal static (int Code, string Told, string Problems) Packer(ScratchFolder folder, params string[] arguments)
    {
        var configuration = Path.GetFileName(Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory))!);
        var packer = Path.Combine(RaceOracle.Engine, "Tools", "Packer", "bin", configuration, Path.GetFileName(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory)), "Packer.dll");
        Assert.True(File.Exists(packer), packer);
        var dotnet = Path.Combine(Path.GetFullPath(Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "..", "..", "..")), OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet");
        using var process = Process.Start(new ProcessStartInfo(dotnet, [packer, .. arguments]) { WorkingDirectory = folder.Root, RedirectStandardOutput = true, RedirectStandardError = true })!;
        var problems = process.StandardError.ReadToEndAsync();
        var told = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, told, problems.Result.Trim());
    }

    internal static string Packed(ScratchFolder folder, string from, string pak)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(folder[pak])!);
        var (code, _, problems) = Packer(folder, "pack", folder[from], folder[pak]);
        Assert.Equal((0, ""), (code, problems));
        return folder[pak];
    }

    static double Shelf(WorldPoint p) => 1000 - Math.Max(Math.Abs(p.X - 1120) - 200, Math.Abs(p.Y - 560));

    /// <summary>A small region's ground as files: so many metres high all over, grass, and none in a hole of 11 × 6 cells at 300, 200.</summary>
    static void WriteGround(ScratchFolder folder, string into, string region, int height, bool hole = false)
    {
        const int Side = 251;
        Directory.CreateDirectory(folder[into]);
        byte[] heights = [.. Enumerable.Repeat((byte)height, Side * Side)], grounds = new byte[Side * Side * 3];
        for (var i = 0; i < Side * Side; i++)
        {
            double x = -600 + i % Side * 8, y = -600 + i / Side * 8;
            if (!hole || x is < 296 or > 376 || y is < 200 or > 240)
                (grounds[i * 3], grounds[i * 3 + 1], grounds[i * 3 + 2]) = (0x7a, 0x9a, 0x52);
        }
        Assert.True(Stb.WritePng(folder[$"{into}/{region}.heights.png"], Side, Side, 1, heights) && Stb.WritePng(folder[$"{into}/{region}.ground.png"], Side, Side, 3, grounds));
        // (Eight bits read as sixteen: a grey is 257 steps.)
        File.WriteAllText(folder[$"{into}/{region}.ground.json"], $$"""{ "x0": -600, "y0": -600, "step": 8, "perMetre": 257, "lowest": 0, "heights": "{{region}}.heights.png", "ground": "{{region}}.ground.png", "grounds": [{ "colour": "#7a9a52", "cover": "grass", "tone": "grass.0" }] }""");
    }

    /// <summary>The two flat regions with their ground as files, packed as the game's: their folder, and the ground's.</summary>
    static (string Packs, string Ground) Game(ScratchFolder folder)
    {
        using (var loose = new ScratchFolder())
        {
            BakeWorld.Small(loose, Shelf);
            Directory.CreateDirectory(folder["loose"]);
            Directory.Move(loose["world"], folder["loose/world"]);
        }
        WriteGround(folder, "ground", "west", 100, hole: true);
        WriteGround(folder, "ground", "east", 60);
        Packed(folder, "loose", "packs/world.pak");
        return (folder["packs"], folder["ground"]);
    }

    static byte[] Bytes(WorldTile tile) => RecordSerializer.ToBinary(typeof(WorldTile), tile);

    static Dictionary<string, byte[]> TilesIn(string pak)
    {
        using var data = new VirtualFileSystem([Mount.Pack(pak)]);
        return data.List(WorldNames.TilesFolder).ToDictionary(p => p, p => Bytes(data.Load<WorldTile>(p)));
    }

    static ContinentBake BakeOf(IReadOnlyList<Mount> mounts, IReadOnlyList<string> grounds) => BakeWorld.Bake(BakeWorld.Load(mounts), name => WorldTerrain.FromFolders(grounds, name));

    /// <summary>
    /// The game's bake holds every tile the library makes and nothing else, tells the holes of the regions' pictures, and is the same file each time; the check passes, and once the ground is another it
    /// names the tiles that are no longer right, a missing one and a strange one among them.
    /// </summary>
    [Fact]
    public void TheBakeIsTheLibrarysAndTheCheckNamesWhatIsNot()
    {
        using var folder = new ScratchFolder();
        var (packs, ground) = Game(folder);
        var (code, told, problems) = Packer(folder, "bake", packs, ground, folder["packs/ground.pak"]);
        Assert.Equal((0, ""), (code, problems));
        Assert.Contains("west: ", told);
        Assert.Contains("places on land have no ground in the region's picture", told);
        Assert.DoesNotContain("east: ", told);
        var made = BakeOf([Mount.Pack(folder["packs/world.pak"])], [ground]).All();
        var tiles = TilesIn(folder["packs/ground.pak"]);
        Assert.Equal(made.Select(m => WorldNames.TilePath(m.Place)).Order(StringComparer.Ordinal), tiles.Keys.Order(StringComparer.Ordinal));
        Assert.All(made, m => Assert.True(Bytes(m.Baked.Tile).AsSpan().SequenceEqual(tiles[WorldNames.TilePath(m.Place)]), m.Place.Name));
        Assert.Equal(0, Packer(folder, "bake", packs, ground, folder["again.pak"]).Code);
        Assert.True(File.ReadAllBytes(folder["again.pak"]).AsSpan().SequenceEqual(File.ReadAllBytes(folder["packs/ground.pak"])));

        (code, told, problems) = Packer(folder, "bake", "--check", packs, ground);
        Assert.Equal((0, ""), (code, problems));
        Assert.Contains($"all {tiles.Count} tiles are what the bake makes now", told);

        // The east 1 m higher: every tile with some of its land is another; one is missing, and one has no business there.
        WriteGround(folder, "ground", "east", 61);
        var strange = new TilePlace(40, 40);
        var writer = new PackWriter();
        var gone = made[0].Place;
        foreach (var (place, baked) in made.Skip(1))
            writer.AddRecord(WorldNames.TilePath(place), baked.Tile);
        writer.AddRecord(WorldNames.TilePath(strange), made[1].Baked.Tile);
        File.Delete(folder["packs/ground.pak"]);
        writer.Write(folder["packs/ground.pak"]);
        var now = BakeOf([Mount.Pack(folder["packs/world.pak"])], [ground]);
        string[] wrong = [.. made.Where(m => m.Place == gone || !Bytes(now.Tile(m.Place).Tile).AsSpan().SequenceEqual(Bytes(m.Baked.Tile))).Select(m => m.Place.Name), $"world/tiles/{strange.Name} (not one of them)"];
        Assert.InRange(wrong.Length, 4, made.Count - 2);
        (code, _, problems) = Packer(folder, "bake", "--check", packs, ground);
        Assert.Equal((1, $"{wrong.Length} of {made.Count} tiles aren't what the bake makes now: {string.Join(", ", wrong.Take(20))}{(wrong.Length > 20 ? ", …" : "")}: run Tools/Scripts/make-ground-pack.sh"), (code, problems));
    }

    /// <summary>
    /// A mod's bake puts into its pack only the tiles that come out otherwise than the game's, and keeps the rest of it: a region on an isle of its own far away brings that isle's alone and changes none
    /// of the game's; ground of its own for a region of the game goes before the game's; what it no longer needs goes when it is baked again.
    /// </summary>
    [Fact]
    public void AModsBakeHoldsOnlyTheTilesThatDiffer()
    {
        using var folder = new ScratchFolder();
        var (packs, ground) = Game(folder);
        Assert.Equal(0, Packer(folder, "bake", packs, ground, folder["packs/ground.pak"]).Code);
        var game = TilesIn(folder["packs/ground.pak"]);
        const int Side = 60;
        void Write(string path, object record)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(folder[$"mod/{path}"])!);
            File.WriteAllBytes(folder[$"mod/{path}.json"], RecordSerializer.ToJsonUtf8(record.GetType(), record));
        }
        Write("world/land/isle", new WorldLand { X0 = 9000, Y0 = 0, Step = 16, Unit = 2, Columns = Side, Rows = Side, Cells = [.. Enumerable.Range(0, Side * Side).Select(i => (byte)Math.Clamp(127 + (300 - Math.Sqrt(Math.Pow(i % Side - 30, 2) + Math.Pow(i / Side - 30, 2)) * 16) / 2, 0, 254))] });
        Write(WorldNames.RegionPath("isle"), new WorldRegion { Name = "Isle", Order = 30, Origin = new(9200, 200), Width = 300, Height = 300, Start = new(150, 150), Land = "isle", Terrain = "isle", Zones = [new() { Id = "sands", Name = "Sands" }], Ground = new() { Tones = [new() { Name = "grass.0", Colour = "#7a9a52" }] } });
        WriteGround(folder, "mod-ground", "isle", 200);
        var mod = Packed(folder, "mod", "isle.pak");

        var (code, told, problems) = Packer(folder, "bake", "--mod", mod, folder["mod-ground"], packs, ground);
        Assert.Equal((0, ""), (code, problems));
        var own = TilesIn(mod);
        Assert.InRange(own.Count, 4, 12);
        Assert.Empty(own.Keys.Intersect(game.Keys));
        Assert.Contains($"{own.Count} tiles are the mod's own: ", told);
        var all = BakeOf([Mount.Pack(folder["packs/world.pak"]), Mount.Pack(mod)], [folder["mod-ground"], ground]).All().ToDictionary(b => WorldNames.TilePath(b.Place), b => Bytes(b.Baked.Tile));
        Assert.Equal(all.Keys.Order(StringComparer.Ordinal), own.Keys.Concat(game.Keys).Order(StringComparer.Ordinal));
        Assert.All(all, t => Assert.True(t.Value.AsSpan().SequenceEqual(own.GetValueOrDefault(t.Key) ?? game[t.Key]), t.Key));
        using (var pack = PackFile.Open(mod))
        {
            Assert.Equal(["world/land/isle", "world/regions/isle"], pack.Entries.Select(e => e.Path).Where(p => !own.ContainsKey(p)).Order(StringComparer.Ordinal));
            Assert.Empty(pack.Verify());
        }
        var once = File.ReadAllBytes(mod);

        // The game's west as the mod would have it: its tiles too, and none of the east's own.
        WriteGround(folder, "mod-ground", "west", 101);
        Assert.Equal(0, Packer(folder, "bake", "--mod", mod, folder["mod-ground"], packs, ground).Code);
        var more = TilesIn(mod);
        Assert.True(more.Count > own.Count && more.Count < own.Count + game.Count && own.Keys.All(more.ContainsKey));
        Assert.All(more.Where(t => !own.ContainsKey(t.Key)), t => Assert.False(t.Value.AsSpan().SequenceEqual(game[t.Key]), t.Key));
        // And without it again: the pack it was.
        foreach (var file in Directory.GetFiles(folder["mod-ground"], "west.*"))
            File.Delete(file);
        Assert.Equal(0, Packer(folder, "bake", "--mod", mod, folder["mod-ground"], packs, ground).Code);
        Assert.True(File.ReadAllBytes(mod).AsSpan().SequenceEqual(once));

        // A mod that sinks the land: tiles of sea where the game has ground, but for what the rules keep round the two starts (80 units).
        Directory.Delete(folder["mod"], recursive: true);
        using (var data = new VirtualFileSystem([Mount.Pack(folder["packs/world.pak"])]))
            Write("world/land/continent", data.Load<WorldLand>("world/land/continent") is var land ? new WorldLand { X0 = land.X0, Y0 = land.Y0, Step = land.Step, Unit = land.Unit, Columns = land.Columns, Rows = land.Rows, Cells = new byte[land.Cells.Length] } : land);
        var sunk = Packed(folder, "mod", "sunk.pak");
        (code, _, problems) = Packer(folder, "bake", "--mod", sunk, folder["mod-ground"], packs, ground);
        Assert.Equal((0, ""), (code, problems));
        using (var data = new VirtualFileSystem([Mount.Pack(folder["packs/world.pak"]), Mount.Pack(folder["packs/ground.pak"]), Mount.Pack(sunk)]))
            Assert.All(game.Keys, path =>
            {
                var (place, sea) = (TilePlace.Of(path[(WorldNames.TilesFolder.Length + 1)..])!.Value, data.Load<WorldTile>(path).Samples());
                for (var i = 0; i < 256 * 256; i++)
                    if (sea.IsLand(i % 256, i / 256))
                        Assert.True(place.PointOf(i % 256, i / 256) is var at && Math.Min(at.DistanceTo(new(560, 560)), at.DistanceTo(new(1680, 560))) < 84, $"{path}: land at {at.X}, {at.Y}");
            });
    }

    /// <summary>
    /// Land for a region in the sea is what the library grows, written over the picture and its description, which then names the region and the seed; the same region twice, another land's
    /// description, a seed that is no number and a region that isn't there are refused, and nothing is written. A mod's is a picture of its own.
    /// </summary>
    [Fact]
    public void TheLandCommandsWriteWhatTheLibraryGrows()
    {
        using var folder = new ScratchFolder();
        BakeWorld.Small(folder, p => Math.Min(p.X + 500, Math.Min(2600 - p.X, Math.Min(p.Y + 60, 2200 - p.Y))));
        var north = new WorldRegion { Name = "North", Order = 30, Origin = new(-300, -860), Width = 600, Height = 600, Start = new(300, 300), Zones = [new() { Id = "sands", Name = "Sands" }] };
        BakeWorld.Write(folder, WorldNames.RegionPath("north"), north);
        // (One in the middle of the land: there is nothing to grow for it.)
        BakeWorld.Write(folder, WorldNames.RegionPath("inland"), north with { Name = "Inland", Order = 40, Origin = new(900, 900), Width = 300, Height = 300 });
        var world = BakeWorld.Load([Mount.Folder(folder.Root)]);
        Directory.CreateDirectory(folder["loose"]);
        Directory.Move(folder["world"], folder["loose/world"]);
        Packed(folder, "loose", "packs/world.pak");
        var old = world.Land["continent"];
        Directory.CreateDirectory(folder["land"]);
        Assert.True(Stb.WritePng(folder["land/continent.png"], old.Columns, old.Rows, 1, old.Cells));
        var description = folder["land/continent.land.json"];
        File.WriteAllBytes(description, LandGrowth.Describe(old, "continent.png", []));
        WorldLand Read(string path) => WorldLand.FromDescription(File.ReadAllBytes(path), name => File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(path)!, name)));

        // What is refused leaves the files alone.
        var files = Directory.GetFiles(folder["land"]).Order(StringComparer.Ordinal).Select(File.ReadAllBytes).ToArray();
        File.Copy(description, folder["other.land.json"]);
        Assert.Equal((1, "the continent's land is continent, not other.land.json"), Refused("land", folder["packs"], folder["other.land.json"], "north", "3"));
        Assert.Equal((1, "\"-3\" isn't a seed (a whole number from 0)"), Refused("land", folder["packs"], description, "north", "-3"));
        Assert.Equal((1, "the region \"inland\" lies on land already: nothing would change"), Refused("land", folder["packs"], description, "inland", "3"));
        Assert.Equal(1, Refused("land", folder["packs"], description, "nowhere", "3").Code);
        Assert.Equal(files, Directory.GetFiles(folder["land"]).Order(StringComparer.Ordinal).Select(File.ReadAllBytes));
        (int Code, string Problems) Refused(params string[] arguments) => Packer(folder, arguments) is var (code, _, problems) ? (code, problems) : default;

        var grown = LandGrowth.For(world, "north", 3);
        var (code, told, problems) = Packer(folder, "land", folder["packs"], description, "north", "3");
        Assert.Equal((0, ""), (code, problems));
        Assert.Contains(grown.LostShores.Count > 0 ? grown.LostShores[0] : "every shore there was is still one", told);
        Assert.Equal((old.X0, old.Y0, old.Columns, old.Rows), Read(description) is var now ? (now.X0, now.Y0, now.Columns, now.Rows) : default);
        Assert.True(Read(description).Cells.AsSpan().SequenceEqual(grown.Land.Cells) && !grown.Land.Cells.AsSpan().SequenceEqual(old.Cells));
        Assert.Equal([("north", 3)], LandGrowth.Added(File.ReadAllBytes(description)));
        (code, problems) = Refused("land", folder["packs"], description, "north", "4");
        Assert.Equal(1, code);
        Assert.Contains("has north's land already (seed 3)", problems);

        // The same region as a mod's, over a game without it.
        File.Delete(folder["loose/world/regions/north.json"]);
        Packed(folder, "loose", "game/world.pak");
        BakeWorld.Write(folder, "mod/" + WorldNames.RegionPath("north"), north);
        var mod = Packed(folder, "mod", "north.pak");
        (code, _, problems) = Packer(folder, "land", "--mod", mod, folder["game"], "north", "3", folder["mod-land"]);
        Assert.Equal((0, ""), (code, problems));
        var own = grown.Own();
        var written = Read(folder["mod-land/north.land.json"]);
        Assert.Equal((own.X0, own.Y0, own.Step, own.Unit, own.Columns, own.Rows), (written.X0, written.Y0, written.Step, written.Unit, written.Columns, written.Rows));
        Assert.True(written.Cells.AsSpan().SequenceEqual(own.Cells));
        Assert.Equal(["north.land.json", "north.png"], Directory.GetFiles(folder["mod-land"]).Select(Path.GetFileName).Order(StringComparer.Ordinal));
    }
}
