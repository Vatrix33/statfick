using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using static Statventure.Game.Tests.ClassScenes;

namespace Statventure.Game.Tests;

/// <summary>
/// What classes do when something happens, by hand (GM5 step A8): the moments (a battle's and a turn's start, a fall, a low HP), what
/// the effects do that a class puts on somebody, what is foretold, and what classes make of items and traps.
/// </summary>
public class BattleClassTriggersTests
{
    // As many as a battle holds.
    const int MostFighters = 100;

    static readonly Effect Stronger = new StatPercent { Target = "strength", Amount = 10 };
    static readonly BattleEffect Strong = new BattleEffect.AttributePercent("strength", 10);
    static string Id(string name) => $"consumable-{name.ToLowerInvariant().Replace("'", "").Replace(' ', '-')}";

    // ---------- The moments ----------

    [Fact]
    public void ABattleBegins()
    {
        // For whoever it is for, by whoever stands, before the first turn.
        var (hero, friend, foe) = (Hero(When(ClassTrigger.BattleStart, To(AppliedEffect.AllAllies, Stronger, 3))), Friend(), Foe(When(ClassTrigger.BattleStart, Self(new ShiftTurnMeter { Amount = 999 })), speed: 5));
        var table = new ClassTable(hero, friend, foe);
        table.Begin();
        Assert.Equal((Strong, Strong), (Assert.Single(hero.Effects).Effect, Assert.Single(friend.Effects).Effect));
        Assert.Equal(foe, table.Battle.Current);
        // The fallen begin nothing.
        (hero, friend) = (Hero(When(ClassTrigger.BattleStart, To(AppliedEffect.AllAllies, Stronger, 3))), Friend());
        Hurt(hero, 0);
        new ClassTable(hero, friend, Foe()).Begin();
        Assert.Empty(friend.Effects);
    }

    // The effects somebody has after the hero's blow has felled the foe.
    static string AfterTheFall(ClassKit kit, string bearer, string by = "hero", string? foeOf = null)
    {
        var fighters = new[] { Hero(bearer == "hero" ? kit : null, speed: by == "hero" ? 60 : 1), Friend(bearer == "friend" ? kit : null, speed: 5), Friend(id: "wolf", summonedBy: "friend", worn: new() { PrimaryHand = Sword }, speed: by == "wolf" ? 60 : 1),
            Foe(bearer == "foe" ? kit : null, summonedBy: foeOf, speed: 6), Foe(bearer == "other" ? kit : null, "other", speed: 7) };
        var table = Begun(fighters);
        Hurt(fighters[3], 1);
        table.Do(battle => battle.Attack(fighters[3]), Lands);
        Assert.False(fighters[3].Alive);
        return string.Join(' ', fighters.Where(fighter => fighter.Effects.Any(timed => timed.Effect == Strong)).Select(fighter => fighter.Id));
    }

    [Fact]
    public void AnEnemyFalls()
    {
        var own = To(AppliedEffect.Self, Stronger, 3);
        // By its own blow, or by one its summons struck; nobody else's.
        Assert.Equal("hero", AfterTheFall(When(ClassTrigger.Kill, own), "hero"));
        Assert.Equal("friend", AfterTheFall(When(ClassTrigger.Kill, own), "friend", by: "wolf"));
        Assert.Equal("", AfterTheFall(When(ClassTrigger.Kill, own), "friend"));
        // By anybody's of its side, not of the other's.
        Assert.Equal("friend", AfterTheFall(When(ClassTrigger.EnemyFalls, own), "friend"));
        Assert.Equal("", AfterTheFall(When(ClassTrigger.EnemyFalls, own), "other"));
        // A summon's fall is its summoner's alone, and no enemy's.
        Assert.Equal("", AfterTheFall(When(ClassTrigger.Kill, own), "hero", foeOf: "other"));
        Assert.Equal("", AfterTheFall(When(ClassTrigger.EnemyFalls, own), "hero", foeOf: "other"));
        Assert.Equal("other", AfterTheFall(When(ClassTrigger.SummonFalls, own), "other", foeOf: "other"));
        Assert.Equal("", AfterTheFall(When(ClassTrigger.SummonFalls, own), "other"));
        // The fallen summoner gets nothing: here the summon falls after it.
        Assert.Equal("", AfterTheFall(When(ClassTrigger.SummonFalls, own), "other", foeOf: "friend"));
    }

    [Fact]
    public void ALowHpCallsForHelpOnceADay()
    {
        var kit = new ClassKit { Passives = [new() { Id = "test:help", Name = "Help", Triggers = [new() { When = ClassTrigger.LowHp, ThresholdPercent = 50, Effects = [Self(Stronger, 9)] }] }] };
        var (hero, foe) = (Hero(), Foe(kit));
        var table = Begun(hero, foe);
        table.Blow(foe);
        Assert.Empty(foe.Effects);
        Hurt(foe, foe.MaxHp!.Value / 2);
        table.Blow(foe);
        Assert.Single(foe.Effects);
        Assert.Contains("test:help", foe.Classes.Resting);
        foe.Effects = [];
        table.UntilTurnOf(hero);
        table.Blow(foe);
        Assert.Empty(foe.Effects);

        // It rested as the battle began.
        (hero, foe) = (Hero(), Foe(kit with { Resting = new HashSet<string> { "test:help" } }));
        table = Begun(hero, foe);
        Hurt(foe, 500);
        table.Blow(foe);
        Assert.Empty(foe.Effects);

        // Nobody could come, so it isn't used up; and nobody comes for the fallen.
        var call = new ClassKit { Passives = [new() { Id = "test:help", Name = "Help", Triggers = [new() { When = ClassTrigger.LowHp, ThresholdPercent = 50, Effects = [Self(new SummonAnimals())] }] }] };
        (hero, foe) = (Hero(), Foe(call));
        table = Begun(hero, foe, Foe(id: "other"));
        Hurt(foe, 500);
        table.Blow(foe);
        Assert.Empty(foe.Classes.Resting);
    }

    [Fact]
    public void WhatATurnStartsWith()
    {
        // Each gives back by itself, whoever's it is: a share of the maximum, rounded down, for an enemy a fifth of the HP.
        var (hero, friend) = (Hero(), Friend(new() { Passives = [.. Aura(StandingEffect.AllAllies, new TurnStartRestorePercent { Hp = 5, Mana = 10 }).Passives, .. Kit(new TurnStartRestorePercent { Hp = 1 }).Passives] }));
        var table = Begun(hero, friend, Foe());
        foreach (var fighter in new[] { hero, friend })
            fighter.Sheet = fighter.Sheet with { Hp = 100, Mana = 0 };
        var happened = table.UntilTurnOf(friend);
        Assert.Equal([Math.Floor(friend.MaxHp!.Value * 0.05), Math.Floor(friend.MaxHp.Value * 0.01)], happened.OfType<HpRestored>().Where(back => back.Fighter == "friend").Select(back => back.Amount));
        Assert.Equal(Math.Floor(friend.MaxMana!.Value / 10), happened.OfType<ManaRestored>().Single(back => back.Fighter == "friend").Amount);
        if (table.Battle.Current != hero)
            table.UntilTurnOf(hero);
        Assert.True(hero.Sheet.Hp > 100);
    }

