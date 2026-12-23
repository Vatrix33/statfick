using System.Text.Json;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Tests;

/// <summary>
/// The numbers a fighter fights with (<see cref="Battle.ValuesOf"/>, <see cref="Battle.NumbersOf(Fighter, Weapon)"/> and
/// their kin) against the old game's own battle: 400 battles of random fighters, their gear, bonuses, timed effects and
/// stances (Reference/old-game/battle-values.json; Tools/OldGameOracle/modules/battle-values.cjs). One rule is the port's
/// own, GM5-5: a held weapon counts every bonus. Where that shows is counted, and held to the old numbers without it.
/// </summary>
public class FighterValuesTests
{
    static readonly string[] Elements = ["physical", "basic", "fire", "water", "holy", "lightning", "blood", "dark", "ice", "earth", "wind", "nature", "death"];

    static Battle New(params Fighter[] fighters) => new(OldScenes.Rules, fighters);

    static ActorSheet Sheet(string race = "human", int level = 30, int each = 40) => new() { Race = race, Level = level, Attributes = AttributeSet.All(each), Hp = 100, Mana = 10 };

    static Fighter Hero(ActorSheet? sheet = null) => new("player", "You", BattleSide.Party, sheet ?? Sheet());
    static Fighter Enemy(ActorSheet? sheet = null, FighterTraits? traits = null, string id = "enemy-1") => new(id, "Enemy", BattleSide.Enemies, sheet ?? Sheet()) { Traits = traits ?? FighterTraits.None };

    [Fact]
    public void EveryNumberIsTheOldBattles()
    {
        var wrong = new List<string>();
        int fighters = 0, everyBonus = 0;
        foreach (var (scene, output) in OldGameReference.Load("battle-values").Cases)
        {
            var battle = OldScenes.Battle(scene);
            foreach (var old in output.EnumerateObject())
            {
                fighters++;
                everyBonus += Compare(scene.GetProperty("name").GetString()!, battle, battle.Find(old.Name)!, old.Value, wrong);
            }
        }
        Assert.True(wrong.Count == 0, $"{wrong.Count} differ\n" + string.Join("\n", wrong.Take(30)));
        Assert.Equal(1469, fighters);
        Assert.True(everyBonus >= 5, $"a held weapon shows a bonus the old one left out {everyBonus} times");
    }

