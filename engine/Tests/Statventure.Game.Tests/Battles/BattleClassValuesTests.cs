using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;
using static Statventure.Game.Tests.ClassScenes;

namespace Statventure.Game.Tests;

/// <summary>
/// What classes make of a fighter's numbers, by hand (GM5 step A8): whom an effect that stands reaches, when it counts, and the
/// numbers <see cref="OldClassesTests"/>' scenes never show or have otherwise on purpose.
/// </summary>
public class BattleClassValuesTests
{
    const string PeaceAndBalance = "weapon-masterwork-peace-and-balance-100-elmyt-elsta-x-s3";

    static double Evasion(Battle battle, Fighter fighter) => battle.ValuesOf(fighter).Evasion;

    // Whether an effect that gives a lot of Evasion has reached them.
    static string Reached(Battle battle) => string.Join(' ', battle.Fighters.Where(fighter => Evasion(battle, fighter) > 5000).Select(fighter => fighter.Id));

    [Theory]
    [InlineData(StandingEffect.Self, "friend")]
    [InlineData(StandingEffect.AllAllies, "hero friend wolf")]
    [InlineData(StandingEffect.OtherAllies, "hero wolf")]
    [InlineData(StandingEffect.AllEnemies, "foe weak thrall")]
    [InlineData(StandingEffect.WeakerEnemies, "weak")]
    [InlineData(StandingEffect.Summons, "wolf")]
    public void AnEffectThatStandsReachesWhoItSays(string recipient, string reached)
    {
        var friend = Friend(Aura(recipient, new EvasionFlat { Amount = 10_000 }));
        // The wolf is somebody else's summon, and one of the enemies' reaches nobody here.
        var table = Begun(Hero(), friend, Friend(id: "wolf", summonedBy: "hero"), Foe(), Foe(id: "weak", level: 39), Foe(id: "thrall", summonedBy: "foe"));
        Assert.Equal(reached, Reached(table.Battle));
        // Fallen, it gives others nothing more.
        Hurt(friend, 0);
        Assert.Equal(recipient is StandingEffect.Self or StandingEffect.AllAllies ? "friend" : "", Reached(table.Battle));
    }

    [Fact]
    public void AnEffectForSomeRacesReachesThemAlone()
    {
        var table = Begun(Hero(Aura(StandingEffect.AllAllies, new EvasionFlat { Amount = 10_000 }, "wolf", "bear")), Friend(race: "wolf"), Friend(id: "man", race: "human"), Friend(id: "nobody"), Foe(race: "wolf"));
        Assert.Equal("friend", Reached(table.Battle));
    }

    // Whether a condition holds for a hero with a buckler, a sword and one artifact, beside a friend, before two foes, one a wolf.
    static bool Holds(EffectCondition condition, Action<Battle>? change = null, ActorEquipment? worn = null, params Fighter[] others)
    {
        var kit = new ClassKit { Passives = [new() { Id = "test:passive", Effects = [new() { Effect = new EvasionFlat { Amount = 10_000 }, While = condition }] }] };
        var hero = Hero(kit, worn ?? new() { PrimaryHand = Sword, OffHand = Buckler, Artifact1 = "artifact-thornknot-brooch-artifact" });
        var table = Begun([hero, .. others.Length > 0 ? others : [Friend(), Foe(race: "wolf"), Foe(id: "other")]]);
        change?.Invoke(table.Battle);
        return Evasion(table.Battle, hero) > 5000;
    }

    [Fact]
    public void AConditionAsksForWhatIsWorn()
    {
        Assert.True(Holds(new()));
        Assert.True(Holds(new() { ArmorTypes = ["heavy", "shield"] }));
        Assert.False(Holds(new() { ArmorTypes = ["heavy"] }));
        Assert.True(Holds(new() { NotArmorTypes = ["heavy"] }));
        Assert.False(Holds(new() { NotArmorTypes = ["heavy", "shield"] }));
        Assert.True(Holds(new() { WeaponType = "melee" }));
        Assert.False(Holds(new() { WeaponType = "ranged" }));
        Assert.True(Holds(new() { ArtifactsAtLeast = 1 }));
        Assert.False(Holds(new() { ArtifactsAtLeast = 2 }));
        // One sword or rapier, and nothing in the other hand.
        var fencer = new EffectCondition { Fencer = true };
        Assert.False(Holds(fencer));
        Assert.True(Holds(fencer, worn: new() { PrimaryHand = Sword }));
        Assert.True(Holds(fencer, worn: new() { PrimaryHand = Rapier }));
        Assert.False(Holds(fencer, worn: new() { PrimaryHand = Dagger }));
        Assert.False(Holds(fencer, worn: new() { PrimaryHand = Greatsword }));
        Assert.False(Holds(fencer, worn: new()));
        // Everything named must hold.
        Assert.False(Holds(new() { WeaponType = "melee", ArtifactsAtLeast = 2 }));
    }

