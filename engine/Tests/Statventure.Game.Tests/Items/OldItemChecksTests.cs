using System.Text.RegularExpressions;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Tests;

/// <summary>
/// The old game's own checks, their item and sheet halves (GM3 step 12; Docs/Game/Arms.md, "What exists", the checks):
/// each test named after its entry in <c>old-game/test-client/tests/</c> and holding the port to the same expectations,
/// through <see cref="ItemRules"/> and the forge's generators. Their battle, drop, shop, look and old-save halves are the
/// later milestones' (GM5, GM6, GM9); the Relic Warden's and the trap limit's lines GM8's and GM4's.
/// </summary>
public class OldItemChecksTests
{
    static ItemRules Rules => ItemRulesTests.Rules;
    static ForgeRules Forge => ForgeItemForms.Rules;

    static SheetContext Context(bool limitless = false) =>
        Rules.Context(SheetContext.Plain.WithRaces(SheetCases.ShippedRaces)) with { Limitless = limitless };

    static string Kind(Effect effect) => OldEffects.ToOld(effect)["kind"]!.GetValue<string>();

    static double Number(Effect effect, string key) => OldEffects.ToOld(effect)[key]!.GetValue<double>();

    /// <summary>The old checks' draws (<c>masterwork-elementals-browser.js</c> 9: a Park–Miller generator from 4321).</summary>
    static Func<double> ParkMiller(long seed = 4321) => () =>
    {
        seed = seed * 16807 % 2147483647;
        return seed / 2147483647.0;
    };

    static GameItem Masterwork(string key, int level, Func<double>? random = null) =>
        Rules.Get(Forge.Encode(Forge.GenerateMasterwork(key, level, random ?? ParkMiller())!))!;

    static ActorSheet Wearing(int level, ActorEquipment equipment, params string[] items) => new()
    {
        Race = "human", Level = level, Gear = new ActorGear { Items = items, Equipment = equipment },
    };

    static string ArtifactId(string name) =>
        "artifact-" + Regex.Replace(name.ToLowerInvariant().Replace("'", "", StringComparison.Ordinal), "[^a-z0-9]+", "-").Trim('-') + "-artifact";

    /// <summary><c>masterwork-rarity-browser.js</c>: the 37 masterwork items and the five key items load as Masterwork, the label, out of shop stock (its old-save half isn't the port's).</summary>
    [Fact]
    public void MasterworkRarity()
    {
        var templates = Forge.Tables.Masterworks.Where(m => !m.Value.Exotic).Select(m => Rules.Get("masterwork-" + m.Key)!).ToList();
        var catalogue = Rules.Catalogue.Artifacts.Select(a => Rules.Get(a.Key)!).Concat(Rules.Catalogue.KeyItems.Select(k => Rules.Get(k.Key)!)).ToList();
        var special = templates.Concat(catalogue).Where(item => ItemRules.IsMasterworkEquipment(item) || item.Category == "key-item").ToList();
        Assert.Equal(42, special.Count);
        Assert.All(special, item => Assert.Equal("masterwork", item.Rarity));
        Assert.Equal(37, special.Count(ItemRules.IsMasterworkEquipment));
        Assert.Equal("Masterwork", ItemRules.ItemRarityLabel("masterwork"));
        Assert.All(special.Where(ItemRules.IsMasterworkEquipment), item => Assert.False(item.ShopAvailable));
        Assert.Equal("masterwork", Rules.Get("key-item-phylactery-core")!.Rarity);
    }

