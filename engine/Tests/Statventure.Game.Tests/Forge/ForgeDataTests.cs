using System.Text.Json;
using System.Text.Json.Nodes;
using Statventure.Core;
using Statventure.Game.Data.Forge;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The forge's tables as records (GM3 step 3; GM3-P26, GM3-P44, GM3-P45; Docs/Game/Arms.md, "How it works", step 3): the
/// converter's output from the <c>forge-tables</c> oracle results is exactly the committed JSON forms in
/// <c>Assets/Data/data/forge/</c> (written with <c>STATVENTURE_FORGE_DATA=write</c>); each committed record, written back
/// in its old table's form apart from the converter, is its old entry (the masterworks' effects since GM3 step 8,
/// GM3-P44); the kinds list in the old tables' orders; every record passes its checks against the game's data; and the game,
/// mounting its packs, has the tables from <c>data.pak</c>.
/// </summary>
public class ForgeDataTests
{
    /// <summary>Set to <c>write</c>: the converter's output is written into <c>Assets/Data/data/forge/</c> (the folder emptied first).</summary>
    public const string WriteVariable = "STATVENTURE_FORGE_DATA";

    static string DataFolder => Path.Combine(RaceOracle.Engine, "Assets", "Data");
    static string ForgeFolder => Path.Combine(DataFolder, "data", "forge");
    static string DataPak => Path.Combine(TestPaths.Packs, "data.pak");

    /// <summary>The committed records as the game reads them (Assets/Data mounted as its data), the tables in their orders.</summary>
    static ForgeTables Committed()
    {
        using var data = new VirtualFileSystem([Mount.Folder(DataFolder)]);
        var tables = ForgeTables.Load(data);
        // Read now, while the data is mounted.
        _ = (tables.Makers, tables.Materials, tables.Shapes, tables.ArmorParts, tables.Weapons, tables.Armors, tables.Stones, tables.Inks, tables.Runes,
            tables.Masterworks, tables.NaturalWeapons);
        return tables;
    }

    static void Same(JsonElement old, JsonNode? record, string what)
    {
        if (ForgeOldForms.Difference(old, record) is { } difference)
            Assert.Fail($"{what} isn't its old table entry: {difference}");
    }

