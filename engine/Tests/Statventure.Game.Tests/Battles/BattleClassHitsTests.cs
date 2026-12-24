using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using static Statventure.Game.Tests.ClassScenes;

namespace Statventure.Game.Tests;

/// <summary>
/// What classes do to a blow and what a blow sets off, by hand (GM5 step A8): each kind's part of the damage, the chances, and what
/// follows a hit, a miss or a lasting ward, with the draws each takes.
/// </summary>
public class BattleClassHitsTests
{
    // A blow of a hero with this does the power of its weapon times a factor to a foe without Armor.
    static void Does(double factor, ClassKit? kit = null, ClassKit? foes = null, string? race = null, Action<Battle>? change = null, string? weapon = Sword, params Fighter[] others)
    {
        var (hero, foe) = (Hero(kit, new() { PrimaryHand = weapon }), Foe(foes, race: race));
        var table = Begun([hero, foe, .. others]);
        change?.Invoke(table.Battle);
        var power = Power(table.Battle, hero);
        Assert.InRange(power, 60, 1000);
        Assert.Equal(Math.Floor(power * factor), table.Blow(foe));
    }

    static ClassSkill Heals(double amount, string recipient) => ClassScenes.Does(To(recipient, new Heal { Amount = amount }));

    static ClassKit OfClass(string id) => new() { Levels = new Dictionary<string, int> { [id] = 1, ["lapsed"] = 0 } };

    [Fact]
    public void ABlowIsAsStrongAsItsWeapon() => Does(1);

    [Fact]
    public void WhatAFighterDoesMoreIsOneSum()
    {
        Does(1.1, Kit(new OutgoingAttackDamagePercent { Amount = 10 }));
        Does(1.1, Kit(new OutgoingAttackDamagePercent { Amount = 10, AttackKinds = ["melee", "spell"] }));
        Does(1, Kit(new OutgoingAttackDamagePercent { Amount = 10, AttackKinds = ["ranged", "spell"] }));
        Does(1.1, Kit(new OutgoingAttackDamagePercent { Amount = 10, AttackKinds = ["ranged"] }), weapon: Bow);
        Does(1.5, Kit(new OutgoingAttackDamagePercent { Amount = 10 }, new OutgoingAttackDamagePercent { Amount = 40 }));
        // For each enemy that stands, two at the most.
        Does(1.1, Kit(new OutgoingDamagePercentPerEnemy { Amount = 10, MaximumEnemies = 2 }));
        Does(1.2, Kit(new OutgoingDamagePercentPerEnemy { Amount = 10, MaximumEnemies = 2 }), others: [Foe(id: "second"), Foe(id: "third")]);
        // Below the share of its HP, not at it.
        var low = new DamagePercentVsLowHp { Amount = 30, ThresholdPercent = 35 };
        Does(1, Kit(low));
        Does(1, Kit(low with { ThresholdPercent = 100 }));
        Does(1.3, Kit(low), change: battle => Hurt(battle.Find("foe")!, battle.Find("foe")!.MaxHp!.Value * 0.35 - 1));
        // Stunned, or its last turn was lost to one.
        var stunned = Kit(new DamagePercentVsStunned { Amount = 30 });
        Does(1, stunned);
        Does(1.3, stunned, change: battle => battle.Find("foe")!.Effects = [For(9, new BattleEffect.Stun())]);
        Does(1.3, stunned, change: battle => (battle.Find("foe")!.Turns, battle.Find("foe")!.LastLostTurn) = (3, 3));
        Does(1, stunned, change: battle => (battle.Find("foe")!.Turns, battle.Find("foe")!.LastLostTurn) = (4, 3));
    }

    [Fact]
    public void WhatIsAgainstSomeMultipliesTheRest()
    {
        var kit = Kit(new DamagePercentVsRace { Amount = 20, RaceIds = ["undead", "wolf"] }, new DamagePercentVsClass { Amount = 30, ClassIds = ["demon"] }, new OutgoingAttackDamagePercent { Amount = 100 });
        Does(2, kit);
        Does(2 * 1.2, kit, race: "wolf");
        Does(2 * 1.3, kit, OfClass("demon"));
        Does(2 * 1.5, kit, OfClass("demon"), "wolf");
        // A class it no longer has a level in is none.
        Does(2, Kit(new DamagePercentVsClass { Amount = 30, ClassIds = ["lapsed"] }, new OutgoingAttackDamagePercent { Amount = 100 }), OfClass("demon"));
        // A weapon's own are one sum of the strike's.
        Does(1.25, Kit(new WeaponPowerPercentVsRace { Amount = 25, RaceIds = ["wolf"] }), race: "wolf");
        Does(1, Kit(new WeaponPowerPercentVsRace { Amount = 25, RaceIds = ["bear"] }), race: "wolf");
        Does(1.55, Kit(new WeaponPowerPercentVsRace { Amount = 25, RaceIds = ["wolf"] }, new WeaponPowerPercentVsClass { Amount = 30, ClassIds = ["demon"] }), OfClass("demon"), "wolf");
    }

