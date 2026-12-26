using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using static Statventure.Game.Tests.ClassScenes;

namespace Statventure.Game.Tests;

/// <summary>
/// Skills as actions, by hand (GM5 step A8): why one can't be used, what it costs, how long it runs and what ends it, strikes that are a
/// part of one, and what a class forbids. What a skill's effects do is <see cref="BattleClassTriggersTests"/>'.
/// </summary>
public class BattleSkillsTests
{
    static readonly Effect Stronger = new StatPercent { Target = "strength", Amount = 10 };
    static ClassSkill Helps => Does(Self(Stronger, 3));

    static Refusal? Why(ClassSkill skill, Action<Battle>? change = null, ClassKit? own = null, Fighter? target = null, params Fighter[] others)
    {
        var hero = Hero((own ?? new()) with { Skills = [skill] });
        var table = Begun([hero, .. others.Length > 0 ? others : [Foe()]]);
        change?.Invoke(table.Battle);
        var (hp, effects) = (hero.Sheet, hero.Effects);
        var why = table.Battle.WhyNotUseSkill("test:skill", target);
        if (why is not null)
        {
            // A refused one has drawn and changed nothing.
            Assert.Throws<InvalidOperationException>(() => table.Battle.UseSkill("test:skill", target));
            Assert.Equal((hp, effects), (hero.Sheet, hero.Effects));
        }
        return why;
    }

    [Fact]
    public void WhyASkillCantBeUsed()
    {
        Assert.Null(Why(Helps));
        var before = new Battle(Rules, [Hero(Skills(Helps)), Foe()]);
        Assert.Equal(Refusal.NotItsTurn, before.WhyNotUseSkill("test:skill"));
        Assert.Equal(Refusal.NotItsSkill, Why(Helps with { Id = "test:other" }));
        Assert.Equal(Refusal.TooFewActionPoints, Why(Helps with { ActionPoints = 5.5 }));
        Assert.Null(Why(Helps with { ActionPoints = 5 }));
        Assert.Equal((Refusal.SkillNotNow, null), (Why(Helps with { While = new() { WeaponType = "ranged" } }), Why(Helps with { While = new() { WeaponType = "melee" } })));
        Assert.Equal(Refusal.SkillUsedUp, Why(Helps with { RestDays = 1 }, own: new() { Resting = new HashSet<string> { "test:skill" } }));
        // What it needs and costs.
        Assert.Equal(Refusal.NotCarried, Why(Helps with { Item = Rapier }));
        Assert.Equal((Refusal.TooFewHp, null), (Why(Helps with { HpPercent = 10 }, battle => Hurt(battle.Fighters[0], 1)), Why(Helps with { HpPercent = 10 }, battle => Hurt(battle.Fighters[0], 2))));
        void Mana(Battle battle, double less) => battle.Fighters[0].Sheet = battle.Fighters[0].Sheet with { Mana = (int)(Math.Floor(battle.Fighters[0].MaxMana!.Value / 10) - less) };
        Assert.Equal((Refusal.TooLittleMana, null), (Why(Helps with { ManaPercent = 10 }, battle => Mana(battle, 1)), Why(Helps with { ManaPercent = 10 }, battle => Mana(battle, 0))));
        // Parts of a point cost nothing.
        Assert.Null(Why(Helps with { ManaPercent = 10.01 }, battle => Mana(battle, 0)));
        var pool = Kit(new KiPoolPercentLevel { Amount = 25 });
        Assert.Equal((Refusal.TooLittleKi, Refusal.TooLittleKi, null), (Why(Helps with { Ki = 1 }), Why(Helps with { Ki = 11 }, own: pool), Why(Helps with { Ki = 10 }, own: pool)));
        Assert.Equal((Refusal.TooFewBloodSupplies, null), (Why(Helps with { BloodSupplies = 2 }, own: new() { BloodSupplies = 1 }), Why(Helps with { BloodSupplies = 2 }, own: new() { BloodSupplies = 2 })));
        void Silver(Battle battle, int silver) => battle.Fighters[0].Sheet = battle.Fighters[0].Sheet with { Purse = new() { Silver = silver } };
        Assert.Equal((Refusal.TooLittleMoney, null), (Why(Helps with { Silver = 20 }, battle => Silver(battle, 19)), Why(Helps with { Silver = 20 }, battle => Silver(battle, 20))));
    }