    [Fact]
    public void ABloodSupplyIsDrunkAsATurnStarts()
    {
        var hero = Hero(Kit(new BloodSupplyTurnRestore { Hp = 10, Mana = 20 }) with { BloodSupplies = 2 });
        var table = new ClassTable(hero, Foe());
        hero.Sheet = hero.Sheet with { Hp = 100, Mana = 0 };
        table.Begin();
        Assert.Equal((1, 100 + Math.Floor(hero.MaxHp!.Value / 10), Math.Floor(hero.MaxMana!.Value / 5)), (hero.Classes.BloodSupplies, hero.Sheet.Hp, hero.Sheet.Mana));
        table.UntilTurnOf(hero);
        var hp = hero.Sheet.Hp;
        table.UntilTurnOf(hero);
        Assert.Equal((0, hp), (hero.Classes.BloodSupplies, hero.Sheet.Hp));
    }

    [Fact]
    public void KiComesBackEveryFewTurns()
    {
        var kit = Kit(new KiPoolPercentLevel { Amount = 25 }, new KiRegenTurns { Turns = 2, Amount = 2 }) with { Skills = [Does(Self(Stronger, 1)) with { Ki = 5, ActionPoints = 1 }] };
        var hero = Hero(kit);
        var table = Begun(hero, Foe());
        // A quarter of level 40.
        Assert.Equal((10, 10), (table.Battle.KiMaximumOf(hero), hero.Classes.Ki));
        table.Use();
        table.Use();
        Assert.Equal((0, Refusal.TooLittleKi), (hero.Classes.Ki, table.Battle.WhyNotUseSkill("test:skill")));
        var back = new List<double>();
        for (var turn = 2; turn <= 5; turn++)
        {
            table.UntilTurnOf(hero);
            back.Add(hero.Classes.Ki);
        }
        Assert.Equal([2, 2, 4, 4], back);
        // Never above the most, and a level's share is 1 at the least.
        hero.Classes = hero.Classes with { Ki = 9 };
        table.UntilTurnOf(hero);
        Assert.Equal(10, hero.Classes.Ki);
        // Whole ones, one at the least, and it is told.
        hero = Hero(Kit(new KiPoolPercentLevel { Amount = 25 }, new KiRegenTurns { Turns = 1, Amount = 1.9 }));
        table = Begun(hero, Foe());
        hero.Classes = hero.Classes with { Ki = 3 };
        Assert.Equal(new KiRestored("hero", 1, 4, new(CauseKind.Class, "test:passive", "Passive")), table.UntilTurnOf(hero).OfType<KiRestored>().Single());
        // None as somebody rises again: that turn began before.
        var (risen, foe) = (Hero(Kit(new KiPoolPercentLevel { Amount = 25 }, new KiRegenTurns { Turns = 1, Amount = 2 }), new() { Artifact1 = "artifact-phoenix-plume-artifact" }), Foe(worn: new() { PrimaryHand = Sword }));
        table = Begun(risen, foe, Friend());
        risen.Classes = risen.Classes with { Ki = 3 };
        Hurt(risen, 1);
        table.UntilTurnOf(foe);
        table.Blow(risen);
        Assert.Contains(table.UntilTurnOf(risen), told => told is RoseAgain { Fighter: "hero" });
        Assert.Equal(3, risen.Classes.Ki);
        var little = Hero(Kit(new KiPoolPercentLevel { Amount = 1 }));
        Assert.Equal((1, 0), (Begun(little, Foe()).Battle.KiMaximumOf(little), Begun(Hero(), Foe()).Battle.KiMaximumOf(Hero())));
    }

    [Fact]
    public void ASkillThatCostsHpEveryTurnItRuns()
    {
        var hero = Hero(Skills(Runs(0, 2, new TurnStartMaxHpLossPercent { Amount = 10 })));
        var table = Begun(hero, Foe());
        table.Use();
        var hp = new List<double> { hero.Sheet.Hp };
        for (var turn = 0; turn < 3; turn++)
        {
            table.UntilTurnOf(hero);
            hp.Add(hero.Sheet.Hp);
        }
        var share = Math.Floor(hero.MaxHp!.Value / 10);
        Assert.Equal([hp[0], hp[0] - share, hp[0] - 2 * share, hp[0] - 2 * share], hp);
    }

    /// <summary>What costs its bearer HP every turn takes the last one too, unless it says that it leaves that (Immolate, GM7-65).</summary>
    [Fact]
    public void WhatCostsHpEveryTurnMayLeaveTheLast()
    {
        const int Share = 118;
        // The hero's HP after each of three turns that begin with a loss of a tenth, from so many HP and with such a barrier; what is left of that; what was told of it.
        static (List<double> Hp, double Barrier, List<BattleEvent> Told, Fighter Hero) From(int hp, bool leaves, double barrier = 0, ActorEquipment? worn = null, params Effect[] beside)
        {
            var hero = Hero(Skills(Runs(0, 4, [new TurnStartMaxHpLossPercent { Amount = 10, LeavesLastHp = leaves }, .. beside])), worn);
            var table = Begun(hero, Foe(), Friend());
            table.Use();
            Assert.Equal(Share, Math.Floor(hero.MaxHp!.Value / 10));
            Hurt(hero, hp);
            hero.Barrier = barrier;
            var (after, told) = (new List<double>(), new List<BattleEvent>());
            for (var turn = 0; turn < 3 && hero.Alive; turn++)
            {
                do
                    told.AddRange(table.Do(battle => battle.EndTurn()).Where(one => one is HpLost or ManaLost or Saved or Fell));
                while (hero.Alive && table.Battle.Current != hero);
                after.Add(hero.Sheet.Hp);
            }
            return (after, hero.Barrier, told, hero);
        }
        Assert.Equal([25, 0], From(Share + 25, leaves: false).Hp);
        // It takes all of its share as long as it can, then what there is but one HP, then nothing, and says nothing of that.
        var (left, _, told, _) = From(Share + 25, leaves: true);
        Assert.Equal([25, 1, 1], left);
        Assert.Equal([Share, 24], told.Cast<HpLost>().Select(lost => lost.Amount));
        // A barrier is spent on it as on every loss; only what gets past that stops at the last HP.
        (left, var barrier, told, _) = From(100, leaves: true, barrier: Share + 60);
        Assert.Equal([100, 42, 1], left);
        Assert.Equal(0, barrier);
        Assert.Equal([(0, Share), (58, 60), (41, 0)], told.Cast<HpLost>().Select(lost => (lost.Amount, lost.Absorbed)));
        (left, barrier, _, _) = From(1, leaves: true, barrier: 3 * Share + 7);
        Assert.Equal([1, 1, 1], left);
        Assert.Equal(7, barrier);
        // What saves a life isn't used up for it.
        var locket = new ActorEquipment { Artifact1 = "artifact-second-chance-locket-artifact" };
        Assert.DoesNotContain(FighterTally.DeathSaved, From(15, leaves: true, worn: locket).Hero.Tally.Once);
        Assert.Contains(FighterTally.DeathSaved, From(15, leaves: false, worn: locket).Hero.Tally.Once);
        // Nor does a Lich pay with its Mana.
        Assert.DoesNotContain(From(15, leaves: true, beside: new LichManaBarrier()).Told, one => one is ManaLost);
        Assert.Contains(From(15, leaves: false, beside: new LichManaBarrier()).Told, one => one is ManaLost);
    }