    /// <summary>
    /// Holds a fighter's numbers to the old battle's (what <c>numbers</c> in Tools/OldGameOracle/shared/battle/scene.cjs gives); gives
    /// how many of its weapons show a bonus the old game left out.
    /// </summary>
    internal static int Compare(string scene, Battle battle, Fighter fighter, JsonElement numbers, List<string> wrong)
    {
        var everyBonus = 0;
        var values = battle.ValuesOf(fighter);
        void Check(string what, double expected, double actual)
        {
            if (!OldGameReference.Same(expected, actual))
                wrong.Add($"{scene} {fighter.Id} ({fighter.Sheet.Race}) {what}: {expected}, port {actual}");
        }
        double Old(string name) => OldGameReference.Number(numbers.GetProperty(name));
        foreach (var key in AttributeKeys.All)
            Check(key, Old(key), values.Attributes[key]);
        Check("armor", Old("armor"), values.Armor);
        Check("evasion", Old("evasion"), values.Evasion);
        Check("maxHp", Old("maxHp"), values.MaxHp);
        Check("maxMana", Old("maxMana"), values.MaxMana);
        Check("actionPoints", Old("actionPoints"), battle.ActionPointsOf(fighter));
        foreach (var element in Elements)
        {
            var given = numbers.GetProperty("resistances").TryGetProperty(element, out var pair);
            Check(element + " blow", given ? OldGameReference.Number(pair[0]) : 0, battle.ResistanceOf(fighter, element, false));
            Check(element + " spell", given ? OldGameReference.Number(pair[1]) : 0, battle.ResistanceOf(fighter, element, true));
        }

        var loadout = battle.LoadoutOf(fighter);
        Check("attackCost", Old("attackCost"), loadout.Cost);
        foreach (var (name, weapon) in new[] { ("weapon", loadout.Primary), ("offHand", loadout.OffHand) })
        {
            var form = numbers.GetProperty(name);
            if (form.ValueKind == JsonValueKind.Null || weapon is null)
            {
                if (form.ValueKind != JsonValueKind.Null || weapon is not null)
                    wrong.Add($"{scene} {fighter.Id} {name}: {form}, port {weapon}");
                continue;
            }
            Assert.Equal((form.GetProperty("type").GetString(), form.GetProperty("unarmed").GetBoolean(), form.GetProperty("handed").GetInt32()), (weapon.Type, weapon.Unarmed, weapon.Handed));
            // The old game took a held weapon's numbers from the sheet with the timed effects alone (fault 2); the
            // Jackhammer's and bare hands' from everything.
            var onSheet = ActorRules.CurrentAttributes(fighter.Sheet, battle.ContextOf(fighter));
            var fromSheet = !weapon.Unarmed && !weapon.Item!.Effects.Any(effect => effect is WeaponPowerFromArmorPercent) && onSheet != values.Attributes;
            var own = battle.NumbersOf(fighter, weapon, fromSheet ? values with { Attributes = onSheet } : values);
            Check(name + " accuracy", OldGameReference.Number(form.GetProperty("hit")), own.Accuracy);
            Check(name + " crit", OldGameReference.Number(form.GetProperty("crit")), own.CritChance);
            Check(name + " rating", OldGameReference.Number(form.GetProperty("critRating")), own.CritRating);
            Check(name + " power", OldGameReference.Number(form.GetProperty("power")), own.Power);
            Assert.Equal(form.GetProperty("alwaysHit").GetBoolean(), own.AlwaysHits);
            if (fromSheet && battle.NumbersOf(fighter, weapon) != own)
                everyBonus++;
            else if (!fromSheet)
                Assert.Equal(own, battle.NumbersOf(fighter, weapon));
        }
        return everyBonus;
    }

    const string Longsword = "weapon-forged-longsword-30-abdam-hfoak-hfque-s0";
    const string PeaceAndBalance = "weapon-masterwork-peace-and-balance-40-elmyt-abrei-x-s1";
    const string TideTurnerCompass = "artifact-tide-turner-compass-artifact";
    const string Chainmail = "armor-forged-chainmail-29-dwdws-hfraw-hmsca-s0";

    static ActorSheet Wearing(ActorSheet sheet, ActorEquipment equipment) =>
        sheet with { Gear = new() { Equipment = equipment, Items = [.. EquipmentSlots.All.Select(slot => equipment[slot]).OfType<string>().Distinct()] } };

    // Lasting effects, each from a source of its own.
    static TimedEffect[] Bearing(params BattleEffect[] effects) => [.. effects.Select((effect, i) => new TimedEffect($"test:{i}", "Test", effect))];

    static TimedEffect[] Percent(string attribute, double amount) => Bearing(new BattleEffect.AttributePercent(attribute, amount));

    [Fact]
    public void AHeldWeaponCountsEveryBonus()
    {
        // GM5-5: the old game took a sword's numbers without the Lamia's envy (its fault 2). The enemy's giant falls, and
        // the envy with it.
        var lamia = Hero(Wearing(Sheet("lamia"), new() { PrimaryHand = Longsword }));
        var battle = New(lamia, Enemy(Sheet(level: 90, each: 300)));
        var weapon = battle.LoadoutOf(lamia).Primary;
        Assert.Equal(Longsword, weapon.Item?.Id);
        var (envious, sharper) = (battle.ValuesOf(lamia), battle.NumbersOf(lamia, weapon));
        battle.Fighters[1].Sheet = battle.Fighters[1].Sheet with { Hp = 0 };
        var (calm, plain) = (battle.ValuesOf(lamia), battle.NumbersOf(lamia, weapon));
        Assert.Equal(Math.Ceiling(calm.Attributes.Strength * 1.15), envious.Attributes.Strength);
        Assert.Equal(Math.Ceiling(calm.Attributes.Intelligence * 1.15), envious.Attributes.Intelligence);
        Assert.Equal(calm.Attributes.Vitality, envious.Attributes.Vitality);
        Assert.True(sharper.Power > plain.Power && sharper.Accuracy > plain.Accuracy, $"{sharper}, {plain}");
    }