    /// <summary><c>runMasterworkElementalItemChecks</c>: the six forge, save and load at Levels 1, 50 and 100 with their makers; the Plasma Blade's details.</summary>
    [Fact]
    public void MasterworkElementalItems()
    {
        var expected = new (string Key, string Name, string Type, string Maker)[]
        {
            ("plasma-blade", "Plasma Blade", "wand", "hellmade"), ("tidepiercer", "Tidepiercer", "lance", "dwarven"), ("first-comet", "First Comet", "mace", "hearthforge"),
            ("peace-and-balance", "Peace and Balance", "quarterstaff", "elven"), ("kugelblitz", "Kugelblitz", "shortbow", "church-of-talos"), ("avalanche", "Avalanche", "brigandine", "roundtable"),
        };
        var random = ParkMiller();
        foreach (var (key, name, type, maker) in expected)
        {
            var definition = Forge.Tables.Masterworks[key];
            Assert.Equal((name, type, maker), (definition.Name, definition.Type, definition.MainMaker));
            Assert.True(definition.Story.Length > 40, $"{name} has a story");
            foreach (var level in new[] { 1, 50, 100 })
            {
                var item = Masterwork(key, level, random);
                Assert.Equal(item.Id, Forge.Encode(Forge.Decode(item.Id)!));
                Assert.Equal("masterwork", item.Rarity);
                Assert.EndsWith(name, item.Name, StringComparison.Ordinal);
                Assert.Equal(maker, item.ForgedSpec!.Parts[0]!.Maker);
            }
        }
        // The Plasma Blade casts as a fire wand (a Greater Ruby) and attacks as a longsword, all Fire, in melee.
        var blade = Masterwork("plasma-blade", 70);
        Assert.Equal(("ruby", 3), (blade.ForgedSpec!.Parts[0]!.Material, blade.ForgedSpec.Parts[0]!.Tier));
        Assert.Contains(blade.Effects, effect => Kind(effect) == "spell-power-percent");
        var weapon = (ForgeWeaponItem)blade.Forge!;
        Assert.Equal(("fire", null, 1), (weapon.Element, weapon.ElementShare, blade.Handed));
        var stats = Rules.ForgedItemStats(blade, Wearing(60, new()), Context());
        Assert.Contains(stats, row => row.Label == "Attacks as" && row.Value == "Longsword");
        Assert.Contains(stats, row => row.Label == "Damage" && row.Value == "Fire");
    }

    /// <summary><c>runMasterworkElementalRuneChecks</c>' item half: each of the four deals half its damage as its rune's element.</summary>
    [Fact]
    public void MasterworkElementalRunes()
    {
        foreach (var (key, element) in new[] { ("tidepiercer", "water"), ("first-comet", "earth"), ("peace-and-balance", "wind"), ("kugelblitz", "lightning") })
            Assert.Equal(new ForgeElementShare(element, 50), ((ForgeWeaponItem)Masterwork(key, 90).Forge!).ElementShare);
        Assert.Empty(Masterwork("plasma-blade", 50).ForgedSpec!.Runes);
    }

    /// <summary><c>runTidepiercerChecks</c>' item half: its Armor Pierce is its parts' plus 50, at most 100, and its effects name the +50.</summary>
    [Fact]
    public void Tidepiercer()
    {
        var random = ParkMiller();
        for (var i = 0; i < 40; i++)
        {
            var item = Masterwork("tidepiercer", 1 + i * 2, random);
            // Its parts' (and runes' and matching bonus's) pierce: the same piece as no masterwork.
            var parts = ((ForgeWeaponItem)Forge.BuildItem(item.ForgedSpec! with { Masterwork = null })).Forged!.Totals!.Pierce;
            Assert.Equal(Math.Min(100, parts + 50), item.ArmorPierce);
        }
        Assert.Contains(Masterwork("tidepiercer", 50).Effects, effect => Kind(effect) == "armor-pierce-bonus" && Number(effect, "amount") == 50);
    }

    /// <summary><c>runPeaceAndBalanceChecks</c>' sheet half: a negative Speed bonus doesn't count while it is held.</summary>
    [Fact]
    public void PeaceAndBalanceOnTheSheet()
    {
        var staff = Masterwork("peace-and-balance", 60);
        var other = Rules.Get(Forge.Encode(Forge.Generate(new ForgeWeaponOptions { Type = "quarterstaff", Level = 60, Source = "shop" }, () => 0.5)))!;
        double Speed(string? held, string carried) =>
            ActorRules.CurrentAttributes(Wearing(60, new() { PrimaryHand = held }, carried) with { Bonuses = new ActorBonuses { Speed = -40 } }, Context()).Speed;
        Assert.True(Speed(staff.Id, staff.Id) > Speed(null, staff.Id));
        Assert.Equal(Speed(null, other.Id), Speed(other.Id, other.Id));
        Assert.True(Rules.EquipmentTotals(Wearing(60, new() { PrimaryHand = staff.Id, OffHand = staff.Id }, staff.Id)).SpeedLock);
    }