    /// <summary>
    /// Such a loss leaves its bearer's last HP (GM7-65), not that of the allies who share it for a Connected Balancer's wearer: they can fall by it (GM7-76). Where it can take nothing, nobody shares it,
    /// and nothing is used up against it.
    /// </summary>
    [Fact]
    public void WhatLeavesTheLastHpLeavesItToItsBearerAlone()
    {
        // The hero's HP and barrier and the friend's HP after a turn that begins with a loss of a tenth, from so many; what was told of it.
        static (double Hp, double Barrier, double Friend, List<BattleEvent> Told, Fighter Hero) From(int hp, int friendHp, bool leaves, ActorEquipment worn, double barrier = 0)
        {
            var (hero, friend) = (Hero(Skills(Runs(0, 4, new TurnStartMaxHpLossPercent { Amount = 10, LeavesLastHp = leaves })), worn), Friend());
            var table = Begun(hero, Foe(), friend);
            table.Use();
            Hurt(hero, hp);
            Hurt(friend, friendHp);
            hero.Barrier = barrier;
            var told = table.UntilTurnOf(hero).Where(one => one is HpLost or BurdenShared or DamageSoftened or Fell).ToList();
            return (hero.Sheet.Hp, hero.Barrier, friend.Sheet.Hp, told, hero);
        }
        var balancer = new ActorEquipment { Armor = "armor-masterwork-connected-balancer-40-bbmyt-abslk-abbor-s1" };
        // An ally takes half of it, which is more than it has left.
        var (hp, _, friend, told, hero) = From(500, 20, leaves: true, balancer);
        var share = Math.Floor(hero.MaxHp!.Value / 10);
        var half = Math.Floor(share / 2);
        Assert.True(half > 20, "it would defeat the ally");
        Assert.Equal((500 - (share - half), 0), (hp, friend));
        Assert.Equal((20, half), (Losses(told, "friend").Single().Amount, told.OfType<BurdenShared>().Single().Each));
        Assert.Equal("friend", told.OfType<Fell>().Single().Fighter);
        Assert.Contains(From(500, 20, leaves: false, balancer).Told, one => one is Fell { Fighter: "friend" });
        // The wearer can lose nothing: neither does the ally, and nothing is told. With a barrier there is something to share.
        (hp, _, friend, told, _) = From(1, 20, leaves: true, balancer);
        Assert.Equal((1, 20), (hp, friend));
        Assert.Empty(told);
        (hp, var barrier, friend, _, _) = From(1, 200, leaves: true, balancer, barrier: 300);
        Assert.Equal((1, 300 - (share - half), 200 - half), (hp, barrier, friend));
        // A Warding Cord softens the first loss there is, not one of nothing.
        var cord = new ActorEquipment { Artifact1 = "artifact-warding-cord-artifact" };
        Assert.DoesNotContain(FighterTally.FirstHitSoftened, From(1, 20, leaves: true, cord).Hero.Tally.Once);
        Assert.Contains(FighterTally.FirstHitSoftened, From(500, 20, leaves: true, cord).Hero.Tally.Once);
    }

    // ---------- What the effects do ----------

    // What happens as the hero uses a skill that does this, and the battle.
    static (IReadOnlyList<BattleEvent> Happened, ClassTable Table, Fighter Hero, Fighter Foe) Doing(AppliedEffect applied, ClassKit? foes = null, Action<Battle>? change = null, ClassKit? own = null, params Fighter[] others)
    {
        var (hero, foe) = (Hero((own ?? new()) with { Skills = [Does(applied)] }), Foe(foes));
        var table = Begun([hero, foe, .. others]);
        change?.Invoke(table.Battle);
        return (table.Use(applied.Recipient switch { AppliedEffect.Target => foe, AppliedEffect.FriendlyTarget => others.First(other => other.Side == BattleSide.Party), _ => null }), table, hero, foe);
    }

    [Fact]
    public void AStunWithoutADraw()
    {
        var (_, table, hero, foe) = Doing(Target(new StunFor(), 2));
        Assert.True(foe.Stunned);
        table.UntilTurnOf(hero);
        table.UntilTurnOf(hero);
        table.UntilTurnOf(foe);
        Assert.Equal((2, 3), (foe.LastLostTurn, foe.Turns));
        // Some can't be stunned, by anything.
        Assert.False(Doing(Target(new StunFor(), 2), Kit(new StunImmunity())).Foe.Stunned);
    }

    [Fact]
    public void DamageOfASkillsOwnPower()
    {
        // 20 and one and a half of 50 Wisdom; Armor lets it through, resistances don't.
        var damage = new SkillDamage { Power = new() { Base = 20, Primary = "wisdom", PrimaryRatio = 1.5, Secondary = "mind", SecondaryRatio = 0.5 }, Elements = ["fire"] };
        double Done(ClassKit? foes = null, ClassKit? own = null) => Losses(Doing(Target(damage), foes, own: own).Happened, "foe").Single().Amount;
        Assert.Equal(120, Done());
        Assert.Equal(120, Done(Kit(new ArmorFlat { Amount = 500 })));
        Assert.Equal(60, Done(Kit(new ElementResistancePercent { Amount = 50, Element = "fire" })));
        Assert.Equal(84, Done(Kit(new IncomingAttackDamagePercent { Amount = -30, AttackKinds = ["spell"] })));
        // Every skill's stronger, or one class's; what is said of spells counts for it.
        Assert.Equal(180, Done(own: Kit(new SkillPowerPercent { Amount = 50 })));
        Assert.Equal((180, 120), (Done(own: Kit(new SkillPowerPercent { Amount = 50, ClassId = "test" })), Done(own: Kit(new SkillPowerPercent { Amount = 50, ClassId = "monk" }))));
        Assert.Equal(180, Done(own: Kit(new OutgoingAttackDamagePercent { Amount = 50, AttackKinds = ["spell"] })));
        // A whole number before what the target makes of it.
        Assert.Equal(20, Losses(Doing(Target(new SkillDamage { Power = new() { Base = 10.9 } }), Kit(new IncomingAttackDamagePercent { Amount = 100 })).Happened, "foe").Single().Amount);
        Assert.Equal(15, Losses(Doing(Target(new SkillDamage { Power = new() { Base = 10.9 } }), own: Kit(new OutgoingAttackDamagePercent { Amount = 50 })).Happened, "foe").Single().Amount);
        // Without an element it is basic; all enemies are struck without a draw for a miss.
        var other = Foe(id: "other");
        var happened = Doing(To(AppliedEffect.AllEnemies, damage with { Elements = [] }), others: other).Happened;
        Assert.Equal([("foe", "basic"), ("other", "basic")], happened.OfType<HpLost>().Select(lost => (lost.Fighter, lost.Element!)));
    }