    [Fact]
    public void AConditionAsksWhoStands()
    {
        Assert.True(Holds(new() { EnemyRaces = ["bear", "wolf"] }));
        Assert.False(Holds(new() { EnemyRaces = ["bear"] }));
        Assert.False(Holds(new() { EnemyRaces = ["wolf"] }, battle => Hurt(battle.Find("foe")!, 0)));
        Assert.True(Holds(new() { EnemiesAtLeast = 2 }));
        Assert.False(Holds(new() { EnemiesAtLeast = 3 }));
        Assert.True(Holds(new() { EnemiesAtMost = 2 }));
        Assert.False(Holds(new() { EnemiesAtMost = 1 }));
        // In a duel it has one to face, but two stand.
        static void Duel(Battle battle)
        {
            battle.Find("hero")!.Effects = [For(9, new BattleEffect.Duel("foe"))];
            battle.Find("foe")!.Effects = [For(9, new BattleEffect.Duel("hero"))];
        }
        Assert.True(Holds(new() { EnemiesAtMost = 1 }, Duel));
        Assert.True(Holds(new() { EnemiesAtLeast = 2 }, Duel));
        // A summon is no company.
        Assert.False(Holds(new() { Alone = true }));
        Assert.True(Holds(new() { Alone = true }, battle => Hurt(battle.Find("friend")!, 0)));
        Assert.True(Holds(new() { Alone = true }, null, null, Friend(id: "wolf", summonedBy: "hero"), Foe()));
    }

    [Fact]
    public void AConditionAsksForHpAndStance()
    {
        void ToHalf(Battle battle, int less) => Hurt(battle.Find("hero")!, Math.Floor(battle.Find("hero")!.MaxHp!.Value / 2) - less);
        // Below the share, not at it.
        Assert.False(Holds(new() { HpBelowPercent = 50 }));
        Assert.True(Holds(new() { HpBelowPercent = 50 }, battle => ToHalf(battle, 1)));
        Assert.False(Holds(new() { HpBelowPercent = 50 }, battle => ToHalf(battle, -1)));
        foreach (var (asked, taken, holds) in new[]
            {
                (EffectCondition.Guard, Stance.Guard, true), (EffectCondition.Guard, Stance.Evade, false), (EffectCondition.Evade, Stance.Evade, true), (EffectCondition.Evade, Stance.Guard, false),
                (EffectCondition.AnyStance, Stance.Guard, true), (EffectCondition.AnyStance, Stance.Evade, true), (EffectCondition.AnyStance, Stance.None, false), (EffectCondition.Guard, Stance.None, false),
            })
            Assert.Equal(holds, Holds(new() { Stance = asked }, battle =>
            {
                if (taken == Stance.Guard)
                    battle.Guard();
                else if (taken == Stance.Evade)
                    battle.Evade();
            }));
    }

    [Fact]
    public void TheWorldAnswersForItself()
    {
        var kit = new ClassKit { Passives = [new() { Id = "test:passive", Effects = [new() { Effect = new EvasionFlat { Amount = 10_000 }, While = new() { World = EffectCondition.River } }] }] };
        foreach (var (rules, holds) in new[] { (Rules, false), (RulesWith(what => what == EffectCondition.River), true), (RulesWith(what => what == EffectCondition.Forest), false) })
        {
            var hero = Hero(kit);
            var table = new ClassTable(rules, hero, Foe());
            table.Begin();
            Assert.Equal(holds, Evasion(table.Battle, hero) > 5000);
        }
    }

