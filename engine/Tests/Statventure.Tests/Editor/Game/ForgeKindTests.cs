using System.Text;
using Statventure.Editor.Entries;
using Statventure.Editor.Game;
using Statventure.Editor.Session;
using Statventure.Editor.Shell;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Tests.Editor.Form;
using Statventure.Tests.Storage;

namespace Statventure.Tests.Editor.Game;

/// <summary>
/// The forge's kinds from the game's data library (GM3 step 3; Docs/Game/Arms.md, "How it works", step 3), as the race's
/// are (RaceKindTests): the game's 220 forge entries in its data.pak are entries of their eleven kinds; a mod's material
/// opens in the generic form with its three sides, its checks at their fields, the code's against the game's materials;
/// New entry offers the eleven kinds in their folders.
/// </summary>
public class ForgeKindTests
{
    const string Bronze = "data/forge/materials/bronze";

    /// <summary>The eleven kinds: their record names, display names and folders.</summary>
    static readonly (string Name, string DisplayName, string Folder, int Entries)[] Kinds =
    [
        ("forge.maker", "Forge maker", "data/forge/makers", 11),
        ("forge.material", "Forge material", "data/forge/materials", 50),
        ("forge.shape", "Forge part shape", "data/forge/shapes", 26),
        ("forge.armor-part", "Forge armour part", "data/forge/armor-parts", 9),
        ("forge.weapon", "Forge weapon type", "data/forge/weapons", 23),
        ("forge.armor", "Forge armour type", "data/forge/armors", 12),
        ("forge.stone", "Forge stone", "data/forge/stones", 12),
        ("forge.ink", "Forge ink", "data/forge/inks", 12),
        ("forge.rune", "Forge rune", "data/forge/runes", 24),
        ("forge.masterwork", "Forge masterwork", "data/forge/masterworks", 37),
        ("forge.natural-weapon", "Forge natural weapon", "data/forge/natural-weapons", 4),
    ];

    static Type KindType(string name) =>
        GameLibraryLoader.Run.Kinds(GameLibrary.Read(GameTesting.BuiltLibrary)).Types.Find(name) ?? throw new InvalidOperationException("the game's data library has no " + name);

    /// <summary>The game's iron (its committed JSON form) as a mod's bronze, the library's type.</summary>
    static object BronzeMaterial()
    {
        var iron = File.ReadAllText(Path.Combine(EditorHarness.EngineFolder, "Assets", "Data", "data", "forge", "materials", "iron.json"));
        Assert.Contains("\"code\": \"iro\"", iron);
        return RecordSerializer.FromJson(KindType("forge.material"), Encoding.UTF8.GetBytes(iron.Replace("\"code\": \"iro\"", "\"code\": \"brz\"").Replace("\"Iron\"", "\"Bronze\"")));
    }

    static (string Game, string Player, string Mod) Scratch(StorageFolder folder)
    {
        var game = GameTesting.MakeGame(folder["game"]);
        var writer = new PackWriter();
        writer.AddRecord(Bronze, KindType("forge.material"), BronzeMaterial());
        var mod = folder["player/mods/bronze.pak"];
        Directory.CreateDirectory(Path.GetDirectoryName(mod)!);
        writer.Write(mod);
        return (game, folder["player"], mod);
    }

    [Fact]
    public void AMaterialOpensInTheFormWithItsSidesAndChecks()
    {
        using var folder = new StorageFolder();
        var (game, player, mod) = Scratch(folder);
        using var editor = new EditorHarness(GameLookup.Find(game, EditorView.Version).Game!, 1280, 900, 1);
        editor.Session.PlayerFolder = player;
        editor.Session.Open(mod);
        var entry = editor.Session.Entry(Bronze)!;
        Assert.Equal(("Forge material", null), (entry.KindName, entry.Reason));
        editor.Session.Select(entry);
        editor.Frame();
        string Label(string path) => editor.Row(path).ElementChildren.First().ElementChildren.First().TextContent;
        Assert.Equal(["Code", "Name", "Rarity", "Natural", "Weapon", "Armor", "Handle"],
            new[] { "$.code", "$.name", "$.rarity", "$.natural", "$.weapon", "$.armor", "$.handle" }.Select(Label));
        Assert.Equal("brz", editor.Row("$.code").Control("input").Value);
        Assert.Equal("3", editor.Row("$.weapon.bonus.finalPct").Control("input", "number").Value);
        Assert.Equal("3", editor.Row("$.armor.bonus.armorPct").Control("input", "number").Value);
        Assert.Equal("40", editor.Row("$.weapon.order").Control("input", "number").Value);
        Assert.Empty(editor.Row("$.code").Problems());
        // The code's checks at its field: its length (its own check, at once), then another material's code among the game's
        // (across entries, the data as edited: after the pause).
        editor.Enter(editor.Row("$.code").Control("input"), "br");
        Assert.Equal(["\"br\" isn't a material's code: 3 small letters a–z (the forged ids read it so)"], editor.Row("$.code").Problems());
        editor.Enter(editor.Row("$.code").Control("input"), "ste");
        Assert.Empty(editor.Row("$.code").Problems());
        editor.Session.Checks.Run();
        editor.Frame();
        Assert.Equal(["2 materials have the code \"ste\" (bronze, steel): the forged ids name a material by its code, so each needs its own"], editor.Row("$.code").Problems());
        // A code of its own again: no problem.
        editor.Enter(editor.Row("$.code").Control("input"), "brz");
        editor.Session.Checks.Run();
        editor.Frame();
        Assert.Empty(editor.Row("$.code").Problems());
        // A maker that isn't one, at its place in the weapon side's list.
        Assert.Equal("roundtable", editor.Row("$.weapon.makers[0]").Control("input").Value);
        editor.Enter(editor.Row("$.weapon.makers[0]").Control("input"), "nobody");
        editor.Session.Checks.Run();
        editor.Frame();
        Assert.Equal(["no forge maker \"nobody\" (data/forge/makers/nobody)"], editor.Row("$.weapon.makers[0]").Problems());
        // New entry offers the eleven kinds, each in its folder.
        foreach (var (name, display, kindFolder, _) in Kinds)
            Assert.Contains(editor.Session.NewKinds(), k => (k.Name, k.DisplayName, k.Folder) == (name, display, kindFolder));
    }

    /// <summary>The game's forge tables (its data.pak) are its entries, each of its kind, beside a mod's own material.</summary>
    [Fact]
    public void TheGamesForgeTablesAreItsEntries()
    {
        using var folder = new StorageFolder();
        var (game, player, mod) = Scratch(folder);
        using var session = new EditorSession(GameLookup.Find(game, EditorView.Version).Game!) { PlayerFolder = player };
        session.Open(mod);
        var forge = session.Entries.Where(e => e.Path.StartsWith("data/forge/", StringComparison.Ordinal)).ToList();
        Assert.Equal(220, forge.Count(e => e.Source == EntrySource.Game));
        Assert.Equal([Bronze], forge.Where(e => e.Source != EntrySource.Game).Select(e => e.Path));
        foreach (var (_, display, kindFolder, entries) in Kinds)
        {
            var inFolder = forge.Where(e => e.Path.StartsWith(kindFolder + "/", StringComparison.Ordinal) && e.Source == EntrySource.Game).ToList();
            Assert.Equal(entries, inFolder.Count);
            Assert.All(inFolder, e => Assert.Equal((display, null), (e.KindName, e.Reason)));
        }
        Assert.Contains(forge, e => e.Path == "data/forge/masterworks/cherubim" && e.KindName == "Forge masterwork");
    }
}