    [Fact]
    public void TheLessItHasTakenTheMore()
    {
        foreach (var effect in new Effect[] { new DamagePercentByUntouched { Amount = 40, CutoffPercent = 50 }, new WeaponPowerPercentByUntouched { Amount = 40, CutoffPercent = 50 } })
        {
            Does(1.4, Kit(effect));
            Does(1.2, Kit(effect), change: battle => battle.Find("hero")!.DamageSum = battle.Find("hero")!.MaxHp!.Value / 4);
            Does(1, Kit(effect), change: battle => battle.Find("hero")!.DamageSum = battle.Find("hero")!.MaxHp!.Value);
        }
    }

    [Fact]
    public void TheFirstBlowTheFirstTurnAndTheSameTargetAgain()
    {
        var hero = Hero(Kit(new FirstAttackDamagePercent { Amount = 50 }), new() { PrimaryHand = Dagger, OffHand = Dagger });
        var foe = Foe();
        var table = Begun(hero, foe);
        var power = Power(table.Battle, hero);
        // Of the first attack the first blow alone, and no other attack's.
        Assert.Equal([Math.Floor(power * 1.5), Math.Floor(power * 0.25)], Losses(table.Do(battle => battle.Attack(foe), [.. Lands, .. Lands]), "foe").Select(lost => lost.Amount));
        Assert.Equal(power, Losses(table.Do(battle => battle.Attack(foe), [.. Lands, .. Lands]), "foe")[0].Amount);
        // Whoever didn't attack in its first turn has missed it.
        (hero, foe) = (Hero(Kit(new FirstAttackDamagePercent { Amount = 50 })), Foe());
        table = Begun(hero, foe);
        table.UntilTurnOf(hero);
        Assert.Equal(Power(table.Battle, hero), table.Blow(foe));

        // Before the foe has had a turn.
        (hero, foe) = (Hero(Kit(new WeaponDamageBeforeFirstTurnPercent { Amount = 50 })), Foe());
        table = Begun(hero, foe);
        Assert.Equal(Math.Floor(Power(table.Battle, hero) * 1.5), table.Blow(foe));
        table.UntilTurnOf(hero);
        Assert.Equal(Power(table.Battle, hero), table.Blow(foe));

        // Whom it attacked in the turn before, hit or miss; not in this one, nor in the one before that.
        (hero, foe) = (Hero(Kit(new RepeatTargetDamagePercent { Amount = 50 })), Foe());
        var other = Foe(id: "other");
        table = Begun(hero, foe, other);
        power = Power(table.Battle, hero);
        Assert.Equal((0, power), (table.Blow(foe, Misses), table.Blow(foe)));
        table.UntilTurnOf(hero);
        Assert.Equal((Math.Floor(power * 1.5), power), (table.Blow(foe), table.Blow(other)));
        table.UntilTurnOf(hero);
        table.UntilTurnOf(hero);
        Assert.Equal(power, table.Blow(foe));
    }

    [Fact]
    public void ArmorPierceAndCriticalDamage()
    {
        var own = 0.0;
        double Against(double armor, double[] draws, params Effect[] effects)
        {
            var (hero, foe) = (Hero(Kit(effects)), Foe(Kit(new ArmorFlat { Amount = armor })));
            var table = Begun(hero, foe);
            own = table.Battle.LoadoutOf(hero).Primary.Item!.ArmorPierce;
            return table.Blow(foe, draws) / Power(table.Battle, hero);
        }
        // 100 Armor lets a third through; half of it ignored a half: beside what the weapon ignores itself.
        Assert.Equal(100 / (100 + 2 * (100 - own)), Against(100, Lands), 0.01);
        Assert.Equal(100 / (100 + 2 * (50 - own)), Against(100, Lands, new WeaponArmorPiercePercent { Amount = 50 }), 0.01);
        Assert.Equal(1, Against(100, Lands, new WeaponArmorPiercePercent { Amount = 70, WeaponType = "melee" }, new WeaponArmorPiercePercent { Amount = 70 }), 0.01);
        Assert.Equal(100 / (100 + 2 * (100 - own)), Against(100, Lands, new WeaponArmorPiercePercent { Amount = 50, WeaponType = "ranged" }), 0.01);
        var critical = Against(0, [0, 0]);
        Assert.Equal(critical + 0.2, Against(0, [0, 0], new CritDamagePercent { Amount = 20 }), 0.02);
        Assert.Equal(1, Against(0, Lands, new CritDamagePercent { Amount = 100 }));
        // A hit that is always critical takes no draw for it.
        Assert.Equal(critical, Against(0, [0], new WeaponCritAlways()));
    }