    [Fact]
    public void NothingThatAsksForHpCountsAsTheMaximaAreFixed()
    {
        // As the battle takes its fighters in nobody has a maximum yet.
        var kit = new ClassKit { Passives = [new() { Id = "test:passive", Effects = [new() { Effect = new MaxHpPercent { Amount = 50 }, While = new() { HpBelowPercent = 100 } }] }] };
        var (hero, plain, raised) = (Hero(kit), Hero(), Hero(Kit(new MaxHpPercent { Amount = 50 })));
        Hurt(hero, 1);
        Begun(hero, Foe());
        Begun(plain, Foe());
        Begun(raised, Foe());
        Assert.Equal(plain.MaxHp, hero.MaxHp);
        Assert.Equal(Math.Floor(plain.MaxHp!.Value * 1.5), raised.MaxHp);
    }

    [Fact]
    public void WhatEveryClassSaysOfBareHandsAndHeldWeapons()
    {
        WeaponNumbers Numbers(ActorEquipment worn, params Effect[] effects)
        {
            var hero = Hero(Kit(effects), worn);
            var battle = Begun(hero, Foe()).Battle;
            return battle.NumbersOf(hero, battle.LoadoutOf(hero).Primary);
        }
        var (fists, sword, staff) = (new ActorEquipment(), new ActorEquipment { PrimaryHand = Sword }, new ActorEquipment { PrimaryHand = Staff });
        var (bare, held, stick) = (Numbers(fists), Numbers(sword), Numbers(staff));
        // An amount for every weapon is one for what is held; one for bare hands is a staff's too. Percentages and Crit Rating are everybody's.
        Assert.Equal(bare.Power, Numbers(fists, new WeaponPowerFlat { Amount = 100 }).Power);
        Assert.Equal(held.Power + 100, Numbers(sword, new WeaponPowerFlat { Amount = 100 }).Power);
        Assert.Equal((1 + 100 + 15) * 0.5, Numbers(fists, new WeaponPowerFlat { Amount = 100, WeaponType = WeaponFit.Unarmed }).Power);
        Assert.Equal(stick.Power + 100, Numbers(staff, new WeaponPowerFlat { Amount = 100, WeaponType = WeaponFit.Unarmed }).Power);
        Assert.Equal(held.Power, Numbers(sword, new WeaponPowerFlat { Amount = 100, WeaponType = WeaponFit.Unarmed }).Power);
        Assert.Equal((bare.Accuracy, held.Accuracy + 40), (Numbers(fists, new WeaponHitFlat { Amount = 40 }).Accuracy, Numbers(sword, new WeaponHitFlat { Amount = 40 }).Accuracy));
        Assert.Equal(bare.Accuracy + 40, Numbers(fists, new WeaponHitFlat { Amount = 40, WeaponType = WeaponFit.Unarmed }).Accuracy);
        Assert.Equal(bare.Accuracy * 1.5, Numbers(fists, new WeaponHitPercent { Amount = 50, WeaponType = WeaponFit.Unarmed }).Accuracy);
        Assert.Equal((bare.CritRating + 7, held.CritRating + 7), (Numbers(fists, new WeaponCritFlat { Amount = 7 }).CritRating, Numbers(sword, new WeaponCritFlat { Amount = 7 }).CritRating));
        Assert.Equal(Math.Floor(16 * 2 * 0.5), Numbers(fists, new WeaponPowerPercent { Amount = 100 }).Power);
        Assert.Equal(Math.Floor(16 * 3 * 0.5), Numbers(fists, new WeaponPowerMultiplier { Amount = 3 }).Power);
        Assert.Equal((1 + 15 + 25) * 0.5, Numbers(fists, new WeaponScaling { Amount = 0.5, Stat = "mind", WeaponType = WeaponFit.Unarmed }).Power, 0.5);
        Assert.Equal(held.Power + 25, Numbers(sword, new WeaponScaling { Amount = 0.5, Stat = "mind" }).Power);
        // Two factors, each on what the one before left; none below nothing.
        Assert.Equal(Math.Floor(16 * 4 * 0.5), Numbers(fists, new WeaponPowerMultiplier { Amount = 2 }, new WeaponPowerMultiplier { Amount = 2 }).Power);
        Assert.Equal(1, Numbers(fists, new WeaponPowerMultiplier { Amount = -2 }).Power);
    }