    [Fact]
    public void WhomASkillCanBeUsedOn()
    {
        var weakens = Does(Target(new StatPercent { Target = "mind", Amount = -10 }, 2));
        var helps = Does(To(AppliedEffect.FriendlyTarget, Stronger, 2));
        Refusal? On(ClassSkill skill, string? target, bool fallen = false)
        {
            var others = new[] { Friend(race: "human"), Foe(race: "wolf"), Foe(id: "other") };
            var picked = others.FirstOrDefault(other => other.Id == target);
            if (fallen)
                Hurt(picked!, 0);
            return Why(skill, null, null, picked, others);
        }
        Assert.Equal((null, Refusal.NoTarget, Refusal.NoTarget), (On(weakens, "foe"), On(weakens, "friend"), On(weakens, null)));
        Assert.Equal((null, Refusal.NoTarget, Refusal.NoTarget), (On(helps, "friend"), On(helps, "foe"), On(helps, null)));
        Assert.Equal((null, Refusal.NoTarget), (On(weakens with { TargetRaces = ["wolf"] }, "foe"), On(weakens with { TargetRaces = ["bear"] }, "foe")));
        Assert.Equal((Refusal.NoTarget, null), (On(helps, "friend", fallen: true), On(weakens, "other")));
        // One for summons alone needs one there; one that does something else as well doesn't.
        var beasts = Does(To(AppliedEffect.Summons, Stronger, 2));
        Assert.Equal((Refusal.NoTarget, null), (Why(beasts), Why(beasts, null, null, null, Friend(id: "wolf", summonedBy: "hero"), Foe())));
        Assert.Null(Why(Does(To(AppliedEffect.Summons, Stronger, 2), Self(Stronger, 2))));
    }

    [Fact]
    public void WhatASkillCosts()
    {
        var hero = Hero(Kit(new KiPoolPercentLevel { Amount = 25 }) with
        {
            BloodSupplies = 2, Skills = [Helps with { ActionPoints = 1.5, ManaPercent = 10, HpPercent = 20, Ki = 3, Silver = 30, BloodSupplies = 2 }],
        }, purse: new() { Silver = 80 });
        var table = Begun(hero, Foe());
        var (hp, mana) = (hero.Sheet.Hp, hero.Sheet.Mana);
        hero.Barrier = 7;
        var happened = table.Use();
        var paid = Math.Floor(hero.MaxHp!.Value / 5);
        Assert.Equal((3.5, mana - Math.Floor(hero.MaxMana!.Value / 10), hp - paid, 7.0, 7.0, 50.0, 2), (table.Battle.ActionPoints, (double)hero.Sheet.Mana, (double)hero.Sheet.Hp, hero.Barrier, hero.Classes.Ki, ShopRules.WalletValue(hero.Sheet.Purse), hero.Classes.BloodSupplies));
        // HP paid count as damage taken, and no barrier pays them.
        Assert.Equal((paid, "hero", 3.5), (hero.DamageSum, happened.OfType<HpLost>().Single().By, happened.OfType<SkillUsed>().Single().ActionPoints));
        // The last HP is never paid.
        Hurt(hero, 5);
        table.UntilTurnOf(hero);
        table.Use();
        Assert.Equal(1, hero.Sheet.Hp);
    }