    [Fact]
    public void WhatASpellSetsOffASkillsDamageDoes()
    {
        var fire = Target(new SkillDamage { Power = new() { Base = 100 }, Elements = ["fire"] });
        var holy = Target(new SkillDamage { Power = new() { Base = 100 }, Elements = ["holy"] });
        // A share of it comes back; a share of it is Mana, if it is an element's.
        Assert.Equal(20, Losses(Doing(fire, Kit(new ReflectSpellDamagePercent { Amount = 20 })).Happened, "hero").Single().Amount);
        // Whole, before what makes all its caster takes more.
        Assert.Equal(38, Losses(Doing(Target(new SkillDamage { Power = new() { Base = 99 } }), Kit(new ReflectSpellDamagePercent { Amount = 20 }), own: Kit(new IncomingAttackDamagePercent { Amount = 100 })).Happened, "hero").Single().Amount);
        double Mana(AppliedEffect applied) => Doing(applied, Kit(new ManaFromElementalSpellDamage { Amount = 25 }), battle => battle.Find("foe")!.Sheet = battle.Find("foe")!.Sheet with { Mana = 0 }).Foe.Sheet.Mana;
        Assert.Equal((25, 0, 25), (Mana(fire), Mana(holy), Mana(Target(new SkillDamage { Power = new() { Base = 100 }, Elements = ["holy", "fire"] }))));
        Assert.Equal(100 - 25, Losses(Doing(fire, own: null, change: battle => battle.Fighters[0].Sheet = battle.Fighters[0].Sheet with { Race = "wolf" }, foes: Kit(new IncomingSpellDamagePercentVsRace { Amount = -25, RaceIds = ["wolf"] })).Happened, "foe").Single().Amount);
        // Calm: one draw for whether it is lowered once more.
        double Calm(double draw)
        {
            var (hero, foe) = (Hero(Skills(Does(fire))), Foe(Kit(new IncomingSpellExtraReductionChance { Chance = 25, Amount = 50 })));
            return Losses(Begun(hero, foe).Use(foe, draw), "foe").Single().Amount;
        }
        Assert.Equal((50, 100), (Calm(0.24), Calm(0.26)));
        // Twice in a row, each a whole number: 99, 49, 24.
        var (caster, calm) = (Hero(Skills(Does(Target(new SkillDamage { Power = new() { Base = 99 } })))), Foe(Kit(new IncomingSpellExtraReductionChance { Chance = 100, Amount = 50 }, new IncomingSpellExtraReductionChance { Chance = 100, Amount = 50 })));
        Assert.Equal(24, Losses(Begun(caster, calm).Use(calm, 0, 0), "foe").Single().Amount);
        // A blow is no spell.
        var (striker, struck) = (Hero(), Foe(Kit(new ReflectSpellDamagePercent { Amount = 20 }, new ManaFromElementalSpellDamage { Amount = 25 }, new IncomingSpellExtraReductionChance { Chance = 100, Amount = 50 })));
        Assert.Empty(Losses(Begun(striker, struck).Do(battle => battle.Attack(struck), Lands), "hero"));
    }

    [Fact]
    public void HealingAndManaOfASkillsOwnPower()
    {
        var friend = Friend();
        var (happened, _, hero, _) = Doing(To(AppliedEffect.FriendlyTarget, new SkillHeal { Power = new() { Base = 15, Primary = "mind", PrimaryRatio = 2 } }), change: battle => Hurt(battle.Find("friend")!, 10), others: friend);
        Assert.Equal((115, "hero"), (happened.OfType<HpRestored>().Single().Amount, happened.OfType<HpRestored>().Single().By));
        // A whole number before what makes healing larger.
        (happened, _, _, _) = Doing(Self(new SkillHeal { Power = new() { Base = 10.9 } }), change: battle => { Hurt(battle.Fighters[0], 10); battle.Fighters[0].Effects = [For(9, new BattleEffect.HealingPercent(100))]; });
        Assert.Equal(20, happened.OfType<HpRestored>().Single().Amount);
        (happened, _, hero, _) = Doing(Self(new SkillMana { Power = new() { Primary = "mind", PrimaryRatio = 0.5 }, MaxPercent = 10 }), change: battle => battle.Fighters[0].Sheet = battle.Fighters[0].Sheet with { Mana = 0 });
        Assert.Equal(CombatRules.Restored(25, hero.MaxMana!.Value, 10), happened.OfType<ManaRestored>().Single().Amount);
    }

    [Fact]
    public void DamageByTheUsersMana()
    {
        double Smite(ClassKit? foes = null) => Losses(Doing(Target(new DamageMaxManaPercent { Amount = 50, Elements = ["holy"] }), foes).Happened, "foe").Single().Amount;
        var hero = Hero();
        Begun(hero, Foe());
        var half = Math.Floor(hero.MaxMana!.Value / 2);
        Assert.Equal((half, Math.Floor(hero.MaxMana.Value / 2 / 3), Math.Floor(hero.MaxMana.Value / 4)),
            (Smite(), Smite(Kit(new ArmorFlat { Amount = 100 })), Smite(Kit(new ElementResistancePercent { Amount = 50, Element = "holy" }))));
        // Without an element it is a blow's.
        Assert.Equal("physical", Losses(Doing(Target(new DamageMaxManaPercent { Amount = 50 })).Happened, "foe").Single().Element);
    }

    [Fact]
    public void MetersArePushed()
    {
        var (happened, _, _, foe) = Doing(Target(new ShiftTurnMeter { Amount = -250 }), change: battle => battle.Find("foe")!.Meter = 600);
        Assert.Equal((350, -250), (foe.Meter, happened.OfType<MeterPushed>().Single().Amount));
        (happened, _, _, foe) = Doing(Target(new ShiftTurnMeter { Amount = 2500 }), change: battle => battle.Find("foe")!.Meter = 600);
        Assert.Equal((999, 399), (foe.Meter, happened.OfType<MeterPushed>().Single().Amount));
        Assert.Empty(Doing(Target(new ShiftTurnMeter { Amount = -10 }), change: battle => battle.Find("foe")!.Meter = 0).Happened.OfType<MeterPushed>());
        // Nobody who is immune to what harms, or steadfast, is pushed back; hurried they are (GM7-95).
        foreach (var guards in new BattleEffect[] { new BattleEffect.DebuffImmune(), new BattleEffect.Steadfast() })
            foreach (var amount in new[] { -250, 250 })
            {
                (happened, _, _, foe) = Doing(Target(new ShiftTurnMeter { Amount = amount }), change: battle => (battle.Find("foe")!.Meter, battle.Find("foe")!.Effects) = (600, [For(9, guards)]));
                Assert.Equal((amount < 0 ? 600 : 850, amount < 0 ? 1 : 0, amount < 0 ? 0 : 1), (foe.Meter, happened.OfType<PushRefused>().Count(), happened.OfType<MeterPushed>().Count()));
            }
    }

    [Fact]
    public void HelpfulEffectsAreTakenAwayTheOldestFirst()
    {
        static void Bears(Battle battle) => battle.Find("foe")!.Effects =
        [
            For(9, new BattleEffect.Stanced(Stance.Guard)), For(9, new BattleEffect.AttributePercent("mind", -10), "weak"), For(9, new BattleEffect.DefensePercent("armor", 10), "stone") with { Incurable = true },
            For(9, new BattleEffect.AttributePercent("mind", 10), "first"), For(9, new BattleEffect.DamagePercent(10), "second"), For(9, new BattleEffect.SpellPowerPercent(10), "third"),
        ];
        string Left(double amount) => string.Join(' ', Doing(Target(new Dispel { Amount = amount }), change: Bears).Foe.Effects.Select(timed => timed.Key));
        Assert.Equal(("test weak stone second third", "test weak stone third", "test weak stone"), (Left(1), Left(2), Left(9)));
        Assert.Equal(2, Doing(Target(new Dispel { Amount = 2 }), change: Bears).Happened.OfType<EffectDispelled>().Count());
    }