    [Fact]
    public void NeverAndAlwaysForSomeWeapons()
    {
        WeaponNumbers Numbers(string? weapon, params Effect[] effects)
        {
            var hero = Hero(Kit(effects), new() { PrimaryHand = weapon });
            var battle = Begun(hero, Foe()).Battle;
            return battle.NumbersOf(hero, battle.LoadoutOf(hero).Primary);
        }
        foreach (var weapon in new[] { Sword, null })
        {
            Assert.Equal((true, 100.0), (Numbers(weapon, new WeaponHitAlways { WeaponType = "melee" }).AlwaysHits, Numbers(weapon, new WeaponHitAlways { WeaponType = "melee" }).Accuracy));
            Assert.False(Numbers(weapon, new WeaponHitAlways { WeaponType = "ranged" }).AlwaysHits);
            Assert.True(Numbers(weapon, new WeaponCritAlways { WeaponType = "melee" }).AlwaysCrits);
            Assert.False(Numbers(weapon, new WeaponCritAlways { WeaponType = "ranged" }).AlwaysCrits);
            // Never goes before always.
            var never = Numbers(weapon, new WeaponCritAlways(), new WeaponCritDisabled());
            Assert.Equal((false, 0.0), (never.AlwaysCrits, never.CritChance));
        }
        Assert.True(Numbers(Bow, new WeaponCritAlways { WeaponType = "one-handed-or-bow" }).AlwaysCrits);
        Assert.True(Numbers(Dagger, new WeaponCritAlways { WeaponType = "one-handed-or-bow" }).AlwaysCrits);
        Assert.False(Numbers(Greatsword, new WeaponCritAlways { WeaponType = "one-handed-or-bow" }).AlwaysCrits);
        Assert.False(Numbers(Bow, new WeaponCritAlways { WeaponType = "one-handed" }).AlwaysCrits);
        Assert.True(Numbers(Bow, new WeaponCritAlways { WeaponType = "ranged" }).AlwaysCrits);
        Assert.False(Numbers(Bow, new WeaponCritAlways { WeaponType = "melee" }).AlwaysCrits);
        Assert.False(Numbers(Sword, new WeaponCritAlways { WeaponType = "bow" }).AlwaysCrits);
    }

    [Fact]
    public void WhatWeaponAClassMeans()
    {
        var sword = Rules.Items.Get(Sword)!;
        GameItem Of(string type, int? handed = 1, string name = "Thing", string category = "weapon") =>
            sword with { Name = name, Category = category, Type = type, Forge = handed is { } hands ? (ForgeWeaponItem)sword.Forge! with { Handed = hands } : null };
        // However it is written; a wand and a staff are melee weapons.
        Assert.All(new[] { "melee", " Melee ", "meele", "magic-wand", "spell-staff", "", "all" }, wanted => Assert.True(WeaponFit.Fits(wanted, Of("melee")), wanted));
        // A bow by its type or its name, and not everything that is thrown.
        Assert.All(new[] { Of("bow"), Of("shortbow"), Of("longbow", 2), Of("ranged", 2, "Warbow") }, bow => Assert.True(WeaponFit.Fits("bow", bow) && WeaponFit.Fits("ranged", bow) && WeaponFit.Fits("one-handed-or-bow", bow), bow.Type));
        var knives = Of("ranged", 2, "Throwing Knives");
        Assert.Equal((false, true, false), (WeaponFit.Fits("bow", knives), WeaponFit.Fits("ranged", knives), WeaponFit.Fits("one-handed-or-bow", knives)));
        Assert.False(WeaponFit.Fits("bow", Of("melee", name: "Elbow Blade")));
        Assert.Equal((true, true, false), (WeaponFit.Fits("one-handed", Of("melee", null)), WeaponFit.Fits("one-handed", Of("melee")), WeaponFit.Fits("one-handed", Of("melee", 2))));
        // A fencer's: a sword or a rapier in one hand.
        Assert.Equal((true, true, false, false, false), (WeaponFit.IsFencers(Of("melee", name: "Longsword")), WeaponFit.IsFencers(Of("melee", name: "Rapier")), WeaponFit.IsFencers(Of("melee", name: "Mace")), WeaponFit.IsFencers(Of("melee", 2, "Greatsword")), WeaponFit.IsFencers(null)));
        Assert.False(WeaponFit.IsFencers(Of("melee", name: "Swordbreaker", category: "armor")));
        // Nothing is so in the world until somebody says it.
        Assert.False(new BattleRules(Rules.Items, Rules.Sheets).World(EffectCondition.Day));
    }