    [Fact]
    public void AnItemIsUsedUp()
    {
        var skill = Helps with { Item = Dagger };
        var hero = Carrying(Hero(Skills(skill), new() { PrimaryHand = Dagger, OffHand = Dagger }), Dagger);
        var table = Begun(hero, Foe());
        // No more stay in the hands than there are copies.
        table.Use();
        Assert.Equal((1, Dagger, null), (hero.Sheet.Gear!.Items.Count, hero.Sheet.Gear.Equipment.PrimaryHand, hero.Sheet.Gear.Equipment.OffHand));
        table.Use();
        Assert.Equal((0, null, null), (hero.Sheet.Gear.Items.Count, hero.Sheet.Gear.Equipment.PrimaryHand, hero.Sheet.Gear.Equipment.OffHand));
        // One two-handed weapon is one copy.
        var two = Hero(Skills(Helps with { Item = Greatsword }), new() { PrimaryHand = Greatsword, OffHand = Greatsword });
        Carrying(two, Greatsword);
        Begun(two, Foe()).Use();
        Assert.Equal((Greatsword, Greatsword), (two.Sheet.Gear!.Equipment.PrimaryHand, two.Sheet.Gear.Equipment.OffHand));
        Assert.Equal(Refusal.NotCarried, table.Battle.WhyNotUseSkill("test:skill"));
    }

    [Fact]
    public void HowOftenASkillCanBeUsed()
    {
        ClassTable Table(ClassSkill skill, out Fighter hero)
        {
            hero = Hero(Skills(skill));
            return Begun(hero, Foe());
        }
        var table = Table(Helps with { UsesPerBattle = 2 }, out var hero);
        table.Use();
        table.Use();
        table.UntilTurnOf(hero);
        Assert.Equal(Refusal.SkillUsedUp, table.Battle.WhyNotUseSkill("test:skill"));
        table = Table(Helps with { OncePerTurn = true }, out hero);
        table.Use();
        Assert.Equal(Refusal.SkillUsedUp, table.Battle.WhyNotUseSkill("test:skill"));
        table.UntilTurnOf(hero);
        Assert.Null(table.Battle.WhyNotUseSkill("test:skill"));
        table = Table(Helps with { RestDays = 2 }, out hero);
        table.Use();
        table.UntilTurnOf(hero);
        Assert.Equal((Refusal.SkillUsedUp, true), (table.Battle.WhyNotUseSkill("test:skill"), hero.Classes.Resting.Contains("test:skill")));
    }

    [Fact]
    public void ADieDecides()
    {
        var hero = Hero(Skills(Helps with { DieSides = 6, UsesPerBattle = 1, RestDays = 1, HpPercent = 10, ManaPercent = 10, OncePerTurn = true }));
        var table = Begun(hero, Foe());
        var (hp, mana) = (hero.Sheet.Hp, hero.Sheet.Mana);
        // Below the highest number nothing happens; the Mana is spent, the HP aren't, and it is ready next turn.
        Assert.Equal((5, 6), table.Use(null, 0.82).OfType<DieRolled>().Select(rolled => (rolled.Roll, rolled.Sides)).Single());
        Assert.Equal((hp, true, 0, Refusal.SkillUsedUp), (hero.Sheet.Hp, hero.Sheet.Mana < mana, hero.Effects.Count, table.Battle.WhyNotUseSkill("test:skill")));
        table.UntilTurnOf(hero);
        table.Use(null, 0.84);
        Assert.Equal((1, true), (hero.Effects.Count, hero.Sheet.Hp < hp));
        table.UntilTurnOf(hero);
        Assert.Equal(Refusal.SkillUsedUp, table.Battle.WhyNotUseSkill("test:skill"));
    }

    // ---------- While it runs ----------

    [Fact]
    public void ASkillRunsForWholeTurns()
    {
        var hero = Hero(Skills(Runs(0, 2, new OutgoingAttackDamagePercent { Amount = 50 })));
        var foe = Foe();
        var table = Begun(hero, foe);
        var power = Power(table.Battle, hero);
        table.Use();
        Assert.Equal(Refusal.SkillRuns, table.Battle.WhyNotUseSkill("test:skill"));
        var dealt = new List<double>();
        for (var turn = 0; turn < 4; turn++)
        {
            dealt.Add(table.Blow(foe));
            var ended = table.UntilTurnOf(hero).OfType<SkillEnded>().Count();
            Assert.Equal(turn == 1 ? 1 : 0, ended);
        }
        // The turn it is used in and the next.
        Assert.Equal([Math.Floor(power * 1.5), Math.Floor(power * 1.5), power, power], dealt);
        Assert.Null(table.Battle.WhyNotUseSkill("test:skill"));
        // Longer by an attribute: every 20 points of 50 a turn.
        var longer = Runs(0, 2, Stronger) with { TurnsAttribute = "mind", PointsPerTurn = 20 };
        Assert.Equal((4, 0), (table.Battle.TurnsOf(hero, longer), table.Battle.TurnsOf(hero, longer with { Turns = 0 })));
    }