    /// <summary>A class's skill ends what a spell can (GM7-106): a barrier, HP each turn and a ward too, and more maximum HP with the HP above what is left; no harm, no taunt, no trap.</summary>
    [Fact]
    public void ASkillEndsEveryBuffASpellCan()
    {
        var (happened, foe) = (default(List<BattleEvent>), default(Fighter));
        string Left(params BattleEffect[] borne)
        {
            var done = Doing(Target(new Dispel { Amount = 9 }), change: battle =>
            {
                var one = battle.Find("foe")!;
                one.Effects = [.. borne.Select((effect, at) => For(9, effect, $"e{at}"))];
                one.Sheet = one.Sheet with { Hp = (int)one.MaxHp!.Value };
            });
            (happened, foe) = ([.. done.Happened], done.Foe);
            return string.Join(' ', done.Foe.Effects.Select(timed => timed.Key).Where(key => key != "test"));
        }
        Assert.Equal("", Left(new BattleEffect.TimedBarrier(50), new BattleEffect.Regeneration(5, 0), new BattleEffect.DamageTakenPercent(-5), new BattleEffect.DebuffImmune()));
        Assert.Equal("e0 e1 e2 e3", Left(new BattleEffect.Poison(5), new BattleEffect.Held(new TauntChance { Amount = 50 }), new BattleEffect.Trap(TrapKind.Spring, 1, 1), new BattleEffect.DamageTakenPercent(5)));
        Assert.Equal("", Left(new BattleEffect.Held(new MaxHpPercent { Amount = 20 })));
        Assert.Equal(foe!.MaxHp!.Value, foe.Sheet.Hp);
        Assert.Contains(happened!, one => one is HpLost { Fighter: "foe" });
    }

    [Fact]
    public void WhatACureTakesAndWhatDebuffImmunityRefuses()
    {
        TimedEffect Held(string key, Effect effect) => For(9, new BattleEffect.Held(effect), key);
        // A duel, a guard, a taunt and a ward are no harm; a mark is one that nothing takes away.
        var friend = Friend();
        var table = Begun(Hero(Skills(Does(To(AppliedEffect.FriendlyTarget, new Cure { Amount = Cure.Everything })))), friend, Foe());
        friend.Effects =
        [
            For(9, new BattleEffect.Duel("foe"), "duel"), For(9, new BattleEffect.Guarded(), "guarded"), For(9, new BattleEffect.Foretold("attack", 1, 1, 1, 1), "foretold"),
            Held("ward", new IncomingAttackDamagePercent { Amount = -20 }), Held("even", new IncomingAttackDamagePercent()), Held("taunt", new TauntChance { Amount = 10 }),
            Held("more", new IncomingAttackDamagePercent { Amount = 20 }), Held("open", new IncomingWeaponHitAlways()),
            For(9, new BattleEffect.Mark(10, 10, false, 0, null), "mark"), For(9, new BattleEffect.Mark(10, 10, true, 0, null), "own") with { Incurable = true },
        ];
        // One draw for each it takes.
        table.Use(friend, 0, 0, 0);
        Assert.Equal("duel guarded foretold ward even taunt own", string.Join(' ', friend.Effects.Select(timed => timed.Key)));
        // Who takes no debuffs isn't opened, but warded.
        bool Takes(Effect effect) => Doing(Target(effect, 2), change: battle => battle.Find("foe")!.Effects = [For(9, new BattleEffect.DebuffImmune(), "immune")]).Foe.Effects.Count == 2;
        Assert.Equal((false, false, true), (Takes(new IncomingWeaponHitAlways()), Takes(new IncomingAttackDamagePercent { Amount = 20 }), Takes(new IncomingAttackDamagePercent { Amount = -20 })));
    }

    [Fact]
    public void AWeaponChangesHands()
    {
        IReadOnlyList<BattleEvent> Steals(ActorEquipment worn, out Fighter thief, out Fighter from, params string[] pack)
        {
            (thief, from) = (Hero(Skills(Does(Target(new StealWeapon())))), Carrying(Foe(worn: worn), pack));
            return Begun(thief, from).Use(from);
        }
        // The first hand's, with the off hand's if it is the same one, and not another copy in the pack.
        Assert.Equal("foe", Steals(new() { PrimaryHand = Dagger, OffHand = Dagger }, out var thief, out var from, Dagger).OfType<WeaponStolen>().Single().From);
        Assert.Contains(Dagger, thief.Sheet.Gear!.Items);
        Assert.Equal((null, null, 1), (from.Sheet.Gear!.Equipment.PrimaryHand, from.Sheet.Gear.Equipment.OffHand, from.Sheet.Gear.Items.Count(item => item == Dagger)));
        Steals(new() { PrimaryHand = Sword, OffHand = Dagger }, out _, out from);
        Assert.Equal((null, Dagger), (from.Sheet.Gear!.Equipment.PrimaryHand, from.Sheet.Gear.Equipment.OffHand));
        // Bare hands have none to take.
        Assert.Empty(Steals(new(), out _, out _).OfType<WeaponStolen>());
    }

    [Fact]
    public void BloodSuppliesAreGainedAndDrunk()
    {
        var (happened, _, hero, _) = Doing(Self(new GainBloodSupplies { Amount = 2 }), own: new() { BloodSupplies = 1 });
        Assert.Equal((3, new BloodSuppliesChanged("hero", 2, 3, new(CauseKind.Class, "test:skill", "Skill"))), (hero.Classes.BloodSupplies, happened.OfType<BloodSuppliesChanged>().Single()));
        // All of them, each worth its share of every attribute.
        (happened, _, hero, _) = Doing(Self(new AllStatsPercentPerBloodSupply { Amount = 10 }, 3), own: new() { BloodSupplies = 4 });
        Assert.Equal((0, new BattleEffect.AttributePercent(null, 40)), (hero.Classes.BloodSupplies, Assert.Single(hero.Effects).Effect));
        Assert.Empty(Doing(Self(new AllStatsPercentPerBloodSupply { Amount = 10 }, 3)).Hero.Effects);
        // The most there can be more are no fewer.
        Assert.Equal(int.MaxValue, Doing(Self(new GainBloodSupplies { Amount = int.MaxValue }), own: new() { BloodSupplies = 1 }).Hero.Classes.BloodSupplies);
        // Nor are there fewer than none.
        Assert.Equal(0, Doing(Self(new GainBloodSupplies { Amount = -3 }), own: new() { BloodSupplies = 1 }).Hero.Classes.BloodSupplies);
    }