    [Fact]
    public void ALamiaEnviesOnlyMoreMaximumHpThanItsOwn()
    {
        var lamia = Hero(Sheet("lamia"));
        var twin = Enemy(Sheet("lamia"));
        var battle = New(lamia, twin);
        Assert.Equal(lamia.MaxHp, twin.MaxHp);
        Assert.Equal(ActorRules.CurrentAttributes(lamia.Sheet, OldScenes.Rules.Sheets), battle.ValuesOf(lamia).Attributes);
    }

    [Fact]
    public void TheMaximaAreFixedWhenTheBattleStarts()
    {
        var hero = Hero(Sheet() with { Hp = 17, Mana = 3 });
        var enemy = Enemy(Sheet() with { Hp = 1, Mana = 0 });
        var battle = New(hero, enemy);
        // The hero comes as it is, an enemy full.
        Assert.Equal((17, 3), (hero.Sheet.Hp, hero.Sheet.Mana));
        Assert.Equal((enemy.MaxHp, enemy.MaxMana), ((double)enemy.Sheet.Hp, (double)enemy.Sheet.Mana));
        var before = battle.ValuesOf(hero);
        Assert.Equal((hero.MaxHp, hero.MaxMana), (before.MaxHp, before.MaxMana));
        hero.Effects = Bearing(new BattleEffect.AttributePercent(AttributeKeys.Vitality, 50), new BattleEffect.AttributePercent(AttributeKeys.Mind, 50));
        var after = battle.ValuesOf(hero);
        Assert.True(after.Attributes.Vitality > before.Attributes.Vitality);
        Assert.Equal((before.MaxHp, before.MaxMana), (after.MaxHp, after.MaxMana));
    }

    [Fact]
    public void AnEnemysTraitsRaiseItsMaxima()
    {
        var plain = Enemy();
        var tough = Enemy(traits: new() { MaxHpPercent = 50, MaxManaPercent = 25 }, id: "enemy-2");
        var sparkling = Enemy(traits: new() { MaxHpPercent = 50, Sparkling = true }, id: "enemy-3");
        var weaker = Enemy(traits: new() { MaxHpPercent = -50, MaxManaPercent = -50 }, id: "enemy-4");
        New(Hero(), plain, tough, sparkling, weaker);
        Assert.Equal((Math.Floor(plain.MaxHp!.Value * 1.5), Math.Floor(plain.MaxMana!.Value * 1.25)), (tough.MaxHp!.Value, tough.MaxMana!.Value));
        Assert.Equal((Math.Floor(plain.MaxHp.Value * 1.5 * 2), plain.MaxMana), (sparkling.MaxHp!.Value, sparkling.MaxMana));
        Assert.Equal((plain.MaxHp, plain.MaxMana), (weaker.MaxHp, weaker.MaxMana));
    }