    /// <summary>The largest number a mod may write doesn't turn round: it runs as long as anything lasts (<see cref="BattleTurnsTests"/>).</summary>
    [Fact]
    public void ASkillOfTheMostTurnsRunsOn()
    {
        foreach (var (turns, attribute) in new[] { (1001, ""), (int.MaxValue, ""), (999, "mind"), (int.MaxValue, "mind") })
        {
            var skill = Runs(0, turns, Stronger) with { TurnsAttribute = attribute, PointsPerTurn = 20 };
            var hero = Hero(Skills(skill));
            var table = Begun(hero, Foe());
            Assert.Equal(1000, table.Battle.TurnsOf(hero, skill));
            table.Use();
            Assert.Equal(1001, hero.Classes.Of("test:skill").Ends);
            Assert.DoesNotContain(table.UntilTurnOf(hero), one => one is SkillEnded);
            Assert.True(hero.Classes.Of("test:skill").Running);
        }
    }

    [Fact]
    public void ASkillRunsForAttacks()
    {
        var skill = Runs(2, 0, new OutgoingAttackDamagePercent { Amount = 50 }) with
        {
            WeaponType = "melee",
            Triggers = [new() { When = ClassTrigger.AfterAttack, Effects = [Self(new ShiftTurnMeter { Amount = 10 })] }, new() { When = ClassTrigger.End, Effects = [Self(Stronger, 5)] }, new() { When = ClassTrigger.Hit, Effects = [Target(new StatPercent { Target = "mind", Amount = -10 }, 5)] }],
        };
        var hero = Hero(Skills(skill), new() { PrimaryHand = Dagger, OffHand = Dagger });
        var foe = Foe();
        var table = Begun(hero, foe);
        table.Use();
        // A miss is an attack; what a hit does the first weapon's does alone.
        table.Do(battle => battle.Attack(foe), [.. Misses, .. Lands]);
        Assert.Equal((1, 10.0, 0, 0), (hero.Classes.Of("test:skill").AttacksLeft, Math.Round(hero.Meter), foe.Effects.Count, hero.Effects.Count));
        var happened = table.Do(battle => battle.Attack(foe), [.. Lands, .. Lands]);
        Assert.Equal((false, 20.0, 1, 1), (hero.Classes.Of("test:skill").Running, Math.Round(hero.Meter), foe.Effects.Count, hero.Effects.Count));
        // It is over with the first weapon's blow: the off hand's is without it.
        var second = Losses(happened, "foe")[1].Amount;
        Assert.Equal(Math.Floor(Power(table.Battle, hero) * 0.25), second, 6.0);
        Assert.True(second < Losses(happened, "foe")[0].Amount / 5);
        // At its end a condition is asked too.
        hero = Hero(Skills(Runs(1, 0, Stronger) with { Triggers = [new() { When = ClassTrigger.End, While = new() { WeaponType = "ranged" }, Effects = [Self(Stronger, 5)] }] }));
        table = Begun(hero, foe = Foe());
        table.Use();
        table.Blow(foe);
        Assert.Equal((false, 0), (hero.Classes.Of("test:skill").Running, hero.Effects.Count));
        // Another kind of weapon's attack isn't one of those it runs for.
        hero = Hero(Skills(skill with { WeaponType = "ranged" }));
        table = Begun(hero, foe = Foe());
        table.Use();
        table.Blow(foe);
        Assert.Equal((2, 0, 0.0), (hero.Classes.Of("test:skill").AttacksLeft, foe.Effects.Count, Math.Round(hero.Meter)));
    }