    [Fact]
    public void HpAndManaBecomeANumber()
    {
        (int Hp, int Mana) Set(double? hp, double? mana, int from = 100)
        {
            var hero = Doing(Self(new SetResources { Hp = hp, Mana = mana }), change: battle => battle.Fighters[0].Sheet = battle.Fighters[0].Sheet with { Hp = from, Mana = 20 }).Hero;
            return (hero.Sheet.Hp, hero.Sheet.Mana);
        }
        Assert.Equal([(1, 0), (1, 20), (100, 5), (150, 25), (100, 20)], new[] { Set(1, 0), Set(1, null), Set(null, 5), Set(150, 25), Set(null, null) });
        // At 0 it falls.
        var (happened, _, hero, _) = Doing(Self(new SetResources { Hp = 0 }));
        Assert.False(hero.Alive);
        Assert.Contains(happened, one => one is Fell { Fighter: "hero" });
        Assert.Equal(new HpLost("hero", 95, 0, null, new(CauseKind.Class, "test:skill", "Skill"), null), Doing(Self(new SetResources { Hp = 5.9 }), change: battle => Hurt(battle.Fighters[0], 100)).Happened.OfType<HpLost>().Single());
        // What it has already is nothing to tell of; parts of one don't count.
        Assert.Single(Doing(Self(new SetResources { Hp = 100, Mana = 20 }), change: battle => battle.Fighters[0].Sheet = battle.Fighters[0].Sheet with { Hp = 100, Mana = 20 }).Happened);
        Assert.Equal(((100, 25), (100, 5)), (Set(null, 25.9), Set(null, 5.9)));
        Assert.Equal(15, Doing(Self(new SetResources { Mana = 5.9 }), change: battle => battle.Fighters[0].Sheet = battle.Fighters[0].Sheet with { Mana = 20 }).Happened.OfType<ManaLost>().Single().Amount);
        // It is no damage taken.
        Assert.Equal(0, Doing(Self(new SetResources { Hp = 5 })).Hero.DamageSum);
    }

    [Fact]
    public void AnAfflictionGoesOnToTheNext()
    {
        var (hero, foe, second, third) = (Hero(When(ClassTrigger.EnemyFalls, Target(new SpreadAffliction()))), Foe(), Foe(id: "second"), Foe(id: "third"));
        var table = Begun(hero, foe, second, third);
        table.UntilTurnOf(hero);
        // The foe is in its first turn's wake; of its poison two whole turns are left.
        Assert.Equal(1, foe.Turns);
        second.Turns = 5;
        foe.Effects = [For(9, new BattleEffect.DefensePercent("armor", 10), "own"), For(9, new BattleEffect.AttributePercent("mind", -10), "mind"), For(4, new BattleEffect.Poison(7), "venom") with { By = "friend" }, For(9, new BattleEffect.DefensePercent("armor", -10), "later")];
        Hurt(foe, 1);
        table.Do(battle => battle.Attack(foe), Lands);
        var spread = Assert.Single(second.Effects);
        Assert.Equal((new BattleEffect.Poison(7), 8, "friend", "test:passive:hero"), (spread.Effect, spread.Ends, spread.By, spread.Key));
        Assert.Empty(third.Effects);
        // A loss of Armor or Evasion too; with nobody left, or nothing to spread, nothing.
        second.Effects = [For(9, new BattleEffect.DefenseFlat("evasion", -10))];
        Hurt(second, 1);
        table.Do(battle => battle.Attack(second), Lands);
        Assert.IsType<BattleEffect.DefenseFlat>(Assert.Single(third.Effects).Effect);
        Hurt(third, 1);
        table.UntilTurnOf(hero);
        table.Do(battle => battle.Attack(third), Lands);
        Assert.Equal(BattleOutcome.Victory, table.Battle.Outcome);
    }

    // ---------- Marks ----------

    static ClassSkill Marking(string id, bool shared, double advance = 0) => new()
    {
        Id = id, Name = "Mark", Target = ClassSkill.Enemy, UsesPerBattle = 1, RestDays = 1,
        Triggers = [new() { Effects = [Target(new MarkTarget { DamagePercent = 50, HitPercent = 100, Shared = shared, TurnAdvance = advance })] }],
    };

    [Fact]
    public void AMarkedOneIsHurtMoreByItsMarker()
    {
        foreach (var shared in new[] { false, true })
        {
            var (hero, friend, foe, second) = (Hero(Skills(Marking("mark", shared), Marking("again", shared))), Friend(worn: new() { PrimaryHand = Sword }, speed: 58), Foe(Kit(new EvasionFlat { Amount = 1000 }), speed: 5), Foe(id: "second", speed: 5));
            var table = Begun(hero, friend, foe, second);
            var chance = table.Battle.OutlookOf(hero, foe)[0].HitPercent;
            table.Do(battle => battle.UseSkill("mark", foe));
            var power = Power(table.Battle, hero);
            Assert.True(table.Battle.OutlookOf(hero, foe)[0].HitPercent > chance);
            Assert.Equal(Math.Floor(power * 1.5), table.Blow(foe));
            // Its own mark is its own, a shared one everybody's of its side.
            table.UntilTurnOf(friend);
            Assert.Equal(Math.Floor(Power(table.Battle, friend) * (shared ? 1.5 : 1)), table.Blow(foe));
            table.UntilTurnOf(hero);
            // One at a time: the new one takes the old one's place.
            table.Do(battle => battle.UseSkill("again", second));
            Assert.Equal((0, 1), (foe.Effects.Count, second.Effects.Count));
        }
    }

    [Fact]
    public void TheMarkedOnesFallMakesTheSkillReady()
    {
        var (hero, foe) = (Hero(Skills(Marking("mark", false))), Foe());
        var table = Begun(hero, foe, Foe(id: "other"));
        table.Do(battle => battle.UseSkill("mark", foe));
        Assert.Equal(Refusal.SkillUsedUp, table.Battle.WhyNotUseSkill("mark", foe));
        Hurt(foe, 1);
        var happened = table.Do(battle => battle.Attack(foe), Lands);
        Assert.Contains(happened, one => one is SkillsRefreshed { Fighter: "hero", Cause.Id: "mark" });
        Assert.Null(table.Battle.WhyNotUseSkill("mark", table.Battle.Find("other")));
        Assert.DoesNotContain("mark", hero.Classes.Resting);
        // By somebody else's hand it isn't.
        var (marker, friend) = (Hero(Skills(Marking("mark", false))), Friend(worn: new() { PrimaryHand = Sword }, speed: 59));
        foe = Foe(speed: 5);
        table = Begun(marker, friend, foe, Foe(id: "other", speed: 5));
        table.Do(battle => battle.UseSkill("mark", foe));
        Hurt(foe, 1);
        table.UntilTurnOf(friend);
        table.Do(battle => battle.Attack(foe), Lands);
        Assert.Contains("mark", marker.Classes.Resting);
    }

    [Fact]
    public void ASharedMarkPushesTheOthersOn()
    {
        var (hero, friend, foe) = (Hero(Skills(Marking("mark", true, 100))), Friend(speed: 1), Foe(speed: 1));
        var table = Begun(hero, friend, foe);
        table.Do(battle => battle.UseSkill("mark", foe));
        (hero.Meter, friend.Meter, foe.Meter) = (0, 300, 300);
        table.Blow(foe, Misses);
        Assert.Equal((0, 300, 300), (hero.Meter, friend.Meter, foe.Meter));
        table.Blow(foe);
        Assert.Equal((0, 400, 300), (hero.Meter, friend.Meter, foe.Meter));
    }

    // ---------- Who comes ----------

