using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;
using static Statventure.Game.Tests.BattleSpellHitsTests;
using static Statventure.Game.Tests.CastScenes;
using static Statventure.Game.Tests.ElementScenes;
using Spell = Statventure.Game.Data.Magic.Spell;

namespace Statventure.Game.Tests;

/// <summary>
/// What a spell gives beside a share of its power (GM7 step A9; Docs/Game/Magic.md, "Effects"): healing, barriers and Mana by the damage it did, the HP its caster paid, what a healing had too
/// much, a maximum and a price; Mana handed on; what a cure counts as done; and what lasts on somebody and gives or takes HP and Mana. Basic, Fire and Water spells are cast by their own
/// records with a power of 1000 (<see cref="Known"/>); a sentence of another element's draft is made here.
/// </summary>
public class BattleSpellHelpTests
{
    static TimedEffect Bearing(string status, double amount = 5) => new($"status:{status}", status, new BattleEffect.Status(status, Rules.Elements.Statuses[status], 1, 1, amount, [])) { Ends = 9 };

    static readonly BattleEffect Dodges = new BattleEffect.SpellsMissPercent(100);

    static SpellPart.Heal Shares(string to, double percent) => new() { To = to, DamagePercent = percent };

    // ---------- Healing ----------

    /// <summary>Solar Verdict: "30% of the damage heals your most wounded ally"; Heartbreaker: "every ally heals for 15%"; Consecrated Wave: a quarter of all of it, "shared among your allies".</summary>
    [Fact]
    public void AHealingCanBeAShareOfTheDamage()
    {
        string Of(string target, params SpellPart[] parts)
        {
            Fighter[] all = [Hero(), Friend(), Friend(id: "second"), Foe(), Foe(id: "other")];
            var table = Begun(Casts(target, parts), all);
            foreach (var (one, hp) in all.Zip(new[] { 300, 100, 200 }))
                Hurt(one, hp);
            var happened = table.Cast(target == Spell.Nobody ? null : all[3], [.. Enumerable.Repeat(Hits, target == Spell.Nobody ? 2 : 1)]);
            return string.Join(", ", happened.OfType<HpRestored>().Select(healed => $"{healed.Fighter} {healed.Amount}"));
        }
        Assert.Equal("friend 300", Of(Spell.Enemy, Strikes(SpellPart.Target), Shares(SpellPart.MostWoundedAlly, 30)));
        Assert.Equal("hero 150, friend 150, second 150", Of(Spell.Enemy, Strikes(SpellPart.Target), Shares(SpellPart.AllAllies, 15)));
        // 500 of 2000 among three, rounded down for each.
        Assert.Equal("hero 166, friend 166, second 166", Of(Spell.Nobody, Strikes(SpellPart.AllEnemies), Shares(SpellPart.AllAllies, 25) with { Shared = true }));
        // One sum with a share of the power.
        Assert.Equal("friend 420", Of(Spell.Enemy, Strikes(SpellPart.Target), Shares(SpellPart.MostWoundedAlly, 30) with { Percent = 5, More = [More(20)] }));
    }

    /// <summary>
    /// Whoever is Withered gets 30% less of a healing. Purifying Spring cures, then heals, so they get the whole of it; Cryostasis heals as its ice ends, "and all their debuffs end" behind that. Its hold is step A13's: here its
    /// two parts are cast by themselves.
    /// </summary>
    [Fact]
    public void ACureBehindTheHealingComesTooLateForIt()
    {
        (double Healed, int Left, double Max) Of(Spell spell)
        {
            var (friend, foe) = (Friend(), Foe());
            var table = Begun(spell, Hero(), friend, foe);
            Hurt(friend, 1);
            table.Lay(foe, friend, Sure("withered", 3));
            // Which debuff goes next is drawn, among one too.
            return (Healed(table.Cast(spell.Target == Spell.Nobody ? null : friend, 0), "friend"), friend.Effects.Count, friend.MaxHp!.Value);
        }
        var (healed, left, _) = Of(Known("purifying-spring-water-support"));
        Assert.Equal((1000, 0), (healed, left));
        var thaws = Known("cryostasis-ice-support").Parts.Single().Parts.OfType<SpellPart.Trigger>().Single().Then;
        (healed, left, var max) = Of(Casts(Spell.Ally, [.. thaws.Select(part => part with { To = SpellPart.Ally })]));
        Assert.Equal((Math.Floor(max * 0.25 * 0.7), 0), (healed, left));
    }

