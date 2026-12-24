using System.Globalization;
using Brutal.StbApi;
using Statventure.Game.Data.World;
using Statventure.Packs;

namespace Statventure.Tools.Packer;

/// <summary>Land for a region outside the coast (GM4 step B5; <see cref="LandGrowth"/>): the continent's picture grown, or a mod's own picture beside it.</summary>
static class LandGrow
{
    public static int ForGame(string packs, string description, string region, string seed)
    {
        var added = LandGrowth.Added(File.ReadAllBytes(description));
        if (added.Any(a => a.Region == region))
            throw new ArgumentException($"{description} has {region}'s land already (seed {added.First(a => a.Region == region).Seed}): put the picture and the description from before it back first");
        using var data = new VirtualFileSystem(GroundBake.GameMounts(packs));
        var tables = WorldTables.Load(data);
        var picture = tables.Continent!.Land + ".png";
        if (Path.GetFileName(description) != tables.Continent.Land + ".land.json")
            throw new ArgumentException($"the continent's land is {tables.Continent.Land}, not {Path.GetFileName(description)}");
        var number = Number(seed);
        var grown = LandGrowth.For(tables, region, number);
        Write(Path.GetDirectoryName(Path.GetFullPath(description))!, tables.Continent.Land, grown.Land, picture, [.. added, (region, number)]);
        Tell(grown);
        return 0;
    }

    public static int ForMod(string mod, string packs, string region, string seed, string folder)
    {
        using var data = new VirtualFileSystem([.. GroundBake.GameMounts(packs), Mount.Pack(mod)]);
        var number = Number(seed);
        var grown = LandGrowth.For(WorldTables.Load(data), region, number);
        Directory.CreateDirectory(folder);
        Write(folder, region, grown.Own(), region + ".png", [(region, number)]);
        Tell(grown);
        return 0;
    }

    static int Number(string seed) => int.TryParse(seed, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : throw new ArgumentException($"\"{seed}\" isn't a seed (a whole number from 0)");

    static void Write(string folder, string name, WorldLand land, string picture, IReadOnlyList<(string Region, int Seed)> added)
    {
        // The picture first: a description beside an old picture would say the region is in it.
        if (!Stb.WritePng(Path.Combine(folder, picture), land.Columns, land.Rows, 1, land.Cells))
            throw new IOException($"could not write {Path.Combine(folder, picture)}");
        File.WriteAllBytes(Path.Combine(folder, name + ".land.json"), LandGrowth.Describe(land, picture, added));
        Console.WriteLine($"{Path.Combine(folder, picture)}: {land.Columns} × {land.Rows} points");
    }

    static void Tell(LandGrowth.Grown grown)
    {
        foreach (var line in grown.LostShores)
            Console.WriteLine(line);
        if (grown.LostShores.Count == 0)
            Console.WriteLine("every shore there was is still one");
    }
}
