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
/// The items' kinds from the game's data library (GM3 step 8, Docs/Game/Arms.md, "How it works", step 8; GM6 step A2,
/// Docs/Game/Towns.md), as the forge's are (ForgeKindTests): the game's 85 artifacts, 5 key items, 71 consumables, 56
/// ingredients and 62 recipes in its data.pak are entries of their kinds, named by their ids; a mod's artifact opens in the
/// generic form, its rarity a select, its effects the union's, its checks at their fields; New entry offers the kinds in
/// their folders.
/// </summary>
public class ItemKindTests
{
    const string Charm = "data/items/artifacts/artifact-my-charm";

    static Type KindType(string name) =>
        GameLibraryLoader.Run.Kinds(GameLibrary.Read(GameTesting.BuiltLibrary)).Types.Find(name) ?? throw new InvalidOperationException("the game's data library has no " + name);

    /// <summary>The game's Brawler's Knuckle Ring (its committed JSON form) as a mod's charm, the library's type.</summary>
    static object MyCharm()
    {
        var ring = File.ReadAllText(Path.Combine(EditorHarness.EngineFolder, "Assets", "Data", "data", "items", "artifacts", "artifact-brawlers-knuckle-ring-artifact.json"));
        Assert.Contains("\"Brawler's Knuckle Ring\"", ring);
        return RecordSerializer.FromJson(KindType("item.artifact"), Encoding.UTF8.GetBytes(ring.Replace("\"Brawler's Knuckle Ring\"", "\"My Charm\"")));
    }

    static (string Game, string Player, string Mod) Scratch(StorageFolder folder)
    {
        var game = GameTesting.MakeGame(folder["game"]);
        var writer = new PackWriter();
        writer.AddRecord(Charm, KindType("item.artifact"), MyCharm());
        var mod = folder["player/mods/charm.pak"];
        Directory.CreateDirectory(Path.GetDirectoryName(mod)!);
        writer.Write(mod);
        return (game, folder["player"], mod);
    }

    [Fact]
    public void AnArtifactOpensInTheFormWithItsChecks()
    {
        using var folder = new StorageFolder();
        var (game, player, mod) = Scratch(folder);
        using var editor = new EditorHarness(GameLookup.Find(game, EditorView.Version).Game!, 1280, 900, 1);
        editor.Session.PlayerFolder = player;
        editor.Session.Open(mod);
        var entry = editor.Session.Entry(Charm)!;
        Assert.Equal(("Artifact", null, "artifact-my-charm"), (entry.KindName, entry.Reason, entry.Name));
        editor.Session.Select(entry);
        editor.Frame();
        string Label(string path) => editor.Row(path).ElementChildren.First().ElementChildren.First().TextContent;
        Assert.Equal(["Name", "Rarity", "Price silver", "Description", "Effects", "Order"],
            new[] { "$.name", "$.rarity", "$.priceSilver", "$.description", "$.effects", "$.order" }.Select(Label));
        Assert.Equal("My Charm", editor.Row("$.name").Control("input").Value);
        Assert.Equal("10", editor.Row("$.order").Control("input", "number").Value);
        // The rarity is a select of the seven, each by its word.
        var rarity = editor.Row("$.rarity").Control("select");
        Assert.Equal("uncommon", rarity.SelectedOption!.TextContent);
        Assert.Equal(7, rarity.ElementChildren.Count());
        // Its effect is the union's, shown by its kind's name.
        Assert.Equal("8", editor.Row("$.effects[0].amount").Control("input", "number").Value);
        Assert.Empty(editor.Row("$.name").Problems());
        // The loader's refusals as checks at their fields: no name; a price that isn't whole silver.
        editor.Enter(editor.Row("$.name").Control("input"), "  ");
        Assert.Equal(["the artifact has no name"], editor.Row("$.name").Problems());
        editor.Enter(editor.Row("$.priceSilver").Control("input", "number"), "2.5");
        Assert.Equal(["the price is a whole number of silver, 0 or more, not 2.5"], editor.Row("$.priceSilver").Problems());
        // New entry offers the kinds, each in its folder.
        Assert.Contains(editor.Session.NewKinds(), k => (k.Name, k.DisplayName, k.Folder) == ("item.artifact", "Artifact", "data/items/artifacts"));
        Assert.Contains(editor.Session.NewKinds(), k => (k.Name, k.DisplayName, k.Folder) == ("item.key-item", "Key item", "data/items/key-items"));
        Assert.Contains(editor.Session.NewKinds(), k => (k.Name, k.DisplayName, k.Folder) == ("item.consumable", "Consumable", "data/items/consumables"));
        Assert.Contains(editor.Session.NewKinds(), k => (k.Name, k.DisplayName, k.Folder) == ("item.ingredient", "Ingredient", "data/items/ingredients"));
        Assert.Contains(editor.Session.NewKinds(), k => (k.Name, k.DisplayName, k.Folder) == ("alchemy.recipe", "Recipe", "data/alchemy/recipes"));
        Assert.Contains(editor.Session.NewKinds(), k => (k.Name, k.DisplayName, k.Folder) == ("battle.status", "Status", "data/battle/statuses"));
        Assert.Contains(editor.Session.NewKinds(), k => (k.Name, k.DisplayName, k.Folder) == ("battle.reaction", "Reaction", "data/battle/reactions"));
        Assert.Contains(editor.Session.NewKinds(), k => (k.Name, k.DisplayName, k.Folder) == ("battle.stage-effect", "Stage effect", "data/battle/stage-effects"));
        Assert.Contains(editor.Session.NewKinds(), k => (k.Name, k.DisplayName, k.Folder) == ("battle.stage-drawing", "Stage drawing", "data/battle/stage-drawings"));
        Assert.Contains(editor.Session.NewKinds(), k => (k.Name, k.DisplayName, k.Folder) == ("spell", "Spell", "data/spells"));
    }