    [Fact]
    public void TheCommittedForgeDataIsTheOldTablesConverted()
    {
        var forms = OldForgeTables.Forms();
        if (Environment.GetEnvironmentVariable(WriteVariable) == "write")
        {
            if (Directory.Exists(ForgeFolder))
                Directory.Delete(ForgeFolder, recursive: true);
            foreach (var (path, bytes) in forms)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(DataFolder, path))!);
                File.WriteAllBytes(Path.Combine(DataFolder, path), bytes);
            }
        }
        var committed = Directory.Exists(ForgeFolder)
            ? Directory.GetFiles(ForgeFolder, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(DataFolder, f).Replace('\\', '/')).Order(StringComparer.Ordinal).ToList()
            : [];
        Assert.Equal(forms.Keys.Order(StringComparer.Ordinal), committed);
        foreach (var (path, bytes) in forms)
            Assert.True(bytes.AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(DataFolder, path))),
                $"Assets/Data/{path} isn't the converter's output from the forge's tables: run the game's tests with {WriteVariable}=write, then Tools/Scripts/make-data-pack.sh");
    }

    /// <summary>The old tables' counts (Docs/Game/Arms.md, "What GM3 makes"): 220 entries in the eleven kinds.</summary>
    [Fact]
    public void TheKindsHaveTheOldTablesEntries()
    {
        var t = Committed();
        Assert.Equal((11, 50, 26, 9, 23, 12, 12, 12, 24, 37, 4),
            (t.Makers.Count, t.Materials.Count, t.Shapes.Count, t.ArmorParts.Count, t.Weapons.Count, t.Armors.Count, t.Stones.Count, t.Inks.Count, t.Runes.Count,
                t.Masterworks.Count, t.NaturalWeapons.Count));
        // The materials: 39 weapon materials, 48 armour materials, 12 handles; 50 ids.
        Assert.Equal((39, 48, 12), (t.WeaponMaterials.Count, t.ArmorMaterials.Count, t.HandleMaterials.Count));
        Assert.Equal(ForgeOracle.Ids("MATERIALS").Union(ForgeOracle.Ids("ARMOR_MATERIALS")).Union(ForgeOracle.Ids("CASTER_HANDLES")).Order(StringComparer.Ordinal),
            t.Materials.Keys);
    }

    /// <summary>Each maker is its entries of MAKERS, MATCHING_BONUS, ARMOR_MAKERS and CASTER_MAKERS; a maker in none of the last three has no side there.</summary>
    [Fact]
    public void EachMakerIsItsEntriesOfTheFourMakerTables()
    {
        var t = Committed();
        Assert.Equal(ForgeOracle.Ids("MAKERS"), t.Makers.Keys);
        var matching = ForgeOracle.Table("MATCHING_BONUS");
        var armor = ForgeOracle.Table("ARMOR_MAKERS");
        var caster = ForgeOracle.Table("CASTER_MAKERS");
        foreach (var (id, old) in ForgeOracle.Entries("MAKERS"))
        {
            var maker = t.Makers[id];
            Same(old, ForgeOldForms.Maker(maker), $"the maker {id}");
            if (matching.TryGetProperty(id, out var bonus))
                Same(bonus, ForgeOldForms.Bonus(maker.Matching!), $"the maker {id}'s matching bonus");
            else
                Assert.Null(maker.Matching);
            if (armor.TryGetProperty(id, out var oldArmor))
                Same(oldArmor, ForgeOldForms.MakerArmor(maker.Armor!), $"the maker {id}'s armour");
            else
                Assert.Null(maker.Armor);
            if (caster.TryGetProperty(id, out var oldCaster))
                Same(oldCaster, ForgeOldForms.MakerCaster(maker.Caster!), $"the maker {id}'s staffs and wands");
            else
                Assert.Null(maker.Caster);
        }
        Assert.Equal(7, t.Makers.Values.Count(m => m.Matching is not null));
        Assert.Equal(11, t.Makers.Values.Count(m => m.Armor is not null));
        Assert.Equal(8, t.Makers.Values.Count(m => m.Caster is not null));
    }

    /// <summary>
    /// Each material is its entry of each of the three tables it is in (the shared ids' code, name, rarity and naturalness
    /// the same in each, as the one record holds them: GM3-P26), and has no side for a table it isn't in.
    /// </summary>
    [Fact]
    public void EachMaterialIsItsEntryOfEachMaterialTable()
    {
        var t = Committed();
        foreach (var (table, form, side) in new (string, Func<string, ForgeMaterial, JsonObject>, Func<ForgeMaterial, object?>)[]
        {
            ("MATERIALS", ForgeOldForms.WeaponMaterial, m => m.Weapon),
            ("ARMOR_MATERIALS", ForgeOldForms.ArmorMaterial, m => m.Armor),
            ("CASTER_HANDLES", ForgeOldForms.HandleMaterial, m => m.Handle),
        })
        {
            var old = ForgeOracle.Table(table);
            foreach (var (id, material) in t.Materials)
            {
                if (old.TryGetProperty(id, out var entry))
                    Same(entry, form(id, material), $"the material {id} ({table})");
                else
                    Assert.True(side(material) is null, $"the material {id} has a side for {table}, which hasn't it");
            }
        }
        // Mythilium is in all three; Exium only a weapon material; silk only armour's.
        Assert.True(t.Materials["mythilium"] is { Weapon: not null, Armor: not null, Handle: not null, Natural: false });
        Assert.True(t.Materials["exium"] is { Weapon: not null, Armor: null, Handle: null, Natural: false });
        Assert.True(t.Materials["silk"] is { Weapon: null, Armor: not null, Handle: null, Code: "slk" });
    }

    [Fact]
    public void EachShapeAndArmourPartIsItsOldEntry()
    {
        var t = Committed();
        foreach (var (id, old) in ForgeOracle.Entries("SHAPES"))
            Same(old, ForgeOldForms.Shape(t.Shapes[id]), $"the shape {id}");
        foreach (var (id, old) in ForgeOracle.Entries("ARMOR_PARTS"))
            Same(old, ForgeOldForms.ArmorPart(t.ArmorParts[id]), $"the armour part {id}");
        Assert.Equal("handle", t.Shapes["staff-shaft"].AlsoRole);
    }

    /// <summary>Each weapon type is its entries of WEAPONS and CRIT.</summary>
    [Fact]
    public void EachWeaponTypeIsItsEntriesOfWeaponsAndCrit()
    {
        var t = Committed();
        var crit = ForgeOracle.Table("CRIT");
        Assert.Equal(ForgeOracle.Ids("WEAPONS").Order(StringComparer.Ordinal), crit.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
        foreach (var (id, old) in ForgeOracle.Entries("WEAPONS"))
        {
            Same(old, ForgeOldForms.Weapon(t.Weapons[id]), $"the weapon type {id}");
            Same(crit.GetProperty(id), ForgeOldForms.Crit(t.Weapons[id]), $"the weapon type {id}'s crit");
        }
        Assert.Equal(["staff-shaft", "reinforcement", null], t.Weapons["quarterstaff"].Shapes);
    }

    [Fact]
    public void EachArmourTypeIsItsOldEntry()
    {
        var t = Committed();
        foreach (var (id, old) in ForgeOracle.Entries("ARMORS"))
            Same(old, ForgeOldForms.Armor(t.Armors[id]), $"the armour type {id}");
    }

    [Fact]
    public void EachStoneAndInkIsItsOldEntry()
    {
        var t = Committed();
        foreach (var (id, old) in ForgeOracle.Entries("STONES"))
            Same(old, ForgeOldForms.Stone(id, t.Stones[id]), $"the stone {id}");
        foreach (var (id, old) in ForgeOracle.Entries("INKS"))
            Same(old, ForgeOldForms.Ink(id, t.Inks[id]), $"the ink {id}");
    }

    /// <summary>
    /// Each rune is its RUNES entry, and what the old <c>armorTotals</c> adds for it on a plain piece (measured by the oracle) is
    /// its <c>armorEffect</c> (ARMOR_RUNE_EFFECTS), or for an element rune 25 % resistance to its element (the constant
    /// ARMOR_RUNE_RESIST), or for a scaling rune the scaling stat its effect names: the record holds all the old armour side.
    /// </summary>
    [Fact]
    public void EachRuneIsItsOldEntryOnAWeaponAndOnArmour()
    {
        var t = Committed();
        var resist = ForgeOracle.Table("ARMOR_RUNE_RESIST").GetDouble();
        Assert.Equal(25, resist);
        foreach (var (id, old) in ForgeOracle.Entries("RUNES"))
        {
            var rune = t.Runes[id];
            Same(old, ForgeOldForms.Rune(rune), $"the rune {id}");
            var measured = ForgeOracle.Table("ARMOR_RUNE_EFFECTS").GetProperty(id);
            Same(measured.GetProperty("effect"), rune.ArmorEffect is null ? new JsonObject() : ForgeOldForms.Bonus(rune.ArmorEffect), $"the rune {id} on armour");
            Same(measured.GetProperty("resist"), rune.Group == "element" ? new JsonObject { [rune.Effect.Element!] = resist } : new JsonObject(), $"the rune {id}'s resistance on armour");
            Same(measured.GetProperty("scalingStat"), rune.Group == "scaling" ? JsonValue.Create(rune.Effect.SecondaryStat) : null, $"the rune {id}'s scaling on armour");
        }
        Assert.Equal(["heft", "precision", "vital-hit", "empower"], t.Runes.Where(r => r.Value.ArmorEffect is not null).Select(r => r.Key));
    }

    /// <summary>
    /// Each masterwork is its MASTERWORKS entry but for the <c>placeholderArt</c> and <c>color</c> the records leave out, its
    /// effects too (GM3 step 8, GM3-P44): each old effect with its members at their field's default left out, which a
    /// record can't tell from absent (<see cref="OldEffects.Comparable"/>).
    /// </summary>
    [Fact]
    public void EachMasterworkIsItsOldEntry()
    {
        var t = Committed();
        foreach (var (id, old) in ForgeOracle.Entries("MASTERWORKS"))
        {
            var kept = JsonNode.Parse(old.GetRawText())!.AsObject();
            foreach (var key in OldForgeTables.MasterworkKeysLeftOut)
                kept.Remove(key);
            kept["effects"] = new JsonArray([.. old.GetProperty("effects").EnumerateArray().Select(e => JsonNode.Parse(OldEffects.Comparable(e).GetRawText()))]);
            using var expected = JsonDocument.Parse(kept.ToJsonString());
            Same(expected.RootElement, ForgeOldForms.Masterwork(t.Masterworks[id]), $"the masterwork {id}");
        }
        Assert.Equal(5, t.Masterworks.Values.Count(m => m.Exotic));
        Assert.Equal(4, t.Masterworks["cherubim"].FixedSlots);
    }

    [Fact]
    public void EachNaturalWeaponIsItsOldEntry()
    {
        var t = Committed();
        foreach (var (id, old) in ForgeOracle.Entries("NATURAL_WEAPONS"))
            Same(old, ForgeOldForms.NaturalWeapon(t.NaturalWeapons[id]), $"the natural weapon {id}");
    }

    /// <summary>
    /// The kinds' orders (GM3-P45) are the old tables' and lists': the makers (MAKER_IDS, ARMOR_MAKERS' too), the casters'
    /// makers (CASTER_MAKERS), the three material tables, the shapes, the armour parts, the weapon types (WEAPON_IDS), the
    /// armour types (ARMOR_IDS), the stones, the inks, the runes (RUNE_IDS, a forged id's runes' order), the masterworks
    /// (MASTERWORK_IDS and EXOTIC_IDS) and the natural weapons.
    /// </summary>
    [Fact]
    public void TheTablesAreInTheOldOrders()
    {
        var t = Committed();
        Assert.Equal(ForgeOracle.List("MAKER_IDS"), t.Makers.Keys);
        Assert.Equal(ForgeOracle.Ids("ARMOR_MAKERS"), t.Makers.Where(m => m.Value.Armor is not null).Select(m => m.Key));
        Assert.Equal(ForgeOracle.Ids("CASTER_MAKERS"), t.CasterMakers);
        Assert.Equal(ForgeOracle.Ids("MATERIALS"), t.WeaponMaterials);
        Assert.Equal(ForgeOracle.Ids("ARMOR_MATERIALS"), t.ArmorMaterials);
        Assert.Equal(ForgeOracle.Ids("CASTER_HANDLES"), t.HandleMaterials);
        Assert.Equal(ForgeOracle.Ids("SHAPES"), t.Shapes.Keys);
        Assert.Equal(ForgeOracle.Ids("ARMOR_PARTS"), t.ArmorParts.Keys);
        Assert.Equal(ForgeOracle.List("WEAPON_IDS"), t.Weapons.Keys);
        Assert.Equal(ForgeOracle.List("REGULAR_IDS"), t.Weapons.Where(w => w.Value.Caster is null).Select(w => w.Key));
        Assert.Equal(ForgeOracle.List("CASTER_IDS"), t.Weapons.Where(w => w.Value.Caster is not null).Select(w => w.Key));
        Assert.Equal(ForgeOracle.List("ARMOR_IDS"), t.Armors.Keys);
        Assert.Equal(ForgeOracle.Ids("STONES"), t.Stones.Keys);
        Assert.Equal(ForgeOracle.Ids("INKS"), t.Inks.Keys);
        Assert.Equal(ForgeOracle.List("RUNE_IDS"), t.Runes.Keys);
        Assert.Equal(ForgeOracle.Ids("MASTERWORKS"), t.Masterworks.Keys);
        Assert.Equal(ForgeOracle.List("MASTERWORK_IDS"), t.Masterworks.Where(m => !m.Value.Exotic).Select(m => m.Key));
        Assert.Equal(ForgeOracle.List("EXOTIC_IDS"), t.Masterworks.Where(m => m.Value.Exotic).Select(m => m.Key));
        Assert.Equal(ForgeOracle.Ids("NATURAL_WEAPONS"), t.NaturalWeapons.Keys);
        // 10, 20, … in each table's order.
        Assert.Equal(Enumerable.Range(1, 24).Select(i => i * 10), t.Runes.Values.Select(r => r.Order));
        Assert.Equal(Enumerable.Range(1, 48).Select(i => i * 10), t.ArmorMaterials.Select(id => t.Materials[id].Armor!.Order));
    }

    /// <summary>Every forge record passes its checks against the game's data (Q10), the references resolved over it as the editor does.</summary>
    [Fact]
    public void EveryForgeRecordPassesItsChecksWithTheGamesData()
    {
        using var data = new VirtualFileSystem([Mount.Folder(DataFolder)]);
        var lookup = TestLooks.Lookup(data);
        var checkedCount = 0;
        foreach (var path in data.List(ForgeNames.Folder))
        {
            var record = data.Load(Statventure.Game.Mods.GameMods.GameKinds, path);
            Assert.Empty(RecordChecks.Check(record, data, lookup).Select(p => $"{path}: {p}"));
            checkedCount++;
        }
        Assert.Equal(220, checkedCount);
    }

    /// <summary>The game's packs mounted as the game mounts them (<c>packs/</c> beside it): the forge's tables are data.pak's, in their orders.</summary>
    [Fact]
    public void TheGameHasTheForgeTablesFromDataPak()
    {
        using var folder = new ScratchFolder();
        Directory.CreateDirectory(folder["game/packs"]);
        foreach (var pack in Directory.GetFiles(TestPaths.Packs, "*.pak"))
            File.Copy(pack, Path.Combine(folder["game/packs"], Path.GetFileName(pack)));
        using var data = new VirtualFileSystem(Application.DataMounts(new ApplicationOptions(), folder["game"], _ => null));
        Assert.Equal(folder["game/packs/data.pak"], data.Origin(ForgeNames.RunesFolder + "/heft"));
        var fromPack = ForgeTables.Load(data);
        var committed = Committed();
        Assert.Equal(ForgeOracle.List("RUNE_IDS"), fromPack.Runes.Keys);
        foreach (var (path, record) in OldForgeTables.Records)
            Assert.Equal(RecordSerializer.ToJson(record.GetType(), record), RecordSerializer.ToJson(record.GetType(), data.Load(record.GetType(), path)));
        Assert.Equal(committed.Masterworks.Keys, fromPack.Masterworks.Keys);
        Assert.Equal(committed.WeaponMaterials, fromPack.WeaponMaterials);
    }

    /// <summary>The forge-tables results are of the old game as it is (OldGameReferenceTests checks every module; this names the script to run).</summary>
    [Fact]
    public void TheResultsAreOfTheOldGameAsItIs()
    {
        foreach (var (path, then) in ForgeOracle.Sources)
            Assert.True(then == OldGameReference.Hash(path), $"old-game/{path} changed since the forge's tables were taken: run Tools/Scripts/make-old-game-references.sh forge-tables");
    }
}