    [Fact]
    public void ChancesOfAHit()
    {
        StrikeOutlook Outlook(ClassKit? hero = null, ClassKit? foe = null, string weapon = Sword, Action<Battle>? change = null)
        {
            var (by, on) = (Hero(hero, new() { PrimaryHand = weapon }), Foe(foe));
            var table = Begun(by, on);
            change?.Invoke(table.Battle);
            return table.Battle.OutlookOf(by, on)[0];
        }
        // A tenth of the Accuracy lost against it, of ranged weapons' alone.
        double Chance(double accuracy, double evasion) => CombatRules.HitChance(accuracy, evasion);
        var numbers = Begun(Hero(worn: new() { PrimaryHand = Bow }), Foe()).Battle;
        var accuracy = numbers.NumbersOf(numbers.Fighters[0], numbers.LoadoutOf(numbers.Fighters[0]).Primary).Accuracy;
        var evasive = new EvasionFlat { Amount = 400 };
        var evasion = Begun(Hero(), Foe(Kit(evasive))).Battle is var there ? there.ValuesOf(there.Fighters[1]).Evasion : 0;
        Assert.Equal(Chance(accuracy, evasion / 2), Outlook(null, Kit(evasive), Bow).HitPercent);
        Assert.Equal(Chance(accuracy * 0.5, evasion / 2), Outlook(null, Kit(evasive, new IncomingWeaponHitPercent { Amount = -50, WeaponType = "ranged" }), Bow).HitPercent);
        Assert.Equal(Outlook(null, Kit(evasive)).HitPercent, Outlook(null, Kit(evasive, new IncomingWeaponHitPercent { Amount = -50, WeaponType = "ranged" })).HitPercent);
        // Its own percentage adds up with what lasts on it; what the target's class says multiplies.
        Assert.Equal(Chance(accuracy * 1.5 * 0.5, evasion / 2), Outlook(null, Kit(evasive, new IncomingWeaponHitPercent { Amount = -50 }), Bow, battle => battle.Fighters[0].Effects = [For(9, new BattleEffect.AccuracyPercent(50))]).HitPercent);
        // One for ranged weapons alone is for those.
        foreach (var (ranged, factor) in new[] { (true, 1.5), (false, 1) })
            Assert.Equal(Chance(accuracy * factor, evasion / 2), Outlook(null, Kit(evasive), Bow, battle => battle.Fighters[0].Effects = [For(9, new BattleEffect.AccuracyPercent(50, ranged))]).HitPercent);
        // Never misses, always critical, never critical.
        Assert.Equal(100, Outlook(Kit(new WeaponHitAlways()), Kit(evasive)).HitPercent);
        Assert.Equal(100, Outlook(null, Kit(evasive, new IncomingWeaponHitAlways())).HitPercent);
        Assert.Equal((100, 0), (Outlook(Kit(new WeaponCritAlways())).CriticalPercent, Outlook(Kit(new WeaponCritDisabled())).CriticalPercent));
        // What always hits takes no draw for it.
        var (hero, foe) = (Hero(), Foe(Kit(evasive, new IncomingWeaponHitAlways())));
        Assert.NotEqual(0, Begun(hero, foe).Blow(foe, 0.999));
        // Fewer enemies, more Accuracy.
        Assert.Equal(Chance(Math.Floor(accuracy * 1.2), evasion / 2), Outlook(Kit(new WeaponHitPercentPerEnemy { Amount = 30, ReductionPerEnemy = 10, Minimum = 5 }), Kit(evasive), Bow).HitPercent, 1.0);
    }

    [Fact]
    public void WhatTheTargetTakesLess()
    {
        Does(0.7, foes: Kit(new IncomingAttackDamagePercent { Amount = -30 }));
        Does(0.7, foes: Kit(new IncomingAttackDamagePercent { Amount = -30, AttackKinds = ["melee"] }));
        Does(1, foes: Kit(new IncomingAttackDamagePercent { Amount = -30, AttackKinds = ["ranged", "spell"] }));
        Does(0.4, foes: Kit(new IncomingAttackDamagePercent { Amount = -30 }, new IncomingAttackDamagePercent { Amount = -30 }));
        Does(0.75, OfClass("demon"), Kit(new IncomingDamagePercentVsClass { Amount = -25, ClassIds = ["demon"] }));
        Does(1, OfClass("demon"), Kit(new IncomingDamagePercentVsClass { Amount = -25, ClassIds = ["lich"] }));
        // The hero's race isn't one.
        Does(1, foes: Kit(new IncomingRaceDamagePercent { Amount = -25, RaceIds = ["wolf"] }));
        var (hero, foe) = (Hero(race: "wolf"), Foe(Kit(new IncomingRaceDamagePercent { Amount = -25, RaceIds = ["wolf"] }, new IncomingSpellDamagePercentVsRace { Amount = -25, RaceIds = ["wolf"] })));
        var table = Begun(hero, foe);
        Assert.Equal(Math.Floor(Power(table.Battle, hero) * 0.75), table.Blow(foe));
    }