    [Fact]
    public void AStandardStandsBesideItsBearer()
    {
        var friend = Friend(worn: new() { PrimaryHand = Sword });
        var (happened, table, hero, foe) = Doing(Self(new RaiseStandard { HpPercent = 20, DamagePercent = 50 }), others: friend);
        var standard = table.Battle.Find(happened.OfType<Summoned>().Single().Fighter)!;
        Assert.Equal((Math.Floor(hero.MaxHp!.Value / 5), Math.Floor(hero.MaxHp.Value / 5), 0.0, 40, BattleSide.Party, Battle.StandardId, 0.0),
            (standard.MaxHp!.Value, (double)standard.Sheet.Hp, standard.MaxMana!.Value, standard.Sheet.Level, standard.Side, standard.CalledAs, table.Battle.ValuesOf(standard).Armor));
        // A thing: not in the way of what is thrown at all who can act.
        Assert.True(standard.Traits.Inert);
        // Its whole side does more as long as it stands, and it never has a turn.
        Assert.Equal(Math.Floor(Power(table.Battle, hero) * 1.5), table.Blow(foe));
        Assert.DoesNotContain(table.UntilTurnOf(hero), one => one is TurnBegan { Fighter: "summon-1" });
        Assert.Equal(Math.Floor(Power(table.Battle, hero) * 1.5), table.Blow(foe));
        Hurt(standard, 0);
        Assert.Equal(Power(table.Battle, hero), table.Blow(foe));
    }

    [Fact]
    public void AStandardFallsWithItsBearer()
    {
        var (hero, friend, foe) = (Hero(Skills(Does(Self(new RaiseStandard())))), Friend(), Foe(worn: new() { PrimaryHand = Sword }));
        var table = Begun(hero, friend, foe);
        table.Use();
        Hurt(hero, 1);
        table.UntilTurnOf(foe);
        var happened = table.Do(battle => battle.Attack(hero), Lands);
        Assert.Equal([new Fell("hero", "foe"), new Fell("summon-1", null)], happened.OfType<Fell>());
        Assert.False(table.Battle.Find("summon-1")!.Alive);
        // Many can stand at once, but the battle holds no more than it holds.
        var crowd = Enumerable.Range(0, MostFighters - 2).Select(i => Friend(id: $"friend-{i}", speed: 1)).ToArray();
        hero = Hero(Skills(Does(Self(new RaiseStandard()))));
        table = Begun([hero, Foe(), .. crowd]);
        table.Use();
        Assert.Equal(MostFighters, table.Battle.Fighters.Count);
    }

    // Two beasts and a man that can be called, by their level.
    static BattleRules WithCreatures()
    {
        Creature Of(string id, int level, string race, string classId)
        {
            var fighter = One(id, BattleSide.Party, 20, new() { Levels = new Dictionary<string, int> { [classId] = level } }, race: race, level: level);
            return new(id, id, fighter.Sheet, FighterTraits.None);
        }
        return RulesWith(null, Of("pup", 5, "wolf", "beast"), Of("wolf", 30, "wolf", "beast"), Of("bear", 38, "bear", "beast"), Of("man", 20, "human", "monk"));
    }

    // The creatures that come as the hero uses a skill that does this.
    static string Called(Effect effect, double[] draws, out ClassTable table, ClassKit? own = null)
    {
        table = new(WithCreatures(), Hero((own ?? new()) with { Skills = [Does(Self(effect))] }), Foe());
        table.Begin();
        table.Use(null, draws);
        return string.Join(' ', table.Battle.Fighters.Skip(2).Select(fighter => fighter.CalledAs));
    }

    [Fact]
    public void ACreatureComesByName()
    {
        Assert.Equal("wolf wolf", Called(new SummonCreature { Creature = "wolf", Count = 2 }, [], out var table));
        var wolf = table.Battle.Fighters[2];
        Assert.Equal(("hero", BattleSide.Party, 50), (wolf.SummonedBy, wolf.Side, wolf.Sheet.Attributes[AttributeKeys.Strength]));
        // Its own class came with it.
        Assert.True(wolf.Classes.Kit.Has("beast"));
        // Stronger by the skill and by its summoner's classes, one sum.
        Called(new SummonCreature { Creature = "wolf", StatsPercent = 10 }, [], out table, Kit(new SummonBaseStatsPercent { Amount = 40 }));
        Assert.Equal(75, table.Battle.Fighters[2].Sheet.Attributes[AttributeKeys.Strength]);
        // At most so many of a kind at a time.
        Assert.Equal("wolf", Called(new SummonCreature { Creature = "wolf", Count = 2, MostActive = 1 }, [], out table));
        table.Use();
        Assert.Equal(3, table.Battle.Fighters.Count);
        Hurt(table.Battle.Fighters[2], 0);
        table.Use();
        Assert.Equal(4, table.Battle.Fighters.Count);
    }

    [Fact]
    public void BeastsComeByChance()
    {
        // One draw for each, of those that fit: the class, the race, the level.
        Assert.Equal("pup bear", Called(new SummonAnimals { Count = 2 }, [0, 0.99], out _));
        Assert.Equal("wolf", Called(new SummonAnimals { RaceIds = ["wolf"] }, [0.5], out _));
        Assert.Equal("pup", Called(new SummonAnimals { LevelFactor = 0.7 }, [0.99], out _));
        Assert.Equal("wolf", Called(new SummonAnimals { LevelFactor = 0.75 }, [0.99], out _));
        Assert.Equal(("wolf", "wolf"), (Called(new SummonAnimals { MinimumLevel = 6 }, [0], out _), Called(new SummonAnimals { MinimumLevel = 30 }, [0], out _)));
        Assert.Equal("wolf", Called(new SummonAnimals { MaximumLevel = 30 }, [0.99], out _));
        Assert.Equal("man", Called(new SummonAnimals { ClassId = "monk" }, [0.99], out _));
        // Where nobody fits there is no draw.
        Assert.Equal("", Called(new SummonAnimals { RaceIds = ["dragon"] }, [], out _));
        // Shown before it happens nobody has come yet.
        var table = new ClassTable(WithCreatures(), Hero(Skills(Does(Self(new SummonAnimals())))), Foe());
        table.Begin();
        var copy = table.Battle.Copy();
        Assert.ThrowsAny<Exception>(() => copy.UseSkill("test:skill"));
    }

    // ---------- Foretelling ----------

    static ClassSkill Foretelling => Does(Target(new PredictAction { DefensePercent = 50, DamageTakenPercent = -20, Turns = 2, WrongDefensePercent = 10 }));

    [Fact]
    public void ForetoldRight()
    {
        var (hero, foe) = (Hero(Skills(Foretelling, Foretelling with { Id = "test:other" })), Foe());
        var table = Begun(hero, foe);
        Assert.Equal((Refusal.NothingForetold, Refusal.NothingForetold, null),
            (table.Battle.WhyNotUseSkill("test:skill", foe), table.Battle.WhyNotUseSkill("test:skill", foe, "sleep"), table.Battle.WhyNotUseSkill("test:skill", foe, Battle.Defend)));
        table.Do(battle => battle.UseSkill("test:skill", foe, Battle.Defend));
        table.UntilTurnOf(foe);
        // Guard is a defence, and only the first thing it does counts.
        var happened = table.Do(battle => battle.Guard());
        Assert.Equal(("hero", "foe", ActionRestriction.Guard, true), happened.OfType<ForetellingTold>().Select(told => (told.Foreteller, told.Fighter, told.Action, told.Right)).Single());
        Assert.Equal([new BattleEffect.DefensePercent("armor", 50), new BattleEffect.DefensePercent("evasion", 50), new BattleEffect.DamageTakenPercent(-20)], hero.Effects.Select(timed => timed.Effect));
        Assert.DoesNotContain(foe.Effects, timed => timed.Effect is BattleEffect.Foretold);
        // Two turns of its own.
        table.UntilTurnOf(hero);
        Assert.Equal(3, hero.Effects.Count);
        table.UntilTurnOf(hero);
        table.UntilTurnOf(hero);
        Assert.Empty(hero.Effects);
    }