    [Fact]
    public void AnEnemyWithoutArmourHasAHide()
    {
        var hero = Hero();
        var bare = Enemy();
        var young = Enemy(Sheet(level: 8), id: "enemy-2");
        var scaled = Enemy(traits: new() { BaseArmor = 90 }, id: "enemy-3");
        var armoured = Enemy(Wearing(Sheet(), new() { Armor = Chainmail }), id: "enemy-4");
        var battle = New(hero, bare, young, scaled, armoured);
        Assert.Equal((5, 25, 65, 110), (battle.ValuesOf(hero).Armor, battle.ValuesOf(bare).Armor, battle.ValuesOf(young).Armor, battle.ValuesOf(scaled).Armor));
        // Its armour lost in the battle grows no hide.
        Assert.True(battle.ValuesOf(armoured).Armor > 25);
        armoured.Sheet = armoured.Sheet with { Gear = null };
        Assert.Equal(5, battle.ValuesOf(armoured).Armor);
    }

    [Fact]
    public void AStanceRaisesOneDefenceAndHalvesTheOther()
    {
        var enemy = Enemy();
        var battle = New(Hero(), enemy);
        var evasion = battle.ValuesOf(enemy).Evasion;
        (double, double) Of(Stance stance, double armorFlat = 10, double evasionFlat = 4)
        {
            enemy.Effects = Bearing(new BattleEffect.DefenseFlat(DefenseKeys.Armor, armorFlat), new BattleEffect.DefenseFlat(DefenseKeys.Evasion, evasionFlat), new BattleEffect.Stanced(stance));
            var values = battle.ValuesOf(enemy);
            return (values.Armor, values.Evasion);
        }
        // The flat part comes after the stance and isn't changed by it: 25 × 1.5 = 37.5.
        Assert.Equal((35, evasion + 4), Of(Stance.None));
        Assert.Equal((37 + 10, Math.Floor(evasion * 0.5) + 4), Of(Stance.Guard));
        Assert.Equal((12 + 10, Math.Floor(evasion * 1.5) + 4), Of(Stance.Evade));
        Assert.Equal((0, 0), Of(Stance.None, -500, -500));
    }

    [Fact]
    public void ATimedPercentageRoundsTowardsItsOwnSide()
    {
        // 50 + 10 % is 56: the product is 55.00000000000001, on the old sheet too (GM5-P8).
        var hero = Hero(Sheet(each: 50) with { Race = null });
        var battle = New(hero, Enemy());
        double Strength(double percent)
        {
            hero.Effects = Percent(AttributeKeys.Strength, percent);
            return battle.ValuesOf(hero).Attributes.Strength;
        }
        Assert.Equal((50, 56, 51, 49, 0), (Strength(0), Strength(10), Strength(1), Strength(-1), Strength(-140)));
        double Armor(double percent)
        {
            hero.Effects = Bearing(new BattleEffect.DefensePercent(DefenseKeys.Armor, percent));
            return battle.ValuesOf(hero).Armor;
        }
        Assert.Equal((5, 6, 4, 0), (Armor(0), Armor(1), Armor(-1), Armor(-140)));
    }

    [Fact]
    public void PeaceAndBalanceKeepsItsBearersSpeed()
    {
        var hero = Hero(Wearing(Sheet(level: 40, each: 50), new() { PrimaryHand = PeaceAndBalance, OffHand = PeaceAndBalance }));
        var other = Hero(Sheet(level: 40, each: 50));
        double Speed(Fighter fighter, params TimedEffect[] effects)
        {
            var battle = New(fighter, Enemy());
            fighter.Effects = effects;
            return battle.ValuesOf(fighter).Attributes.Speed;
        }
        var slowed = Bearing(new BattleEffect.AttributePercent(AttributeKeys.Speed, 10), new BattleEffect.AttributePercent(AttributeKeys.Speed, -30));
        var (own, plain) = (Speed(hero), Speed(other));
        Assert.Equal(Math.Ceiling(own * 1.1), Speed(hero, slowed));
        Assert.Equal(Math.Floor(plain * 0.8), Speed(other, slowed));
        // Only Speed is safe.
        var weaker = New(hero, Enemy());
        hero.Effects = Percent(AttributeKeys.Dexterity, -20);
        Assert.True(weaker.ValuesOf(hero).Attributes.Dexterity < ActorRules.CurrentAttributes(hero.Sheet, OldScenes.Rules.Sheets).Dexterity);
    }