    [Fact]
    public void WhatStandsWithoutAnEndRunsForTheBattle()
    {
        var hero = Hero(Skills(Runs(0, 0, new OutgoingAttackDamagePercent { Amount = 50 })));
        var foe = Foe();
        var table = Begun(hero, foe);
        table.Use();
        for (var turn = 0; turn < 5; turn++)
            table.UntilTurnOf(hero);
        Assert.Equal(Math.Floor(Power(table.Battle, hero) * 1.5), table.Blow(foe));
        // So does what only waits for a moment, whatever it does as it is used.
        hero = Hero(Skills(Helps with { Triggers = [.. Helps.Triggers, new() { When = ClassTrigger.Hit, Effects = [Self(new GainBloodSupplies { Amount = 1 })] }] }));
        table = Begun(hero, foe = Foe());
        table.Use();
        table.UntilTurnOf(hero);
        Assert.Equal(Refusal.SkillRuns, table.Battle.WhyNotUseSkill("test:skill"));
        Assert.Single(table.Do(battle => battle.Attack(foe), Lands).OfType<BloodSuppliesChanged>());
        // One with nothing that stands is over at once.
        hero = Hero(Skills(Helps));
        Begun(hero, Foe()).Use();
        Assert.False(hero.Classes.Of("test:skill").Running);
    }

    [Fact]
    public void AConditionIsAskedAsItIsUsed()
    {
        var skill = new ClassSkill { Id = "test:skill", Triggers = [new() { While = new() { World = EffectCondition.Day }, Effects = [Self(Stronger, 2)] }, new() { While = new() { World = EffectCondition.Night }, Effects = [Self(new StatPercent { Target = "mind", Amount = 10 }, 2)] }] };
        foreach (var time in new[] { EffectCondition.Day, EffectCondition.Night })
        {
            var hero = Hero(Skills(skill));
            var table = new ClassTable(RulesWith(what => what == time), hero, Foe());
            table.Begin();
            table.Use();
            Assert.Equal(new BattleEffect.AttributePercent(time == EffectCondition.Day ? "strength" : "mind", 10), Assert.Single(hero.Effects).Effect);
        }
    }

    [Fact]
    public void AllItsOtherSkillsAreReadyAgain()
    {
        var mark = new ClassSkill { Id = "test:mark", Target = ClassSkill.Enemy, UsesPerBattle = 1, Triggers = [new() { Effects = [Target(new MarkTarget { DamagePercent = 50 })] }] };
        var runs = Runs(0, 9, new OutgoingAttackDamagePercent { Amount = 50 }) with { Id = "test:runs" };
        var hero = Hero(Skills(Does(Self(new RefreshSkills())) with { UsesPerBattle = 1 }, mark, runs, Helps with { Id = "test:helps", RestDays = 1 }));
        var foe = Foe();
        var table = Begun(hero, foe);
        table.Do(battle => battle.UseSkill("test:mark", foe));
        table.Do(battle => battle.UseSkill("test:runs"));
        table.Do(battle => battle.UseSkill("test:helps"));
        hero.Effects = [.. hero.Effects, For(9, new BattleEffect.AttributePercent("luck", 10), "other")];
        // On a foe only its own marks by those skills.
        foe.Effects = [.. foe.Effects, For(9, new BattleEffect.AttributePercent("luck", -10), "its") with { By = "hero" }, For(9, new BattleEffect.Mark(10, 0, false, 0, "test:mark"), "another's") with { By = "friend" }];
        Assert.Equal(new SkillsRefreshed("hero", new(CauseKind.Class, "test:skill", "Skill")), table.Use().OfType<SkillsRefreshed>().Single());
        Assert.Equal(("other", "its, another's"), (Assert.Single(hero.Effects).Key, string.Join(", ", foe.Effects.Select(timed => timed.Key))));
        Assert.Equal((null, null, null, Refusal.SkillUsedUp), (table.Battle.WhyNotUseSkill("test:mark", foe), table.Battle.WhyNotUseSkill("test:runs"), table.Battle.WhyNotUseSkill("test:helps"), table.Battle.WhyNotUseSkill("test:skill")));
        Assert.Equal(Power(table.Battle, hero), table.Blow(foe));
    }

