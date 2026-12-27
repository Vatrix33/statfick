using Statventure.Game.Data.World;
using Statventure.Packs;

namespace Statventure.Game.Tests;

/// <summary>
/// The packer's command for where the map's things stand (GM4 step D4; Docs/Assets.md, "Where things stand"), run as <c>make-scatter-pack.sh</c> runs it, over a small world: <c>strew</c>
/// puts in what the library works out, the same file each time, and <c>strew --check</c> names what no longer holds.
/// </summary>
public class StrewingTests
{
    static readonly IReadOnlyDictionary<string, WorldModel> Models = new Dictionary<string, WorldModel> { ["stone"] = ThingWorld.Model(new() { Room = 1.5 }) };

    static WorldRegion Strewn(WorldRegion region, double density) => region with { Scatter = [new() { Feature = "stone", Density = new Dictionary<string, double> { ["grass"] = density } }] };

    /// <summary>The small world's records in <c>packs/world.pak</c>.</summary>
    static WorldTables Pack(ScratchFolder folder, double west)
    {
        if (Directory.Exists(folder["loose"]))
            Directory.Delete(folder["loose"], true);
        using var loose = new ScratchFolder();
        var tables = ThingWorld.With(Models, r => Strewn(r, west), r => Strewn(r, 0.01), loose);
        Directory.CreateDirectory(folder["loose"]);
        Directory.Move(loose["world"], folder["loose/world"]);
        File.Delete(folder["packs/world.pak"]);
        GroundPackerTests.Packed(folder, "loose", "packs/world.pak");
        return tables;
    }

    [Fact]
    public void TheStrewnPackIsTheLibrarysAndTheCheckNamesWhatIsNot()
    {
        using var folder = new ScratchFolder();
        Directory.CreateDirectory(folder["packs"]);
        var tables = Pack(folder, 0.02);
        var ground = new PackWriter();
        foreach (var (place, tile) in ThingWorld.Baked)
            ground.AddRecord(WorldNames.TilePath(place), tile);
        ground.Write(folder["packs/ground.pak"]);

        var (code, _, problems) = GroundPackerTests.Packer(folder, "strew", folder["packs"], folder["packs/scatter.pak"]);
        Assert.Equal((0, ""), (code, problems));
        var placer = ThingWorld.Placer(tables);
        using (var data = new VirtualFileSystem([Mount.Pack(folder["packs/scatter.pak"])]))
        {
            Assert.Equal([WorldNames.PlacedPath("east"), WorldNames.PlacedPath("west")], data.List().Order(StringComparer.Ordinal));
            foreach (var region in new[] { "east", "west" })
                Assert.True(ThingWorld.Bytes(data.Load<WorldPlaced>(WorldNames.PlacedPath(region))).AsSpan().SequenceEqual(ThingWorld.Bytes(placer.Place(region))), region);
        }
        Assert.Equal(0, GroundPackerTests.Packer(folder, "strew", folder["packs"], folder["again.pak"]).Code);
        Assert.True(File.ReadAllBytes(folder["again.pak"]).AsSpan().SequenceEqual(File.ReadAllBytes(folder["packs/scatter.pak"])));
        (code, var told, problems) = GroundPackerTests.Packer(folder, "strew", "--check", folder["packs"]);
        Assert.Equal((0, "", "the things of all 2 regions stand where the rules put them"), (code, problems, told.Trim()));

        // The west strewn otherwise; then the east's missing, and one of no region.
        Pack(folder, 0.03);
        (code, _, problems) = GroundPackerTests.Packer(folder, "strew", "--check", folder["packs"]);
        Assert.Equal((1, "the things of west don't stand where the rules put them now: run Tools/Scripts/make-scatter-pack.sh"), (code, problems));
        var writer = new PackWriter();
        writer.AddRecord(WorldNames.PlacedPath("west"), placer.Place("west"));
        writer.AddRecord(WorldNames.PlacedPath("north"), placer.Place("west"));
        File.Delete(folder["packs/scatter.pak"]);
        writer.Write(folder["packs/scatter.pak"]);
        (code, _, problems) = GroundPackerTests.Packer(folder, "strew", "--check", folder["packs"]);
        Assert.Equal((1, "the things of west, east, north (not a region) don't stand where the rules put them now: run Tools/Scripts/make-scatter-pack.sh"), (code, problems));
    }
}
