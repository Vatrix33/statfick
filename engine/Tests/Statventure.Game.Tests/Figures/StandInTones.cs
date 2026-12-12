using Statventure.Game.Data.Forge;
using Statventure.Packs;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// Stand-in tones for the forge's records (GM3-P68: step 18 gives the game's; the tests' own until then): a few materials'
/// and makers' as step 9's parts were drawn with (the manager's <c>forge.py</c>, <c>METALS</c>, <c>WOODS</c>, <c>THREADS</c>
/// and <c>STYLE</c>), written over the game's records in a test data folder.
/// </summary>
static class StandInTones
{
    static ForgeTone T(string lit, string shadow, string? shine = null) => new() { Lit = lit, Shadow = shadow, Shine = shine };

    static ForgeMaterialTones Metal(string lit, string shadow, string shine, (string, string) edge, (string Colour, double Strength, string Channel)? glow = null) => new()
    {
        Kind = "metal", Body = T(lit, shadow, shine), Edge = T(edge.Item1, edge.Item2),
        Glow = glow is { } g ? new() { Lit = g.Channel, Shadow = g.Channel, Glow = g.Colour, Strength = g.Strength } : null,
    };

    /// <summary>Materials' tones by id: iron, steel, the gold alloy, the Vulcan alloy (glowing), oak, and wool (step 9's hemp string's).</summary>
    public static readonly IReadOnlyDictionary<string, ForgeMaterialTones> Materials = new Dictionary<string, ForgeMaterialTones>
    {
        ["iron"] = Metal("#c3cad3", "#8690a6", "#eef3f8", ("#d9dfe6", "#9ea8bb")),
        ["steel"] = Metal("#d5dce5", "#96a2b9", "#ffffff", ("#eaeff4", "#b0bacd")),
        ["gold-manyullin-alloy"] = Metal("#f2cd6c", "#bb873c", "#fff5cc", ("#fbe29a", "#d2a04e")),
        ["vulcan-alloy"] = Metal("#e9824c", "#a8462c", "#ffe0b4", ("#ffae78", "#c8603a"), ("#ff8a3d", 1.0, "#ffe08a")),
        ["oakwood"] = new() { Kind = "wood", Body = T("#a8774a", "#6e4a30") },
        ["wool"] = new() { Kind = "thread", Body = T("#e6dcc0", "#b0a488") },
    };

    /// <summary>Makers' tones by id: Roundtable's, the Elven's and the Dwarven's.</summary>
    public static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, ForgeTone>> Makers = new Dictionary<string, IReadOnlyDictionary<string, ForgeTone>>
    {
        ["roundtable"] = new Dictionary<string, ForgeTone>
        {
            ["trim"] = T("#f0cb68", "#b8843a", "#fff4c6"), ["gem"] = T("#5d94f0", "#2c4f9e", "#eaf3ff") with { Glow = "#7fb0ff" }, ["wrap"] = T("#7d5338", "#4f3226"),
        },
        ["elven"] = new Dictionary<string, ForgeTone>
        {
            ["trim"] = T("#f3e08c", "#bfa652", "#fffbe0"), ["gem"] = T("#7fd894", "#3e9458", "#f0fff2") with { Glow = "#8fe8a0" }, ["wrap"] = T("#7a8c48", "#4c5a2c"),
            ["accent"] = T("#93d46c", "#4d8a42"), ["bloom"] = T("#fdfff2", "#cfe3b4"), ["rune"] = T("#e4ff9c", "#e4ff9c") with { Glow = "#74ff52" },
        },
        ["dwarven"] = new Dictionary<string, ForgeTone>
        {
            ["trim"] = T("#dc9a52", "#96602e", "#ffe4b4"), ["gem"] = T("#ea563c", "#98281c", "#ffe9e2") with { Glow = "#ff6a48" }, ["wrap"] = T("#6e4c36", "#402b1f"),
            ["dark"] = T("#3a2e2e", "#231a1c"), ["rune"] = T("#ffc08c", "#ffc08c") with { Glow = "#ff6a3a" },
        },
    };

    /// <summary>The game's records of these materials and makers with their stand-in tones, by their entry paths.</summary>
    public static IEnumerable<(string Path, object Record)> Records()
    {
        object Game(string path) => OldForgeTables.Records.Single(r => r.Path == path).Record;
        return
        [
            .. Materials.Select(m => ($"{ForgeNames.MaterialsFolder}/{m.Key}", (object)((ForgeMaterial)Game($"{ForgeNames.MaterialsFolder}/{m.Key}") with { Tones = m.Value }))),
            .. Makers.Select(m => ($"{ForgeNames.MakersFolder}/{m.Key}", (object)((ForgeMaker)Game($"{ForgeNames.MakersFolder}/{m.Key}") with { Tones = m.Value }))),
        ];
    }

    static readonly Lazy<ForgeTables> LazyTables = new(() =>
    {
        using var folder = new ScratchFolder();
        foreach (var (path, record) in OldForgeTables.Records.Concat(Records()))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(folder[path + ".json"])!);
            File.WriteAllBytes(folder[path + ".json"], RecordSerializer.ToJsonUtf8(record.GetType(), record));
        }
        using var data = new VirtualFileSystem([Mount.Folder(folder.Root)]);
        var tables = ForgeTables.Load(data);
        // Read now, while the data is mounted.
        _ = (tables.Makers, tables.Materials, tables.Shapes, tables.ArmorParts, tables.Weapons, tables.Armors, tables.Stones, tables.Inks, tables.Runes,
            tables.Masterworks, tables.NaturalWeapons);
        return tables;
    });

    /// <summary>The game's forge tables with these stand-in tones written over them (a test data folder).</summary>
    public static ForgeTables Tables => LazyTables.Value;
}