    /// <summary><c>checkArtifactSheetEffects</c>: what the worn artifacts give the sheet (the Relic Warden's line is GM8's, the trap limit GM4's).</summary>
    [Fact]
    public void ArtifactSheetEffects()
    {
        ArtifactSheetTotals Wear(params string[] names)
        {
            var ids = names.Select(ArtifactId).ToArray();
            return Rules.ArtifactTotals(Wearing(30, new() { Artifact1 = ids.ElementAtOrDefault(0), Artifact2 = ids.ElementAtOrDefault(1) }, ids));
        }
        var effects = Wear("Brawler's Knuckle Ring", "Hare's Anklet");
        Assert.Equal((8, 6), (effects.StatPermanentPercent.Strength, effects.StatPermanentPercent.Speed));
        effects = Wear("Worldtree Acorn");
        Assert.All(AttributeKeys.All, key => Assert.Equal(10, effects.StatPermanentPercent[key]));
        effects = Wear("Heart of the Mountain", "Wellspring Drop");
        Assert.Equal((20, 25, 15, 12), (effects.StatPermanentPercent.Vitality, effects.MaxHpPercent, effects.ArmorPercent, effects.MaxManaPercent));
        effects = Wear("Feather Token", "Riveted Buckle");
        Assert.Equal((6, 10), (effects.EvasionFlat, effects.ArmorPercent));
        effects = Wear("Sunforged Sigil", "Steady Eye Lens");
        Assert.Equal((22, 25, 8), (effects.WeaponPowerPercent, effects.WeaponHitFlat, effects.WeaponCritFlat));
        effects = Wear("Hawkwind Fletch");
        Assert.Contains(effects.WeaponModifiers, effect => Kind(effect) == "weapon-power-percent" && OldEffects.ToOld(effect)["weaponType"]?.GetValue<string>() == "ranged" && Number(effect, "amount") == 18);
        effects = Wear("Crown of the Archmagus", "Inkwell Charm");
        Assert.Equal((25, 21, 20), (effects.SpellPowerPercent, effects.SpellCostPercent, effects.MaxManaPercent));
        Assert.Equal(1, Wear("Snare Twine").TrapLimitFlat);
        // Two copies of one artifact both count (worn twice, carried twice).
        var anklet = ArtifactId("Hare's Anklet");
        Assert.Equal(12, Rules.ArtifactTotals(Wearing(30, new() { Artifact1 = anklet, Artifact2 = anklet }, anklet, anklet)).StatPermanentPercent.Speed);
    }

    /// <summary><c>checkMasterworkArtifacts</c>' item half: fixed at the level found, the ramp to Level 80 that keeps rising, the price too; a plain id is a Level 80 copy.</summary>
    [Fact]
    public void MasterworkArtifacts()
    {
        GameItem At(string name, int? level) => Rules.Get(level is { } l ? $"{ArtifactId(name)}-lv{l}" : ArtifactId(name))!;
        foreach (var (name, values, key) in new[] { ("Second Wind", new[] { 3, 5.96, 9, 10.52 }, "amount"), ("Arrowtip Rain", [6, 15.38, 25, 29.81], "amount"), ("Titanfall", [40, 84.43, 130, 152.78], "strengthPercent") })
            Assert.All(new[] { 1, 40, 80, 100 }.Zip(values), pair => Assert.InRange(Number(At(name, pair.First).Effects[0], key), pair.Second - 0.05, pair.Second + 0.05));
        Assert.Equal("[[10,2],[29.7,5.9],[50,10],[60.1,12]]",
            "[" + string.Join(",", new[] { 1, 40, 80, 100 }.Select(level => "[" + string.Join(",", At("Wraithguard", level).Effects.Select(e => JsValues.ToJsString(Number(e, "amount")))) + "]")) + "]");
        Assert.Equal("2000,18800,36000,44600", string.Join(",", new[] { 1, 40, 80, 100 }.Select(level => JsValues.ToJsString(At("Second Wind", level).PriceSilver))));
        Assert.Equal((80, 9.0), (At("Second Wind", null).ArtifactLevel, Number(At("Second Wind", null).Effects[0], "amount")));
        Assert.Contains("restore 6", At("Second Wind", 40).Description, StringComparison.Ordinal);
        Assert.True(Number(At("Second Wind", 150).Effects[0], "amount") > Number(At("Second Wind", 100).Effects[0], "amount"));
        Assert.Null(Rules.Get(ArtifactId("Second Wind") + "-lv0")?.ArtifactBaseId);
    }

