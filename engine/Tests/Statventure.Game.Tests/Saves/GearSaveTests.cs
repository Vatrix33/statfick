using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Saves;
using Statventure.Packs;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// The gear in the save (GM3 step 12; GM3-P30, GM3-P31; Docs/Game/Arms.md, "The gear, the equip rules and the paper
/// doll"): a GM2 save opens with empty gear; on open a slot the race can't wear is emptied silently, the favourites kept
/// each once; the checks refuse what the game can't make (an id worn in more slots than the pack holds copies, an off hand
/// holding a two-handed weapon the primary hand doesn't), and unknown ids stay (Q11).
/// </summary>
public class GearSaveTests
{
    const string Plate = "armor-forged-full-plate-20-abvul-hmsca-hmiro-s0";
    const string Leather = "armor-forged-leather-armor-37-hfdws-abwol-hfbor-s0";
    const string Dagger = "weapon-forged-dagger-37-abdam-hmbir-dwbir-s0";
    const string Greatsword = "weapon-forged-greatsword-37-hfdam-hmdam-hmbir-s0";
    const string Shield = "armor-forged-kite-shield-37-hfbir-rtdws-dwbir-s0";
    const string Anklet = "artifact-hares-anklet-artifact";
    const string Unknown = "weapon-iron-sword-meele";