    [Fact]
    public void ABeastsOwnWeaponIsStruckWithWhileNothingIsHeld()
    {
        var kit = Kit(new NaturalWeapon { Weapon = "beast-claws" }, new WeaponPowerFlat { Amount = 1000, WeaponType = WeaponFit.Natural });
        var (beast, armed) = (Hero(kit, new()), Hero(kit));
        var claws = Begun(beast, Foe()).Battle;
        Assert.Equal("natural-beast-claws", claws.LoadoutOf(beast).Primary.Item!.Id.Split("-l")[0]);
        Assert.InRange(Power(claws, beast), 1000, 2000);
        var sword = Begun(armed, Foe()).Battle;
        Assert.Equal(Sword, sword.LoadoutOf(armed).Primary.Item!.Id);
        Assert.InRange(Power(sword, armed), 1, 999);
    }

    [Fact]
    public void AttributesRiseInTheOldOrder()
    {
        double Strength(params Effect[] effects)
        {
            var hero = Hero(Kit(effects));
            var battle = Begun(hero, Foe(), Foe(id: "other")).Battle;
            return battle.ValuesOf(hero).Attributes.Strength;
        }
        // The permanent ones are one sum with the sheet's; each that is timed in kind is a step of its own, rounded up, a loss down.
        Assert.Equal(60, Strength(new AllStatsPermanentPercent { Amount = 10 }, new StatPermanentPercent { Target = "strength", Amount = 10 }));
        Assert.Equal(56, Strength(new StatPercent { Target = "strength", Amount = 5 }, new StatPercent { Target = "strength", Amount = 5 }));
        Assert.Equal(63, Strength(new AllStatsPercent { Amount = 15 }, new AllStatsPercent { Amount = 10 }));
        Assert.Equal(48, Strength(new StatPercent { Target = "strength", Amount = -3 }));
        Assert.Equal(50, Strength(new StatPercent { Target = "mind", Amount = 10 }));
        Assert.Equal(55, Strength(new StatPermanentPercentPerEnemy { Target = "strength", Amount = 5 }));
        // Its first turn has begun, one of at most three.
        Assert.Equal(60, Strength(new CombatAllStatsPercentPerTurn { Amount = 20, MaximumTurns = 3 }));
        Assert.Equal(50, Strength(new CombatAllStatsPercentPerTurn { Amount = 10, MaximumTurns = 0 }));
        // The enemies' loss first (47.5, 47), then one's own (51.7, 52); the other way round it would be 53.
        var weakened = Hero(Kit(new StatPercent { Target = "strength", Amount = 10 }));
        Assert.Equal(52, Begun(weakened, Foe(Aura(StandingEffect.AllEnemies, new StatPercent { Target = "strength", Amount = -5 }))).Battle.ValuesOf(weakened).Attributes.Strength);
    }

    [Fact]
    public void AttributesByTurnsClassesAndGold()
    {
        var kit = Kit(new CombatAllStatsPercentPerTurn { Amount = 10, MaximumTurns = 2 });
        var hero = Hero(kit);
        var table = Begun(hero, Foe());
        table.UntilTurnOf(hero);
        table.UntilTurnOf(hero);
        Assert.Equal((3, 60.0), (hero.Turns, table.Battle.ValuesOf(hero).Attributes.Strength));

        // Two of its classes have come to level 3.
        hero = Hero(Kit(new AllStatsPermanentPercentPerClassLevel { Amount = 10, MinimumLevel = 3 }) with { Levels = new Dictionary<string, int> { ["monk"] = 3, ["bard"] = 2, ["mage"] = 7 } });
        Assert.Equal(60, Begun(hero, Foe()).Battle.ValuesOf(hero).Attributes.Strength);

        // Two percent for every five gold held, six at the most.
        double Rich(int gold)
        {
            var hero = Hero(Kit(new CombatAllStatsPercentPerGold { Amount = 2, GoldPerStep = 5, Maximum = 6 }), purse: new() { Gold = gold });
            return Begun(hero, Foe()).Battle.ValuesOf(hero).Attributes.Strength;
        }
        Assert.Equal([50, 51, 52, 53, 53], new[] { 4, 5, 10, 15, 90 }.Select(Rich));
    }

