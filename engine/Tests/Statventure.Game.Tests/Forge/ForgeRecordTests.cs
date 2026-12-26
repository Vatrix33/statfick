using System.Reflection;
using Statventure.Game.Data.Forge;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The forge's records' checks (Q10, "only what the ids need", GM3 step 3; Docs/Game/Arms.md, "How it works", step 3): a
/// maker's code two small letters, a material's, a stone's, an ink's and a rune's three, none the same as another of its
/// kind's; names an id can hold; references that exist; the parts and scalings a type's pieces are made with; a masterwork's
/// shapes in its type's places (the role rule, corrected 2026-12-04); at most four fixed slots; no limits on the numbers. Each against a copy of the game's forge data in a scratch folder, mounted as
/// the game's data with the references' lookup over it, as the editor and the mod check give them. And the kinds' order
/// rule (GM3-P45) and their layout fixtures.
/// </summary>
public class ForgeRecordTests
{
    /// <summary>The game's forge records copied into a scratch folder, mounted as the data; an entry written there replaces or adds one.</summary>
    sealed class TestForge : IDisposable
    {
        readonly ScratchFolder _folder = new();
        VirtualFileSystem? _data;

        public TestForge()
        {
            foreach (var (path, record) in OldForgeTables.Records)
                Write(path, record);
        }