    static VirtualFileSystem Data() => new([Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data"))]);

    static SheetContext Races => SheetContext.Plain.WithRaces(SheetCases.ShippedRaces);

    static ActorSheet Wearing(string race, ActorEquipment equipment, params string[] items) =>
        new() { Race = race, Gear = new ActorGear { Items = items, Equipment = equipment } };

    [Fact]
    public void TheIdsHereAreTheKindsTheTestsNeed()
    {
        var rules = ItemRulesTests.Rules;
        Assert.Equal(("armor", "heavy"), (rules.Get(Plate)!.Category, rules.Get(Plate)!.Type));
        Assert.Equal(("armor", "light"), (rules.Get(Leather)!.Category, rules.Get(Leather)!.Type));
        Assert.Equal(("armor", "shield"), (rules.Get(Shield)!.Category, rules.Get(Shield)!.Type));
        Assert.Equal(1, rules.Get(Dagger)!.Handed);
        Assert.True(rules.Get(Greatsword)!.TwoHanded);
        Assert.Null(rules.Get(Unknown));
        Assert.Equal("Hobbit", SheetCases.ShippedRaces.Single(r => r.Id == "hobbit").Race.Name);
    }

    [Fact]
    public void AGm2SaveOpensWithEmptyGear()
    {
        // The GM2 fixtures (save.game 2 holding actor.sheet 1) read with no gear; the sheet's rules see empty gear.
        foreach (var name in new[] { "ser-alrik", "ser-alrik-new-hero", "ser-alrik-played" })
            foreach (var extension in new[] { ".json", ".rec" })
            {
                var save = (SaveGame)LibraryRecords.Load("save.game", name, extension);
                Assert.Null(save.Hero.Gear);
                Assert.Same(ActorGear.Empty, save.Hero.GearOrEmpty);
                Assert.Empty(RecordChecks.Check(save, null, null));
            }
        // actor.sheet 1's upgrade gives none.
        var v1 = new ActorSheet.V1 { Race = "elf", Level = 7 };
        Assert.Null(v1.Upgrade().Gear);
        Assert.Equal(("elf", 7), (v1.Upgrade().Race, v1.Upgrade().Level));
    }

    [Fact]
    public void ASlotTheRaceCantWearIsEmptiedOnOpen()
    {
        var rules = ItemRulesTests.Rules;
        var equipment = new ActorEquipment { PrimaryHand = Dagger, OffHand = Shield, Armor = Plate, Artifact1 = Anklet, Artifact2 = Unknown };
        string[] items = [Dagger, Shield, Plate, Anklet, Unknown];
        // A hobbit can't wear heavy armour: the armour slot emptied, the plate kept in the pack, the unknown id kept (Q11).
        var hobbit = new SaveGame { Name = "Pip", Hero = Wearing("hobbit", equipment, items) };
        var corrected = hobbit.Corrected(rules, Races);
        Assert.Equal(equipment with { Armor = null }, corrected.Hero.GearOrEmpty.Equipment);
        Assert.Equal(items, corrected.Hero.GearOrEmpty.Items);
        // A human keeps it all; light armour a hobbit keeps; a hero with no race keeps it all.
        Assert.Equal(equipment, new SaveGame { Hero = Wearing("human", equipment, items) }.Corrected(rules, Races).Hero.GearOrEmpty.Equipment);
        var light = equipment with { Armor = Leather };
        Assert.Equal(light, new SaveGame { Hero = Wearing("hobbit", light, [.. items, Leather]) }.Corrected(rules, Races).Hero.GearOrEmpty.Equipment);
        Assert.Equal(equipment, new SaveGame { Hero = Wearing(null!, equipment, items) with { Race = null } }.Corrected(rules, Races).Hero.GearOrEmpty.Equipment);
        // Without the rules (no data) only the numbers are corrected.
        Assert.Equal(equipment, hobbit.Corrected().Hero.GearOrEmpty.Equipment);
        // A save with no gear stays with none.
        Assert.Null(new SaveGame { Hero = new ActorSheet { Race = "hobbit" } }.Corrected(rules, Races).Hero.Gear);
    }

    [Fact]
    public void TheFavouritesAreKeptEachOnce()
    {
        var gear = new ActorGear { Items = [Anklet, Dagger], Favourites = [Anklet, "", Dagger, Anklet, Unknown, Dagger] };
        var corrected = new SaveGame { Hero = new ActorSheet { Gear = gear } }.Corrected();
        Assert.Equal([Anklet, Dagger, Unknown], corrected.Hero.GearOrEmpty.Favourites);
        Assert.Equal(gear.Items, corrected.Hero.GearOrEmpty.Items);
        var kept = new ActorGear { Favourites = [Dagger, Anklet] };
        Assert.Same(kept, kept.Corrected());
    }

    static IReadOnlyList<string> Problems(ActorGear gear, VirtualFileSystem? data) =>
        [.. RecordChecks.Check(new SaveGame { Name = "Pip", Hero = new ActorSheet { Gear = gear } }, data, null).Select(p => $"{p.Path}: {p.Message}")];

    [Fact]
    public void TheChecksRefuseWhatTheGameCantMake()
    {
        using var data = Data();
        foreach (var with in new[] { null, data })
        {
            // Every copy worn carried: nothing to say (a two-handed weapon in both hands is one copy; two of one artifact need two).
            Assert.Empty(Problems(new ActorGear { Items = [Greatsword, Anklet, Anklet, Unknown], Equipment = new() { PrimaryHand = Greatsword, OffHand = Greatsword, Artifact1 = Anklet, Artifact2 = Anklet, Armor = Unknown } }, with));
            Assert.Empty(Problems(new ActorGear { Items = [Dagger, Dagger], Equipment = new() { PrimaryHand = Dagger, OffHand = Dagger } }, with));
            // An artifact worn twice and carried once; an armour carried none; an unknown id worn and not carried.
            Assert.Equal(["$.hero.gear.equipment.artifact1: artifact-hares-anklet-artifact is worn in 2 slots but carried once"],
                Problems(new ActorGear { Items = [Anklet], Equipment = new() { Artifact1 = Anklet, Artifact2 = Anklet } }, with));
            Assert.Equal([$"$.hero.gear.equipment.armor: {Plate} is worn in 1 slot but not carried"],
                Problems(new ActorGear { Equipment = new() { Armor = Plate } }, with));
            Assert.Equal([$"$.hero.gear.equipment.offHand: {Unknown} is worn in 1 slot but not carried"],
                Problems(new ActorGear { Items = [Dagger], Equipment = new() { PrimaryHand = Dagger, OffHand = Unknown } }, with));
        }
        // A one-handed weapon in both hands carried once: two copies needed (the data knows it is one-handed; alone, the same
        // id in both hands is taken as a two-handed weapon's).
        var daggers = new ActorGear { Items = [Dagger], Equipment = new() { PrimaryHand = Dagger, OffHand = Dagger } };
        Assert.Equal([$"$.hero.gear.equipment.primaryHand: {Dagger} is worn in 2 slots but carried once"], Problems(daggers, data));
        Assert.Empty(Problems(daggers, null));
        // An off hand holding a two-handed weapon the primary hand doesn't: only the data knows it.
        var offHand = new ActorGear { Items = [Greatsword, Dagger], Equipment = new() { PrimaryHand = Dagger, OffHand = Greatsword } };
        Assert.Equal([$"$.hero.gear.equipment.offHand: the off hand holds the two-handed {Greatsword}, which the primary hand doesn't"], Problems(offHand, data));
        Assert.Empty(Problems(offHand, null));
        Assert.Equal([$"$.hero.gear.equipment.offHand: the off hand holds the two-handed {Greatsword}, which the primary hand doesn't"],
            Problems(offHand with { Equipment = new() { OffHand = Greatsword } }, data));
        Assert.Empty(Problems(offHand with { Equipment = new() { OffHand = Unknown }, Items = [Unknown] }, data));
    }
}