    /// <summary>A Battle Standard is passed by as healing is shared out, and is never "your most wounded ally"; what heals every ally heals it too (GM7-85).</summary>
    [Fact]
    public void AStandardTakesNoPartOfAHealing()
    {
        string Of(string target, params SpellPart[] parts)
        {
            Fighter[] all = [Hero(), Friend(), Friend(new() { Inert = true }, id: "standard"), Foe()];
            var table = Begun(Casts(target, parts), all);
            foreach (var (one, hp) in all.Zip(new[] { 200, 100, 50 }))
                Hurt(one, hp);
            return string.Join(", ", table.Cast(target == Spell.Nobody ? null : all[3], Hits).OfType<HpRestored>().Select(healed => $"{healed.Fighter} {healed.Amount}"));
        }
        Assert.Equal("hero 125, friend 125", Of(Spell.Nobody, Strikes(SpellPart.AllEnemies), Shares(SpellPart.AllAllies, 25) with { Shared = true }));
        Assert.Equal("friend 300", Of(Spell.Enemy, Strikes(SpellPart.Target), Shares(SpellPart.MostWoundedAlly, 30)));
        Assert.Equal("hero 250, friend 250, standard 250", Of(Spell.Nobody, Strikes(SpellPart.AllEnemies), Shares(SpellPart.AllAllies, 25)));
    }

    /// <summary>A healing that may come is drawn for each it is for.</summary>
    [Fact]
    public void AHealingsChanceIsDrawnForEach()
    {
        var (hero, friend, second) = (Hero(), Friend(), Friend(id: "second"));
        var table = Begun(Casts(Spell.Nobody, Heals(SpellPart.AllAllies, 10) with { Chance = 50 }), hero, friend, second, Foe());
        foreach (var one in new[] { hero, friend, second })
            Hurt(one, 100);
        Assert.Equal(["friend"], table.Cast(null, 0.5, 0.49, 0.9).OfType<HpRestored>().Select(healed => healed.Fighter));
    }