    /// <summary>The game's items (its data.pak) are its entries, each of its kind and named by its id, beside a mod's own artifact.</summary>
    [Fact]
    public void TheGamesItemsAreItsEntries()
    {
        using var folder = new StorageFolder();
        var (game, player, mod) = Scratch(folder);
        using var session = new EditorSession(GameLookup.Find(game, EditorView.Version).Game!) { PlayerFolder = player };
        session.Open(mod);
        var items = session.Entries.Where(e => e.Path.StartsWith("data/items/", StringComparison.Ordinal)).ToList();
        Assert.Equal([Charm], items.Where(e => e.Source != EntrySource.Game).Select(e => e.Path));
        var artifacts = items.Where(e => e.Path.StartsWith("data/items/artifacts/", StringComparison.Ordinal) && e.Source == EntrySource.Game).ToList();
        var keyItems = items.Where(e => e.Path.StartsWith("data/items/key-items/", StringComparison.Ordinal) && e.Source == EntrySource.Game).ToList();
        Assert.Equal((85, 5, 90 + 71 + 56), (artifacts.Count, keyItems.Count, items.Count(e => e.Source == EntrySource.Game)));
        void Kind(string folder, string kind, string start, int count)
        {
            var entries = session.Entries.Where(e => e.Path.StartsWith(folder + "/", StringComparison.Ordinal)).ToList();
            Assert.Equal(count, entries.Count);
            Assert.All(entries, e => Assert.Equal((kind, null, EntrySource.Game), (e.KindName, e.Reason, e.Source)));
            Assert.All(entries, e => Assert.StartsWith(start, e.Name, StringComparison.Ordinal));
        }
        Kind("data/items/consumables", "Consumable", "consumable-", 71);
        Kind("data/items/ingredients", "Ingredient", "ingredient-", 56);
        Kind("data/alchemy/recipes", "Recipe", "consumable-", 62);
        Assert.All(artifacts, e => Assert.Equal(("Artifact", null), (e.KindName, e.Reason)));
        Assert.All(keyItems, e => Assert.Equal(("Key item", null), (e.KindName, e.Reason)));
        Assert.All(artifacts, e => Assert.StartsWith("artifact-", e.Name, StringComparison.Ordinal));
        Assert.All(keyItems, e => Assert.StartsWith("key-item-", e.Name, StringComparison.Ordinal));
        Assert.Contains(artifacts, e => e.Name == "artifact-second-wind-artifact");
    }
}