    /// <summary><c>checkArtifactCatalogue</c> (but the 32 retired ids, the old saves'): the rarities, prices rising with them, an effect each with a label, the approved numbers.</summary>
    [Fact]
    public void ArtifactCatalogue()
    {
        var artifacts = Rules.Catalogue.Artifacts.Select(a => Rules.Get(a.Key)!).ToList();
        int Count(string rarity) => artifacts.Count(item => item.Rarity == rarity);
        Assert.Equal((32, 24, 16, 8, 5, 0), (Count("uncommon"), Count("rare"), Count("epic"), Count("legendary"), Count("masterwork"), Count("common")));
        Assert.Contains(artifacts, item => item.Rarity == "masterwork" && item.Name == "Treasure Seeker");
        (double Low, double High) Range(string rarity) => (artifacts.Where(i => i.Rarity == rarity).Min(i => i.PriceSilver), artifacts.Where(i => i.Rarity == rarity).Max(i => i.PriceSilver));
        Assert.True(Range("uncommon").High < Range("rare").Low && Range("rare").High < Range("epic").Low && Range("epic").High < Range("legendary").Low);
        var regular = artifacts.Where(item => item.Rarity != "masterwork").ToList();
        Assert.Equal(regular.Count, regular.Select(item => string.Join("|", item.Effects.Select(e => OldEffects.ToOld(e).ToJsonString()))).Distinct().Count());
        var context = Context();
        Assert.All(regular, item =>
        {
            Assert.NotEmpty(item.Effects);
            Assert.All(item.Effects, effect => Assert.NotEqual(Kind(effect), Rules.EffectLabel(effect, context)));
            Assert.False(string.IsNullOrEmpty(item.Description));
        });
        Assert.All(artifacts, item => Assert.False(item.IsForged || Regex.IsMatch(item.Name, "^(Empowered|Fortified|Nimble|Critical|Unyielding|Swift|Lucky|Mighty) ")));
        Effect EffectOf(string name, string kind) => Rules.Get(ArtifactId(name))!.Effects.First(e => Kind(e) == kind);
        Assert.Equal(6, Number(EffectOf("Hare's Anklet", "stat-permanent-percent"), "amount"));
        Assert.Equal(25, Number(EffectOf("Heart of the Mountain", "max-hp-percent"), "amount"));
        Assert.Equal(30, Number(EffectOf("Phoenix Plume", "party-revive"), "amount"));
        Assert.Equal(15, Number(EffectOf("Starfall Orb", "turn-start-star"), "amount"));
        Assert.Equal(3, Number(EffectOf("Venomglass Vial", "on-hit-poison"), "durationTurns"));
    }