    [Fact]
    public void WhoHoldsPeaceAndBalanceLosesNoSpeedToAnAura()
    {
        double Speed(string held, double percent)
        {
            var hero = Hero(null, new() { PrimaryHand = held });
            return Begun(hero, Foe(Aura(StandingEffect.AllEnemies, new StatPercent { Target = "speed", Amount = percent }))).Battle.ValuesOf(hero).Attributes.Speed;
        }
        Assert.Equal((30, 60, 90), (Speed(Staff, -50), Speed(PeaceAndBalance, -50), Speed(PeaceAndBalance, 50)));
    }

    [Fact]
    public void AnAllysArtifactsLendAShare()
    {
        // Titan's Band is worth 18 % of 50 Strength: the bearer has all of it, the friend half, rounded down.
        (double Bearer, double Friend, double Foe) Strengths(params Effect[] own)
        {
            var kit = new ClassKit { Passives = [.. Aura(StandingEffect.AllAllies, new ShareArtifactStatsPercent { Amount = 50 }).Passives, .. Kit(own).Passives] };
            var battle = Begun(Hero(kit, new() { PrimaryHand = Sword, Artifact1 = "artifact-titans-band-artifact" }), Friend(), Foe()).Battle;
            double Of(string id) => battle.ValuesOf(battle.Find(id)!).Attributes.Strength;
            return (Of("hero"), Of("friend"), Of("foe"));
        }
        Assert.Equal((59, 54, 50), Strengths());
        // A class that makes its artifacts worth twice as much lends twice as much.
        Assert.Equal((68, 59, 50), Strengths(new ArtifactStatPowerPercent { Amount = 100 }));
    }

    [Fact]
    public void ArmorEvasionAndTheirCaps()
    {
        double Armor(double armor, params Effect[] effects)
        {
            var hero = Hero(Kit([new ArmorFlat { Amount = armor }, .. effects]));
            return Begun(hero, Foe()).Battle.ValuesOf(hero).Armor;
        }
        Assert.Equal(200, Armor(200));
        // A permanent percentage is of what is worn, not of a flat amount.
        Assert.Equal(200, Armor(200, new DefensePermanentPercent { Target = "armor", Amount = 50 }));
        // What stands on it as a timed one would is taken last, rounded down, before the caps.
        Assert.Equal((300, 36), (Armor(200, new DefensePercent { Target = "armor", Amount = 50 }), Armor(33, new DefensePercent { Target = "armor", Amount = 10 })));
        Assert.Equal(200, Armor(200, new DefensePercent { Target = "evasion", Amount = 50 }));
        Assert.Equal(0, Armor(200, new DefensePercent { Target = "armor", Amount = -150 }));
        Assert.Equal(120, Armor(200, new DefensePercent { Target = "armor", Amount = 50 }, new DefenseCap { Target = "armor", Amount = 150 }, new DefenseCap { Target = "armor", Amount = 120 }));
    }

    [Fact]
    public void WornArmourOfATypeIsWorthMore()
    {
        (double Armor, double Evasion) Worn(string armour, params Effect[] effects)
        {
            var hero = Hero(Kit([new EvasionFlat { Amount = 1000 }, .. effects]), new() { Armor = armour });
            var values = Begun(hero, Foe()).Battle.ValuesOf(hero);
            return (values.Armor, values.Evasion);
        }
        var (plate, leather) = (Worn(Plate), Worn(Leather));
        Assert.True(plate.Armor > 0 && leather.Armor > 0);
        Assert.Equal(plate.Armor * 2, Worn(Plate, new EquipmentArmorPercent { Amount = 100 }).Armor, 1.0);
        Assert.Equal(plate.Armor * 2, Worn(Plate, new EquipmentArmorPercent { Amount = 100, ArmorType = "heavy" }).Armor, 1.0);
        Assert.Equal(plate.Armor * 1.5, Worn(Plate, new DefensePermanentPercent { Target = "armor", Amount = 50 }).Armor, 1.0);
        Assert.Equal(leather.Armor, Worn(Leather, new EquipmentArmorPercent { Amount = 100, ArmorType = "heavy" }).Armor);
        // Plate takes Evasion; half of it is spared, or all of it and no more.
        var lost = Worn(Leather).Evasion - plate.Evasion;
        Assert.True(lost > 0);
        var (half, all, more) = (Worn(Plate, new HeavyArmorEvasionPenaltyReduction { Amount = 50 }).Evasion, Worn(Plate, new HeavyArmorEvasionPenaltyReduction { Amount = 100 }).Evasion, Worn(Plate, new HeavyArmorEvasionPenaltyReduction { Amount = 300 }).Evasion);
        Assert.Equal((half - plate.Evasion) * 2, all - plate.Evasion, 1.0);
        Assert.Equal(all, more);
        Assert.Equal(leather.Evasion, Worn(Leather, new HeavyArmorEvasionPenaltyReduction { Amount = 100 }).Evasion);
    }

