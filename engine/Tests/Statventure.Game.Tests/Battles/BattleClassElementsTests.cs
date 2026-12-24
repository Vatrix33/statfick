using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using static Statventure.Game.Tests.ClassScenes;

namespace Statventure.Game.Tests;

/// <summary>What the classes (GM5 step A8) and the elements' statuses (step A6) are to each other.</summary>
public class BattleClassElementsTests
{
    static StatusChance Sure(string status, int stacks = 1) => new(status, 100, 3) { Amount = 10, Stacks = stacks };

    // A spell of the hero's that does nothing but put a status on somebody; whether it was refused.
    static bool Refused(ClassTable table, Fighter target, StatusChance status)
    {
        var hero = table.Battle.Find("hero")!;
        var cause = new Cause(CauseKind.Item, "spell", "Spell");
        return table.Do(battle => battle.Happened(() => battle.StrikeWith(new(0, ["none"], HitKind.Spell, hero, cause), [target], new(status))), 0.0).OfType<EffectRefused>().Any();
    }

    [Fact]
    public void WhoseClassCantBeStunnedNeverFreezesButIsShocked()
    {
        var foe = Foe(Kit(new StunImmunity()));
        var table = Begun(Hero(), foe);
        Assert.True(Refused(table, foe, Sure("frozen") with { Unpreventable = true }));
        Assert.True(Refused(table, foe, Sure("chilled", stacks: 3)));
        Assert.Equal("chilled x3", ElementScenes.Borne(foe));
        // Its Action Points it can lose.
        Assert.False(Refused(table, foe, Sure("shocked")));
        Assert.Equal("chilled x3, shocked", ElementScenes.Borne(foe));
        Assert.Contains(new ActionPointsLost("foe", 1, ActionPointLoss.Shock), table.UntilTurnOf(foe));
    }

    // Whether a foe that resists Fire by so much burns, with these classes on it and against it.
    static bool Burns(double resists, ClassKit? own = null, ClassKit? against = null, Action<ClassTable>? first = null)
    {
        var foe = One("foe", BattleSide.Enemies, 70, own, traits: ElementScenes.Resisting("fire", resists));
        var table = Begun(Hero(against), foe);
        first?.Invoke(table);
        return !Refused(table, foe, Sure("burning"));
    }

    [Fact]
    public void AClassThatResistsAnElementWhollyIsImmuneToItsStatus()
    {
        Assert.True(Burns(99));
        Assert.False(Burns(100));
        Assert.True(Burns(0, Kit(new ElementResistancePercent { Element = "fire", Amount = 99 })));
        Assert.False(Burns(0, Kit(new ElementResistancePercent { Element = "fire", Amount = 100 })));
        Assert.True(Burns(0, Kit(new ElementResistancePercent { Element = "ice", Amount = 100 })));
        // Spells that hurt it less count as a resistance, its race's way; those that hurt it more by its own nature too.
        Assert.False(Burns(80, Kit(new IncomingSpellDamagePercent { Element = "fire", Amount = -20 })));
        Assert.True(Burns(80, Kit(new IncomingSpellDamagePercent { Element = "ice", Amount = -20 })));
        Assert.True(Burns(110, Kit(new IncomingSpellDamagePercent { Element = "fire", Amount = 20 })));
        Assert.True(Burns(110, Kit(new IncomingSpellDamagePercent { Amount = 20 })));
    }

    [Fact]
    public void WhatOpensItToSpellsForAWhileOrByAnEnemyLetsNoStatusIn()
    {
        IncomingSpellDamagePercent open = new() { Element = "fire", Amount = 20 };
        Assert.False(Burns(110, against: Aura(StandingEffect.AllEnemies, open)));
        Assert.False(Burns(110, against: Aura(StandingEffect.AllEnemies, open with { Element = "" })));
        Assert.False(Burns(110, Skills(Runs(0, 3, open)), first: table => table.Use()));
        // Of an enemy's class, only that part: what it lacks to 100 it lacks all the same, and another element's adds nothing.
        Assert.True(Burns(99, against: Aura(StandingEffect.AllEnemies, open)));
        Assert.True(Burns(90, against: Aura(StandingEffect.AllEnemies, open with { Element = "ice" })));
        // An enemy's that makes them hurt it less counts as it is.
        Assert.False(Burns(90, against: Aura(StandingEffect.AllEnemies, open with { Amount = -20 })));
    }

    [Fact]
    public void WhatAClassForbidsIsSaidBeforeWhatHoldsFast()
    {
        ActionRestriction stand = new() { AllowedActions = [ActionRestriction.Attack] };
        foreach (var (kit, why) in new[] { (null, Refusal.HeldFast), (Kit(stand), Refusal.Forbidden) })
        {
            var hero = Hero(kit);
            var table = Begun(hero, Foe());
            Assert.Equal(kit is null ? null : Refusal.Forbidden, table.Battle.WhyNotRun);
            Assert.False(Refused(table, hero, Sure("rooted")));
            Assert.Equal(why, table.Battle.WhyNotRun);
        }
    }
}