    [Fact]
    public void ATideTurnerCompassHelpsBelowHalfTheHp()
    {
        var hero = Hero(Wearing(Sheet(), new() { Artifact1 = TideTurnerCompass }));
        var battle = New(hero, Enemy());
        var half = (int)(hero.MaxHp!.Value / 2);
        double Evasion(int hp)
        {
            hero.Sheet = hero.Sheet with { Hp = hp };
            Assert.Equal(5, battle.ValuesOf(hero).Armor);
            return battle.ValuesOf(hero).Evasion;
        }
        var usual = Evasion((int)hero.MaxHp.Value);
        Assert.Equal((usual, usual + 10, usual + 10, usual), (Evasion(half + 1), Evasion(half - 1), Evasion(1), Evasion(0)));
    }

    [Fact]
    public void ALizardmanMindsEveryFoeThatStands()
    {
        var lizard = Hero(Sheet("lizardman"));
        var battle = New(lizard, Enemy(), Enemy(id: "enemy-2"), new Fighter("ally-1", "Ally", BattleSide.Party, Sheet()));
        var both = battle.ValuesOf(lizard).Evasion;
        battle.Fighters[2].Sheet = battle.Fighters[2].Sheet with { Hp = 0 };
        Assert.Equal(both - 2, battle.ValuesOf(lizard).Evasion);
        Assert.Equal(["enemy-1"], battle.FoesOf(lizard).Select(foe => foe.Id));
    }

    [Fact]
    public void AFighterStrikesWithWhatItHoldsOrItsOwnBody()
    {
        Loadout Of(ActorSheet sheet, string? natural = null)
        {
            var enemy = Enemy(sheet, new() { NaturalWeapon = natural });
            return New(Hero(), enemy).LoadoutOf(enemy);
        }
        Assert.Equal(("Unarmed", 1), (Of(Sheet()).Primary.Name, Of(Sheet()).Cost));
        Assert.Equal(("Claws", 1), (Of(Sheet("half-beast")).Primary.Name, Of(Sheet("half-beast")).Cost));
        var beast = Of(Sheet(), "beast-claws");
        Assert.Equal((false, 2, "natural-beast-claws"), (beast.Primary.Unarmed, beast.Cost, beast.Primary.Item!.Id));
        Assert.Equal("Unarmed", Of(Sheet(), "no-such-weapon").Primary.Name);
        // A held weapon goes before claws, one in the off hand alone too; two in one hand each strike both.
        var single = Of(Wearing(Sheet(), new() { OffHand = Longsword }), "beast-claws");
        Assert.Equal((Longsword, null), (single.Primary.Item!.Id, single.OffHand));
        Assert.Equal(Longsword, Of(Wearing(Sheet(), new() { PrimaryHand = Longsword, OffHand = Longsword })).OffHand?.Item?.Id);
    }

    [Fact]
    public void GodforgedPlateLetsNothingRaiseEvasion()
    {
        var hero = Hero(Wearing(Sheet(level: 40), new() { Armor = "armor-masterwork-godforged-plate-40-hfmyt-hmslk-hmbor-s1" }));
        var battle = New(hero, Enemy());
        hero.Effects = Bearing(new BattleEffect.DefenseFlat(DefenseKeys.Evasion, 30), new BattleEffect.Stanced(Stance.Evade));
        Assert.Equal(0, battle.ValuesOf(hero).Evasion);
    }

