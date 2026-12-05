using System.Text.Json;
using System.Text.Json.Nodes;
using Statventure.Core;
using Statventure.Game.Data.Items;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The artifacts and key items as records (GM3 step 8; Docs/Game/Arms.md, "How it works", step 8): the converter's output
/// from the old <c>objects/artifacts.json</c> and <c>objects/key-items.json</c> is exactly the committed JSON forms in
/// <c>Assets/Data/data/items/</c> (written with <c>STATVENTURE_ITEM_DATA=write</c>); each committed record, written back in
/// its old file's form apart from the converter, is its old entry (but for the keys the records leave out, and an
/// effect's members at their field's default, <see cref="OldEffects.Comparable"/>); the catalogue lists them in the old
/// files' orders; every record passes its checks; and the game, mounting its packs, has them from <c>data.pak</c>.
/// </summary>
public class ItemDataTests
{
    /// <summary>Set to <c>write</c>: the converter's output is written into <c>Assets/Data/data/items/</c> (the folder emptied first).</summary>
    public const string WriteVariable = "STATVENTURE_ITEM_DATA";

    static string DataFolder => Path.Combine(RaceOracle.Engine, "Assets", "Data");
    static string ItemsFolder => Path.Combine(DataFolder, "data", "items");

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
            if (Directory.Exists(ItemsFolder))
                Directory.Delete(ItemsFolder, recursive: true);
            foreach (var (path, bytes) in forms)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(DataFolder, path))!);
                File.WriteAllBytes(Path.Combine(DataFolder, path), bytes);
            }
        }
        var committed = Directory.Exists(ItemsFolder)
            ? Directory.GetFiles(ItemsFolder, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(DataFolder, f).Replace('\\', '/')).Order(StringComparer.Ordinal).ToList()
            : [];
        Assert.Equal(forms.Keys.Order(StringComparer.Ordinal), committed);
        foreach (var (path, bytes) in forms)
            Assert.True(bytes.AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(DataFolder, path))),
                $"Assets/Data/{path} isn't the converter's output from the item files: run the game's tests with {WriteVariable}=write, then Tools/Scripts/make-data-pack.sh");
    }

    /// <summary>The old files' counts (Docs/Game/Arms.md, "What GM3 makes"): 85 artifacts (5 masterworks) and 5 key items.</summary>
    [Fact]
    public void TheKindsHaveTheOldFilesEntries()
    {
        var items = Committed();
        Assert.Equal(85, items.Artifacts.Count);
        Assert.Equal(5, items.Artifacts.Values.Count(a => a.Levelled));
        Assert.Equal(5, items.KeyItems.Count);
        Assert.Equal(56, items.Artifacts.Values.SelectMany(a => a.Effects).Select(e => e.Type).Distinct().Count());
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
            var kept = JsonNode.Parse(raw.GetRawText())!.AsObject();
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

    /// <summary>10, 20, … in each file's order (the catalogue's order, by <c>order</c> then id).</summary>
    [Fact]
    public void TheItemsAreInTheOldOrders()
    {
        var items = Committed();
        Assert.Equal(Enumerable.Range(1, 85).Select(i => i * 10), items.Artifacts.Values.Select(a => a.Order));
        Assert.Equal(Enumerable.Range(1, 5).Select(i => i * 10), items.KeyItems.Values.Select(k => k.Order));
        Assert.Equal(OldItemFiles.FileArtifacts.Select(a => a.Id), items.Artifacts.Keys);
        Assert.Equal(OldItemFiles.FileKeyItems.Select(k => k.Id), items.KeyItems.Keys);
    }

    /// <summary>Every item record passes its checks against the game's data, the references resolved over it as the editor does.</summary>
    [Fact]
    public void EveryItemRecordPassesItsChecksWithTheGamesData()
    {
        using var data = new VirtualFileSystem([Mount.Folder(DataFolder)]);
        var lookup = TestLooks.Lookup(data);
        var checkedCount = 0;
        foreach (var path in data.List(ItemNames.Folder))
        {
            var record = data.Load(Statventure.Game.Mods.GameMods.GameKinds, path);
            Assert.Empty(RecordChecks.Check(record, data, lookup).Select(p => $"{path}: {p}"));
            checkedCount++;
        }
        Assert.Equal(90, checkedCount);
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
    }
}