    // ---------- Strikes that are part of a skill ----------

    [Fact]
    public void AStrikeOfASkill()
    {
        (List<double> Dealt, ClassTable Table, Fighter Hero, IReadOnlyList<BattleEvent> Happened) Strikes(WeaponStrike strike, double[] draws, Action<Fighter>? change = null, double cost = 1)
        {
            var hero = Hero(Skills(Does(Target(strike)) with { ActionPoints = cost }), new() { PrimaryHand = Dagger, OffHand = Dagger });
            var foe = Foe();
            var table = Begun(hero, foe);
            change?.Invoke(foe);
            var happened = table.Use(foe, draws);
            return ([.. Losses(happened, "foe").Select(lost => lost.Amount)], table, hero, happened);
        }
        // One blow with the first weapon, for the skill's price.
        var (dealt, table, hero, _) = Strikes(new() { PowerPercent = 60 }, Lands);
        var power = Power(table.Battle, hero);
        Assert.Equal([Math.Floor(power * 1.6)], dealt);
        Assert.Equal(4, table.Battle.ActionPoints);
        Assert.Empty(hero.Classes.StruckThisTurn);
        // Another power against the badly hurt.
        var execute = new WeaponStrike { PowerPercent = -50, ThresholdPercent = 35, ThresholdPowerPercent = 100 };
        Assert.Equal([Math.Floor(power * 0.5)], Strikes(execute, Lands).Dealt);
        Assert.Equal([Math.Floor(power * 2)], Strikes(execute, Lands, foe => Hurt(foe, foe.MaxHp!.Value * 0.34)).Dealt);
        // Action Points back for a hit, up to a turn's; for a miss the rest is gone.
        Assert.Equal((4.5, 5.0), (Strikes(new() { RefundAp = 1 }, Lands, cost: 1.5).Table.Battle.ActionPoints, Strikes(new() { RefundAp = 9 }, Lands).Table.Battle.ActionPoints));
        var missed = Strikes(new() { RefundAp = 1, MissEndsTurn = true }, Misses);
        Assert.Equal((0, 4), (missed.Table.Battle.ActionPoints, missed.Happened.OfType<TurnForfeited>().Single().ActionPoints));
        Assert.Equal(4, Strikes(new() { RefundAp = 1 }, Misses).Table.Battle.ActionPoints);
        Assert.Equal(5, Strikes(new() { RefundAp = 1, MissEndsTurn = true }, Lands).Table.Battle.ActionPoints);
    }

    [Fact]
    public void ASkillIsOneActionForWhatWaitsForOne()
    {
        // Seventh Cycle's charges go with all a skill does at once, and none is left for the next.
        var hero = Hero(Skills(Does(To(AppliedEffect.AllEnemies, new SkillDamage { Power = new() { Base = 100 } }))), new() { PrimaryHand = Sword, Armor = "armor-masterwork-seventh-cycle-40-hmmyt-hmslk-hmbor-s1" });
        var foe = Foe(speed: 70);
        var table = Begun(hero, foe, Foe(id: "other", speed: 1));
        for (var blow = 0; blow < 3; blow++)
            table.Do(battle => battle.Attack(hero), Lands);
        table.UntilTurnOf(hero);
        var happened = table.Use();
        Assert.Equal((30, 130, 130), (happened.OfType<PowerReleased>().Single().Percent, Losses(happened, "foe").Single().Amount, Losses(happened, "other").Single().Amount));
        Assert.Equal(100, Losses(table.Use(), "other").Single().Amount);
        // First Light Pin's bonus is each strike's of the first skill, and no longer the next attack's.
        hero = Hero(Skills(Does(To(AppliedEffect.AllEnemies, new WeaponStrike()))), new() { PrimaryHand = Sword, Artifact1 = "artifact-first-light-pin-artifact" });
        foe = Foe();
        table = Begun(hero, foe, Foe(id: "other"));
        var power = Power(table.Battle, hero);
        happened = table.Use(null, [.. Lands, .. Lands]);
        Assert.True(Losses(happened, "foe").Single().Amount > power && Losses(happened, "other").Single().Amount > power);
        Assert.Equal(power, table.Blow(foe));
    }