    /// <summary>A share of nothing is no healing: nobody is told of one, and no element touches them.</summary>
    [Fact]
    public void AShareOfNoDamageHealsNobody()
    {
        foreach (var missed in new[] { true, false })
        {
            var (hero, foe) = (Hero(), Foe(missed ? null : Resisting("water", 100)));
            var table = Begun(Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies), Shares(SpellPart.Self, 30), new SpellPart.Barrier { To = SpellPart.Self, DamagePercent = 30, Turns = 2 }) with { Element = "water" }, hero, foe);
            Bear(hero, Bearing("burning"));
            if (missed)
                Bear(foe, For(9, Dodges));
            table.Cast(null, Hits);
            Assert.Equal(("burning", 0), (Borne(hero), hero.BarrierTotal));
        }
    }

    /// <summary>Crimson Renewal: "[X], 10% of its maximum HP and twice the HP you paid"; the last HP is never paid, and gives nothing back.</summary>
    [Fact]
    public void AHealingCanBeOfWhatTheCasterPaid()
    {
        (double Healed, double Barrier, double Max) Of(double? hp)
        {
            var (hero, friend) = (Hero(), Friend());
            var table = Begun(Casts(Spell.Ally, new SpellPart.Heal { To = SpellPart.Ally, Percent = 100, MaxHpPercent = 10, PaidPercent = 200 },
                new SpellPart.Barrier { To = SpellPart.Self, Percent = 10, PaidPercent = 200, Turns = 3 }) with { HpPercent = 5 }, hero, friend, Foe());
            Hurt(friend, 1);
            Hurt(hero, hp ?? hero.MaxHp!.Value);
            return (Healed(table.Cast(friend), "friend"), hero.BarrierTotal, hero.MaxHp!.Value);
        }
        var (healed, barrier, max) = Of(null);
        var paid = Math.Floor(max * 0.05);
        Assert.Equal((Math.Floor(1000 + max / 10 + 2 * paid), 100 + 2 * paid), (healed, barrier));
        Assert.Equal((Math.Floor(1000 + max / 10 + 20), 120), (Of(11).Healed, Of(11).Barrier));
        // Lament carries it on with what was paid once.
        var (caster, one, two) = (Hero(worn: new() { PrimaryHand = "weapon-masterwork-lament-50-elaqu3-hfsta-elblu" }), Friend(), Friend(id: "second"));
        var both = Begun(Casts(Spell.Ally, new SpellPart.Heal { To = SpellPart.Ally, PaidPercent = 200 }) with { HpPercent = 5 }, caster, one, two, Foe());
        Hurt(one, 1);
        Hurt(two, 1);
        var happened = both.Do(battle => battle.Cast(Id, one, two));
        var each = 2 * Math.Floor(caster.MaxHp!.Value * 0.05);
        Assert.Equal((each, each), (Healed(happened, "friend"), Healed(happened, "second")));
    }

    /// <summary>Mending Spring: "What is too much goes to your most wounded other ally": as much of the healing as wasn't needed, before what makes either of them take more or less of it.</summary>
    [Fact]
    public void WhatWasTooMuchHealsAnother()
    {
        string Of(double missing, double received = 0, bool alone = false)
        {
            var (hero, friend, second) = (Hero(), Friend(), Friend(id: "second"));
            var table = Begun(Known("mending-spring-water-support"), alone ? [friend, Foe()] : [hero, friend, second, Foe()]);
            Hurt(friend, friend.MaxHp!.Value - missing);
            Hurt(second, 100);
            if (received != 0)
                Bear(friend, For(9, new BattleEffect.HealingPercent(received)));
            return string.Join(", ", table.Cast(friend).OfType<HpRestored>().Select(healed => $"{healed.Fighter} {healed.Amount}"));
        }
        Assert.Equal("friend 300, second 700", Of(300));
        Assert.Equal(("friend 1000", "second 1000"), (Of(5000), Of(0)));
        // Of 2000 it takes 300: 85 % of the 1000 are left. Of 500 it takes 300: 40 %.
        Assert.Equal(("friend 300, second 850", "friend 300, second 400"), (Of(300, 100), Of(300, -50)));
        Assert.Equal("friend 300", Of(300, alone: true));
        // Of a healing for several it is what all of them had too much.
        var (hero, friend, second) = (Hero(), Friend(), Friend(id: "second"));
        var table = Begun(Casts(Spell.Nobody, Heals(SpellPart.OtherAllies), new SpellPart.Heal { To = SpellPart.Self, SurplusPercent = 100 }), hero, friend, second, Foe());
        Hurt(hero, 100);
        Hurt(friend, friend.MaxHp!.Value - 300);
        Assert.Equal(1700, Healed(table.Cast(), "hero"));
    }

    /// <summary>Ocean's Embrace: "Whatever is more than its maximum becomes a barrier for 3 turns."</summary>
    [Fact]
    public void WhatWasTooMuchIsABarrier()
    {
        var (hero, friend) = (Hero(), Friend());
        var table = Begun(Known("oceans-embrace-water-support"), hero, friend, Foe());
        Hurt(friend, friend.MaxHp!.Value - 400);
        var happened = table.Cast(friend);
        Assert.Equal((400, 600 + Math.Floor(friend.MaxHp!.Value * 0.3), 4), (Healed(happened, "friend"), friend.BarrierTotal, friend.Effects.Single().Ends));
        // What it takes more of a healing is too much as well.
        (hero, friend) = (Hero(), Friend());
        table = Begun(Known("oceans-embrace-water-support"), hero, friend, Foe());
        Hurt(friend, friend.MaxHp!.Value - 400);
        Bear(friend, For(9, new BattleEffect.HealingPercent(100)));
        table.Cast(friend);
        Assert.Equal(1600 + 2 * Math.Floor(friend.MaxHp!.Value * 0.3), friend.BarrierTotal);
        // None is too much: no barrier, and none is told.
        (hero, friend) = (Hero(), Friend());
        table = Begun(Known("oceans-embrace-water-support"), hero, friend, Foe());
        Hurt(friend, 1);
        Assert.Equal(("SpellCast ManaLost HpRestored", ""), (Told(table.Cast(friend)), Borne(friend)));
        // Of the healing right before it, not of the one before that, and of all that one healed.
        (hero, friend) = (Hero(), Friend());
        table = Begun(Casts(Spell.Nobody, Heals(SpellPart.AllAllies, 10), new SpellPart.Barrier { To = SpellPart.Self, SurplusPercent = 50, Turns = 2 }, Heals(SpellPart.Self, 1), new SpellPart.Barrier { To = SpellPart.OtherAllies, SurplusPercent = 100, Turns = 2 }), hero, friend, Foe());
        table.Cast();
        Assert.Equal((100, 10), (hero.BarrierTotal, friend.BarrierTotal));
    }

    // ---------- Barriers ----------

    /// <summary>Obsidian Pillar: "You gain a barrier of 30% of the damage for 2 turns"; Sanguine Shell: "[X] and twice the HP you paid".</summary>
    [Fact]
    public void ABarrierCanBeAShareOfTheDamageAndOfWhatWasPaid()
    {
        var (hero, foe) = (Hero(), Foe());
        Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target), new SpellPart.Barrier { To = SpellPart.Self, DamagePercent = 30, Turns = 2 }), hero, foe).Cast(foe, Hits);
        Assert.Equal((300, hero.Turns + 2), (hero.BarrierTotal, hero.Effects.Single().Ends));
        hero = Hero();
        Begun(Casts(Spell.Nobody, new SpellPart.Barrier { To = SpellPart.Self, Percent = 100, PaidPercent = 200, Turns = 3 }) with { HpPercent = 8 }, hero, Foe()).Cast();
        Assert.Equal(1000 + 2 * Math.Floor(hero.MaxHp!.Value * 0.08), hero.BarrierTotal);
        // One of the power is 1 at the least.
        hero = Hero();
        Begun(Casts(Spell.Nobody, new SpellPart.Barrier { To = SpellPart.Self, Percent = 0.01, Turns = 3 }), hero, Foe()).Cast();
        Assert.Equal(1, hero.BarrierTotal);
    }

    // ---------- Mana ----------

    /// <summary>Mana Spring: "[X] and 5% of its maximum Mana"; Mana Tide: 5 % to every other ally; Ocean Without Shores: 10 % to all; Soul Bargain: a quarter of one's own for HP.</summary>
    [Fact]
    public void ManaIsGivenBySharesOfThePowerAndOfTheMaximum()
    {
        (double Hero, double Friend) Of(Spell spell, int mana = 10)
        {
            var (hero, friend) = (Minded(Hero()), Minded(Friend()));
            var table = Begun(spell with { Parts = [.. spell.Parts.Where(part => part is SpellPart.Mana)] }, hero, friend, Foe());
            HasMana(hero, mana);
            HasMana(friend, 0);
            table.Cast(spell.Target == Spell.Nobody ? null : friend);
            return (hero.Sheet.Mana, friend.Sheet.Mana);
        }
        // 5 % of 2050 are 102.5.
        Assert.Equal(((0, 1102), (0, 102), (205, 205)), (Of(Known("mana-spring-water-support")), Of(Known("mana-tide-water-support")), Of(Known("ocean-without-shores-water-support"))));
        Assert.Equal((0, 1002), Of(Casts(Spell.Ally, new SpellPart.Mana { To = SpellPart.Ally, Percent = 90.004, MaxManaPercent = 5 }) with { Power = new() { Base = 1000 } }) is var one ? (one.Hero, one.Friend) : default);
        Assert.Equal((512, 0), Of(Casts(Spell.Nobody, new SpellPart.Mana { To = SpellPart.Self, MaxManaPercent = 25 }) with { Mana = 0, HpPercent = 15 }, mana: 0));
        // No more than there is room for.
        Assert.Equal((2050, 205), Of(Known("ocean-without-shores-water-support"), mana: 2050));
    }

    /// <summary>Phoenix Spear: "If it defeats the target, you regain half of its Mana cost": of what it did cost.</summary>
    [Fact]
    public void ADefeatGivesHalfThePriceBack()
    {
        double Of(bool fells, double cheaper = 0)
        {
            var (hero, foe) = (Minded(Hero()), Foe());
            var table = Begun(Known("phoenix-spear-fire-damage") with { Mana = 101 }, hero, foe, Foe(id: "other"));
            if (cheaper != 0)
                Bear(hero, For(9, new BattleEffect.SpellCostPercent(cheaper)));
            if (fells)
                Hurt(foe, 500);
            return table.Cast(foe, fells ? [Hits, NoArtifact] : [Hits]).OfType<ManaRestored>().Sum(restored => restored.Amount);
        }
        Assert.Equal((0, 50), (Of(false), Of(true)));
        var (cost, back) = (0.0, Of(true, 50));
        var (caster, target) = (Minded(Hero()), Foe());
        var priced = Begun(Known("phoenix-spear-fire-damage") with { Mana = 101 }, caster, target);
        Bear(caster, For(9, new BattleEffect.SpellCostPercent(50)));
        cost = priced.Battle.NumbersFor(caster, Id)!.Mana;
        Assert.True(cost != 101);
        Assert.Equal(Math.Floor(cost / 2), back);
    }

    /// <summary>Mana Transfer: "Give up to [X] of your Mana to an ally, who gains 120% of it": no more than there is.</summary>
    [Fact]
    public void ManaIsHandedOnWithAFifthMore()
    {
        (double Hero, double Friend, string Told) Of(int mine, int theirs)
        {
            var (hero, friend) = (Minded(Hero()), Minded(Friend()));
            var table = Begun(Known("mana-transfer-basic-support"), hero, friend, Foe());
            HasMana(hero, mine);
            HasMana(friend, theirs);
            return (table.Cast(friend) is var happened ? hero.Sheet.Mana : 0, friend.Sheet.Mana, string.Join(" ", happened.OfType<ManaLost>().Select(lost => $"{lost.Amount} {lost.By}")));
        }
        Assert.Equal((490, 1200, "10 hero 1000 "), Of(1500, 0));
        Assert.Equal((0, 612, "10 hero 510 "), Of(520, 0));
        // No more is given than the ally has room for (GM7-84): 41 and a fifth are 49, 42 and a fifth fill the 50 there are.
        Assert.Equal((1448, 2050, "10 hero 42 "), Of(1500, 2000));
        Assert.Equal((1490, 2050, "10 hero"), Of(1500, 2050));
        // None is left to give.
        Assert.Equal((0, 0, "10 hero"), Of(10, 0));
    }

    // ---------- Cures ----------

    /// <summary>Tide Ward (GM7-66): "Remove one debuff from an ally (Burning first)": the Burning its Water puts out is that one.</summary>
    [Fact]
    public void ACureCountsTheBurningItsWaterPutOut()
    {
        string Of(string spell, SpellPart.Cure? instead, params string[] statuses)
        {
            var known = Known(spell);
            var (hero, friend) = (Hero(), Friend());
            var table = Begun(known with { Target = Spell.Ally, Parts = [instead ?? known.Parts.OfType<SpellPart.Cure>().Single()] }, hero, friend, Foe());
            Bear(friend, [.. statuses.Select(status => Bearing(status))]);
            // A cure draws whom it takes for everyone it takes.
            var happened = new List<BattleEvent>();
            var draws = 0;
            var battle = new Battle(table.Battle.Rules, table.Battle.ToState(), () => { draws++; return 0; });
            happened.AddRange(battle.Cast(Id, battle.Find("friend")));
            return $"{Borne(battle.Find("friend")!)} / {string.Join(" ", happened.Where(one => one is EffectCured or NothingToCure).Select(one => one is EffectCured cured ? cured.Effect.Name : "nothing"))}";
        }
        const string TideWard = "tide-ward-water-support";
        Assert.Equal("chilled / burning", Of(TideWard, null, "burning", "chilled"));
        Assert.Equal("chilled / burning", Of(TideWard, null, "chilled", "burning"));
        Assert.Equal(" / burning", Of(TideWard, null, "burning"));
        Assert.Equal(" / chilled", Of(TideWard, null, "chilled"));
        Assert.Equal(" / nothing", Of(TideWard, null));
        // Of two it takes the rest beside it; where it names none, the Burning goes with the water and its own beside.
        var one = new SpellPart.Cure { To = SpellPart.Ally, Amount = 1 };
        Assert.Equal("hexed / burning chilled", Of(TideWard, one with { Amount = 2, First = ["burning"] }, "burning", "chilled", "hexed"));
        Assert.Equal("hexed / burning chilled", Of(TideWard, one, "burning", "chilled", "hexed"));
        // All of them: nothing is left, and nothing was amiss.
        Assert.Equal(" / burning", Of(TideWard, one with { Amount = null, First = ["burning"] }, "burning"));
        // For each it is their own Burning that counts.
        var (hero, friend) = (Hero(), Friend());
        var both = Begun(Casts(Spell.Nobody, new SpellPart.Barrier { To = SpellPart.AllAllies, Percent = 10, Turns = 2 }, one with { To = SpellPart.AllAllies, First = ["burning"] }) with { Element = "water" }, hero, friend, Foe());
        Bear(hero, Bearing("chilled"));
        Bear(friend, Bearing("burning"), Bearing("hexed"));
        both.Cast(null, 0);
        Assert.Equal(("Test Spell", "hexed, Test Spell"), (Borne(hero), Borne(friend)));
    }

    /// <summary>Whom the spell has rid of something isn't told to have had nothing; whoever had nothing is.</summary>
    [Fact]
    public void ACureKnowsWhatTheSpellHasTakenOffAlready()
    {
        string Of(Spell spell, Action<Fighter>? before = null, params string[] statuses)
        {
            var (hero, friend) = (Hero(), Friend());
            var table = Begun(spell, hero, friend, Foe());
            Bear(friend, [.. statuses.Select(status => Bearing(status))]);
            before?.Invoke(friend);
            var battle = new Battle(table.Battle.Rules, table.Battle.ToState(), () => 0);
            var happened = battle.Cast(Id, spell.Target == Spell.Nobody ? null : battle.Find("friend"));
            return string.Join(", ", happened.Select(one => one switch
            {
                EffectCured cured => $"{cured.Fighter} {cured.Effect.Name}",
                NothingToCure nothing => $"{nothing.Fighter} nothing",
                LossesLifted lifted => $"{lifted.Fighter} lifted",
                _ => null,
            }).OfType<string>());
        }
        // The Burning goes with the water: each of these cures has no debuff left to take.
        foreach (var id in new[] { "purifying-spring-water-support", "ocean-without-shores-water-support", "tideborn-refuge-water-support", "soothing-rain-water-support", "ocean-s-mercy-water-support" })
            Assert.Equal((id, "hero nothing, friend burning"), (id, string.Join(", ", Of(Known(id), null, "burning").Split(", ").OrderBy(one => one != "hero nothing"))));
        Assert.Equal(("friend burning", "friend nothing", "friend burning, friend chilled"),
            (Of(Known("restoration-tide-water-support"), null, "burning"), Of(Known("restoration-tide-water-support")), Of(Known("restoration-tide-water-support"), null, "burning", "chilled")));
        // Fresh Breeze: "removes Soaked and Chilled and what lowers their Speed".
        var breeze = Casts(Spell.Ally, new SpellPart.EndStatuses { To = SpellPart.Ally, Statuses = ["chilled"] }, new SpellPart.Cure { To = SpellPart.Ally, Lowers = "speed" });
        Assert.Equal(("friend chilled", "friend nothing"), (Of(breeze, null, "chilled"), Of(breeze, null, "burning")));
        // Of two cures the second says nothing new.
        var one = new SpellPart.Cure { To = SpellPart.Ally, Amount = 1 };
        Assert.Equal(("friend nothing", "friend chilled"), (Of(Casts(Spell.Ally, one, one)), Of(Casts(Spell.Ally, one, one), null, "chilled")));
        // One of everything still gives back the Action Points that wait to be taken off, whatever burnt before.
        foreach (var first in new[] { null, new[] { "burning" } })
            Assert.Equal("friend burning, friend lifted", Of(Casts(Spell.Ally, one with { Amount = null, First = first }) with { Element = "water" }, friend => friend.Waiting = new(1), "burning"));
    }

    // ---------- What lasts ----------

    /// <summary>Solar Condemnation: "can't be healed for 2 turns"; a cure takes it away.</summary>
    [Fact]
    public void WhoeverCannotBeHealedIsNot()
    {
        var spell = Casts(Spell.Enemy, Strikes(SpellPart.Target), Lasts(SpellPart.Target, new HealingDisabled()));
        var (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        var table = Begun(spell, hero, foe, other);
        table.Cast(foe, Hits);
        Bear(foe, For(9, new BattleEffect.Regeneration(5, 0)));
        Assert.Equal((0, true, 3), (Healed(table.Help(other, foe, "none", 5000, new()), "foe"), foe.Effects[0].Curable, foe.Effects[0].Ends));
        Assert.Equal(0, Healed(table.UntilNextTurnOf(foe), "foe"));
        Assert.Equal(0, Healed(table.UntilNextTurnOf(foe), "foe"));
        // The third turn's start ends it, after the regeneration of that start.
        Assert.Equal(0, Healed(table.UntilNextTurnOf(foe), "foe"));
        Assert.Equal(1000, Healed(table.Help(other, foe, "none", 5000, new()), "foe"));
        Hurt(foe, 100);
        Assert.Equal(Math.Floor(Math.Floor(foe.MaxHp!.Value * 0.05) / 5), Healed(table.UntilNextTurnOf(foe), "foe"));
    }

    /// <summary>Crimson Fury: "heals for 10% of all damage it does"; Bloodbrand: "15% of its weapon damage".</summary>
    [Fact]
    public void DamageHealsWhoeverDrinksOfIt()
    {
        // A gift, unless it takes.
        Assert.Equal([false, true, false, true], new Effect[] { new DamageLifestealPercent { Amount = 10 }, new DamageLifestealPercent { Amount = -10 }, new WeaponLifestealPercent { Amount = 10 }, new WeaponLifestealPercent { Amount = -10 } }
            .Select(effect => new BattleEffect.Held(effect).Harmful));
        (double Spell, double Weapon, double Struck) Of(Effect drinks)
        {
            var (hero, foe) = (Hero(worn: new() { PrimaryHand = ClassScenes.Sword }), Foe());
            var table = Begun(RulesWith(new Dictionary<string, Spell> { [Id] = Casts(Spell.Nobody, Lasts(SpellPart.Self, drinks, 3)) with { ActionPoints = 1 }, ["bolt"] = Casts(Spell.Enemy, Strikes(SpellPart.Target)) with { ActionPoints = 1 } }), hero, foe);
            Hurt(hero, 1000);
            table.Cast();
            var spell = Healed(table.Do(battle => battle.Cast("bolt", foe), Hits), "hero");
            var blow = table.Do(battle => battle.Attack(foe), 0, 0.999);
            return (spell, Healed(blow, "hero"), Damage(blow, foe));
        }
        var fury = Of(new DamageLifestealPercent { Amount = 10 });
        Assert.Equal((100, Math.Floor(fury.Struck / 10)), (fury.Spell, fury.Weapon));
        Assert.True(fury.Weapon > 0);
        var brand = Of(new WeaponLifestealPercent { Amount = 50 });
        Assert.Equal((0, Math.Floor(brand.Struck / 2)), (brand.Spell, brand.Weapon));
    }

    /// <summary>Immolate: 20 % more spell power and 3 % of the maximum HP lost at the start of each of the next 3 turns. It is a debuff, the power isn't.</summary>
    [Fact]
    public void HpAreLostAsTurnsStart()
    {
        var hero = Hero();
        var table = Begun(Known("immolate-fire-support"), hero, Foe());
        table.Cast();
        Assert.Equal([false, true], hero.Effects.Select(timed => timed.Effect.Harmful));
        var loss = Math.Floor(hero.MaxHp!.Value * 0.03);
        Assert.Equal([loss, loss, loss, 0], Enumerable.Range(0, 4).Select(_ => Damage(table.UntilNextTurnOf(hero), hero)));
        Assert.Empty(hero.Effects);
    }

    // ---------- Mana for healing ----------

    // A battle in which Wellspring lies on the hero, who is hurt themselves, and so is a friend.
    static (Table, Fighter Hero, Fighter Friend, Fighter Foe) Springing(Func<ActorSheet, ClassKit>? classes = null, double missing = 5000, string? race = null, ActorEquipment? friends = null, IReadOnlyDictionary<string, Spell>? spells = null)
    {
        var (hero, friend, foe) = (Minded(Hero()), Friend(race: race, worn: friends), Foe());
        var table = Begun(RulesWith(spells ?? new Dictionary<string, Spell> { [Id] = Casts(Spell.Ally, Heals(SpellPart.Ally)) }, classes: classes), hero, friend, Friend(id: "second"), foe);
        Hurt(friend, friend.MaxHp!.Value - missing);
        Hurt(table.Battle.Find("second")!, 100);
        HasMana(hero, 100);
        var wellspring = Known("wellspring-water-support").Parts.OfType<SpellPart.Lasting>().Single();
        Bear(hero, new TimedEffect("spell:wellspring-water-support", "Wellspring", new BattleEffect.Held(wellspring.Effect)) { Ends = 9 });
        return (table, hero, friend, foe);
    }

    static double Regained(IEnumerable<BattleEvent> happened) => happened.OfType<ManaRestored>().Where(restored => restored.Cause.Name == "Wellspring").Sum(restored => restored.Amount);

    /// <summary>Wellspring (GM7-67): "an ally who heals somebody regains Mana equal to 10%": of the HP that came back by a spell, a skill or an item.</summary>
    [Fact]
    public void HealingGivesManaForWhatCameBack()
    {
        var (table, hero, friend, _) = Springing();
        var happened = table.Cast(friend);
        Assert.Equal(("SpellCast ManaLost HpRestored ManaRestored", 100, 190), (Told(happened), Regained(happened), hero.Sheet.Mana));
        // Not for what was too much; nor for nothing.
        Assert.Equal((30, 0), (Regained(Springing(missing: 300) is var (few, _, its, _) ? few.Cast(its) : []), Regained(Springing(missing: 0) is var (none, _, full, _) ? none.Cast(full) : [])));
        // What a Connected Balancer hands on came back too.
        (table, _, friend, _) = Springing(friends: new() { Armor = "armor-masterwork-connected-balancer-40-bbmyt-abslk-abbor-s1" });
        happened = table.Cast(friend);
        Assert.True(happened.OfType<HpRestored>().Select(healed => healed.Fighter).Distinct().Count() > 1);
        Assert.Equal(Math.Floor(happened.OfType<HpRestored>().Sum(healed => healed.Amount) / 10), Regained(happened));
        // Whoever heals, not whoever is healed.
        (table, hero, friend, _) = Springing();
        Assert.Equal(0, Regained(table.Help(friend, hero, "none", 1000, new())));
    }

    [Fact]
    public void ASkillAndAnItemGiveManaToo()
    {
        var heals = ClassScenes.Skills(ClassScenes.Does(ClassScenes.To(AppliedEffect.FriendlyTarget, new SkillHeal { Power = new() { Base = 500 } })));
        var (table, _, friend, _) = Springing(sheet => heals);
        Assert.Equal(50, Regained(table.Do(battle => battle.UseSkill("test:skill", friend))));
        // HP that a skill sets come as healing.
        var sets = ClassScenes.Skills(ClassScenes.Does(ClassScenes.To(AppliedEffect.Self, new SetResources { Hp = 600 })));
        (table, var user, _, _) = Springing(sheet => sets);
        Hurt(user, 100);
        Assert.Equal(50, Regained(table.Do(battle => battle.UseSkill("test:skill", null))));
        const string Potion = "consumable-potion-of-superior-health";
        (table, var hero, friend, _) = Springing();
        hero.Sheet = hero.Sheet with { Gear = hero.Sheet.GearOrEmpty with { Items = [Potion] } };
        var happened = table.Do(battle => battle.Use(Potion, friend), 0);
        Assert.Equal((true, Math.Floor(Healed(happened, "friend") / 10)), (Healed(happened, "friend") >= 10, Regained(happened)));
    }

    /// <summary>Neither what a class heals by itself nor a drain, a life-steal, a blessing or HP regained each turn.</summary>
    [Fact]
    public void NoOtherHealingGivesMana()
    {
        // As a passive does whose bearer's blow lands.
        var heals = ClassScenes.When(ClassTrigger.Hit, ClassScenes.To(AppliedEffect.AllAllies, new SkillHeal { Power = new() { Base = 500 } }));
        var (table, hero, _, foe) = Springing(sheet => heals);
        var happened = table.Do(battle => battle.Attack(foe), 0, 0.999);
        Assert.Equal((500, 0), (Healed(happened, "friend"), Regained(happened)));
        (table, hero, _, foe) = Springing(spells: new Dictionary<string, Spell> { [Id] = Casts(Spell.Enemy, Strikes(SpellPart.Target), new SpellPart.Drain { Percent = 50 }) });
        Hurt(hero, 100);
        Bear(hero, For(9, new BattleEffect.Held(new DamageLifestealPercent { Amount = 10 })), Bearing("blessed", 100), For(9, new BattleEffect.Regeneration(1, 0)));
        happened = [.. table.Cast(foe, Hits), .. table.UntilNextTurnOf(hero)];
        Assert.Equal(4, happened.OfType<HpRestored>().Count());
        Assert.Equal(0, Regained(happened));
    }

    /// <summary>What the game's Wellspring puts on everybody of the side, for three turns.</summary>
    [Fact]
    public void WellspringLiesOnEveryAlly()
    {
        Fighter[] all = [Hero(), Friend(), Foe()];
        Begun(Known("wellspring-water-support"), all).Cast();
        Assert.Equal([(1, 3), (1, 4), (0, 0)], all.Select(one => (one.Effects.Count, (one.Effects.SingleOrDefault()?.Ends ?? one.Turns) - one.Turns)));
        Assert.All(all[..2], one => Assert.False(one.Effects[0].Effect.Harmful));
    }
}