    [Fact]
    public void AStanceIsWorthMore()
    {
        (double Guarding, double Evading) In(Stance stance, params Effect[] effects)
        {
            var hero = Hero(Kit([new ArmorFlat { Amount = 200 }, new EvasionFlat { Amount = 1000 }, .. effects]));
            var table = Begun(hero, Foe());
            table.Do(battle => stance == Stance.Guard ? battle.Guard() : battle.Evade());
            var values = table.Battle.ValuesOf(hero);
            return (values.Armor, values.Evasion);
        }
        var bonus = new StanceBonusPercent { Amount = 50 };
        Assert.Equal((300, 400), (In(Stance.Guard).Guarding, In(Stance.Guard, bonus).Guarding));
        Assert.Equal(In(Stance.Guard).Evading, In(Stance.Guard, bonus).Evading);
        Assert.Equal(In(Stance.Evade).Evading / 1.5 * 2, In(Stance.Evade, bonus).Evading, 1.0);
        Assert.Equal(100, In(Stance.Evade, bonus).Guarding);
    }

    [Fact]
    public void TurnsComeFasterAndHoldMore()
    {
        // Speed 30 with 150 percent more on the meter is quicker than 60, but only there.
        var slow = Friend(Kit(new TurnMeterGainPercent { Amount = 150 }));
        var battle = Begun(slow, Foe(speed: 60)).Battle;
        Assert.Equal((slow, 30.0), (battle.Current, battle.ValuesOf(slow).Attributes.Speed));
        // Action Points: whole ones, before what lasts on it.
        var hero = Hero(Kit(new TurnStartAp { Amount = 1.6 }, new TurnStartAp { Amount = 0.6 }));
        Assert.Equal(7, Begun(hero, Foe()).Battle.ActionPoints);
        // Traps: one more may lie.
        hero = Hero(Kit(new TrapLimitFlat { Amount = 2 }));
        Assert.Equal(3, Begun(hero, Foe()).Battle.TrapLimitOf(hero));
    }

    [Fact]
    public void ResistancesOfOneOfSomeAndOfAll()
    {
        double Resists(Effect effect, string element, bool spell = false)
        {
            var hero = Hero(Kit(effect));
            return Begun(hero, Foe()).Battle.ResistanceOf(hero, element, spell);
        }
        Assert.Equal((20, 0), (Resists(new ElementResistancePercent { Amount = 20, Element = "fire" }, "fire"), Resists(new ElementResistancePercent { Amount = 20, Element = "fire" }, "ice")));
        Assert.Equal((20, 0), (Resists(new ElementResistancePercent { Amount = 20, Elements = ["fire", "ice"] }, "ice"), Resists(new ElementResistancePercent { Amount = 20, Elements = ["fire", "ice"] }, "wind")));
        Assert.Equal((20, 20), (Resists(new ElementResistancePercent { Amount = 20 }, "ice"), Resists(new ElementResistancePercent { Amount = 20, Element = "all" }, "ice")));
        // Less damage from spells is resistance to them, and to them alone.
        var ward = new IncomingSpellDamagePercent { Amount = -30, Element = "fire" };
        Assert.Equal((30, 0, 0), (Resists(ward, "fire", spell: true), Resists(ward, "fire"), Resists(ward, "ice", spell: true)));
        Assert.Equal(30, Resists(new IncomingSpellDamagePercent { Amount = -30 }, "ice", spell: true));
    }
}
