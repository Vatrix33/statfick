using System.Text.Json;
using Statventure.Core;
using Statventure.Game.Data.Magic;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The game's spells as data (GM7 step A3; SP4; Docs/Game/Magic.md, "How it works", step A3): the seven kept as they were are exactly the
/// converter's output from the old game's file (<c>Assets/Data/data/spells/</c>, written with <c>STATVENTURE_SPELL_DATA=write</c>), each
/// written back in the old form is its old record field by field, its text with the numbers filled in the old text; every spell passes its
/// checks against the game's data, and the game, mounting its packs, has them from <c>data.pak</c>.
/// </summary>
public class SpellDataTests
{
    /// <summary>Set to <c>write</c>: the converter's output is written into <c>Assets/Data/data/spells/</c>, over the seven; every other spell stays.</summary>
    public const string WriteVariable = "STATVENTURE_SPELL_DATA";

    static string DataFolder => Path.Combine(RaceOracle.Engine, "Assets", "Data");
    static string SpellFolder => Path.Combine(DataFolder, "data", "spells");

    /// <summary>The committed spells as the game reads them.</summary>
    internal static SpellCatalogue Committed()
    {
        using var data = BattleElementsRecordTests.Shipped();
        return SpellCatalogue.Load(data);
    }

    /// <summary>A spell's text with the record's own numbers, the power as the old texts have it: [X].</summary>
    internal static string Shown(Spell spell) => SpellPlaces.Fill(spell.Description, place => place == SpellPlaces.Power ? "[X]" : SpellPlaces.Of(spell, place) is { } found ? SpellPlaces.Shown(found.Value, found.Field) : $"{{{place}?}}");

    [Fact]
    public void TheSevenAreTheOldOnesConverted()
    {
        var forms = OldSpells.Forms();
        if (Environment.GetEnvironmentVariable(WriteVariable) == "write")
        {
            Directory.CreateDirectory(SpellFolder);
            foreach (var (path, bytes) in forms)
                File.WriteAllBytes(Path.Combine(DataFolder, path), bytes);
        }
        foreach (var (path, bytes) in forms)
            Assert.True(File.Exists(Path.Combine(DataFolder, path)) && bytes.AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(DataFolder, path))),
                $"Assets/Data/{path} isn't the converter's output from the old game's spells: run the game's tests with {WriteVariable}=write, then Tools/Scripts/make-data-pack.sh");
    }

    /// <summary>The seven field by field, apart from the converter; the one key the old record leaves out is the Action Points of Imp Retinue, 3 to the old game's reader.</summary>
    [Fact]
    public void EachOfTheSevenIsItsOldRecord()
    {
        var spells = Committed().Spells;
        Assert.Equal(7, OldSpells.Kept.Count);
        foreach (var id in OldSpells.Kept)
        {
            var record = OldSpells.OldForm(id, spells[id]);
            if (!OldSpells.All[id].TryGetProperty("actionPoints", out _))
            {
                Assert.Equal("summon-imp-retinue-dark-summon", id);
                Assert.Equal(3, record["actionPoints"]!.GetValue<int>());
                record.Remove("actionPoints");
            }
            if (ForgeOldForms.Difference(OldSpells.All[id], record) is { } difference)
                Assert.Fail($"{id} isn't its old record: {difference}");
        }
        // No tower teaches them and no catalogue shows them; six are a creature's own.
        Assert.All(OldSpells.Kept, id => Assert.True(spells[id] is { InShops: false, InCatalogue: false, PriceSilver: 0, Augments: [] }, id));
        Assert.Equal(["summon-imp-retinue-dark-summon"], OldSpells.Kept.Where(id => spells[id].Casters is null));
        Assert.Equal(["enemy"], OldSpells.Kept.Select(id => spells[id].Target).Where(target => target != Spell.Nobody));
        Assert.Equal(["summon", "damage", "damage", "damage", "support", "summon", "support"], OldSpells.Kept.Select(id => spells[id].Kind));
    }

    /// <summary>They come in the old file's order, each 10 for its place there, so that those made anew come between.</summary>
    [Fact]
    public void TheyComeInTheOldFilesOrder()
    {
        var spells = Committed().Spells;
        Assert.Equal(OldSpells.Kept, spells.Keys.Where(OldSpells.Kept.Contains));
        Assert.Equal([1300, 3830, 3840, 3850, 3860, 3870, 3880], OldSpells.Kept.Select(id => spells[id].Order));
        Assert.Equal(388, OldSpells.All.Count);
        Assert.Equal(spells.Values.Select(spell => spell.Order).Order(), spells.Values.Select(spell => spell.Order));
    }

    /// <summary>Every spell passes its checks against the game's data as the mod check asks them, and is in its id's words: name, element, kind.</summary>
    [Fact]
    public void EverySpellPassesItsChecksWithTheGamesData()
    {
        using var data = BattleElementsRecordTests.Shipped();
        var lookup = TestLooks.Lookup(data);
        var files = Directory.GetFiles(SpellFolder).Select(Path.GetFileNameWithoutExtension).ToList();
        Assert.Equal(files.Order(StringComparer.Ordinal), Committed().Spells.Keys.Order(StringComparer.Ordinal));
        foreach (var path in data.List(Spell.Folder))
            Assert.Empty(RecordChecks.Check(data.Load(Mods.GameMods.GameKinds, path), data, lookup).Select(problem => $"{path}: {problem}"));
    }

    /// <summary>The game's packs mounted as the game mounts them (<c>packs/</c> beside it): the spells are data.pak's.</summary>
    [Fact]
    public void TheGameHasTheSpellsFromDataPak()
    {
        using var folder = new ScratchFolder();
        Directory.CreateDirectory(folder["game/packs"]);
        foreach (var pack in Directory.GetFiles(TestPaths.Packs, "*.pak"))
            File.Copy(pack, Path.Combine(folder["game/packs"], Path.GetFileName(pack)));
        using var data = new VirtualFileSystem(Application.DataMounts(new ApplicationOptions(), folder["game"], _ => null));
        Assert.Equal(folder["game/packs/data.pak"], data.Origin(Spell.Folder + "/" + OldSpells.Kept[0]));
        var (packed, committed) = (SpellCatalogue.Load(data).Spells, Committed().Spells);
        Assert.Equal(committed.Keys, packed.Keys);
        Assert.All(committed, spell => Assert.Equal(RecordSerializer.ToJson(spell.Value), RecordSerializer.ToJson(packed[spell.Key])));
    }
}