    [Fact]
    public void AStrikesOwnAccuracy()
    {
        // The hit takes a draw between the two chances.
        var evasive = Kit(new EvasionFlat { Amount = 300 });
        var foe = Foe(evasive);
        var hero = Hero(Skills(Does(Target(new WeaponStrike { HitPercent = 100 }))));
        var table = Begun(hero, foe);
        var chance = table.Battle.OutlookOf(hero, foe)[0].HitPercent;
        Assert.InRange(chance, 5, 60);
        Assert.Single(table.Use(foe, (chance + 5) / 100, 0.999).OfType<StrikeLanded>());
        Assert.Single(table.Do(battle => battle.Attack(foe), (chance + 5) / 100).OfType<StrikeMissed>());
    }

    [Fact]
    public void ASweepIsOneAttack()
    {
        // Over all enemies, each with its own draws, and guards may step in; it is one of the attacks another skill runs for, whatever else
        // the skill does with it.
        var sweep = Does(To(AppliedEffect.AllEnemies, new WeaponStrike()), Self(new GainBloodSupplies { Amount = 1 }));
        var runs = Runs(2, 0, new OutgoingAttackDamagePercent { Amount = 50 }) with
        {
            Id = "test:runs", Triggers = [new() { When = ClassTrigger.AfterAttack, Effects = [Self(new ShiftTurnMeter { Amount = 10 })] }, new() { When = ClassTrigger.Hit, Effects = [Target(new StatPercent { Target = "mind", Amount = -10 }, 5)] }],
        };
        var hero = Hero(Skills(sweep, runs, Does(Target(new WeaponStrike())) with { Id = "test:one" }));
        var (foe, other, third) = (Foe(), Foe(id: "other"), Foe(id: "third"));
        var table = Begun(hero, foe, other, third);
        table.Do(battle => battle.UseSkill("test:runs"));
        // A strike at one isn't.
        table.Do(battle => battle.UseSkill("test:one", foe), Lands);
        Assert.Equal((2, 1), (hero.Classes.Of("test:runs").AttacksLeft, foe.Effects.Count));
        hero.Meter = 0;
        var happened = table.Use(null, [.. Lands, .. Misses, .. Lands]);
        Assert.Equal(["foe", "third"], happened.OfType<StrikeLanded>().Select(landed => landed.Target));
        // What follows an attack follows it once, and what its hits do each does.
        Assert.Equal((1, 10.0), (hero.Classes.Of("test:runs").AttacksLeft, hero.Meter));
        Assert.Equal((1, 0, 1), (foe.Effects.Count, other.Effects.Count, third.Effects.Count));

        (foe, other) = (Foe(), Foe(Kit(new InterceptAllyAttackChance { Amount = 50 }), "other"));
        happened = Begun(Hero(Skills(sweep)), foe, other).Use(null, [0.4, .. Lands, .. Lands]);
        Assert.Equal(["other", "other"], happened.OfType<StrikeLanded>().Select(landed => landed.Target));
        // Whoever fell on the way strikes no more, nor is struck.
        hero = Hero(Skills(sweep));
        (foe, other) = (Foe(worn: new() { Artifact1 = "artifact-thornknot-brooch-artifact" }), Foe(id: "other"));
        table = Begun(hero, Friend(), foe, other);
        Hurt(hero, 1);
        Assert.Single(table.Use(null, Lands).OfType<StrikeLanded>());
    }

