using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;
using static Statventure.Game.Tests.BattleSpellHitsTests;
using static Statventure.Game.Tests.CastScenes;
using static Statventure.Game.Tests.ElementScenes;
using Spell = Statventure.Game.Data.Magic.Spell;

namespace Statventure.Game.Tests;

/// <summary>
/// Where the rules of several steps of GM7 meet that were built beside each other (Docs/Game/Magic.md, "Effects"): what waits (A10) and what counts for the next attack or spell, for one
/// alone or as a chance to miss (A24).
/// </summary>
public class BattleSpellsTogetherTests
{
    static BattleEffect.Held Next(double percent, int hits = 1, params string[] kinds) => new(new DamageDealtPercent { Amount = percent, Hits = hits, AttackKinds = kinds }, hits);

    static int? Left(Fighter fighter) => fighter.Effects.Select(timed => timed.Effect).OfType<BattleEffect.Held>().SingleOrDefault()?.Hits;

    static double[] BySpells(IEnumerable<BattleEvent> happened, Fighter fighter) => [.. Losses(happened, fighter.Id).Where(lost => lost.Cause.Kind == CauseKind.Spell).Select(lost => lost.Amount)];

    static IReadOnlyList<BattleEvent> Swing(Table table, Fighter target) => table.Do(battle => battle.Attack(target), 0, 0.999);

    /// <summary>"Its next attack deals 30% less damage" and a charge on that attack's weapon: both the blow and what is added are less, that one attack uses each once, and it is what was shown before.</summary>
    [Fact]
    public void AChargeIsPartOfTheNextAttack()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(Casts(Spell.Nobody, new SpellPart.Charge { To = SpellPart.Self, Attacks = 2 }), hero, foe);
        table.Cast();
        table.UntilNextTurnOf(hero);
        hero.Effects = [.. hero.Effects, For(9, Next(-30))];
        var shown = table.Battle.OutlookOf(hero, foe).Single().Damage;
        var happened = Swing(table, foe);
        Assert.Equal((shown, null), (Damage(happened, foe), Left(hero)));
        Assert.Equal([700], BySpells(happened, foe));
        table.UntilNextTurnOf(hero);
        shown = table.Battle.OutlookOf(hero, foe).Single().Damage;
        happened = Swing(table, foe);
        Assert.Equal(shown, Damage(happened, foe));
        Assert.Equal([1000], BySpells(happened, foe));
    }

    /// <summary>Contempt: what a charge adds to a blow at the one who "takes 15% less" is less as the blow is, and to nobody else's.</summary>
    [Fact]
    public void AChargeKnowsWhomItStrikes()
    {
        foreach (var (by, added) in new[] { ("foe", 850.0), ("other", 1000.0) })
        {
            var (hero, foe) = (Hero(), Foe());
            var table = Begun(Casts(Spell.Nobody, new SpellPart.Charge { To = SpellPart.Self, Attacks = 1 }), hero, foe);
            table.Cast();
            table.UntilNextTurnOf(hero);
            hero.Effects = [.. hero.Effects, For(9, new BattleEffect.Held(new DamageDealtPercent { Amount = -15, AgainstCaster = true })) with { By = by }];
            Assert.Equal([added], BySpells(Swing(table, foe), foe));
        }
    }

    /// <summary>Recursion's second cast is one cast with the first: both are "the next spell", and one of several is used up.</summary>
    [Fact]
    public void ASecondCastIsTheSameNextSpell()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(RulesWith(new Dictionary<string, Spell>
        {
            [Id] = Casts(Spell.Nobody, new SpellPart.NextSpell { To = SpellPart.Self, Turns = 2, RepeatPercent = 60 }), ["bolt"] = Casts(Spell.Enemy, Strikes(SpellPart.Target)),
        }), hero, foe);
        table.Cast();
        table.UntilNextTurnOf(hero);
        hero.Effects = [.. hero.Effects, For(9, Next(-30, 2, "spell"))];
        Assert.Equal([700, 420], BySpells(table.Do(battle => battle.Cast("bolt", foe), Hits, Hits), foe));
        // It is counted as the next action begins.
        Swing(table, foe);
        Assert.Equal(1, Left(hero));
    }

    /// <summary>What lies on an enemy and takes HP from it whenever it is struck is a toll: neither the attack that set it off nor "the next spell", though it comes in its caster's own action.</summary>
    [Fact]
    public void ATollIsNotTheNextSpell()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(Casts(Spell.Enemy, new SpellPart.Trigger { To = SpellPart.Target, At = SpellPart.Trigger.Struck, Turns = 3, Then = [Strikes(SpellPart.Bearer)] }), hero, foe);
        table.Cast(foe, Hits);
        table.UntilNextTurnOf(hero);
        hero.Effects = [For(9, Next(-30, 1, "spell"))];
        Assert.Equal([1000], BySpells(Swing(table, foe), foe));
        table.UntilNextTurnOf(hero);
        Assert.Equal(1, Left(hero));
    }

    /// <summary>A chance to miss is for spells that are cast (Tempest Veil), and for a later strike of a spell's own; an answer always arrives.</summary>
    [Fact]
    public void AnAnswerArrivesThroughAChanceToMiss()
    {
        (Table, Fighter, Fighter) At(string moment, string to)
        {
            var (hero, foe) = (Hero(), Foe());
            var table = Begun(Casts(Spell.Nobody, new SpellPart.Trigger { To = SpellPart.Self, At = moment, Turns = 3, Then = [Strikes(to)] }), hero, foe);
            table.Cast();
            foe.Effects = [For(9, new BattleEffect.Held(new IncomingAttackMissChance { Amount = 50, AttackKinds = ["spell"] }))];
            return (table, hero, foe);
        }
        var (table, hero, foe) = At(SpellPart.Trigger.Struck, SpellPart.Other);
        table.UntilNextTurnOf(foe);
        Assert.Equal([1000], BySpells(Swing(table, hero), foe));
        foreach (var misses in new[] { true, false })
        {
            (table, hero, foe) = At(SpellPart.Trigger.TurnStart, SpellPart.AllEnemies);
            var later = table.UntilNextTurnOf(hero, misses ? 0.49 : 0.5);
            Assert.Equal(misses ? [] : [1000], BySpells(later, foe));
            Assert.Equal(misses, later.OfType<SpellMissed>().Any());
        }
    }

    /// <summary>A Battle Standard has no turns: what waits on it for a moment takes no Action Points from it either.</summary>
    [Fact]
    public void WhatWaitsLeavesAStandardsTurnsAlone()
    {
        foreach (var inert in new[] { false, true })
        {
            var (hero, foe) = (Hero(), Foe(new() { Inert = inert }));
            var table = Begun(Casts(Spell.Nobody, new SpellPart.Trigger { To = SpellPart.Self, At = SpellPart.Trigger.Hits, Turns = 3, Then = [new SpellPart.ActionPoints { To = SpellPart.Other, Amount = -1 }] }), hero, foe, Foe(id: "second"));
            table.Cast();
            table.UntilNextTurnOf(hero);
            Assert.Equal(inert ? 0 : 1, Swing(table, foe).OfType<LossAwaits>().Count());
        }
    }
}