        public void Write(string path, object record)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_folder[path + ".json"])!);
            File.WriteAllBytes(_folder[path + ".json"], RecordSerializer.ToJsonUtf8(record.GetType(), record));
            _data?.Dispose();
            _data = null;
        }

        public void Delete(string path)
        {
            File.Delete(_folder[path + ".json"]);
            _data?.Dispose();
            _data = null;
        }

        public VirtualFileSystem Data => _data ??= new VirtualFileSystem([Mount.Folder(_folder.Root)]);

        /// <summary>Every problem of <paramref name="record"/> with the data and the references resolved over it.</summary>
        public IReadOnlyList<string> Problems(object record) => [.. RecordChecks.Check(record, Data, TestLooks.Lookup(Data)).Select(p => p.ToString())];

        public void Dispose()
        {
            _data?.Dispose();
            _folder.Dispose();
        }
    }

    static T Game<T>(string folder, string id) where T : class =>
        (T)OldForgeTables.Records.Single(r => r.Path == folder + "/" + id).Record;

    static ForgeMaker Maker(string id) => Game<ForgeMaker>(ForgeNames.MakersFolder, id);
    static ForgeMaterial Material(string id) => Game<ForgeMaterial>(ForgeNames.MaterialsFolder, id);
    static ForgeMasterwork Masterwork(string id) => Game<ForgeMasterwork>(ForgeNames.MasterworksFolder, id);

    [Theory]
    [InlineData("r")]
    [InlineData("rtx")]
    [InlineData("Rt")]
    [InlineData("r1")]
    [InlineData("r-")]
    [InlineData("")]
    public void AMakersCodeIsTwoSmallLetters(string code)
    {
        using var forge = new TestForge();
        Assert.Equal([$"\"{code}\" isn't a maker's code: 2 small letters a–z (the forged ids read it so) (at $.code)"], forge.Problems(Maker("elven") with { Code = code }));
        // Checked alone, the same.
        Assert.Equal([$"\"{code}\" isn't a maker's code: 2 small letters a–z (the forged ids read it so) (at $.code)"],
            RecordChecks.Check(Maker("elven") with { Code = code }).Select(p => p.ToString()));
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("abcd")]
    [InlineData("Abc")]
    [InlineData("ab1")]
    public void AMaterialsStonesInksAndRunesCodeIsThreeSmallLetters(string code)
    {
        using var forge = new TestForge();
        Assert.Equal([$"\"{code}\" isn't a material's code: 3 small letters a–z (the forged ids read it so) (at $.code)"], forge.Problems(Material("iron") with { Code = code }));
        Assert.Equal([$"\"{code}\" isn't a stone's code: 3 small letters a–z (the forged ids read it so) (at $.code)"],
            forge.Problems(Game<ForgeStone>(ForgeNames.StonesFolder, "ruby") with { Code = code }));
        Assert.Equal([$"\"{code}\" isn't an ink's code: 3 small letters a–z (the forged ids read it so) (at $.code)"],
            forge.Problems(Game<ForgeInk>(ForgeNames.InksFolder, "red-ink") with { Code = code }));
        Assert.Equal([$"\"{code}\" isn't a rune's code: 3 small letters a–z (the forged ids read it so) (at $.code)"],
            forge.Problems(Game<ForgeRune>(ForgeNames.RunesFolder, "heft") with { Code = code }));
    }

    /// <summary>A second entry of a kind with a code another has: both are refused, each naming the two (the forged ids name an entry by its code).</summary>
    [Fact]
    public void NoTwoOfAKindHaveOneCode()
    {
        using var forge = new TestForge();
        var mirror = Maker("elven") with { Name = "Mirror" };
        forge.Write(ForgeNames.MakersFolder + "/mirror", mirror);
        const string makers = "2 makers have the code \"el\" (elven, mirror): the forged ids name a maker by its code, so each needs its own (at $.code)";
        Assert.Equal([makers], forge.Problems(mirror));
        Assert.Equal([makers], forge.Problems(Maker("elven")));
        Assert.Empty(forge.Problems(Maker("dwarven")));
        foreach (var (folder, id, copy, kind) in new (string, string, object, string)[]
        {
            (ForgeNames.MaterialsFolder, "iron", Material("iron"), "material"),
            (ForgeNames.StonesFolder, "ruby", Game<ForgeStone>(ForgeNames.StonesFolder, "ruby"), "stone"),
            (ForgeNames.InksFolder, "red-ink", Game<ForgeInk>(ForgeNames.InksFolder, "red-ink"), "ink"),
            (ForgeNames.RunesFolder, "heft", Game<ForgeRune>(ForgeNames.RunesFolder, "heft"), "rune"),
        })
        {
            forge.Write(folder + "/twin", copy);
            var code = (string)copy.GetType().GetProperty("Code")!.GetValue(copy)!;
            Assert.Equal([$"2 {kind}s have the code \"{code}\" ({id}, twin): the forged ids name a {kind} by its code, so each needs its own (at $.code)"], forge.Problems(copy));
            forge.Delete(folder + "/twin");
            Assert.Empty(forge.Problems(copy));
        }
        // A code that isn't one is reported for that alone, though another entry has it too.
        forge.Write(ForgeNames.MakersFolder + "/mirror", mirror with { Code = "x" });
        forge.Write(ForgeNames.MakersFolder + "/elven", Maker("elven") with { Code = "x" });
        Assert.Equal(["\"x\" isn't a maker's code: 2 small letters a–z (the forged ids read it so) (at $.code)"], forge.Problems(Maker("elven") with { Code = "x" }));
    }

    /// <summary>Only within a kind: the game's own rune of Cinder and stone Cinnabar share "cin", and that's no clash (a forged id reads each in its place).</summary>
    [Fact]
    public void ACodeIsOnlyItsKindsOwn()
    {
        using var forge = new TestForge();
        Assert.Equal("cin", Game<ForgeRune>(ForgeNames.RunesFolder, "cinder").Code);
        Assert.Equal("cin", Game<ForgeStone>(ForgeNames.StonesFolder, "cinnabar").Code);
        Assert.Empty(forge.Problems(Game<ForgeRune>(ForgeNames.RunesFolder, "cinder")));
        Assert.Empty(forge.Problems(Game<ForgeStone>(ForgeNames.StonesFolder, "cinnabar")));
        // A material with a stone's code, an ink with a rune's: none.
        Assert.Empty(forge.Problems(Material("iron") with { Code = "rub" }));
        Assert.Empty(forge.Problems(Game<ForgeInk>(ForgeNames.InksFolder, "red-ink") with { Code = "hef" }));
    }

    /// <summary>References that exist (the records' marks, resolved over the data as the editor does): makers, shapes, armour parts, runes, weapon types.</summary>
    [Fact]
    public void ReferencesNameEntriesThatExist()
    {
        using var forge = new TestForge();
        Assert.Equal(["no forge maker \"nobody\" (data/forge/makers/nobody) (at $.weapon.makers[1])"],
            forge.Problems(Material("iron") with { Weapon = Material("iron").Weapon! with { Makers = ["roundtable", "nobody"] } }));
        Assert.Equal(["no forge maker \"nobody\" (data/forge/makers/nobody) (at $.handle.makers[0])"],
            forge.Problems(Material("oakwood") with { Handle = Material("oakwood").Handle! with { Makers = ["nobody"] } }));
        Assert.Equal(["no forge maker \"nobody\" (data/forge/makers/nobody) (at $.makers[0])"],
            forge.Problems(Game<ForgeStone>(ForgeNames.StonesFolder, "ruby") with { Makers = ["nobody"] }));
        var longsword = Game<ForgeWeapon>(ForgeNames.WeaponsFolder, "longsword");
        Assert.Equal(["no forge part shape \"no-blade\" (data/forge/shapes/no-blade) (at $.shapes[0])"],
            forge.Problems(longsword with { Shapes = ["no-blade", "crossguard", "short-handle"] }));
        Assert.Equal(["no forge maker \"nobody\" (data/forge/makers/nobody) (at $.onlyMaker)"], forge.Problems(longsword with { OnlyMaker = "nobody" }));
        Assert.Equal(["no forge armour part \"skin\" (data/forge/armor-parts/skin) (at $.parts[2])"],
            forge.Problems(Game<ForgeArmor>(ForgeNames.ArmorsFolder, "robe") with { Parts = ["weave", "lining", "skin"] }));
        Assert.Equal(["no forge maker \"nobody\" (data/forge/makers/nobody) (at $.mainMaker)", "no forge rune \"nothing\" (data/forge/runes/nothing) (at $.fixedRunes[0])"],
            forge.Problems(Masterwork("tidepiercer") with { MainMaker = "nobody", FixedRunes = ["nothing"] }));
        Assert.Equal(["no forge weapon type \"glaive\" (data/forge/weapons/glaive) (at $.attacksAs.type)"],
            forge.Problems(Masterwork("plasma-blade") with { AttacksAs = Masterwork("plasma-blade").AttacksAs! with { Type = "glaive" } }));
        // A name no weapon type can have.
        Assert.Equal(["\"club-of-ages\" can't name a forge weapon type in data/forge/weapons (at $.attacksAs.type)"],
            forge.Problems(Masterwork("plasma-blade") with { AttacksAs = Masterwork("plasma-blade").AttacksAs! with { Type = "club-of-ages" } }));
        // A masterwork's type: a weapon type or an armour type.
        Assert.Equal(["no forge weapon type or armour type \"glaive\" (data/forge/weapons/glaive, data/forge/armors/glaive) (at $.type)"],
            forge.Problems(Masterwork("keening") with { Type = "glaive" }));
        // A reference to an entry of another kind isn't one.
        forge.Write(ForgeNames.MakersFolder + "/iron", Material("iron"));
        Assert.Equal(["data/forge/makers/iron isn't a forge maker: it holds a forge.material record (at $.makers[0])"],
            forge.Problems(Game<ForgeStone>(ForgeNames.StonesFolder, "ruby") with { Makers = ["iron"] }));
    }

    /// <summary>The game's 37 masterworks pass the shapes rule: Stunted Sword's short blade, Bloody Mary's crossguard and long handle, Quasar Jet's pommel and Tidepiercer's crossguard among them (the role in each place, not the type's own shape).</summary>
    [Fact]
    public void TheGamesMasterworksFillTheirTypesPlaces()
    {
        using var forge = new TestForge();
        var masterworks = OldForgeTables.Masterworks();
        Assert.Equal(37, masterworks.Count);
        foreach (var (id, masterwork) in masterworks)
            Assert.Empty(forge.Problems(masterwork).Select(p => $"{id}: {p}"));
        Assert.Equal("short-blade", Masterwork("stunted-sword").Shapes[0]);
        Assert.Equal("long-blade", Game<ForgeWeapon>(ForgeNames.WeaponsFolder, "longsword").Shapes[0]);
    }

    /// <summary>Each way a masterwork's shapes miss its type's places is refused at its place.</summary>
    [Fact]
    public void AMasterworksShapesFillTheRolesOfItsTypesParts()
    {
        using var forge = new TestForge();
        var keening = Masterwork("keening");
        // A shape of another role in a place.
        Assert.Equal(["\"pommel\" is a guard, and a longsword's part 1 is a head (\"long-blade\") (at $.shapes[0])"],
            forge.Problems(keening with { Shapes = ["pommel", "crossguard", "short-handle"] }));
        Assert.Equal(["\"long-handle\" is a handle, and a longsword's part 2 is a guard (\"crossguard\") (at $.shapes[1])"],
            forge.Problems(keening with { Shapes = ["long-blade", "long-handle", "short-handle"] }));
        // A shape of the role, though not the type's own: fine (Stunted Sword's short blade).
        Assert.Empty(forge.Problems(keening with { Shapes = ["thin-blade", "pommel", "long-handle"] }));
        // A shape that isn't one.
        Assert.Equal(["no forge part shape \"no-blade\" (data/forge/shapes/no-blade) (at $.shapes[0])"],
            forge.Problems(keening with { Shapes = ["no-blade", "crossguard", "short-handle"] }));
        // None where the type has a part; one where it has none (the quarterstaff's third).
        Assert.Equal(["a longsword's part 3 is a handle: the masterwork needs a shape there (at $.shapes[2])"],
            forge.Problems(keening with { Shapes = ["long-blade", "crossguard", null] }));
        var peace = Masterwork("peace-and-balance");
        Assert.Equal(["a quarterstaff has no part 3: the masterwork's shape there must be left out (at $.shapes[2])"],
            forge.Problems(peace with { Shapes = ["staff-shaft", "reinforcement", "short-handle"] }));
        // Three places, no more, no fewer.
        Assert.Equal(["a masterwork of a longsword has three places for its parts (its id names three), not 2 (at $.shapes)"],
            forge.Problems(keening with { Shapes = ["long-blade", "crossguard"] }));
        Assert.Equal(["a masterwork of a longsword has three places for its parts (its id names three), not 4 (at $.shapes)"],
            forge.Problems(keening with { Shapes = ["long-blade", "crossguard", "short-handle", "pommel"] }));
        // A staff's or wand's masterwork has none.
        Assert.Equal(["a wand's masterwork has no shapes: its parts are the wand's gem, handle and inscription (at $.shapes)"],
            forge.Problems(Masterwork("lament") with { Shapes = ["gem"] }));
        // An armour masterwork's are its type's part roles, each in its place.
        var rootbark = Masterwork("rootbark");
        Assert.Equal(["a scale armor's part 1 is its shell: the masterwork's part there is the same, not \"plates\" (at $.shapes[0])"],
            forge.Problems(rootbark with { Shapes = ["plates", "lining", "fittings"] }));
        Assert.Equal(["a scale armor's part 3 is its fittings: the masterwork's part there is the same, not none (at $.shapes[2])"],
            forge.Problems(rootbark with { Shapes = ["shell", "lining", null] }));
        Assert.Equal(["a masterwork of a scale-armor has three places for its parts (its id names three), not 0 (at $.shapes)"],
            forge.Problems(rootbark with { Shapes = [] }));
        // Checked alone (no data): nothing to check them against.
        Assert.Empty(RecordChecks.Check(keening with { Shapes = ["pommel"] }));
    }

    /// <summary>A weapon of parts needs its main part's shape and a secondary scaling, an armour type three parts; without them no piece of the type can be made.</summary>
    [Fact]
    public void ATypeHasWhatItsPiecesAreMadeWith()
    {
        const string shape = "a weapon needs the shape of its main part, the first (only a staff or wand has a jewel or gem instead) (at $.shapes)";
        const string scaling = "a weapon needs a secondary scaling (only a staff or wand has none) (at $.secondary)";
        static string[] Problems(object record) => [.. RecordChecks.Check(record).Select(p => p.ToString())];
        var longsword = Game<ForgeWeapon>(ForgeNames.WeaponsFolder, "longsword");
        Assert.Equal([shape], Problems(longsword with { Shapes = [] }));
        Assert.Equal([shape], Problems(longsword with { Shapes = [null, "crossguard", "short-handle"] }));
        Assert.Equal([scaling], Problems(longsword with { Secondary = null }));
        Assert.Equal([shape, scaling], Problems(new ForgeWeapon { Name = "Nothing yet" }));
        // Its other parts may be left out (the quarterstaff's third); a staff or wand needs neither.
        Assert.Empty(Problems(longsword with { Shapes = ["long-blade"] }));
        Assert.Empty(Problems(longsword with { Caster = "gem", Shapes = [], Secondary = null }));

        var robe = Game<ForgeArmor>(ForgeNames.ArmorsFolder, "robe");
        Assert.Equal(["a piece of armour has three parts (its id names three), not 2 (at $.parts)"], Problems(robe with { Parts = ["weave", "lining"] }));
        Assert.Equal(["a piece of armour has three parts (its id names three), not 4 (at $.parts)"], Problems(robe with { Parts = ["weave", "lining", "trim", "trim"] }));
        foreach (var (path, record) in OldForgeTables.Records.Where(r => r.Record is ForgeWeapon or ForgeArmor))
            Assert.Empty(Problems(record).Select(p => $"{path}: {p}"));
    }

    /// <summary>What a staff's or wand's masterwork attacks as: a weapon of parts, by two scalings.</summary>
    [Fact]
    public void AMasterworkAttacksAsAWeaponWithTwoScalings()
    {
        using var forge = new TestForge();
        var plasma = Masterwork("plasma-blade");
        IReadOnlyList<string> Problems(Func<ForgeAttacksAs, ForgeAttacksAs> change) => forge.Problems(plasma with { AttacksAs = change(plasma.AttacksAs!) });
        Assert.Empty(Problems(attacks => attacks));
        foreach (var scaling in new string[][] { [], ["mind"], ["mind", "luck", "mind"] })
            Assert.Equal([$"it scales with two attributes, the primary and the secondary, not {scaling.Length} (at $.attacksAs.scaling)"], Problems(attacks => attacks with { Scaling = scaling }));
        foreach (var type in new[] { "staff", "wand" })
            Assert.Equal([$"a {type} has no secondary scaling to attack with: name a weapon of parts (at $.attacksAs.type)"], Problems(attacks => attacks with { Type = type }));
        // Checked alone (no data), only the scalings are known.
        Assert.Empty(RecordChecks.Check(plasma.AttacksAs! with { Type = "staff" }));
    }

    /// <summary>
    /// A weapon type's and a masterwork's name is part of the forged ids, which read one word of small letters and such words joined by
    /// "-"; the tables pass over an entry named otherwise, and the editor doesn't make one. An armour type may have any name.
    /// </summary>
    [Fact]
    public void ATypesAndAMasterworksNameIsOneAnIdCanHold()
    {
        static bool Named(NameRule rule, string folder, string name)
        {
            Assert.Equal(rule.PathOf(folder, name), rule.NameOf(folder, folder + "/" + name) is { } read ? folder + "/" + read : null);
            return rule.PathOf(folder, name) is not null;
        }
        foreach (var (name, weapon, masterwork) in new[]
        {
            ("warscythe", true, true), ("war-scythe", false, true), ("bloody-mary-of-old", false, true), ("scythe2", false, false), ("blade-2", false, false),
            ("war_scythe", false, false), ("war-", false, false), ("-war", false, false), ("war--scythe", false, false), ("sense", true, true), ("s\u00e9ance", false, false),
        })
        {
            Assert.Equal((name, weapon), (name, Named(ForgeWeaponNameRule.Instance, ForgeNames.WeaponsFolder, name)));
            Assert.Equal((name, masterwork), (name, Named(ForgeMasterworkNameRule.Instance, ForgeNames.MasterworksFolder, name)));
        }
        Assert.Null(ForgeMasterworkNameRule.Instance.PathOf(ForgeNames.MasterworksFolder, "blades/keening"));
        // The kinds' own rules, which the editor names an entry by.
        Assert.Equal((typeof(ForgeWeaponNameRule), typeof(ForgeMasterworkNameRule)),
            (typeof(ForgeWeapon).GetCustomAttribute<KindAttribute>()!.Rule, typeof(ForgeMasterwork).GetCustomAttribute<KindAttribute>()!.Rule));

        using var forge = new TestForge();
        forge.Write(ForgeNames.WeaponsFolder + "/war-scythe", Game<ForgeWeapon>(ForgeNames.WeaponsFolder, "longsword"));
        forge.Write(ForgeNames.WeaponsFolder + "/warscythe", Game<ForgeWeapon>(ForgeNames.WeaponsFolder, "longsword"));
        forge.Write(ForgeNames.MasterworksFolder + "/blade-2", Masterwork("keening"));
        forge.Write(ForgeNames.MasterworksFolder + "/blade-two", Masterwork("keening"));
        forge.Write(ForgeNames.ArmorsFolder + "/long-cape-2", Game<ForgeArmor>(ForgeNames.ArmorsFolder, "robe"));
        foreach (var tables in new[] { ForgeTables.Load(forge.Data), ForgeTables.Read(forge.Data) })
        {
            Assert.Equal(["warscythe"], tables.Weapons.Keys.Where(id => id.Contains("scythe")));
            Assert.Equal(["blade-two"], tables.Masterworks.Keys.Where(id => id.StartsWith("blade-", StringComparison.Ordinal)));
            Assert.Contains("long-cape-2", tables.Armors.Keys);
        }
        // The game's own all hold to it.
        Assert.Equal(OldForgeTables.Records.Count(r => r.Record is ForgeWeapon) + 1, ForgeTables.Load(forge.Data).Weapons.Count);
        Assert.Equal(OldForgeTables.Masterworks().Count + 1, ForgeTables.Load(forge.Data).Masterworks.Count);
        // An armour's name in its ids: the pattern is made of the types' own.
        var rules = new ForgeRules(ForgeTables.Load(forge.Data));
        Assert.Equal("long-cape-2", rules.Decode("armor-forged-long-cape-2-20-olsth-olraw-bblin-s0")!.Type);
    }

    /// <summary>At most four fixed slots, and none below 0 (a masterwork's id says s0 to s4).</summary>
    [Theory]
    [InlineData(5, true)]
    [InlineData(-1, true)]
    [InlineData(4, false)]
    [InlineData(0, false)]
    public void AMasterworkHasAtMostFourFixedSlots(int slots, bool refused)
    {
        var cherubim = Masterwork("cherubim") with { FixedSlots = slots };
        string[] expected = refused ? [$"a masterwork has 0 to 4 rune slots, not {slots} (its id says s0 to s4) (at $.fixedSlots)"] : [];
        Assert.Equal(expected, RecordChecks.Check(cherubim).Select(p => p.ToString()));
    }

    /// <summary>A resistance is to one of the twelve elements, in a bonus and a masterwork's own; the words' choices are the marks'.</summary>
    [Fact]
    public void TheWordsAreAmongTheirChoices()
    {
        var bonus = new ForgeBonus { Resist = new Dictionary<string, double> { ["fire"] = 5, ["steam"] = 5 } };
        Assert.Equal(["\"steam\" isn't one of the elements: basic, fire, water, earth, wind, lightning, ice, holy, dark, nature, death, blood (at $.resist[\"steam\"])"],
            RecordChecks.Check(bonus).Select(p => p.ToString()));
        Assert.Equal(["\"steam\" isn't one of the elements: basic, fire, water, earth, wind, lightning, ice, holy, dark, nature, death, blood (at $.resist[\"steam\"])"],
            RecordChecks.Check(Masterwork("rootbark") with { Resist = new Dictionary<string, double> { ["steam"] = 15 } }).Select(p => p.ToString()));
        Assert.Equal(["\"mithril\" isn't one of the choices: common, uncommon, rare, epic, legendary, masterwork, exotic (at $.rarity)"],
            RecordChecks.Check(Material("iron") with { Rarity = "mithril" }).Select(p => p.ToString()));
        Assert.Equal(["\"steam\" isn't one of the choices: basic, fire, water, earth, wind, lightning, ice, holy, dark, nature, death, blood (at $.weapon.bonus.element)"],
            RecordChecks.Check(Material("elvenleaf-string") with { Weapon = Material("elvenleaf-string").Weapon! with { Bonus = new() { Element = "steam" } } }).Select(p => p.ToString()));
    }

    /// <summary>No limits on the numbers (Q10): a bonus far beyond the old tables', a negative armour, a weapon of 9 hands, all pass.</summary>
    [Fact]
    public void TheNumbersHaveNoLimits()
    {
        using var forge = new TestForge();
        Assert.Empty(forge.Problems(Material("iron") with { Weapon = Material("iron").Weapon! with { Bonus = new() { FinalPct = 1e9, Crit = -1e9, Pierce = 400 } } }));
        Assert.Empty(forge.Problems(Game<ForgeArmor>(ForgeNames.ArmorsFolder, "robe") with { ArmorAtLevel1 = -50, EvasionPercent = 900 }));
        Assert.Empty(forge.Problems(Game<ForgeWeapon>(ForgeNames.WeaponsFolder, "longsword") with { Handed = 9, CritBase = 250 }));
    }

    /// <summary>
    /// The tables' order (GM3-P45): by <c>order</c>, the same number by id, whatever the files' names; a material's three
    /// sides and a maker's casters' side each by its own, the same number there by id too; an entry without a side isn't
    /// in its list. A kind's entries are those directly in its folder: one in a folder below isn't of the table.
    /// </summary>
    [Fact]
    public void TheTablesAreByOrderThenById()
    {
        using var folder = new ScratchFolder();
        void Write(string path, object record)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(folder[path + ".json"])!);
            File.WriteAllBytes(folder[path + ".json"], RecordSerializer.ToJsonUtf8(record.GetType(), record));
        }
        var rune = new ForgeRune { Code = "aaa", Name = "A", Group = "g" };
        Write(ForgeNames.RunesFolder + "/a", rune with { Order = 30 });
        Write(ForgeNames.RunesFolder + "/b", rune with { Order = 10 });
        Write(ForgeNames.RunesFolder + "/c-2", rune with { Order = 20 });
        Write(ForgeNames.RunesFolder + "/c-10", rune with { Order = 20 });
        Write(ForgeNames.RunesFolder + "/d", rune with { Order = -5 });
        Write(ForgeNames.RunesFolder + "/old/e", rune with { Order = 1 });
        var iron = Material("iron");
        Write(ForgeNames.MaterialsFolder + "/x", iron with { Weapon = iron.Weapon! with { Order = 20 }, Armor = iron.Armor! with { Order = 10 }, Handle = null });
        Write(ForgeNames.MaterialsFolder + "/y", iron with { Weapon = iron.Weapon! with { Order = 10 }, Armor = iron.Armor! with { Order = 20 }, Handle = new() { Order = 5 } });
        Write(ForgeNames.MaterialsFolder + "/z", iron with { Weapon = null, Armor = iron.Armor! with { Order = 15 }, Handle = new() { Order = 1 } });
        Write(ForgeNames.MaterialsFolder + "/w", iron with { Weapon = iron.Weapon! with { Order = 10 }, Armor = iron.Armor! with { Order = 15 }, Handle = new() { Order = 5 } });
        var maker = Maker("elven");
        Write(ForgeNames.MakersFolder + "/p", maker with { Order = 2, Caster = maker.Caster! with { Order = 9 } });
        Write(ForgeNames.MakersFolder + "/q", maker with { Order = 1, Caster = maker.Caster! with { Order = 3 } });
        Write(ForgeNames.MakersFolder + "/r", maker with { Order = 3, Caster = null });
        Write(ForgeNames.MakersFolder + "/o", maker with { Order = 4, Caster = maker.Caster! with { Order = 9 } });
        using var data = new VirtualFileSystem([Mount.Folder(folder.Root)]);
        var tables = ForgeTables.Load(data);
        Assert.Equal(["d", "b", "c-10", "c-2", "a"], tables.Runes.Keys);
        Assert.Equal(["w", "y", "x"], tables.WeaponMaterials);
        Assert.Equal(["x", "w", "z", "y"], tables.ArmorMaterials);
        Assert.Equal(["z", "w", "y"], tables.HandleMaterials);
        Assert.Equal(["q", "p", "r", "o"], tables.Makers.Keys);
        Assert.Equal(["q", "o", "p"], tables.CasterMakers);
        Assert.Equal(["w", "x", "y", "z"], tables.Materials.Keys);
    }

    /// <summary>The game reads its forge data strictly (an entry of another kind in a forge folder is the data's error); the checks pass over it.</summary>
    [Fact]
    public void AnEntryOfAnotherKindIsTheDatasErrorAndTheChecksPassOverIt()
    {
        using var forge = new TestForge();
        forge.Write(ForgeNames.RunesFolder + "/iron", Material("iron"));
        Assert.Throws<DataFileException>(() => ForgeTables.Load(forge.Data).Runes);
        Assert.Equal(24, ForgeTables.Read(forge.Data).Runes.Count);
        Assert.DoesNotContain("iron", ForgeTables.Read(forge.Data).Runes.Keys);
    }

    /// <summary>The layout guard's fixtures of the forge's kinds and their parts (GM3 step 3: every type at version 1), from the game's own entries; since GM3 step 18's batch 2a a garment.</summary>
    [Fact]
    public void EveryForgeKindHasItsFixtures()
    {
        LibraryRecords.Ensure("vampiric", Maker("vampiric"));
        LibraryRecords.Ensure("mythilium", Material("mythilium"));
        LibraryRecords.Ensure("staff-shaft", Game<ForgeShape>(ForgeNames.ShapesFolder, "staff-shaft"));
        LibraryRecords.Ensure("shell", Game<ForgeArmorPart>(ForgeNames.ArmorPartsFolder, "shell"));
        LibraryRecords.Ensure("quarterstaff", Game<ForgeWeapon>(ForgeNames.WeaponsFolder, "quarterstaff"));
        LibraryRecords.Ensure("full-plate", Game<ForgeArmor>(ForgeNames.ArmorsFolder, "full-plate"));
        LibraryRecords.Ensure("diamond", Game<ForgeStone>(ForgeNames.StonesFolder, "diamond"));
        LibraryRecords.Ensure("white-ink", Game<ForgeInk>(ForgeNames.InksFolder, "white-ink"));
        LibraryRecords.Ensure("empower", Game<ForgeRune>(ForgeNames.RunesFolder, "empower"));
        LibraryRecords.Ensure("bloody-mary", Masterwork("bloody-mary"));
        LibraryRecords.Ensure("plasma-blade", Masterwork("plasma-blade"));
        LibraryRecords.Ensure("cherubim", Masterwork("cherubim"));
        LibraryRecords.Ensure("stardragon-claws", Game<ForgeNaturalWeapon>(ForgeNames.NaturalWeaponsFolder, "stardragon-claws"));
        // GM3 step 18's batch 2a: a garment (forge.garment 1), the first pieces of Roundtable's common full plate on the man; read
        // now, each piece in its model's own slots. Version 2 (batch 2b, the user's Q276), with forge.garment.piece: pieces of
        // Elven's common leather armour on him, two of them of models Roundtable's splint mail wore first.
        const string man = "models/garments/roundtable/human-male-average/pieces/";
        var plate = new ForgeGarment { Pieces = [.. new[] { "lining-top", "rt.cuirass", "rt.helm" }.Select(p => new ForgeGarmentPiece { Model = $"{man}{p}/full-plate-common" })] };
        LibraryRecords.Ensure("roundtable-full-plate-common", plate);
        LibraryRecords.Ensure("elven-leather-armor-common", new ForgeGarment
        {
            Pieces =
            [
                new() { Model = man + "lining-top/splint-mail-common" },
                new() { Model = man + "lining-shorts/splint-mail-common", Slots = new Dictionary<string, string> { ["lining/body"] = "lining/deep" } },
                new() { Model = "models/garments/elven/human-male-average/pieces-light/lt.tunic/scale-armor-common" },
            ],
        });
        // Version 3 (batch 2c, the manager's answer): the Vampiric women's common robe hides the body's top under its open
        // neckline.
        const string woman = "models/garments/vampiric/human-female-average/pieces-clothing/";
        var robe = new ForgeGarment { Pieces = [new() { Model = woman + "vp.robe-dress/robe-common-fabric" }], Hides = ["top"] };
        LibraryRecords.Ensure("vampiric-robe-common-fabric", robe);
        foreach (var form in new[] { ".rec", ".json" })
        {
            Assert.Equal([("forge.garment", 1)], LibraryRecords.Table("forge.garment", "roundtable-full-plate-common", form));
            Assert.Equal([("forge.garment", 2), ("forge.garment.piece", 1)], LibraryRecords.Table("forge.garment", "elven-leather-armor-common", form));
            Assert.Equal([("forge.garment", 3), ("forge.garment.piece", 1)], LibraryRecords.Table("forge.garment", "vampiric-robe-common-fabric", form));
            var upgraded = Assert.IsType<ForgeGarment>(LibraryRecords.Load("forge.garment", "roundtable-full-plate-common", form));
            Assert.Equal(plate.Pieces, upgraded.Pieces);
            Assert.All(upgraded.Pieces, p => Assert.Null(p.Slots));
            Assert.Empty(upgraded.Hides);
            var second = Assert.IsType<ForgeGarment>(LibraryRecords.Load("forge.garment", "elven-leather-armor-common", form));
            Assert.Equal("lining/deep", second.Pieces[1].Slots!["lining/body"]);
            Assert.Empty(second.Hides);
            var third = Assert.IsType<ForgeGarment>(LibraryRecords.Load("forge.garment", "vampiric-robe-common-fabric", form));
            Assert.Equal(robe.Pieces, third.Pieces);
            Assert.Equal(["top"], third.Hides);
        }
        // Version 2 of the material, the maker and the rune (GM3-P68): the tones of a part made of it or by it, and the
        // colour of a rune's glyph; with them forge.tone and forge.material.tones at version 1.
        LibraryRecords.Ensure("vulcan-alloy-toned", Material("vulcan-alloy") with { Tones = StandInTones.Materials["vulcan-alloy"] });
        LibraryRecords.Ensure("elven-toned", Maker("elven") with { Tones = StandInTones.Makers["elven"] });
        LibraryRecords.Ensure("empower-glow", Game<ForgeRune>(ForgeNames.RunesFolder, "empower") with { Glow = "#ffd47a" });
        Assert.Equal(("forge.material", 2), LibraryRecords.Table("forge.material", "vulcan-alloy-toned", ".json")[0]);
        Assert.Contains(("forge.material.tones", 1), LibraryRecords.Table("forge.material", "vulcan-alloy-toned", ".rec"));
        Assert.Contains(("forge.tone", 1), LibraryRecords.Table("forge.maker", "elven-toned", ".rec"));
        Assert.Equal(("forge.rune", 2), LibraryRecords.Table("forge.rune", "empower-glow", ".json")[0]);
        // Version 2 of the stone and the ink (GM3 step 18): a jewel's cut and colours, an inscription's; with them
        // forge.stone.tones at version 1.
        LibraryRecords.Ensure("diamond-toned", Game<ForgeStone>(ForgeNames.StonesFolder, "diamond"));
        LibraryRecords.Ensure("white-ink-toned", Game<ForgeInk>(ForgeNames.InksFolder, "white-ink"));
        Assert.Equal(("forge.stone", 2), LibraryRecords.Table("forge.stone", "diamond-toned", ".json")[0]);
        Assert.Contains(("forge.stone.tones", 1), LibraryRecords.Table("forge.stone", "diamond-toned", ".rec"));
        Assert.Equal(("forge.ink", 2), LibraryRecords.Table("forge.ink", "white-ink-toned", ".json")[0]);
        Assert.Contains(("forge.tone", 1), LibraryRecords.Table("forge.ink", "white-ink-toned", ".rec"));
    }

    /// <summary>
    /// The tones (GM3-P68; the stone's and the ink's GM3 step 18's): a material, a maker, a rune, a stone or an ink written
    /// before them (version 1, either form) reads with none, every other field kept; the stand-in tones and the game's
    /// stone's and ink's read back as written; each colour "#rrggbb", a glow's strength from 0 to 10, a maker's tones only
    /// its roles and a stone's cut one of the cuts, or the checks say so.
    /// </summary>
    [Fact]
    public void TheTonesAreAbsentBeforeVersion2AndChecked()
    {
        foreach (var form in new[] { ".json", ".rec" })
        {
            Assert.Equal(("forge.material", 1), LibraryRecords.Table("forge.material", "mythilium", form)[0]);
            var mythilium = (ForgeMaterial)LibraryRecords.Load("forge.material", "mythilium", form);
            Assert.Null(mythilium.Tones);
            Assert.Equal(LibraryRecords.Json(typeof(ForgeMaterial), Material("mythilium") with { Tones = null }), LibraryRecords.Json(typeof(ForgeMaterial), mythilium));
            var vampiric = (ForgeMaker)LibraryRecords.Load("forge.maker", "vampiric", form);
            Assert.Null(vampiric.Tones);
            Assert.Equal(LibraryRecords.Json(typeof(ForgeMaker), Maker("vampiric") with { Tones = null }), LibraryRecords.Json(typeof(ForgeMaker), vampiric));
            Assert.Equal(("forge.stone", 1), LibraryRecords.Table("forge.stone", "diamond", form)[0]);
            var diamond = (ForgeStone)LibraryRecords.Load("forge.stone", "diamond", form);
            Assert.Null(diamond.Tones);
            Assert.Equal(LibraryRecords.Json(typeof(ForgeStone), Game<ForgeStone>(ForgeNames.StonesFolder, "diamond") with { Tones = null }), LibraryRecords.Json(typeof(ForgeStone), diamond));
            Assert.Equal(("forge.ink", 1), LibraryRecords.Table("forge.ink", "white-ink", form)[0]);
            var whiteInk = (ForgeInk)LibraryRecords.Load("forge.ink", "white-ink", form);
            Assert.Null(whiteInk.Tones);
            Assert.Equal(LibraryRecords.Json(typeof(ForgeInk), Game<ForgeInk>(ForgeNames.InksFolder, "white-ink") with { Tones = null }), LibraryRecords.Json(typeof(ForgeInk), whiteInk));
            Assert.Equal(new ForgeStoneTones { Cut = "brilliant", Colour = new() { Lit = "#dfe9f6", Shadow = "#8299b8", Shine = "#ffffff", Glow = "#eef6ff", Strength = 0.55 } },
                ((ForgeStone)LibraryRecords.Load("forge.stone", "diamond-toned", form)).Tones);
            Assert.Equal(Game<ForgeInk>(ForgeNames.InksFolder, "white-ink").Tones, ((ForgeInk)LibraryRecords.Load("forge.ink", "white-ink-toned", form)).Tones);
            var empower = (ForgeRune)LibraryRecords.Load("forge.rune", "empower", form);
            Assert.Null(empower.Glow);
            Assert.Equal(StandInTones.Materials["vulcan-alloy"], ((ForgeMaterial)LibraryRecords.Load("forge.material", "vulcan-alloy-toned", form)).Tones);
            Assert.Equal(StandInTones.Makers["elven"], ((ForgeMaker)LibraryRecords.Load("forge.maker", "elven-toned", form)).Tones);
            Assert.Equal("#ffd47a", ((ForgeRune)LibraryRecords.Load("forge.rune", "empower-glow", form)).Glow);
        }
        // The game's runes: none yet (step 19's, with their glyphs).
        Assert.All(OldForgeTables.Records.Select(r => r.Record).OfType<ForgeRune>(), r => Assert.Null(r.Glow));
        using var forge = new TestForge();
        var iron = Material("iron") with { Tones = StandInTones.Materials["iron"] };
        Assert.Empty(forge.Problems(iron));
        Assert.Equal(["\"#c3cad\" isn't a colour (#rrggbb) (at $.tones.body.lit)"],
            forge.Problems(iron with { Tones = iron.Tones! with { Body = iron.Tones.Body with { Lit = "#c3cad" } } }));
        Assert.Equal(["\"white\" isn't a colour (#rrggbb) (at $.tones.glow.glow)"],
            forge.Problems(iron with { Tones = iron.Tones! with { Glow = new() { Glow = "white" } } }));
        Assert.Single(forge.Problems(iron with { Tones = iron.Tones! with { Glow = new() { Glow = "#ffffff", Strength = 11 } } }));
        var elven = Maker("elven") with { Tones = StandInTones.Makers["elven"] };
        Assert.Empty(forge.Problems(elven));
        Assert.Equal([$"\"blade\" isn't a maker's tone ({string.Join(", ", ForgeToneRoles.Maker)}; or a design colour: {string.Join(", ", ForgeToneRoles.Design)}) (at $.tones[\"blade\"])"],
            forge.Problems(elven with { Tones = new Dictionary<string, ForgeTone>(elven.Tones!) { ["blade"] = new() } }));
        // A design colour of the armour's and shields' (GM3 step 18, batch 2a: rt.tabard, dw.gold …) is a maker's tone too.
        Assert.Empty(forge.Problems(elven with { Tones = new Dictionary<string, ForgeTone>(elven.Tones!) { ["tabard"] = new() { Lit = "#3f60b4", Shadow = "#283f80" } } }));
        Assert.Equal(["\"#12\" isn't a colour (#rrggbb) (at $.glow)"], forge.Problems(Game<ForgeRune>(ForgeNames.RunesFolder, "empower") with { Glow = "#12" }));
        var diamondToned = Game<ForgeStone>(ForgeNames.StonesFolder, "diamond");
        Assert.Empty(forge.Problems(diamondToned));
        Assert.Equal(["\"#dfe9f\" isn't a colour (#rrggbb) (at $.tones.colour.lit)"],
            forge.Problems(diamondToned with { Tones = diamondToned.Tones! with { Colour = diamondToned.Tones.Colour with { Lit = "#dfe9f" } } }));
        Assert.Single(forge.Problems(diamondToned with { Tones = diamondToned.Tones! with { Cut = "rose" } }));
        var whiteInkToned = Game<ForgeInk>(ForgeNames.InksFolder, "white-ink");
        Assert.Empty(forge.Problems(whiteInkToned));
        Assert.Equal(["\"red\" isn't a colour (#rrggbb) (at $.tones.glow)"], forge.Problems(whiteInkToned with { Tones = whiteInkToned.Tones! with { Glow = "red" } }));
    }

    /// <summary>
    /// A rune's glyph's colour (Q4; the old game's <c>runeColor</c>, forge-art.js 807–813, the manager's choice for GM3 step
    /// 11): its own when it gives one; else an element rune's its element's glow, a scaling rune's pale blue, any other's
    /// pale gold, over the game's 24 runes.
    /// </summary>
    [Fact]
    public void ARunesGlyphGlowsInItsElementsColour()
    {
        var runes = OldForgeTables.Records.Where(r => r.Record is ForgeRune).ToDictionary(r => r.Path.Split('/')[^1], r => (ForgeRune)r.Record);
        Assert.Equal(24, runes.Count);
        foreach (var (id, rune) in runes)
            Assert.Equal(rune.Group switch
            {
                "element" => ForgeRune.ElementGlow[rune.Effect.Element!],
                "scaling" => "#9fd8ff",
                _ => "#ffd47a",
            }, rune.GlyphColour);
        Assert.Equal(("#ff8a4a", "#5ab4ff", "#9fd8ff", "#ffd47a"),
            (runes["cinder"].GlyphColour, runes["humidity"].GlyphColour, runes["accel"].GlyphColour, runes["empower"].GlyphColour));
        Assert.Equal("#123456", (runes["cinder"] with { Glow = "#123456" }).GlyphColour);
        // An element rune of an element the old table hasn't, or of none: the pale blue.
        Assert.Equal("#9fd8ff", (runes["cinder"] with { Effect = runes["cinder"].Effect with { Element = "steam" } }).GlyphColour);
        Assert.Equal("#9fd8ff", (runes["cinder"] with { Effect = runes["cinder"].Effect with { Element = null } }).GlyphColour);
    }
}