    /// <summary><c>checkExoticForging</c>' item half (its reforge offers GM6's, Sparkling's pool GM5's): the five Exotics, their templates, labels and Cherubim's runes.</summary>
    [Fact]
    public void ExoticForging()
    {
        var expected = new (string Key, string Type, string Maker, string Category)[]
        {
            ("fletcher", "dagger", "abyss", "weapon"), ("tough-out", "tower-shield", "hearthforge", "armor"), ("winged-hussar", "longsword", "roundtable", "weapon"),
            ("cherubim", "lance", "church-of-talos", "weapon"), ("connected-balancer", "brigandine", "boreal-bolt", "armor"),
        };
        Assert.Equal(expected.Select(e => e.Key), Forge.Tables.Masterworks.Where(m => m.Value.Exotic).OrderBy(m => m.Value.Order).Select(m => m.Key));
        foreach (var (key, type, maker, category) in expected)
        {
            var item = Masterwork(key, 150, () => 0.1);
            Assert.Equal(("exotic", category, type, maker), (item.Rarity, item.Category, item.ForgedSpec!.Type, item.ForgedSpec.Parts[0]!.Maker));
            Assert.Equal(150, item.ForgedSpec.Level);
            Assert.Equal(category == "weapon" ? "exium" : "mythilium", item.ForgedSpec.Parts[0]!.Material);
            Assert.StartsWith("An exotic ", item.Description, StringComparison.Ordinal);
            Assert.Equal("exotic", Rules.Get("masterwork-" + key)!.Rarity);
            Assert.True(ItemRules.IsExoticEquipment(item) && !ItemRules.IsMasterworkEquipment(item));
            Assert.Contains("Exotic", ItemRules.ItemRarityLabel(item.Rarity), StringComparison.Ordinal);
            Assert.Contains("Exotic", Rules.ForgedAvailability(item), StringComparison.Ordinal);
            Assert.Null(item.ShopOffer);
            Assert.Null(item.SoldAt);
        }
        // Cherubim: +12% final power and +12 Armor Pierce per rune, Holy; an elemental rune mixes in at 50%.
        var lance = Forge.GenerateMasterwork("cherubim", 100, () => 0.9)!;
        var bare = Rules.Get(Forge.Encode(lance with { Runes = [] }))!;
        foreach (var runes in new[] { new string[0], ["heft"], ["heft", "precision"], ["heft", "precision", "vital-hit"], ["empower", "precision", "vital-hit", "cinder"] })
        {
            var item = Rules.Get(Forge.Encode(lance with { Runes = runes }))!;
            var own = runes.Select(rune => Forge.Tables.Runes[rune].Effect).ToList();
            Assert.Equal(bare.FinalPowerPercent + own.Sum(e => e.FinalPct ?? 0) + 12 * runes.Length, item.FinalPowerPercent);
            Assert.Equal(Math.Min(100, bare.ArmorPierce + own.Sum(e => e.Pierce ?? 0) + 12 * runes.Length), item.ArmorPierce);
            Assert.Equal("holy", ((ForgeWeaponItem)item.Forge!).Element);
        }
        Assert.Equal(new ForgeElementShare("fire", 50), ((ForgeWeaponItem)Rules.Get(Forge.Encode(lance with { Runes = ["cinder"] }))!.Forge!).ElementShare);
    }

    /// <summary><c>checkLimitlessLooks</c>' item half: a Level-150 piece marked and not worn while Limitless is off, a Level-100 one is; an Exotic at Level 90 stays worn and working.</summary>
    [Fact]
    public void LimitlessLooks()
    {
        string Longsword(int level) => Forge.Encode(Forge.Generate(new ForgeWeaponOptions { Type = "longsword", Level = level, Source = "shop" }, () => 0.5));
        var high = Rules.Get(Longsword(150))!;
        var low = Rules.Get(Longsword(100))!;
        var exotic = Masterwork("winged-hussar", 90);
        var hero = Wearing(100, new() { PrimaryHand = exotic.Id }, high.Id, low.Id, exotic.Id);
        Assert.Equal("Level 150 required", ItemRules.LimitlessNote(high, false));
        Assert.Null(ItemRules.LimitlessNote(low, false));
        Assert.False(Rules.CanEquip(high, EquipmentSlot.PrimaryHand, hero, Context()));
        Assert.True(Rules.CanEquip(low, EquipmentSlot.PrimaryHand, hero, Context()));
        Assert.True(Rules.CanEquip(exotic, EquipmentSlot.PrimaryHand, hero, Context()));
        Assert.True(Rules.EquipmentDefense(hero, Context(), ActorRules.CurrentAttributes(hero, Context())).EvasionPercent >= 15);
        Assert.Null(ItemRules.LimitlessNote(high, true));
        Assert.True(Rules.CanEquip(high, EquipmentSlot.PrimaryHand, hero, Context(limitless: true)));
    }