    [Fact]
    public void AFocusedFighterStrikesHarderWithEverything()
    {
        var hero = Hero(Kit(new OffensePowerPercent { Amount = 50 }, new OffensePowerPercent { Amount = -20 }) with { Skills = [Does(Target(new WeaponStrike())), Does(Target(new SkillDamage { Power = new() { Base = 100 } })) with { Id = "test:burst" }] });
        var foe = Foe();
        var table = Begun(hero, foe);
        var focused = Math.Floor(Power(table.Battle, hero) * 1.5);
        Assert.Equal((focused, focused), (table.Blow(foe), Losses(table.Use(foe, Lands), "foe").Single().Amount));
        // A skill's own damage isn't a blow's.
        Assert.Equal(100, Losses(table.Do(battle => battle.UseSkill("test:burst", foe)), "foe").Single().Amount);
        // So does the off hand, as was foretold.
        var both = Hero(Kit(new OffensePowerPercent { Amount = 100 }), new() { PrimaryHand = Dagger, OffHand = Dagger });
        table = Begun(both, foe = Foe());
        var outlook = table.Battle.OutlookOf(both, foe).Select(strike => strike.Damage).ToList();
        Assert.Equal([2 * Power(table.Battle, both), Math.Floor(2 * Battle.OffHandShare * Power(table.Battle, both))], outlook);
        Assert.Equal(outlook, Losses(table.Do(battle => battle.Attack(foe), [.. Lands, .. Lands]), "foe").Select(lost => lost.Amount));
    }

    // ---------- What a class forbids ----------

    [Fact]
    public void WhatAClassForbids()
    {
        var actions = new (string Name, Func<Battle, Refusal?> Why)[]
        {
            (ActionRestriction.Attack, battle => battle.WhyNotAttack(battle.Find("foe")!)), (ActionRestriction.Skill, battle => battle.WhyNotUseSkill("test:skill")), (ActionRestriction.Guard, battle => battle.WhyNotGuard),
            (ActionRestriction.Evade, battle => battle.WhyNotEvade), (ActionRestriction.Meditate, battle => battle.WhyNotMeditate), (ActionRestriction.Run, battle => battle.WhyNotRun),
            (ActionRestriction.Item, battle => battle.WhyNotUse("consumable-potion-of-health", battle.Find("hero"))),
        };
        string Forbidden(params Effect[] effects)
        {
            var hero = Carrying(Hero(Kit(effects) with { Skills = [Helps] }), "consumable-potion-of-health");
            var battle = Begun(hero, Foe()).Battle;
            Assert.All(actions, action => Assert.True(action.Why(battle) is null or Refusal.Forbidden, $"{action.Name}: {action.Why(battle)}"));
            return string.Join(' ', actions.Where(action => action.Why(battle) is Refusal.Forbidden).Select(action => action.Name));
        }
        Assert.Equal("", Forbidden());
        Assert.Equal("skill guard evade meditate item", Forbidden(new ActionRestriction { AllowedActions = ["attack", "run"] }));
        // Two leave only what both do.
        Assert.Equal("attack guard evade meditate run item", Forbidden(new ActionRestriction { AllowedActions = ["attack", "skill"] }, new ActionRestriction { AllowedActions = ["skill", "run"] }));
        Assert.Equal("attack skill guard evade meditate run item", Forbidden(new ActionRestriction()));
    }

    /// <summary>For the words on a button (GM5-74): of several that forbid it the first, its own passives, its running skills, others', what is on it.</summary>
    [Fact]
    public void WhoForbidsIt()
    {
        static ActionRestriction But(params string[] allowed) => new() { AllowedActions = allowed };
        var hero = Hero(Kit(But("skill", "guard", "evade", "run", "item")) with { Skills = [Runs(0, 5, But("guard", "evade", "item"))] });
        var foe = Foe(Aura(StandingEffect.AllEnemies, But("skill", "evade", "item")));
        hero.Effects = [For(9, new BattleEffect.Held(But("skill", "item")))];
        var table = new ClassTable(hero, foe);
        string?[] Causes() => [.. new[] { "attack", "run", "guard", "evade", "item" }.Select(action => table.Battle.ForbiddenBy(action)?.Name)];
        // Nobody's turn, nobody to forbid anything.
        Assert.Equal([null, null, null, null, null], Causes());
        table.Begin();
        Assert.Equal(["Passive", "Aura", "Aura", "Test", null], Causes());
        table.Use();
        Assert.Equal(["Passive", "Skill", "Aura", "Test", null], Causes());
        table.UntilTurnOf(foe);
        Assert.Equal([null, null, null, null, null], Causes());
    }
}