    [Fact]
    public void WhatLowersAllDamageLowersThornsToo()
    {
        // Thorns come back as a share, without Armor and resistance; what is said of melee attacks isn't said of them.
        double Pricked(params Effect[] effects)
        {
            var (hero, foe) = (Hero(Kit(effects)), Foe(worn: new() { Artifact1 = "artifact-thornknot-brooch-artifact" }));
            return Losses(Begun(hero, foe).Do(battle => battle.Attack(foe), Lands), "hero").Sum(lost => lost.Amount);
        }
        var pricked = Pricked();
        Assert.True(pricked >= 4);
        Assert.Equal(Math.Floor(pricked / 2), Pricked(new IncomingAttackDamagePercent { Amount = -50 }));
        Assert.Equal(pricked, Pricked(new IncomingAttackDamagePercent { Amount = -50, AttackKinds = ["melee"] }));
    }

    [Fact]
    public void AWardForSomeHitsIsUsedUpByThem()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(hero, foe);
        var power = Power(table.Battle, hero);
        TimedEffect Ward(int hits, params string[] kinds) => new("ward", "Ward", new BattleEffect.Held(new IncomingAttackDamagePercent { Amount = -50, AttackKinds = kinds }, hits));
        // Two hits of a kind it is about; a miss is none.
        foe.Effects = [Ward(2, "melee"), Ward(1, "spell") with { Key = "other" }];
        Assert.Equal((Math.Floor(power / 2), 0, 1), (table.Blow(foe), table.Blow(foe, Misses), ((BattleEffect.Held)foe.Effects[0].Effect).Hits));
        table.UntilTurnOf(hero);
        Assert.Equal((Math.Floor(power / 2), power), (table.Blow(foe), table.Blow(foe)));
        Assert.Equal("other", Assert.Single(foe.Effects).Key);
    }

    // ---------- Chance ----------

    [Fact]
    public void LuckAddsToAnyHit()
    {
        // 50 Luck: half a point a chance is 25 %, and between 25 and 75 percent more.
        var kit = Kit(new RandomDamagePercent { ChancePerLuck = 0.5, MinimumPerLuck = 0.5, MaximumPerLuck = 1.5 });
        double Lucky(params double[] draws)
        {
            var (hero, foe) = (Hero(kit), Foe());
            var table = Begun(hero, foe);
            return table.Blow(foe, [.. Lands, .. draws]) / Power(table.Battle, hero);
        }
        Assert.Equal(1, Lucky(0.26));
        Assert.Equal(1.25, Lucky(0.24, 0), 0.02);
        Assert.Equal(1.5, Lucky(0.24, 0.5), 0.02);
        var (lucky, struck) = (Hero(kit), Foe());
        Assert.Equal(new PowerReleased("hero", 50, new(CauseKind.Class, "test:passive", "Passive")), Begun(lucky, struck).Do(battle => battle.Attack(struck), [.. Lands, 0.24, 0.5]).OfType<PowerReleased>().Single());
    }

    [Fact]
    public void ABrawlersMeleeHitMayHaveMorePower()
    {
        double Brawl(string? weapon, params double[] draws)
        {
            var (hero, foe) = (Hero(Kit(new MeleeRandomBonusDamage { Chance = 30, Minimum = 5, Maximum = 25 }), new() { PrimaryHand = weapon }), Foe());
            var table = Begun(hero, foe);
            return table.Blow(foe, [.. Lands, .. draws]) - Power(table.Battle, hero);
        }
        Assert.Equal((0, 5, 25, 15), (Brawl(Sword, 0.31), Brawl(Sword, 0.29, 0), Brawl(Sword, 0.29, 0.999), Brawl(Sword, 0.29, 0.5)));
        Assert.Equal(5, Brawl(null, 0.29, 0));
        // Whole numbers, each as likely: 21 of them, so half of the draws is the eleventh; and parts of one don't count.
        Assert.Equal((5, 6), (Brawl(Sword, 0.29, 0.047), Brawl(Sword, 0.29, 0.048)));
        var (odd, other) = (Hero(Kit(new MeleeRandomBonusDamage { Chance = 100, Minimum = 5.9, Maximum = 5.95 }, new OutgoingAttackDamagePercent { Amount = 900 })), Foe());
        var strikes = Begun(odd, other);
        Assert.Equal(10 * (Power(strikes.Battle, odd) + 5), strikes.Blow(other, [.. Lands, 0, 0.99]));
        // They are in the power, so what makes the blow stronger makes them more.
        double Strong(double draw)
        {
            var (hero, foe) = (Hero(Kit(new MeleeRandomBonusDamage { Chance = 100, Minimum = 5, Maximum = 25 }, new OutgoingAttackDamagePercent { Amount = 100 })), Foe());
            var table = Begun(hero, foe);
            return table.Blow(foe, [.. Lands, 0, draw]) - 2 * Power(table.Battle, hero);
        }
        Assert.Equal((10, 10, 12), (Strong(0), Strong(0.047), Strong(0.048)));
        // No draw for a bow.
        Assert.Equal(0, Brawl(Bow));
    }

    // ---------- What follows ----------

    [Fact]
    public void AMissIsStruckBackOnceUntilItsNextTurn()
    {
        var (hero, foe) = (Hero(), Foe(Kit(new Riposte { Amount = 60 }), worn: new() { PrimaryHand = Sword }));
        var table = Begun(hero, foe);
        double Struck(params double[] draws) => Losses(table.Do(battle => battle.Attack(foe), draws), "hero").Sum(lost => lost.Amount);
        Assert.Equal((0, Math.Floor(Power(table.Battle, foe) * 0.6), 0), (Struck(Lands), Struck(Misses), table.UntilTurnOf(hero).OfType<HpLost>().Count()));
        Assert.Equal((Math.Floor(Power(table.Battle, foe) * 0.6), 0), (Struck(Misses), Struck(Misses)));
        // Nobody strikes back from the ground, or who hasn't learned it.
        (hero, foe) = (Hero(), Foe());
        table = Begun(hero, foe);
        Assert.Equal(0, Struck(Misses));
    }

    [Fact]
    public void AnAttackThatHitNothingGivesActionPointsBack()
    {
        var (hero, foe) = (Hero(Kit(new GambitMissRefundAp { Amount = 1.5 }), new() { PrimaryHand = Dagger, OffHand = Dagger }), Foe());
        var table = Begun(hero, foe);
        double Left(params double[] draws)
        {
            table.Do(battle => battle.Attack(foe), draws);
            return table.Battle.ActionPoints;
        }
        // One of two blows is enough to have hit; both missed give back once a turn.
        Assert.Equal((3, 2.5, 0.5), (Left([.. Misses, .. Lands]), Left([.. Misses, .. Misses]), Left([.. Misses, .. Misses])));
        table.UntilTurnOf(hero);
        Assert.Equal(4.5, Left([.. Misses, .. Misses]));
        // No more than a turn starts with; and nothing is told of nothing.
        (hero, foe) = (Hero(Kit(new GambitMissRefundAp { Amount = 9 })), Foe());
        table = Begun(hero, foe);
        var happened = table.Do(battle => battle.Attack(foe), Misses);
        Assert.Equal((5, new ActionPointsGained("hero", table.Battle.LoadoutOf(hero).Cost, new(CauseKind.Class, "test:passive", "Passive"))), (table.Battle.ActionPoints, happened.OfType<ActionPointsGained>().Single()));
        (hero, foe) = (Hero(Kit(new GambitMissRefundAp())), Foe());
        table = Begun(hero, foe);
        Assert.Empty(table.Do(battle => battle.Attack(foe), Misses).OfType<ActionPointsGained>());
    }

    [Fact]
    public void AHitEchoesOnceATurnOrAlways()
    {
        List<double> Echoes(bool every, params Effect[] more)
        {
            var (hero, foe) = (Hero(Kit([new EchoWeaponHit { Amount = 50, EveryHit = every }, .. more])), Foe());
            var table = Begun(hero, foe);
            var first = Losses(table.Do(battle => battle.Attack(foe), [0, 0]), "foe");
            return [.. first.Concat(Losses(table.Do(battle => battle.Attack(foe), Lands), "foe")).Select(lost => lost.Amount)];
        }
        // A blow a barrier has taken whole has no echo.
        var (loud, warded) = (Hero(Kit(new EchoWeaponHit { Amount = 50, EveryHit = true })), Foe());
        var quiet = Begun(loud, warded);
        warded.Barrier = 1e6;
        Assert.Equal(0, Assert.Single(Losses(quiet.Do(battle => battle.Attack(warded), Lands), "foe")).Amount);
        var once = Echoes(false);
        Assert.Equal(3, once.Count);
        Assert.Equal(Math.Floor(once[0] / 2), once[1]);
        var always = Echoes(true);
        Assert.Equal((4, Math.Floor(always[2] / 2)), (always.Count, always[3]));
        // What its bearer does more is in the blow already and isn't added again (GM5-9).
        var strong = Echoes(false, new OutgoingAttackDamagePercent { Amount = 100 });
        Assert.Equal(Math.Floor(strong[0] / 2), strong[1]);
        // None after the last blow, nor of a miss.
        var (hero, foe) = (Hero(Kit(new EchoWeaponHit { Amount = 50 })), Foe());
        var table = Begun(hero, foe, Foe(id: "other"));
        Assert.Empty(Losses(table.Do(battle => battle.Attack(foe), Misses), "foe"));
        Hurt(foe, 1);
        Assert.Single(Losses(table.Do(battle => battle.Attack(foe), Lands), "foe"));
    }

    [Fact]
    public void AHitDrinks()
    {
        var (hero, foe) = (Hero(Kit(new WeaponLifestealPercent { Amount = 10 })), Foe());
        var table = Begun(hero, foe);
        Hurt(hero, 100);
        var happened = table.Do(battle => battle.Attack(foe), Lands);
        Assert.Equal(Math.Floor(Losses(happened, "foe").Single().Amount / 10), happened.OfType<HpRestored>().Single().Amount);
        // A whole number before what makes healing larger: of 73.
        hero.Effects = [For(9, new BattleEffect.HealingPercent(900))];
        happened = table.Do(battle => battle.Attack(foe), Lands);
        Assert.Equal(Math.Floor(Losses(happened, "foe").Single().Amount / 10) * 10, happened.OfType<HpRestored>().Single().Amount);
        Assert.NotEqual(0, Losses(happened, "foe").Single().Amount % 10);
    }

    [Fact]
    public void TheSecondOfTwoSameBlowsCountsAsAHitButNotAsACriticalOne()
    {
        List<double> Drunk(ClassKit kit)
        {
            var (hero, foe) = (Hero(kit, new() { PrimaryHand = "weapon-masterwork-noble-hero-40-rtmyt-abrei-bbsth-s1" }), Foe());
            foe.MaxHp = 1e6;
            var table = Begun(hero, foe);
            hero.Classes = hero.Classes with { BloodSupplies = 0 };
            Hurt(hero, 1);
            var happened = table.Do(battle => battle.Attack(foe), 0, 0);
            Assert.Single(happened.OfType<StruckAgain>());
            return [.. happened.Select(told => told switch { BloodSuppliesChanged gained => gained.Amount, HpRestored healed => healed.Amount, _ => 0 }).Where(amount => amount != 0)];
        }
        Assert.Equal([1, 1], Drunk(When(ClassTrigger.Hit, Self(new GainBloodSupplies { Amount = 1 }))));
        Assert.Equal([1], Drunk(When(ClassTrigger.CriticalHit, Self(new GainBloodSupplies { Amount = 1 }))));
        var drunk = Drunk(Kit(new WeaponLifestealPercent { Amount = 1 }));
        Assert.Equal((2, drunk[0]), (drunk.Count, drunk[1]));
    }

    [Fact]
    public void ArmorGrowsWithEachBlowTaken()
    {
        var (hero, foe) = (Hero(), Foe(Kit(new ArmorPercentOnWeaponHit { Amount = 20, Maximum = 30 }, new ArmorFlat { Amount = 100 })));
        var table = Begun(hero, foe);
        double Armor() => table.Battle.ValuesOf(foe).Armor;
        Assert.Equal(100, Armor());
        table.Blow(foe, Misses);
        Assert.Equal(100, Armor());
        table.Blow(foe);
        Assert.Equal(120, Armor());
        table.UntilTurnOf(hero);
        table.Blow(foe);
        Assert.Equal((130, 1), (Armor(), foe.Effects.Count));
        // For the battle.
        table.UntilTurnOf(hero);
        Assert.Equal(130, Armor());
        // Beside what else lasts on its Armor, which isn't counted into it.
        (hero, foe) = (Hero(), Foe(Kit(new ArmorPercentOnWeaponHit { Amount = 20, Maximum = 30 })));
        table = Begun(hero, foe);
        foe.Effects = [For(9, new BattleEffect.DefensePercent("armor", 7), "stone")];
        table.Blow(foe);
        Assert.Equal([7, 20], foe.Effects.Select(timed => ((BattleEffect.DefensePercent)timed.Effect).Amount));
    }

    [Fact]
    public void AllPoisonOfAHitIsOne()
    {
        var kit = new ClassKit
        {
            Passives =
            [
                new() { Id = "test:venom", Name = "Venom", Triggers = [new() { When = ClassTrigger.Hit, Effects = [Target(new ClassPoison { Amount = 10 }, 2)] }], Effects = [new() { Effect = new PoisonHealingReductionPercent { Amount = 50 } }] },
                new() { Id = "test:more", Name = "More", Triggers = [new() { When = ClassTrigger.Hit, Effects = [Target(new ClassPoison { Amount = 5, PercentMaxHp = 1 }, 4)] }] },
            ],
        };
        var (hero, foe) = (Hero(kit), Foe(Skills(Heals(100, AppliedEffect.Self))));
        var table = Begun(hero, foe);
        table.Blow(foe);
        table.Blow(foe);
        // The longest's turns, each amount in it; a second hit's takes its place.
        var poison = Assert.Single(foe.Effects);
        Assert.Equal((new BattleEffect.Poison(15, 1, HealingPenalty: 50), 4, "hero"), (poison.Effect, poison.Ends, poison.By));
        Assert.Equal(15 + Math.Floor(foe.MaxHp!.Value / 100), Losses(table.UntilTurnOf(foe), "foe").Single().Amount);
        // It takes half of what heals its bearer: an enemy's fifth of 100 is 10.
        Assert.Equal(10, table.Use().OfType<HpRestored>().Single().Amount);
    }

    [Fact]
    public void WhatAHitDoesItDoesToTheOneStruck()
    {
        // On a hit, on a critical one; only if its condition holds; with the off hand a skill's nothing, a passive's too.
        var kit = new ClassKit
        {
            Passives = [new()
            {
                Id = "test:passive", Name = "Passive", Triggers =
                [
                    new() { When = ClassTrigger.Hit, Effects = [Target(new StatPercent { Target = "mind", Amount = -10 }, 2)] },
                    new() { When = ClassTrigger.CriticalHit, Effects = [Target(new StunFor(), 1)] },
                    new() { When = ClassTrigger.Hit, While = new() { WeaponType = "ranged" }, Effects = [Target(new StatPercent { Target = "luck", Amount = -10 }, 2)] },
                    new() { When = ClassTrigger.Hit, Races = ["bear"], Effects = [Target(new StatPercent { Target = "wisdom", Amount = -10 }, 2)] },
                ],
            }],
        };
        var (hero, foe) = (Hero(kit), Foe(race: "wolf"));
        var table = Begun(hero, foe);
        table.Blow(foe, Misses);
        Assert.Empty(foe.Effects);
        table.Blow(foe);
        Assert.Equal(new BattleEffect.AttributePercent("mind", -10), Assert.Single(foe.Effects).Effect);
        table.UntilTurnOf(hero);
        table.Blow(foe, 0, 0);
        Assert.True(foe.Stunned);
    }

    // ---------- What a skill does with a next hit ----------

    [Fact]
    public void TheNextHitThatNothingLowers()
    {
        var foe = Foe(Kit(new ArmorFlat { Amount = 500 }, new IncomingAttackDamagePercent { Amount = -90 }));
        var hero = Hero(Skills(Runs(0, 0, new NextDamageUnreducible())));
        var table = Begun(hero, foe);
        table.Use();
        var power = Power(table.Battle, hero);
        table.Blow(foe, Misses);
        Assert.True(hero.Classes.Of("test:skill").Running);
        // A barrier soaks it all the same, and a hit that does nothing isn't the one.
        foe.Barrier = 1000;
        Assert.Equal(0, table.Blow(foe));
        Assert.True(hero.Classes.Of("test:skill").Running);
        table.UntilTurnOf(hero);
        foe.Barrier = 10;
        Assert.Equal(power - 10, table.Blow(foe));
        Assert.False(hero.Classes.Of("test:skill").Running);
        table.UntilTurnOf(hero);
        Assert.True(table.Blow(foe) < power / 5);
        // A critical hit is one all the same.
        hero = Hero(Skills(Runs(0, 0, new NextDamageUnreducible())));
        table = Begun(hero, foe = Foe(Kit(new ArmorFlat { Amount = 500 })));
        table.Use();
        Assert.Equal(Math.Floor(power * CritRules.CriticalMultiplier(true, table.Battle.LoadoutOf(hero).Primary.Item!.CritDamage)), table.Blow(foe, 0, 0));
    }

    [Fact]
    public void TheNextHitOverloaded()
    {
        var foe = Foe(Kit(new ArmorFlat { Amount = 100 }));
        var hero = Hero(Skills(Runs(0, 0, new NextDamageOverload { Amount = 100, ArmorPiercePercent = 50, ManaBurnPercent = 10 }, new OutgoingAttackDamagePercent { Amount = 50 })));
        var table = Begun(hero, foe);
        table.Use();
        var (power, mana) = (Power(table.Battle, hero), foe.Sheet.Mana);
        // Its own factor beside the sum, through half the Armor; a tenth of the damage off the Mana.
        var dealt = table.Blow(foe);
        Assert.Equal(CombatRules.Damage(power * 1.5 * 2, 50 - table.Battle.LoadoutOf(hero).Primary.Item!.ArmorPierce), dealt);
        Assert.Equal(mana - Math.Floor(dealt / 10), foe.Sheet.Mana);
        Assert.False(hero.Classes.Of("test:skill").Running);
        // What comes beside a blow or a spell doesn't release it, nor what nothing lowers: a smite, an echo.
        foreach (var next in new Effect[] { new NextDamageOverload { Amount = 100 }, new NextDamageUnreducible() })
        {
            foe = Foe(Kit(new ArmorFlat { Amount = 100 }));
            hero = Hero(Skills(Runs(0, 0, next), ClassScenes.Does(Target(new DamageMaxManaPercent { Amount = 50 })) with { Id = "smite" }));
            table = Begun(hero, foe);
            table.Use();
            Assert.Equal(CombatRules.Damage(hero.MaxMana!.Value / 2, 100), Losses(table.Do(battle => battle.UseSkill("smite", foe)), "foe").Single().Amount);
            Assert.True(hero.Classes.Of("test:skill").Running);
        }
    }

    // ---------- Health ----------

    [Fact]
    public void ALichsManaTakesWhatWouldFellIt()
    {
        var (hero, foe) = (Hero(), Foe(Kit(new LichManaBarrier())));
        var table = Begun(hero, foe);
        var power = Power(table.Battle, hero);
        Assert.Equal((power, foe.MaxMana), (table.Blow(foe), (double)foe.Sheet.Mana));
        // All but the last HP, the rest of the damage from the Mana, and it counts as taken.
        Hurt(foe, 11);
        var taken = foe.DamageSum;
        table.Do(battle => battle.Attack(foe), Lands);
        Assert.Equal((1, foe.MaxMana - Math.Min(foe.MaxMana!.Value, power - 10), taken + power), (foe.Sheet.Hp, (double)foe.Sheet.Mana, foe.DamageSum));
        // Whoever drinks of the damage drinks of all of it, and what answers damage answers all of it.
        var (thirsty, drained) = (Hero(Kit(new WeaponLifestealPercent { Amount = 10 })), Foe(Kit(new LichManaBarrier())));
        var fight = Begun(thirsty, drained);
        Hurt(thirsty, 100);
        Hurt(drained, 2);
        drained.Sheet = drained.Sheet with { Mana = 100_000 };
        var happened = fight.Do(battle => battle.Attack(drained), Lands);
        Assert.Equal((1, Math.Floor(power / 10)), (drained.Sheet.Hp, happened.OfType<HpRestored>().Single().Amount));
        var (rebuker, brute) = (Hero(Kit(new LichManaBarrier()), new() { PrimaryHand = "weapon-masterwork-hellish-rebuke-40-hmrub3-hfsta-elred" }), Foe(worn: new() { PrimaryHand = Sword }, speed: 70));
        fight = Begun(rebuker, brute);
        rebuker.Sheet = rebuker.Sheet with { Hp = 2, Mana = 100_000 };
        fight.Do(battle => battle.Attack(rebuker), Lands);
        Assert.Equal((1, power), (rebuker.Sheet.Hp, fight.Battle.Waiting!.Damage));
        // Without Mana for all of it, it falls.
        foe.Sheet = foe.Sheet with { Mana = 3 };
        table.UntilTurnOf(hero);
        table.Do(battle => battle.Attack(foe), Lands);
        Assert.False(foe.Alive);
    }

    [Fact]
    public void WhatHealsTooMuchWards()
    {
        var (healer, hero) = (Hero(Kit(new OverhealBarrierPercent { Amount = 10 }) with { Skills = [Heals(25, AppliedEffect.FriendlyTarget), Heals(1_000_000, AppliedEffect.FriendlyTarget) with { Id = "test:more" }] }), Friend(Skills(Heals(100, AppliedEffect.Self))));
        var table = Begun(healer, hero, Foe());
        var most = Math.Floor(hero.MaxHp!.Value / 10);
        Hurt(hero, hero.MaxHp.Value - 5);
        table.Use(hero);
        Assert.Equal((hero.MaxHp.Value, 20.0), ((double)hero.Sheet.Hp, hero.Barrier));
        table.Do(battle => battle.UseSkill("test:more", hero));
        Assert.Equal(most, hero.Barrier);
        // A bigger one that is there already stays (fault 11), and nobody else's healing wards.
        hero.Barrier = most + 50;
        table.Use(hero);
        Assert.Equal(most + 50, hero.Barrier);
        // One that is as big already isn't raised.
        hero.Barrier = most;
        Assert.Empty(table.Use(hero).OfType<BarrierRaised>());
        hero.Barrier = 0;
        table.UntilTurnOf(hero);
        table.Use();
        Assert.Equal(0, hero.Barrier);
    }

    [Fact]
    public void AWoundedHealerHealsOthersMore()
    {
        double Healed(double ofHealer, string recipient)
        {
            var (healer, friend) = (Hero(Kit(new LowHpHealingPercent { Amount = 50, ThresholdPercent = 40 }) with { Skills = [Heals(100, recipient)] }), Friend());
            var table = Begun(healer, friend, Foe());
            Hurt(healer, healer.MaxHp!.Value * ofHealer);
            Hurt(friend, 100);
            return table.Use(friend).OfType<HpRestored>().Single().Amount;
        }
        Assert.Equal((100, 150), (Healed(0.5, AppliedEffect.FriendlyTarget), Healed(0.39, AppliedEffect.FriendlyTarget)));
        // Not itself.
        Assert.Equal(100, Healed(0.2, AppliedEffect.Self));
    }
}