    /// <summary><c>checkTreasureSeeker</c>' item and sheet halves (its battle silver, sales and quest rewards GM5's, GM6's and GM10's): the ramp, its card, Luck per Platinum held.</summary>
    [Fact]
    public void TreasureSeeker()
    {
        const string id = "artifact-treasure-seeker-artifact";
        GameItem At(int level) => Rules.Get($"{id}-lv{level}")!;
        string Amounts(GameItem item) => string.Join(",", item.Effects.Select(e => JsValues.ToJsString(Number(e, "amount"))));
        Assert.Equal(("15,0.15", "100,1", "121.5,1.22"), (Amounts(At(1)), Amounts(Rules.Get(id)!), Amounts(At(100))));
        Assert.Matches("15% more money", At(1).Description);
        Assert.Matches(@"by 0\.15 for every Platinum", At(1).Description);
        Assert.Equal((2000.0, 36000.0), (At(1).PriceSilver, Rules.Get(id)!.PriceSilver));
        var plain = Rules.Get(id)!;
        Assert.Equal(("masterwork", false, false), (plain.Rarity, plain.ShopAvailable, plain.AutomaticDrop));
        double Luck(string? worn, double wallet)
        {
            var (silver, gold, platinum) = ShopRules.WalletFromValue(wallet);
            var sheet = Wearing(40, new() { Artifact1 = worn }, worn is null ? [] : [worn]) with { Purse = new Purse { Silver = (int)silver, Gold = (int)gold, Platinum = (int)platinum } };
            return Rules.ArtifactTotals(sheet).StatFlat.Luck;
        }
        Assert.Equal(25, Luck(id, 255000));
        Assert.Equal(15, Luck($"{id}-lv1", 1000000));
        Assert.Equal(0, Luck(null, 255000));
    }

    /// <summary><c>new-masterworks-browser.js</c>, each entry's definition: Moneyshot, Lament, Noble Hero and the Hexbane Coat as their items.</summary>
    [Fact]
    public void NewMasterworksDefinitions()
    {
        var moneyshot = Masterwork("moneyshot", 40);
        Assert.EndsWith("Moneyshot", moneyshot.Name, StringComparison.Ordinal);
        Assert.Equal(("longbow", "outlaw"), (moneyshot.ForgedSpec!.Type, moneyshot.ForgedSpec.Parts[0]!.Maker));
        Assert.Contains(moneyshot.Effects, e => e is FifthAttackBoost { Amount: 50, Every: 5, CriticalAmount: 200, EchoPercent: 5 });
        var lament = Masterwork("lament", 40);
        Assert.Equal(("wand", "elven", 3), (lament.ForgedSpec!.Type, lament.ForgedSpec.Parts[0]!.Maker, lament.ForgedSpec.Parts[0]!.Tier));
        Assert.Contains("aquamarine", lament.ForgedSpec.Parts[0]!.Material, StringComparison.Ordinal);
        var noble = Masterwork("noble-hero", 40);
        Assert.Equal(("crossbow", "roundtable"), (noble.ForgedSpec!.Type, noble.ForgedSpec.Parts[0]!.Maker));
        Assert.Contains(noble.Effects, e => Kind(e) == "second-strike" && Number(e, "amount") == 25);
        var coat = Masterwork("hexbane-coat", 40);
        Assert.Equal(("coat", "clothing", "boreal-bolt"), (coat.ForgedSpec!.Type, ((ForgeArmorItem)coat.Forge!).Forged!.Category, coat.ForgedSpec.Parts[0]!.Maker));
    }
}
