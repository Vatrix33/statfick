using System.Text.Json;
using System.Text.Json.Nodes;
using Statventure.Core;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The item files and the recipes as records (GM3 step 8, Docs/Game/Arms.md, "How it works", step 8; GM6 step A2,
/// Docs/Game/Towns.md): the converter's output from the old <c>objects/artifacts.json</c>, <c>objects/key-items.json</c>,
/// <c>objects/consumables.json</c> and <c>alchemy-data.js</c> is exactly the committed JSON forms in <c>Assets/Data/data/items/</c>
/// and <c>data/alchemy/</c> (written with <c>STATVENTURE_ITEM_DATA=write</c>); each committed record, written back in its old
/// file's form apart from the converter, is its old entry (but for the keys the records leave out, an effect's members at
/// their field's default, <see cref="OldEffects.Comparable"/>, and GM6-12's three cures); the catalogue lists them in the
/// old files' orders; every record passes its checks; and the game, mounting its packs, has them from <c>data.pak</c>.
/// </summary>
public class ItemDataTests
{
    /// <summary>Set to <c>write</c>: the converter's output is written into <c>Assets/Data/data/items/</c> and <c>data/alchemy/</c> (the folders emptied first).</summary>
    public const string WriteVariable = "STATVENTURE_ITEM_DATA";

    static string DataFolder => Path.Combine(RaceOracle.Engine, "Assets", "Data");
    static IReadOnlyList<string> Folders => [Path.Combine(DataFolder, "data", "items"), Path.Combine(DataFolder, "data", "alchemy")];

    /// <summary>The committed records as the game reads them (Assets/Data mounted as its data), in their orders.</summary>
    internal static ItemCatalogue Committed()
    {
        using var data = new VirtualFileSystem([Mount.Folder(DataFolder)]);
        return ItemCatalogue.Load(data);
    }

    [Fact]
    public void TheCommittedItemsAreTheOldFilesConverted()
    {
        var forms = OldItemFiles.Forms();
        if (Environment.GetEnvironmentVariable(WriteVariable) == "write")
        {
            foreach (var folder in Folders.Where(Directory.Exists))
                Directory.Delete(folder, recursive: true);
            foreach (var (path, bytes) in forms)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(DataFolder, path))!);
                File.WriteAllBytes(Path.Combine(DataFolder, path), bytes);
            }
        }
        var committed = Folders.Where(Directory.Exists).SelectMany(folder => Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
            .Select(f => Path.GetRelativePath(DataFolder, f).Replace('\\', '/')).Order(StringComparer.Ordinal).ToList();
        Assert.Equal(forms.Keys.Order(StringComparer.Ordinal), committed);
        foreach (var (path, bytes) in forms)
            Assert.True(bytes.AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(DataFolder, path))),
                $"Assets/Data/{path} isn't the converter's output from the item files: run the game's tests with {WriteVariable}=write, then Tools/Scripts/make-data-pack.sh");
    }

    /// <summary>The old files' counts (Docs/Game/Arms.md, "What GM3 makes"; Docs/Game/Towns.md): 85 artifacts (5 masterworks), 5 key items, 71 consumables, 56 ingredients and 62 recipes.</summary>
    [Fact]
    public void TheKindsHaveTheOldFilesEntries()
    {
        var items = Committed();
        Assert.Equal(85, items.Artifacts.Count);
        Assert.Equal(5, items.Artifacts.Values.Count(a => a.Levelled));
        Assert.Equal(5, items.KeyItems.Count);
        Assert.Equal(56, items.Artifacts.Values.SelectMany(a => a.Effects).Select(e => e.Type).Distinct().Count());
        Assert.Equal((71, 56, 62), (items.Consumables.Count, items.Ingredients.Count, items.Recipes.Count));
        Assert.Equal([("camp", 1), ("poison", 12), ("potion", 50), ("trap", 8)],
            items.Consumables.Values.CountBy(c => c.Use).OrderBy(use => use.Key, StringComparer.Ordinal).Select(use => (use.Key, use.Value)));
    }

    /// <summary>Each artifact is its entry of artifacts.json, but its <c>look</c> and <c>placeholderArt</c>.</summary>
    [Fact]
    public void EachArtifactIsItsOldEntry()
    {
        var items = Committed();
        using var file = JsonDocument.Parse(File.ReadAllText(OldItemFiles.ArtifactsFile));
        var ids = new List<string>();
        foreach (var raw in file.RootElement.EnumerateArray())
        {
            var id = raw.GetProperty("id").GetString()!;
            ids.Add(id);
            var kept = JsonNode.Parse(OldGameReference.Reword(raw.GetRawText()))!.AsObject();
            foreach (var key in OldItemFiles.ArtifactKeysLeftOut)
                kept.Remove(key);
            kept["effects"] = new JsonArray([.. raw.GetProperty("effects").EnumerateArray().Select(e => JsonNode.Parse(OldEffects.Comparable(e).GetRawText()))]);
            using var expected = JsonDocument.Parse(kept.ToJsonString());
            if (ForgeOldForms.Difference(expected.RootElement, ItemOldForms.Artifact(id, items.Artifacts[id])) is { } difference)
                Assert.Fail($"the artifact {id} isn't its old entry: {difference}");
        }
        Assert.Equal(ids, items.Artifacts.Keys);
    }

    /// <summary>Each key item is its entry of key-items.json, but its <c>type</c> (always <c>key-item</c>) and <c>shopAvailable</c> (always false).</summary>
    [Fact]
    public void EachKeyItemIsItsOldEntry()
    {
        var items = Committed();
        using var file = JsonDocument.Parse(File.ReadAllText(OldItemFiles.KeyItemsFile));
        var ids = new List<string>();
        foreach (var raw in file.RootElement.EnumerateArray())
        {
            var id = raw.GetProperty("id").GetString()!;
            ids.Add(id);
            Assert.Equal("key-item", raw.GetProperty("type").GetString());
            Assert.Equal(JsonValueKind.False, raw.GetProperty("shopAvailable").ValueKind);
            var kept = JsonNode.Parse(raw.GetRawText())!.AsObject();
            foreach (var key in OldItemFiles.KeyItemKeysLeftOut)
                kept.Remove(key);
            using var expected = JsonDocument.Parse(kept.ToJsonString());
            if (ForgeOldForms.Difference(expected.RootElement, ItemOldForms.KeyItem(id, items.KeyItems[id])) is { } difference)
                Assert.Fail($"the key item {id} isn't its old entry: {difference}");
        }
        Assert.Equal(ids, items.KeyItems.Keys);
    }

    /// <summary>
    /// Each consumable is its entry of consumables.json, every field and every number of its effects, but the three cures' text
    /// and use outside a battle, which are GM6-12's (<see cref="TheThreeCuresWorkOnlyInABattleAndSaySo"/>), and the Action Points
    /// two of them take, which are GM5-193's (<see cref="WhatTakesActionPointsTakesTwoAndSaysSo"/>).
    /// </summary>
    [Fact]
    public void EachConsumableIsItsOldEntry()
    {
        var items = Committed();
        using var file = JsonDocument.Parse(File.ReadAllText(OldItemFiles.ConsumablesFile));
        var ids = new List<string>();
        foreach (var raw in file.RootElement.EnumerateArray())
        {
            var id = raw.GetProperty("id").GetString()!;
            ids.Add(id);
            var record = items.Consumables[id];
            if (OldItemFiles.Cures.TryGetValue(id, out var text))
                record = record with { Description = text, OutsideBattle = true };
            if (OldItemFiles.Losses.Contains(id))
                record = OldItemFiles.Taking(record, OldItemFiles.LostBefore);
            using var reworded = JsonDocument.Parse(OldGameReference.Reword(raw.GetRawText()));
            if (ForgeOldForms.Difference(OldEffects.ComparableApplied(reworded.RootElement), ItemOldForms.Consumable(id, record)) is { } difference)
                Assert.Fail($"the consumable {id} isn't its old entry: {difference}");
        }
        Assert.Equal(ids, items.Consumables.Keys);
    }

    /// <summary>GM6-12: Antidote, Clarity Draught and Purging Elixir can't be drunk outside a battle, and only their texts grew, by two words and a stop; the other potions that could be still can, Panacea among them.</summary>
    [Fact]
    public void TheThreeCuresWorkOnlyInABattleAndSaySo()
    {
        var items = Committed();
        Assert.Equal("Removes one negative effect (a poison first, if any). Only in battle.", items.Consumables["consumable-antidote"].Description);
        Assert.Equal("Removes up to two negative effects. Only in battle.", items.Consumables["consumable-clarity-draught"].Description);
        Assert.Equal("Removes every negative effect, and none can take hold. The protection lasts 1 turn. Only in battle.",
            items.Consumables["consumable-purging-elixir"].Description);
        using var file = JsonDocument.Parse(File.ReadAllText(OldItemFiles.ConsumablesFile));
        var old = file.RootElement.EnumerateArray().Where(c => c.TryGetProperty("outsideBattle", out _)).Select(c => c.GetProperty("id").GetString()!).ToList();
        Assert.Equal(14, old.Count);
        Assert.Equal(old.Except(OldItemFiles.Cures.Keys), items.Consumables.Where(c => c.Value.OutsideBattle).Select(c => c.Key));
        Assert.True(items.Consumables["consumable-panacea"].OutsideBattle);
        // The three only cure: whatever else heals or restores is used outside a battle as before.
        Assert.Equal(OldItemFiles.Cures.Keys, items.Consumables.Where(c => c.Value.Effects.Any(e => e.Effect is Cure) && c.Value.Effects.All(e => e.Effect is Cure or DebuffImmune)).Select(c => c.Key));
    }

    /// <summary>GM5-193: Tripwire and Paralytic Toxin take 2 Action Points where the old ones took 1, and say so; so does Gravity Well, as it always did, and nothing else takes any.</summary>
    [Fact]
    public void WhatTakesActionPointsTakesTwoAndSaysSo()
    {
        var items = Committed();
        static double? Taken(Effect effect) => effect switch { RootAp root => root.Amount, TrapTripwire wire => wire.Amount, TrapGravityWell well => well.Amount, _ => null };
        Assert.Equal([("consumable-tripwire", 2.0), ("consumable-gravity-well", 2.0), ("consumable-paralytic-toxin", 2.0)],
            items.Consumables.SelectMany(one => one.Value.Effects.Select(applied => (one.Key, Amount: Taken(applied.Effect)))).Where(one => one.Amount is not null).Select(one => (one.Key, one.Amount!.Value)));
        Assert.Equal("Triggers when an enemy uses a melee attack on you: it loses 2 AP on its next turn.", items.Consumables["consumable-tripwire"].Description);
        Assert.Equal("Thrown at an enemy: 35% chance to stun it for 1 turn, and it loses 2 AP on its next turn. Lasts 1 turn. Bosses are only half as likely to be stunned.",
            items.Consumables["consumable-paralytic-toxin"].Description);
        // Of it alone a boss doesn't take half of everything (GM5-194).
        Assert.All(items.Consumables.Where(one => one.Value.Use == ItemConsumable.Poison && one.Key != "consumable-paralytic-toxin"), one => Assert.EndsWith(" Bosses take it at half strength.", one.Value.Description));
        Assert.Equal(["consumable-paralytic-toxin"], items.Consumables.Where(one => one.Value.Use == ItemConsumable.Poison && !ItemRules.ConsumableUsage(one.Value).EndsWith(" · half strength on bosses")).Select(one => one.Key));
        Assert.Equal("Poison · thrown at an enemy · 1 AP in battle", ItemRules.ConsumableUsage(items.Consumables["consumable-paralytic-toxin"]));
        Assert.Equal("35% chance to stun, −2 AP next turn", string.Join(", ", items.Consumables["consumable-paralytic-toxin"].Effects.Select(applied => EffectWords.Of(applied.Effect))));
        Assert.DoesNotContain(items.Consumables.Values, one => one.Description.Contains("1 AP on"));
    }

    /// <summary>Each ingredient is its entry of alchemy-data.js as the old game loaded it, each recipe its three ingredients in the old order, two of them known from the start.</summary>
    [Fact]
    public void EachIngredientAndRecipeIsItsOldEntry()
    {
        var items = Committed();
        foreach (var raw in AlchemyOracle.Ingredients)
        {
            var id = raw.GetProperty("id").GetString()!;
            if (ForgeOldForms.Difference(raw, ItemOldForms.Ingredient(id, items.Ingredients[id])) is { } difference)
                Assert.Fail($"the ingredient {id} isn't its old entry: {difference}");
        }
        Assert.Equal(AlchemyOracle.Ingredients.Select(i => i.GetProperty("id").GetString()), items.Ingredients.Keys);
        foreach (var raw in AlchemyOracle.Recipes)
        {
            var (id, recipe) = (raw.GetProperty("id").GetString()!, items.Recipes[raw.GetProperty("id").GetString()!]);
            Assert.Equal(id, recipe.Product);
            Assert.Equal(raw.GetProperty("ingredients").EnumerateArray().Select(i => i.GetString()), recipe.Ingredients);
            var product = items.Consumables[recipe.Product];
            Assert.Equal((raw.GetProperty("name").GetString(), raw.GetProperty("rarity").GetString()), (product.Name, product.Rarity));
        }
        Assert.Equal(AlchemyOracle.Recipes.Select(r => r.GetProperty("id").GetString()), items.Recipes.Keys);
        Assert.Equal(["consumable-potion-of-lesser-health", "consumable-potion-of-lesser-mana"], items.Recipes.Where(r => r.Value.KnownFromStart).Select(r => r.Key));
        Assert.Equal(AlchemyOracle.StartingRecipes, items.Recipes.Where(r => r.Value.KnownFromStart).Select(r => r.Key));
    }

    /// <summary>10, 20, … in each file's order (the catalogue's order, by <c>order</c> then id).</summary>
    [Fact]
    public void TheItemsAreInTheOldOrders()
    {
        var items = Committed();
        Assert.Equal(Enumerable.Range(1, 85).Select(i => i * 10), items.Artifacts.Values.Select(a => a.Order));
        Assert.Equal(Enumerable.Range(1, 5).Select(i => i * 10), items.KeyItems.Values.Select(k => k.Order));
        Assert.Equal(OldItemFiles.FileArtifacts.Select(a => a.Id), items.Artifacts.Keys);
        Assert.Equal(OldItemFiles.FileKeyItems.Select(k => k.Id), items.KeyItems.Keys);
        Assert.Equal(Enumerable.Range(1, 71).Select(i => i * 10), items.Consumables.Values.Select(c => c.Order));
        Assert.Equal(Enumerable.Range(1, 56).Select(i => i * 10), items.Ingredients.Values.Select(i => i.Order));
        Assert.Equal(Enumerable.Range(1, 62).Select(i => i * 10), items.Recipes.Values.Select(r => r.Order));
    }

    /// <summary>Every item record passes its checks against the game's data, the references resolved over it as the editor does.</summary>
    [Fact]
    public void EveryItemRecordPassesItsChecksWithTheGamesData()
    {
        using var data = new VirtualFileSystem([Mount.Folder(DataFolder)]);
        var lookup = TestLooks.Lookup(data);
        var checkedCount = 0;
        foreach (var path in data.List(ItemNames.Folder).Concat(data.List(ItemNames.RecipesFolder)))
        {
            var record = data.Load(Statventure.Game.Mods.GameMods.GameKinds, path);
            Assert.Empty(RecordChecks.Check(record, data, lookup).Select(p => $"{path}: {p}"));
            checkedCount++;
        }
        Assert.Equal(90 + 71 + 56 + 62, checkedCount);
    }

    /// <summary>The game's packs mounted as the game mounts them (<c>packs/</c> beside it): the items are data.pak's, in their orders.</summary>
    [Fact]
    public void TheGameHasTheItemsFromDataPak()
    {
        using var folder = new ScratchFolder();
        Directory.CreateDirectory(folder["game/packs"]);
        foreach (var pack in Directory.GetFiles(TestPaths.Packs, "*.pak"))
            File.Copy(pack, Path.Combine(folder["game/packs"], Path.GetFileName(pack)));
        using var data = new VirtualFileSystem(Application.DataMounts(new ApplicationOptions(), folder["game"], _ => null));
        Assert.Equal(folder["game/packs/data.pak"], data.Origin(ItemNames.ArtifactPath("artifact-second-wind-artifact")!));
        var fromPack = ItemCatalogue.Load(data);
        foreach (var (path, record) in OldItemFiles.Records)
            Assert.Equal(RecordSerializer.ToJson(record.GetType(), record), RecordSerializer.ToJson(record.GetType(), data.Load(record.GetType(), path)));
        Assert.Equal(OldItemFiles.FileArtifacts.Select(a => a.Id), fromPack.Artifacts.Keys);
        Assert.Equal(OldItemFiles.FileKeyItems.Select(k => k.Id), fromPack.KeyItems.Keys);
        Assert.Equal(OldItemFiles.FileConsumables.Select(c => c.Id), fromPack.Consumables.Keys);
        Assert.Equal(OldItemFiles.FileIngredients.Select(i => i.Id), fromPack.Ingredients.Keys);
        Assert.Equal(OldItemFiles.FileRecipes.Select(r => r.Id), fromPack.Recipes.Keys);
    }
}