    [Fact]
    public void ForetoldWrong()
    {
        var (hero, foe) = (Hero(Skills(Foretelling)), Foe());
        var table = Begun(hero, foe);
        table.Do(battle => battle.UseSkill("test:skill", foe, ActionRestriction.Spell));
        table.UntilTurnOf(foe);
        // Somebody who does nothing shows nothing yet.
        table.UntilTurnOf(foe);
        var happened = table.Do(battle => battle.Attack(hero), Lands);
        Assert.False(happened.OfType<ForetellingTold>().Single().Right);
        Assert.Equal([new BattleEffect.DefensePercent("armor", 10), new BattleEffect.DefensePercent("evasion", 10)], hero.Effects.Select(timed => timed.Effect));
        // Told once.
        Assert.Empty(table.Do(battle => battle.Attack(hero), Lands).OfType<ForetellingTold>());
        // Running, too, is something else than what was foretold.
        (hero, foe) = (Hero(), Foe(Skills(Foretelling)));
        table = Begun(hero, foe);
        table.UntilTurnOf(foe);
        table.Do(battle => battle.UseSkill("test:skill", hero, ActionRestriction.Attack));
        table.UntilTurnOf(hero);
        Assert.False(table.Do(battle => battle.Run(), 0.9999).OfType<ForetellingTold>().Single().Right);
    }

    [Fact]
    public void WhatCanBeForetold()
    {
        foreach (var (foretold, act) in new (string, Func<Battle, IReadOnlyList<BattleEvent>>)[]
            {
                (ActionRestriction.Attack, battle => battle.Attack(battle.Find("hero")!)), (ActionRestriction.Skill, battle => battle.UseSkill("test:skill")), (Battle.Defend, battle => battle.Evade()),
                (ActionRestriction.Meditate, battle => battle.Meditate()), (ActionRestriction.Item, battle => battle.Use(Id("Potion of Health"), battle.Current)),
            })
        {
            var (hero, foe) = (Hero(Skills(Foretelling)), Carrying(Foe(Skills(Does(Self(Stronger, 1)))), Id("Potion of Health")));
            var table = Begun(hero, foe);
            table.Do(battle => battle.UseSkill("test:skill", foe, foretold));
            table.UntilTurnOf(foe);
            Assert.True(table.Do(act, foretold is ActionRestriction.Attack ? Lands : foretold is ActionRestriction.Item ? [0] : []).OfType<ForetellingTold>().Single().Right, foretold);
        }
        Assert.Contains(ActionRestriction.Spell, Battle.Foretellable);
        // Whatever else the skill does.
        var teller = Hero(Skills(Foretelling with { Triggers = [new() { Effects = [Self(Stronger, 1), .. Foretelling.Triggers[0].Effects] }] }));
        var seen = Foe();
        Assert.Equal(Refusal.NothingForetold, Begun(teller, seen).Battle.WhyNotUseSkill("test:skill", seen));
    }

    // ---------- Items and traps ----------

    [Fact]
    public void ItemsInAnAlchemistsHand()
    {
        (double Healed, int Left) Drinks(double draw, params Effect[] effects)
        {
            var hero = Carrying(Hero(Kit(effects)), Id("Potion of Health"));
            var table = Begun(hero, Foe());
            Hurt(hero, 1);
            var happened = table.Do(battle => battle.Use(Id("Potion of Health"), hero), draw);
            return (happened.OfType<HpRestored>().Single().Amount, hero.Sheet.Gear!.Items.Count(item => item == Id("Potion of Health")));
        }
        var plain = Drinks(0);
        Assert.Equal(0, plain.Left);
        Assert.Equal(plain.Healed * 1.5, Drinks(0, new ConsumablePowerPercent { Amount = 50 }).Healed, 1.0);
        Assert.Equal((1, 0), (Drinks(0.19, new ConsumableRetentionChance { Amount = 20 }).Left, Drinks(0.21, new ConsumableRetentionChance { Amount = 20 }).Left));
        // A Mana potion's does so too, both of its parts.
        var drinker = Carrying(Hero(Kit(new ConsumablePowerPercent { Amount = 50 })), Id("Potion of Mana"));
        var bar = Begun(drinker, Foe());
        drinker.Sheet = drinker.Sheet with { Mana = 0 };
        Assert.Equal(CombatRules.Restored(20 * 1.5, drinker.MaxMana!.Value, 10 * 1.5), bar.Do(battle => battle.Use(Id("Potion of Mana"), drinker), 0).OfType<ManaRestored>().Single().Amount);
        // What keeps traps keeps nothing else.
        Assert.Equal(0, Drinks(0, new TrapRetentionChance { Amount = 100 }).Left);
    }

    [Fact]
    public void TrapsInATrappersHand()
    {
        (List<double> Snapped, int Left) LaysFor(double armor, double keeps, params Effect[] effects)
        {
            var (hero, foe) = (Carrying(Hero(Kit(effects), new()), Id("Spring Trap")), Foe(Kit(new ArmorFlat { Amount = armor })));
            var table = Begun(hero, foe);
            table.Do(battle => battle.Use(Id("Spring Trap"), battle.Find("hero")), keeps);
            var kept = hero.Sheet.Gear!.Items.Count(item => item == Id("Spring Trap"));
            var bites = new List<double>();
            for (var blow = 0; blow < 3; blow++)
            {
                table.UntilTurnOf(foe);
                bites.Add(Losses(table.Do(battle => battle.Attack(hero), Lands), "foe").Sum(lost => lost.Amount));
            }
            return (bites, kept);
        }
        (List<double> Snapped, int Left) Lays(double keeps, params Effect[] effects) => LaysFor(50, keeps, effects);
        // Twenty through 50 Armor, once.
        var (snapped, left) = Lays(0);
        Assert.Equal([10, 0, 0], snapped);
        Assert.Equal(0, left);
        Assert.Equal([15, 0, 0], Lays(0, new TrapDamagePercent { Amount = 50 }).Snapped);
        Assert.Equal([13, 0, 0], Lays(0, new TrapArmorPiercePercent { Amount = 50 }).Snapped);
        Assert.Equal([10, 10, 0], Lays(0, new TrapAdditionalTriggers { Amount = 1 }).Snapped);
        Assert.Equal([10, 10, 10], Lays(0, new TrapAdditionalTriggers { Amount = int.MaxValue }).Snapped);
        // 27.8 are 27 before the Armor.
        Assert.Equal([21, 0, 0], LaysFor(12, 0, new TrapDamagePercent { Amount = 39 }).Snapped);
        Assert.Equal((1, 0), (Lays(0.24, new TrapRetentionChance { Amount = 25 }).Left, Lays(0, new ConsumableRetentionChance { Amount = 100 }).Left));
        // A skill can lay one too, and uses nothing up for it.
        var (layer, foe) = (Hero(Skills(Does(Self(new TrapSpring { Amount = 10, Cap = 20 })))), Foe());
        var table = Begun(layer, foe);
        table.Use();
        Assert.Single(layer.Effects);
        table.UntilTurnOf(foe);
        Assert.Equal(20, Losses(table.Do(battle => battle.Attack(layer), Lands), "foe").Sum(lost => lost.Amount));
    }
}