    [Fact]
    public void TheClassesPartCountsInABattle()
    {
        // A passive made up here: percentages with the permanent ones, flat amounts, then the caps.
        static FighterValues Values(params Effect[] effects)
        {
            var hero = Hero();
            var kit = new ClassKit { Passives = [new() { Id = "test:hide", Name = "Hide", Effects = [.. effects.Select(effect => new StandingEffect { Effect = effect })] }] };
            var rules = new BattleRules(ItemRulesTests.Rules, OldScenes.Rules.Sheets) { Classes = sheet => sheet.Level == hero.Sheet.Level ? kit : ClassKit.None };
            return new Battle(rules, [hero, Enemy(Sheet(level: 5))]).ValuesOf(hero);
        }
        var plain = Values();
        Assert.Equal(5, plain.Armor);
        var percent = Values(new DefensePermanentPercent { Target = DefenseKeys.Armor, Amount = 100 }, new DefensePermanentPercent { Target = DefenseKeys.Evasion, Amount = 50 });
        Assert.Equal((10, Math.Floor(plain.Evasion * 1.5)), (percent.Armor, percent.Evasion));
        var flat = Values(new ArmorFlat { Amount = 7 }, new EvasionFlat { Amount = 3 });
        Assert.Equal((12, plain.Evasion + 3), (flat.Armor, flat.Evasion));
        var capped = Values(new DefenseCap { Target = DefenseKeys.Armor, Amount = 2 }, new DefenseCap { Target = DefenseKeys.Evasion, Amount = 1 });
        Assert.Equal((2, 1), (capped.Armor, capped.Evasion));
    }

    [Fact]
    public void TheSameWeaponInBothHandsResistsOnce()
    {
        const string bloodyMary = "weapon-masterwork-bloody-mary-40-bbmyt-abrei-rtrei-s1";
        var enemy = Enemy(Wearing(Sheet(level: 40), new() { PrimaryHand = bloodyMary, OffHand = bloodyMary }));
        var battle = New(Hero(), enemy);
        Assert.Equal((15, 15, 0), (battle.ResistanceOf(enemy, "dark", false), battle.ResistanceOf(enemy, "blood", true), battle.ResistanceOf(enemy, "fire", true)));
    }

    [Fact]
    public void TheWeakestStillHaveNumbers()
    {
        // Bare hands do 1 at the least; an attribute a race takes below 0 is shown so, in a battle as on the sheet.
        var nobody = Hero(Sheet(each: 0) with { Race = null });
        var battle = New(nobody, Enemy());
        Assert.Equal(1, battle.NumbersOf(nobody, battle.LoadoutOf(nobody).Primary).Power);
        var troll = Hero(Sheet("troll", each: 0));
        var attributes = New(troll, Enemy()).ValuesOf(troll).Attributes;
        Assert.Contains(AttributeKeys.All, key => attributes[key] < 0);
        Assert.Equal(ActorRules.CurrentAttributes(troll.Sheet, SheetContext.Plain.WithRaces(SheetCases.ShippedRaces)), attributes);
    }

    [Fact]
    public void ACopyChangesApart()
    {
        var hero = Hero();
        var battle = New(hero, Enemy());
        var before = battle.ValuesOf(hero);
        var copy = battle.Copy();
        var twin = copy.Find("player")!;
        Assert.Equal(before, copy.ValuesOf(twin));
        twin.Sheet = twin.Sheet with { Hp = 1 };
        twin.Effects = Bearing(new BattleEffect.AttributePercent(AttributeKeys.Strength, 50), new BattleEffect.Stanced(Stance.Guard));
        copy.Find("enemy-1")!.Sheet = Sheet() with { Hp = 0 };
        Assert.NotEqual(before, copy.ValuesOf(twin));
        Assert.Equal(before, battle.ValuesOf(hero));
        Assert.Equal((100, Stance.None, 1), (hero.Sheet.Hp, hero.Stance, battle.FoesOf(hero).Count()));
    }

    [Fact]
    public void NoTwoFightersShareAnId()
    {
        var error = Assert.Throws<ArgumentException>(() => New(Hero(), Enemy(), Enemy()));
        Assert.Contains("enemy-1", error.Message);
        Assert.Null(New(Hero(), Enemy()).Find("enemy-2"));
    }
}
