using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Magic;
using static Statventure.Game.Tests.CastScenes;
using static Statventure.Game.Tests.ElementScenes;
using Spell = Statventure.Game.Data.Magic.Spell;

namespace Statventure.Game.Tests;

/// <summary>
/// What a spell's hits have beyond their size, and what comes of them (GM7 step A9; Docs/Game/Magic.md, "Effects"): drains, Mana burnt and taken, statuses that change or are spent, good
/// effects ended or stolen, the element somebody resists least, what a hit passes by, and an attack with the weapon. Basic, Fire and Water spells are cast by their own records with a
/// power of 1000 (<see cref="Known"/>); a sentence of another element's draft is made here. What a spell gives is <see cref="BattleSpellHelpTests"/>'.
/// </summary>
public class BattleSpellHitsTests
{
    // ---------- What the tests share ----------

    /// <summary>A spell of the game's with its own parts, its power 1000 and its price 10 Mana.</summary>
    internal static Spell Known(string id) => SpellDataTests.Committed().Spells[id] with { Power = new() { Base = 1000 }, Mana = 10, Casters = null };

    /// <summary>One with 2050 Mana, so that a share of a hit of 1000 is there to be taken and to be given.</summary>
    internal static Fighter Minded(Fighter fighter)
    {
        fighter.Sheet = ActorRules.Settle(fighter.Sheet with { Attributes = fighter.Sheet.Attributes.With(AttributeKeys.Mind, 2000), Hp = int.MaxValue, Mana = int.MaxValue }, Rules.Sheets);
        return fighter;
    }

    internal static void HasMana(Fighter fighter, int mana) => fighter.Sheet = fighter.Sheet with { Mana = mana };

    /// <summary>One that burns, bleeds and so on until the end of its third turn from now.</summary>
    internal static TimedEffect Bearing(string status, double amount = 0, int ends = 3) =>
        new($"status:{status}", status, new BattleEffect.Status(status, Rules.Elements.Statuses[status], 1, 1, amount, [])) { Ends = ends };

    internal static TimedEffect Good(string name, int ends = 9, double amount = 5) => For(ends, new BattleEffect.AttributePercent("luck", amount), name) with { Name = name };

    static readonly BattleEffect Dodges = new BattleEffect.SpellsMissPercent(100);

    // ---------- Drains ----------

    /// <summary>"You heal for 40% of the damage" (Drain); "… of all the damage" (Scarlet Surge) is one sum, rounded down once.</summary>
    [Fact]
    public void ADrainHealsByAShareOfAllTheDamage()
    {
        var drains = new SpellPart.Drain { Percent = 40 };
        var (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        var table = Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target), drains), hero, foe);
        Hurt(hero, 100);
        var happened = table.Cast(foe, Hits);
        Assert.Equal(("SpellCast ManaLost HpLost HpRestored", 400, 500), (Told(happened), Healed(happened, "hero"), hero.Sheet.Hp));
        Assert.Equal(("hero", CauseKind.Spell), (happened.OfType<HpRestored>().Single().By, happened.OfType<HpRestored>().Single().Cause.Kind));
        // 335 of each: a tenth is 67, not 33 twice.
        table = Begun(Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies, 33.5), new SpellPart.Drain { Percent = 10 }), hero = Hero(), foe = Foe(), other);
        Hurt(hero, 100);
        Assert.Equal(67, Healed(table.Cast(null, Hits, Hits), "hero"));
        // Of every strike and every hit before it, not of one after it.
        table = Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target, 30, 2), Strikes(SpellPart.OtherEnemies, 10), new SpellPart.Drain { Percent = 10 }, Strikes(SpellPart.Target)), hero = Hero(), foe = Foe(), Foe(id: "other"));
        Hurt(hero, 100);
        Assert.Equal(70, Healed(table.Cast(foe, Hits, Hits), "hero"));
    }

    [Fact]
    public void ADrainIsOfWhatTheHitReallyDid()
    {
        double Of(Action<Fighter, Fighter> before, FighterTraits? traits = null, params double[] draws)
        {
            var (hero, foe) = (Hero(), Foe(traits));
            var table = Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target), new SpellPart.Drain { Percent = 40 }), hero, foe, Foe(id: "other"));
            Hurt(hero, 100);
            before(hero, foe);
            return Healed(table.Cast(foe, [.. draws.DefaultIfEmpty(Hits)]), "hero");
        }
        Assert.Equal(400, Of((_, _) => { }));
        // Resisted, soaked by a barrier, more than the target had left, and none.
        Assert.Equal(200, Of((_, _) => { }, Resisting("none", 50)));
        Assert.Equal(160, Of((_, foe) => foe.Barrier = 600));
        Assert.Equal(120, Of((_, foe) => Hurt(foe, 300), null, Hits, NoArtifact));
        Assert.Equal(0, Of((_, foe) => Bear(foe, For(9, Dodges))));
        // Whoever is healed less is healed less by it too (GM5-6), one who can't be healed not at all.
        Assert.Equal(200, Of((hero, _) => Bear(hero, For(9, new BattleEffect.HealingPercent(-50)))));
        Assert.Equal(0, Of((hero, _) => Bear(hero, For(9, new BattleEffect.Held(new HealingDisabled())))));
    }

    /// <summary>An enemy regains a fifth, as by everything (GM1).</summary>
    [Fact]
    public void AnEnemysDrainHealsItAFifth()
    {
        var (foe, hero) = (Foe(), Hero());
        var table = Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target), new SpellPart.Drain { Percent = 40 }), foe, hero);
        Hurt(foe, 100);
        Assert.Equal(80, Healed(table.Cast(hero, Hits), "foe"));
    }

    /// <summary>Crimson Harvest: "30% of the damage you do to Bleeding enemies, 15% of the rest".</summary>
    [Fact]
    public void ADrainsConditionAsksEachItStruck()
    {
        var (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        var table = Begun(Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies), new SpellPart.Drain { Percent = 30, When = new() { Status = "bleeding" } }, new SpellPart.Drain { Percent = 15, When = new() { Without = "bleeding" } }), hero, foe, other);
        Hurt(hero, 100);
        Bear(foe, Bearing("bleeding"));
        Assert.Equal([300, 150], table.Cast(null, Hits, Hits).OfType<HpRestored>().Select(healed => healed.Amount));
    }

    /// <summary>Mana Needle, Abyssal Pressure, Arcane Shrapnel: Mana for a share of the damage, which nobody loses. Soul Leech: only from whoever was Withered.</summary>
    [Fact]
    public void ADrainOfManaTakesNobodys()
    {
        double Of(Spell spell, Fighter[] foes, params double[] draws)
        {
            var hero = Minded(Hero());
            var table = Begun(spell, [hero, .. foes]);
            HasMana(hero, 500);
            var mana = foes.Select(foe => foe.Sheet.Mana).ToList();
            var happened = table.Cast(spell.Target == Spell.Nobody ? null : foes[0], draws);
            Assert.Equal(mana, foes.Select(foe => foe.Sheet.Mana));
            Assert.Empty(happened.OfType<HpRestored>());
            Assert.Equal(hero.Sheet.Mana - 490, happened.OfType<ManaRestored>().Sum(restored => restored.Amount));
            return hero.Sheet.Mana - 490;
        }
        Assert.Equal(250, Of(Known("mana-needle-basic-damage"), [Foe()], Hits));
        Assert.Equal(200, Of(Known("abyssal-pressure-water-damage"), [Foe()], Hits, 0.9));
        Assert.Equal(200, Of(Known("arcane-shrapnel-basic-damage"), [Foe(), Foe(id: "other")], Hits, Hits, 0.9, 0.9));
        Spell leech = Casts(Spell.Enemy, Strikes(SpellPart.Target), new SpellPart.Drain { ManaPercent = 30, When = new() { Status = "withered" } });
        var withered = Foe();
        Bear(withered, Bearing("withered"));
        Assert.Equal((0, 300), (Of(leech, [Foe()], Hits), Of(leech, [withered], Hits)));
    }

    [Fact]
    public void ADrainsChanceIsDrawnOnce()
    {
        double Of(double draw)
        {
            var hero = Hero();
            var table = Begun(Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies), new SpellPart.Drain { Percent = 10, Chance = 50 }), hero, Foe(), Foe(id: "other"));
            Hurt(hero, 100);
            return Healed(table.Cast(null, Hits, Hits, draw), "hero");
        }
        Assert.Equal((200, 0), (Of(0.49), Of(0.5)));
        // Of no damage there is nothing to draw for.
        Begun(Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies), new SpellPart.Drain { Percent = 10, Chance = 50 }) with { Element = "fire" }, Hero(), Foe(Resisting("fire", 100))).Cast(null, Hits);
    }

    // ---------- Mana burnt and taken ----------

    /// <summary>Mana Fracture: "loses Mana equal to 50% of the damage"; Aether Cascade: 30 %, each by what it took itself.</summary>
    [Fact]
    public void BurntManaIsAShareOfTheDamageToEach()
    {
        var (hero, foe, other) = (Minded(Hero()), Minded(Foe()), Minded(Foe(Resisting("basic", 50), id: "other")));
        var table = Begun(Known("mana-fracture-basic-damage"), hero, foe, other);
        var happened = table.Cast(foe, Hits);
        Assert.Equal((2050 - 500, 2050 - 10, 2050), (foe.Sheet.Mana, hero.Sheet.Mana, other.Sheet.Mana));
        Assert.Equal(("foe", 500, "hero"), happened.OfType<ManaLost>().Last() is var lost ? (lost.Fighter, lost.Amount, lost.By) : default);
        (hero, foe, other) = (Minded(Hero()), Minded(Foe()), Minded(Foe(Resisting("basic", 50), id: "other")));
        Begun(Known("aether-cascade-basic-damage"), hero, foe, other).Cast(null, Hits, Hits);
        Assert.Equal((2050 - 300, 2050 - 150, 2050 - 10), (foe.Sheet.Mana, other.Sheet.Mana, hero.Sheet.Mana));
        // One it missed keeps theirs.
        (hero, foe, other) = (Minded(Hero()), Minded(Foe()), Minded(Foe(id: "other")));
        table = Begun(Known("aether-cascade-basic-damage"), hero, foe, other);
        Bear(foe, For(9, Dodges));
        table.Cast(null, Hits, Hits);
        Assert.Equal((2050, 1750), (foe.Sheet.Mana, other.Sheet.Mana));
    }

    /// <summary>Dark Siphon: "steals Mana equal to 25% of the damage": as much as there is, and only that.</summary>
    [Fact]
    public void StolenManaIsWhatTheOtherHad()
    {
        (double Theirs, double Mine) Of(int had, double percent = 25)
        {
            var (hero, foe) = (Minded(Hero()), Minded(Foe()));
            var table = Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target), new SpellPart.ManaBurn { To = SpellPart.Target, Percent = percent, Steals = true }), hero, foe);
            (hero.Sheet, foe.Sheet) = (hero.Sheet with { Mana = 10 }, foe.Sheet with { Mana = had });
            table.Cast(foe, Hits);
            return (foe.Sheet.Mana, hero.Sheet.Mana);
        }
        Assert.Equal(((750, 250), (0, 100), (0, 0)), (Of(1000), Of(100), Of(0)));
        // Eventide Absolute: 20 % from each.
        var (caster, one, two) = (Minded(Hero()), Minded(Foe()), Minded(Foe(id: "other")));
        var all = Begun(Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies), new SpellPart.ManaBurn { To = SpellPart.AllEnemies, Percent = 20, Steals = true }), caster, one, two);
        (caster.Sheet, two.Sheet) = (caster.Sheet with { Mana = 10 }, two.Sheet with { Mana = 50 });
        all.Cast(null, Hits, Hits);
        Assert.Equal((1850, 0, 250), (one.Sheet.Mana, two.Sheet.Mana, caster.Sheet.Mana));
    }

    // ---------- A status that is spent ----------

    /// <summary>Combustion: "If the target is Burning, the rest of its Burning happens at once with 50% more."</summary>
    [Fact]
    public void ASpentStatusTakesAllItHadLeftAndMore()
    {
        IReadOnlyList<BattleEvent> Of(TimedEffect? burns, out Fighter foe, out Table table, params double[] draws)
        {
            (var hero, foe) = (Hero(), Foe());
            table = Begun(Known("combustion-fire-damage"), hero, foe, Foe(id: "other"));
            if (burns is not null)
                Bear(foe, burns);
            if (draws.Length > 1)
                Hurt(foe, 1200);
            return table.Cast(foe, [.. draws.DefaultIfEmpty(Hits)]);
        }
        var happened = Of(Bearing("burning", 100), out var burnt, out var table);
        // Three turns of 100, and half as much again.
        Assert.Equal("1000 fire, 450 fire", string.Join(", ", Losses(happened, "foe").Select(lost => $"{lost.Amount} {lost.Element}")));
        Assert.Equal(("", 1), (Borne(burnt), happened.Count(one => one is EffectCured)));
        Assert.Empty(Losses(table.UntilNextTurnOf(burnt), "foe"));
        // No resistance is between, but barriers soak it as they do a burn's: 1000 of the hit, then as much of the 450 as they can.
        foreach (var (barrier, lost, left) in new[] { (5000, "0 (1000), 0 (450)", 3550), (1300, "0 (1000), 150 (300)", 0) })
        {
            var (burner, warded) = (Hero(), Foe(Resisting("fire", 50)));
            table = Begun(Known("combustion-fire-damage") with { Power = new() { Base = 2000 } }, burner, warded);
            Bear(warded, Bearing("burning", 100));
            warded.Barrier = barrier;
            Assert.Equal((lost, left, ""), (string.Join(", ", Losses(table.Cast(warded, Hits), "foe").Select(one => $"{one.Amount} ({one.Absorbed})")), warded.Barrier, Borne(warded)));
        }
        // Two left; none.
        Assert.Equal([1000, 300], Losses(Of(Bearing("burning", 100, ends: 2), out _, out _), "foe").Select(lost => lost.Amount));
        Assert.Equal([1000], Losses(Of(null, out _, out _), "foe").Select(lost => lost.Amount));
        // It heals nobody but the bearer of a Bloodmoon Chalice, as a reaction that does so (GM5-18).
        var drinker = Hero(worn: new() { Artifact1 = "artifact-bloodmoon-chalice-artifact" });
        table = Begun(Known("combustion-fire-damage"), drinker, burnt = Foe());
        Bear(burnt, Bearing("burning", 100));
        Hurt(drinker, 100);
        Assert.Equal(["Bloodmoon Chalice", "Bloodmoon Chalice"], table.Cast(burnt, Hits).OfType<HpRestored>().Select(healed => healed.Cause.Name));
        // Whoever it fells is felled, not cured.
        happened = Of(Bearing("burning", 100), out burnt, out _, Hits, NoArtifact);
        Assert.Equal((false, 0, 1), (burnt.Alive, happened.Count(one => one is EffectCured), happened.Count(one => one is Fell)));
    }

    // ---------- Statuses that change ----------

    /// <summary>Searing Ray: "A Burning target burns anew for the full time; another has a 30% chance to burn."</summary>
    [Fact]
    public void ARenewedStatusStartsItsTurnsAgain()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(Known("searing-ray-fire-damage"), hero, foe);
        table.Lay(hero, foe, Sure("burning", 3) with { Amount = 100 });
        Assert.Equal((3, 3), (On(foe, "burning")!.Ends, Status(foe, "burning").Turns));
        // Two turns of it are over, and the third would be the last.
        table.UntilNextTurnOf(foe);
        table.UntilNextTurnOf(foe);
        var happened = table.CastAgain(hero, foe, Hits);
        Assert.Equal((5, 100, 1), (On(foe, "burning")!.Ends, Status(foe, "burning").Amount, foe.Effects.Count));
        Assert.Equal((3, "burning"), happened.OfType<EffectBegan>().Single() is var began ? (began.Turns, ((BattleEffect.Status)began.Effect.Effect).Id) : default);
        Assert.Equal(3, Enumerable.Range(0, 5).Sum(_ => Losses(table.UntilNextTurnOf(foe), "foe").Count(lost => lost.Amount == 100)));
        // Whoever doesn't burn burns by its chance for two turns, a sixth and a bit of the hit.
        (hero, foe) = (Hero(), Foe());
        table = Begun(Known("searing-ray-fire-damage"), hero, foe);
        Assert.Empty(table.Cast(foe, Hits, 0.3).OfType<EffectBegan>());
        table.CastAgain(hero, foe, Hits, 0.29);
        Assert.Equal((150, 2), (Status(foe, "burning").Amount, Status(foe, "burning").Turns));
    }

    /// <summary>Permafrost Torrent: "every Chill lasts 2 turns longer"; Everfrost Spike: "a Frozen target stays Frozen a turn longer".</summary>
    [Fact]
    public void ALengthenedStatusLastsLonger()
    {
        SpellPart.ChangeStatus Longer(string to, string status, int turns) => new() { To = to, Status = status, MoreTurns = turns };
        var (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        var table = Begun(Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies), Puts(SpellPart.AllEnemies, "chilled", 3) with { Chance = 50 }, Longer(SpellPart.AllEnemies, "chilled", 2)), hero, foe, other);
        Bear(foe, Bearing("chilled", ends: 1));
        // The older one gets the three turns first, and one more stack; the other has none and gets none.
        table.Cast(null, Hits, Hits, 0.4, 0.6);
        Assert.Equal(("chilled x2", foe.Turns + 6, ""), (Borne(foe), On(foe, "chilled")!.Ends, Borne(other)));
        // Renewed it lasts as long as it did with what was added.
        (hero, foe) = (Hero(), Foe());
        table = Begun(Casts(Spell.Enemy, Longer(SpellPart.Target, "chilled", 2), new SpellPart.ChangeStatus { To = SpellPart.Target, Status = "chilled", Renews = true }), hero, foe);
        table.Lay(hero, foe, Sure("chilled", 3));
        table.Cast(foe, Hits);
        Assert.Equal((foe.Turns + 6, 5), (On(foe, "chilled")!.Ends, Status(foe, "chilled").Turns));
        // Of two that become one the turns of the longer count.
        foreach (var (first, then) in new[] { (5, 2), (2, 5) })
        {
            (hero, foe) = (Hero(), Foe());
            table = Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target)), hero, foe);
            table.Lay(hero, foe, Sure("chilled", first));
            table.Lay(hero, foe, Sure("chilled", then));
            Assert.Equal(("chilled x2", foe.Turns + 6, 5), (Borne(foe), On(foe, "chilled")!.Ends, Status(foe, "chilled").Turns));
        }
        // Frozen has a turn by itself.
        (hero, foe) = (Hero(), Foe());
        table = Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target), Longer(SpellPart.Target, "frozen", 1)), hero, foe);
        table.Lay(hero, foe, Sure("frozen", 1));
        table.Cast(foe, Hits);
        Assert.Equal(2, On(foe, "frozen")!.Ends);
        Assert.Equal((2, 0), (Enumerable.Range(0, 2).Sum(_ => table.UntilNextTurnOf(foe).Count(one => one is TurnLost)), table.UntilNextTurnOf(foe).Count(one => one is TurnLost)));
    }

    /// <summary>
    /// What Ice does to the Frozen and the Chilled: Glacial Lance, Rime Spike and Shatterstorm strike a Frozen one 50% harder, and it is Frozen no longer, nor Chilled by the same spell. Winter's Needle
    /// strikes 15% harder for each stack of Chill, Shatterstorm 10%.
    /// </summary>
    [Fact]
    public void TheFrozenShatter()
    {
        string Of(string spell, string? status, int stacks, params double[] draws)
        {
            var (hero, foe) = (Hero(), Foe());
            var table = Begun(Known(spell + "-ice-damage"), hero, foe);
            if (status is not null)
                table.Lay(hero, foe, Sure(status, 1) with { Stacks = stacks });
            return $"{Damage(table.Cast(spell == "shatterstorm" ? null : foe, draws), foe)} {Borne(foe)}";
        }
        Assert.Equal(["1500 ", "1000 chilled", "1000 "], [Of("glacial-lance", "frozen", 1, Hits), Of("glacial-lance", null, 0, Hits, 0.39), Of("glacial-lance", null, 0, Hits, 0.4)]);
        Assert.Equal(["1500 ", "1000 chilled"], [Of("rime-spike", "frozen", 1, Hits, Comes), Of("rime-spike", null, 0, Hits, Comes)]);
        Assert.Equal(["1500 ", "1000 ", "1200 chilled x2"], [Of("shatterstorm", "frozen", 1, Hits), Of("shatterstorm", null, 0, Hits), Of("shatterstorm", "chilled", 2, Hits)]);
        Assert.Equal(["1000 chilled", "1150 chilled x2", "1300 frozen"], [Of("winters-needle", null, 0, Hits, Comes), Of("winters-needle", "chilled", 1, Hits, Comes), Of("winters-needle", "chilled", 2, Hits, Comes)]);
    }

    /// <summary>Freezing Spray's Chill uses up the water somebody had, for a second stack, and then it Soaks them anew; Permafrost Torrent's own Chill, of two turns, lasts two longer too.</summary>
    [Fact]
    public void WhatComesBehindTheChillMeetsIt()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(Known("freezing-spray-ice-damage"), hero, foe);
        table.Lay(hero, foe, Sure("soaked", 1));
        table.Cast(null, Hits, Comes, Comes);
        Assert.Equal(("chilled x2, soaked", 2), (Borne(foe), Status(foe, "soaked").Turns));
        (hero, foe) = (Hero(), Foe());
        table = Begun(Known("permafrost-torrent-ice-damage"), hero, foe);
        table.Cast(null, Hits, Comes);
        Assert.Equal(("chilled", 4), (Borne(foe), Status(foe, "chilled").Turns));
    }

    /// <summary>The Unending Winter: "every one of them freezes", even one just thawed, whom nothing can Chill yet.</summary>
    [Fact]
    public void TheUnendingWinterFreezesTheThawed()
    {
        foreach (var freezes in new[] { true, false })
        {
            var (hero, foe) = (Hero(), Foe());
            var table = Begun(Known(freezes ? "the-unending-winter-ice-damage" : "numbing-frost-ice-damage"), hero, foe);
            table.Lay(hero, foe, Sure("frozen", 1));
            table.UntilNextTurnOf(foe);
            table.UntilNextTurnOf(hero);
            Assert.Equal("Thawed", Borne(foe));
            var happened = table.Cast(freezes ? null : foe, Hits, Comes);
            Assert.Equal((freezes, freezes), (On(foe, "frozen") is not null, !happened.Any(one => one is EffectRefused)));
            Assert.Equal(freezes, table.UntilNextTurnOf(foe).Any(one => one is TurnLost));
        }
    }

    /// <summary>Hemorrhage Halo: "enemies already Bleeding bleed twice as fast": each loss still to come is doubled, its turns stay ("Told, not asked").</summary>
    [Fact]
    public void AStrongerStatusTakesMoreForAsLongAsItWas()
    {
        var halo = Casts(Spell.Nobody, new SpellPart.ChangeStatus { To = SpellPart.AllEnemies, Status = "bleeding", Strength = 2 });
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(halo, hero, foe);
        Bear(foe, Bearing("bleeding"));
        table.Cast();
        Assert.Equal((2, 3), (Status(foe, "bleeding").Strength, On(foe, "bleeding")!.Ends));
        Assert.Equal(Math.Floor(foe.MaxHp!.Value * 0.06), Losses(table.UntilNextTurnOf(foe), "foe").Single().Amount);
        // One that takes a number takes twice that.
        (hero, foe) = (Hero(), Foe());
        table = Begun(Casts(Spell.Nobody, new SpellPart.ChangeStatus { To = SpellPart.AllEnemies, Status = "burning", Strength = 2 }), hero, foe);
        Bear(foe, Bearing("burning", 100));
        table.Cast();
        Assert.Equal(200, Status(foe, "burning").Amount);
        // Once at most for the same one (GM7-83), and nothing is told of the second; one that comes after it is over can be doubled anew.
        Assert.DoesNotContain(table.CastAgain(hero), one => one is EffectBegan);
        Assert.Equal((200, true), (Status(foe, "burning").Amount, Status(foe, "burning").Strengthened));
        foe.Effects = [];
        Bear(foe, Bearing("burning", 70));
        table.CastAgain(hero);
        Assert.Equal(140, Status(foe, "burning").Amount);
        // More stacks that come to one are no new one.
        (hero, foe) = (Hero(), Foe());
        table = Begun(Casts(Spell.Nobody, new SpellPart.ChangeStatus { To = SpellPart.AllEnemies, Status = "cracked", Strength = 2 }, Puts(SpellPart.AllEnemies, "cracked", 9)), hero, foe);
        Bear(foe, Bearing("cracked"));
        table.Cast(null, Comes);
        Assert.Equal((2, 2), (Status(foe, "cracked").Stacks, Status(foe, "cracked").Strength));
        table.CastAgain(hero, null, Comes);
        Assert.Equal((3, 2), (Status(foe, "cracked").Stacks, Status(foe, "cracked").Strength));
    }

    /// <summary>What nothing changes isn't told: a status that isn't there, one that no turn ends, one that lasts as long already.</summary>
    [Fact]
    public void AStatusThatDoesNotChangeIsNotTold()
    {
        SpellPart.ChangeStatus renews = new() { To = SpellPart.Target, Status = "shocked", MoreTurns = 2, Renews = true };
        foreach (var (part, bears) in new (SpellPart.ChangeStatus, TimedEffect?)[] { (renews, null), (renews, Bearing("shocked") with { Ends = null }), (renews with { Status = "burning", MoreTurns = null }, Bearing("burning", 5, ends: 4)) })
        {
            var (hero, foe) = (Hero(), Foe());
            var table = Begun(Casts(Spell.Enemy, part), hero, foe);
            if (bears is not null)
                Bear(foe, bears);
            Assert.Equal("SpellCast ManaLost", Told(table.Cast(foe, Hits)));
            Assert.Equal(bears is null ? [] : [bears], foe.Effects);
        }
    }

    /// <summary>Hemalock: Bleeding for 3 turns that nothing takes away, and every Bleeding 2 turns longer: five together, an older one too.</summary>
    [Fact]
    public void WhatNothingTakesAwayStaysSoOnAnOlderOne()
    {
        var hemalock = Casts(Spell.Enemy, Puts(SpellPart.Target, "bleeding", 3) with { Ignores = [SpellPart.Cures] }, new SpellPart.ChangeStatus { To = SpellPart.Target, Status = "bleeding", MoreTurns = 2 });
        foreach (var strength in new[] { 0, 1, 5 })
        {
            var (hero, foe) = (Hero(), Foe());
            var table = Begun(hemalock, hero, foe);
            if (strength > 0)
                table.Lay(hero, foe, Sure("bleeding", 1) with { Strength = strength });
            table.Cast(foe, Hits, Comes);
            // The stronger one keeps its own turns.
            Assert.Equal((strength == 5 ? 3 : 5, Math.Max(1, strength), false), (On(foe, "bleeding")!.Ends, Status(foe, "bleeding").Strength, On(foe, "bleeding")!.Curable));
            // So does a stronger one that comes to it.
            table.Lay(hero, foe, Sure("bleeding", 2) with { Strength = 9 });
            Assert.Equal((9, false), (Status(foe, "bleeding").Strength, On(foe, "bleeding")!.Curable));
        }
    }

    // ---------- Good effects ended and stolen ----------

    /// <summary>Arcane Sundering ends the newest of each enemy, Fracture the Law all of them; what harms them stays.</summary>
    [Fact]
    public void ADispelEndsTheNewestGoodOnes()
    {
        (string Foe, string Other, string Ended) Of(string spell)
        {
            var (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
            var table = Begun(Known(spell) is var known && known.Parts.OfType<SpellPart.PutStatus>().Any() ? known with { Parts = [.. known.Parts.Where(part => part is not SpellPart.PutStatus)] } : known, hero, foe, other);
            // What nothing takes away, and a blessing, aren't among them (GM7-81).
            Bear(foe, Good("older"), Good("newer"), Bearing("chilled"), Good("sure") with { Incurable = true }, Bearing("blessed", 5));
            Bear(other, Good("only"));
            var happened = table.Cast(null, Hits, Hits);
            Assert.DoesNotContain(happened, one => one is NothingToDispel);
            return (Borne(foe), Borne(other), string.Join(" ", happened.OfType<EffectDispelled>().Select(ended => $"{ended.Fighter}:{ended.Effect.Name}")));
        }
        Assert.Equal(("older, chilled, sure, blessed", "", "foe:newer other:only"), Of("arcane-sundering-basic-damage"));
        Assert.Equal(("chilled, sure, blessed", "", "foe:newer foe:older other:only"), Of("fracture-the-law-basic-damage"));
    }

    /// <summary>
    /// What a spell can end or steal (GM7-81), and a class's skill end (GM7-106): everything helpful that lasts on somebody for some turns, barriers, HP each turn, life-steal, less damage taken, wards, charges and what waits for a blow too. No harm,
    /// no status, and nothing somebody does or is: a stance, a guard over another, a season, a trap, a duel, a foretelling, a taunt.
    /// </summary>
    [Fact]
    public void EverythingHelpfulIsABuff()
    {
        bool Ends(BattleEffect effect)
        {
            var (hero, foe) = (Hero(), Foe());
            var table = Begun(Casts(Spell.Enemy, new SpellPart.Damage { To = SpellPart.Target, Percent = 100, More = [More(20, new() { NoBuff = true })] }, new SpellPart.Dispel { To = SpellPart.Target }), hero, foe);
            Bear(foe, For(9, effect) with { By = "foe" });
            var happened = table.Cast(foe, Hits);
            var ended = happened.OfType<EffectDispelled>().Any();
            // "If the target has no buff" asks the same.
            Assert.True(ended == (Losses(happened, "foe").First().Amount + Losses(happened, "foe").First().Absorbed < 1200), $"{effect}: {string.Join(" ", happened)}");
            Assert.Equal(ended ? 0 : 1, foe.Effects.Count(timed => timed.Key == "test"));
            return ended;
        }
        foreach (var good in new BattleEffect[]
        {
            new BattleEffect.TimedBarrier(5000), new BattleEffect.Regeneration(5, 0), new BattleEffect.Held(new WeaponLifestealPercent { Amount = 5 }), new BattleEffect.DamageTakenPercent(-5), new BattleEffect.DebuffImmune(),
            new BattleEffect.Steadfast(), Ward(-10, "ice"), new BattleEffect.SpellsMissPercent(1), new BattleEffect.DefensePercent(DefenseKeys.Armor, 5), new BattleEffect.SpellCostPercent(10),
        })
            Assert.True(Ends(good), good.ToString());
        foreach (var other in new BattleEffect[]
        {
            new BattleEffect.Poison(5), new BattleEffect.DamageTakenPercent(5), new BattleEffect.Trap(TrapKind.Spring, 1, 1), new BattleEffect.Held(new TauntChance { Amount = 50 }),
        })
            Assert.False(Ends(other), other.ToString());
    }

    static BattleEffect.Held Ward(double amount, params string[] elements) => new(new IncomingElementDamagePercent { Amount = amount, Elements = elements });

    /// <summary>A maximum that is stolen takes the HP above the old one with it, as when it ends.</summary>
    [Fact]
    public void AStolenMaximumTakesItsHp()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(Casts(Spell.Enemy, new SpellPart.Dispel { To = SpellPart.Target, Steals = true }), hero, foe);
        var most = foe.MaxHp!.Value;
        Bear(foe, For(9, new BattleEffect.Held(new MaxHpPercent { Amount = 20 })) with { By = "foe" });
        Hurt(foe, foe.MaxHp!.Value);
        Assert.True(foe.Sheet.Hp > most);
        table.Cast(foe, Hits);
        Assert.Equal((most, most), (foe.Sheet.Hp, foe.MaxHp!.Value));
        Assert.Contains(hero.Effects, timed => timed.Effect is BattleEffect.Held { Effect: MaxHpPercent });
    }

    /// <summary>Dispel Magic: the newest buff of an enemy or the newest debuff of an ally; it says so where there is none. A spell that struck says nothing.</summary>
    [Fact]
    public void ADispelThatFindsNothingSaysSo()
    {
        string Of(string on, Spell spell, params TimedEffect[] bears)
        {
            var fighters = new[] { Hero(), Friend(), Foe() };
            var table = Begun(spell, fighters);
            var one = fighters.Single(fighter => fighter.Id == on);
            Bear(one, bears);
            var happened = table.Cast(one, spell.Parts.Any(part => part is SpellPart.Damage) || on == "foe" ? [Hits] : []);
            return $"{Told(happened)} {Borne(one)}".Replace("SpellCast ManaLost ", "", StringComparison.Ordinal);
        }
        var dispel = Known("dispel-magic-basic-support");
        Assert.Equal("EffectDispelled a, chilled", Of("foe", dispel, Good("a"), Good("b"), Bearing("chilled")));
        Assert.Equal("NothingToDispel chilled", Of("foe", dispel, Bearing("chilled")));
        Assert.Equal("EffectCured chilled, b", Of("friend", dispel, Bearing("chilled"), Bearing("burning", 5), Good("b")));
        Assert.Equal("NothingToCure b", Of("friend", dispel, Good("b")));
        Assert.Equal("HpLost ", Of("foe", Casts(Spell.Enemy, Strikes(SpellPart.Target), new SpellPart.Dispel { To = SpellPart.Target, Amount = 1 })));
    }

    /// <summary>Umbral Hook: "steals the target's newest buff for the turns it has left"; Sovereign's Nightlance steals all.</summary>
    [Fact]
    public void AStolenEffectIsTheCastersForTheTurnsItHadLeft()
    {
        IReadOnlyList<BattleEvent> Steal(int? amount, out Fighter hero, out Fighter foe, params TimedEffect[] mine)
        {
            (hero, foe) = (Hero(), Foe());
            var table = Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target), new SpellPart.Dispel { To = SpellPart.Target, Amount = amount, Steals = true }), hero, foe);
            // On the foe until the end of its second turn from now, and of its first.
            Bear(foe, Good("long", ends: 3), Good("short", ends: 2, amount: 7) with { By = "foe" });
            Bear(hero, mine);
            return table.Cast(foe, Hits);
        }
        var happened = Steal(1, out var hero, out var foe);
        Assert.Equal(("long", "short"), (Borne(foe), Borne(hero)));
        // The hero's own turn that runs is the first of them.
        Assert.Equal((hero.Turns + 1, "hero", new BattleEffect.AttributePercent("luck", 7)), (hero.Effects[0].Ends, hero.Effects[0].By, (BattleEffect.AttributePercent)hero.Effects[0].Effect));
        Assert.Equal("SpellCast ManaLost HpLost EffectDispelled EffectBegan", Told(happened));
        Assert.Equal((1, "hero"), (happened.OfType<EffectBegan>().Single().Turns, happened.OfType<EffectDispelled>().Single().StolenBy));
        Steal(null, out hero, out foe);
        Assert.Equal(("", "short, long", hero.Turns + 2), (Borne(foe), Borne(hero), hero.Effects[1].Ends));
        // A better one of the same kind that the caster has already isn't made worse by it (GM5-8).
        Steal(1, out hero, out foe, Good("short", amount: 20));
        Assert.Equal(("long", 20.0), (Borne(foe), ((BattleEffect.AttributePercent)hero.Effects.Single().Effect).Amount));
    }

    /// <summary>What is stolen is told as the thief's, not as what its source gives: the Rallying Banner Pin gives its bearer's whole side, and only the thief has it now.</summary>
    [Fact]
    public void AStolenEffectIsToldAsTheThiefs()
    {
        var (hero, friend, foe, other) = (Hero(), Friend(), Foe(worn: new() { Artifact1 = "artifact-rallying-banner-pin-artifact" }), Foe(id: "other"));
        var table = Begun(Casts(Spell.Enemy, new SpellPart.Dispel { To = SpellPart.Target, Steals = true }) with { Name = "Umbral Hook" }, hero, friend, foe, other);
        // Nothing else tells of what a trap's smoke, or a weapon, gives its bearer.
        Bear(foe, [.. foe.Effects, new("trap:foe:smoke", "Smoke Bomb", new BattleEffect.DefensePercent(DefenseKeys.Evasion, 20)) { UntilTurnOf = "foe", By = "foe" },
            new("equipment:x:damage-buff", "Trident", new BattleEffect.WeaponDamagePercent(5)) { Ends = foe.Turns + 3, By = "foe" }]);
        var told = Screens.Battle.BattleStory.Tell(table.Battle, table.Cast(foe, Hits)).Select(line => line.Text);
        Assert.Equal(["Hero casts Umbral Hook (10 Mana, 3 AP).", "Umbral Hook steals foe's Trident: hero has it for 2 turns.", "Umbral Hook steals foe's Smoke Bomb: hero has it now.", "Umbral Hook steals foe's Rallying Banner Pin: hero has it for 1 turn."], told);
        Assert.Equal(("Trident, Smoke Bomb, Rallying Banner Pin", "", "Rallying Banner Pin", ""), (Borne(hero), Borne(friend), Borne(other), Borne(foe)));
    }

    /// <summary>Spellbreaker Lance: "20% more to a target without a buff", as it was before the spell, and it ends one.</summary>
    [Fact]
    public void WhoeverHasNothingGoodTakesMore()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(Known("spellbreaker-lance-basic-damage"), hero, foe);
        Bear(foe, Good("a"), For(9, new BattleEffect.AttributePercent("luck", -5)));
        Assert.Equal((1000, "Test"), (Damage(table.Cast(foe, Hits), foe), Borne(foe)));
        Assert.Equal(1200, Damage(table.CastAgain(hero, foe, Hits), foe));
    }

    // ---------- The element resisted least ----------

    static FighterTraits But(params (string Element, double Percent)[] elements) =>
        new() { Resistances = ItemNames.SpellElements.ToDictionary(element => element, element => elements.FirstOrDefault(one => one.Element == element, (element, 10)).Item2) };

    /// <summary>Prismatic Bolt strikes with the element its target resists least, one of those alike drawn (GM7-21), and may leave that element's status.</summary>
    [Fact]
    public void AHitOfTheLeastResistedElementLeavesItsStatus()
    {
        (string? Element, double Damage, string Bears, double Amount) Of(FighterTraits traits, params double[] draws)
        {
            var (hero, foe) = (Hero(), Foe(traits));
            var happened = Begun(Known("prismatic-bolt-basic-damage"), hero, foe).Cast(foe, [Hits, .. draws]);
            var lost = Losses(happened, "foe").Single();
            return (lost.Element, lost.Amount, Borne(foe), foe.Effects.Select(timed => timed.Effect).OfType<BattleEffect.Status>().SingleOrDefault()?.Amount ?? 0);
        }
        // One draw though there is one; the status by its chance of 30 %.
        Assert.Equal(("ice", 1000, "chilled", 0), Of(But(("ice", 0)), 0.9, 0.29));
        Assert.Equal(("ice", 1000, "", 0), Of(But(("ice", 0)), 0.9, 0.3));
        // Burning takes 15 % of the hit (GM7-46); as Holy it leaves Exposed (GM7-48).
        Assert.Equal(("fire", 1200, "burning", 180), Of(But(("fire", -20), ("ice", 0)), 0, Comes));
        Assert.Equal(("holy", 1000, "exposed", 0), Of(But(("holy", 0)), 0, Comes));
        // Fire, Ice and Death alike, in the elements' own order.
        var three = But(("fire", 0), ("ice", 0), ("death", 0));
        Assert.Equal(("fire", "ice", "death"), (Of(three, 0.33, 0.9).Element, Of(three, 0.34, 0.9).Element, Of(three, 0.67, 0.9).Element));
    }

    /// <summary>One element for a cast, however often it strikes; a status without a hit is the spell's own element's.</summary>
    [Fact]
    public void TheElementIsPickedOnceForACast()
    {
        var prism = Strikes(SpellPart.AllEnemies, 100, 2) with { Element = SpellPart.Damage.LeastResisted };
        var (hero, foe, other) = (Hero(), Foe(But(("fire", 0), ("ice", 0))), Foe(But(("dark", 0)), id: "other"));
        var happened = Begun(Casts(Spell.Nobody, prism), hero, foe, other).Cast(null, Hits, Hits, 0.9, 0);
        Assert.Equal("ice ice, dark dark", string.Join(", ", new[] { "foe", "other" }.Select(id => string.Join(" ", Losses(happened, id).Select(lost => lost.Element)))));
        // What makes somebody take more from spells of an element is less resistance to it.
        (hero, foe) = (Hero(), Foe(But()));
        Bear(foe, For(9, new BattleEffect.SpellDamageTakenPercent(20, "wind")));
        Assert.Equal("wind", Losses(Begun(Casts(Spell.Enemy, prism with { To = SpellPart.Target, Strikes = null }), hero, foe).Cast(foe, Hits, 0), "foe").Single().Element);
        (hero, foe) = (Hero(), Foe());
        Begun(Casts(Spell.Enemy, new SpellPart.PutStatus { To = SpellPart.Target, OfElement = true, Turns = 2 }) with { Element = "earth" }, hero, foe).Cast(foe, Hits, Comes);
        Assert.Equal("cracked", Borne(foe));
        // What is said of a hit before goes by its own element too.
        (hero, foe) = (Hero(), Foe(Resisting("fire", 100)));
        var battle = new Table(hero, foe).Battle;
        Assert.Equal((0, 1000), (battle.OutlookOf(HitOf(hero, "fire"), foe, new SpellTouch()).Damage, battle.OutlookOf(HitOf(hero, "fire"), foe, new SpellTouch { Element = "ice" }).Damage));
    }

    // ---------- What a hit passes by ----------

    /// <summary>Absolute Aether: "Ignores Resistance and barriers." What makes one more vulnerable stays.</summary>
    [Fact]
    public void AHitCanPassByResistanceAndBarriers()
    {
        var (hero, foe) = (Hero(), Foe(Resisting("basic", 60)));
        var table = Begun(RulesWith(new Dictionary<string, Spell> { [Id] = Known("absolute-aether-basic-damage"), ["plain"] = Casts(Spell.Enemy, Strikes(SpellPart.Target)) }), hero, foe);
        foe.Barrier = 300;
        Bear(foe, For(9, new BattleEffect.TimedBarrier(500)));
        Assert.Equal((1000, 800), (Damage(table.Cast(foe, Hits), foe), foe.BarrierTotal));
        // The next hit meets them again.
        table.UntilNextTurnOf(hero);
        Assert.Equal((200, 0), (Damage(table.Do(battle => battle.Cast("plain", foe), Hits), foe), foe.BarrierTotal));
        (hero, foe) = (Hero(), Foe(Resisting("basic", -20)));
        Assert.Equal(1200, Damage(Begun(Known("absolute-aether-basic-damage"), hero, foe).Cast(foe, Hits), foe));
    }

    /// <summary>Verdict of Light passes by barriers alone.</summary>
    [Fact]
    public void AHitThatPassesByBarriersIsStillResisted()
    {
        var (hero, foe) = (Hero(), Foe(Resisting("none", 40)));
        var table = Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target) with { Ignores = [SpellPart.Barriers] }), hero, foe);
        foe.Barrier = 5000;
        Assert.Equal((600, 5000), (Damage(table.Cast(foe, Hits), foe), foe.Barrier));
        (hero, foe) = (Hero(), Foe(Resisting("none", 40)));
        table = Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target) with { Ignores = [SpellPart.Resistance] }), hero, foe);
        foe.Barrier = 300;
        Assert.Equal((700, 0), (Damage(table.Cast(foe, Hits), foe), foe.Barrier));
        // One that does nothing at all passes by nothing either: the burn after it meets the barrier.
        (hero, foe) = (Hero(), Foe(Resisting("none", 100)));
        table = Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target) with { Ignores = [SpellPart.Barriers] }), hero, foe);
        foe.Barrier = 300;
        Bear(foe, Bearing("burning", 100));
        table.Cast(foe, Hits);
        Assert.Equal((0, 200), (Losses(table.UntilNextTurnOf(foe), "foe").Single().Amount, foe.Barrier));
    }

    /// <summary>Damage by a share of what was done has the caster's bonuses in it already (GM5-9); a share of nothing strikes nobody.</summary>
    [Fact]
    public void AShareOfTheDamageIsAHitWithoutBonuses()
    {
        var spell = Casts(Spell.Enemy, Strikes(SpellPart.Target), new SpellPart.Damage { To = SpellPart.OtherEnemies, DamagePercent = 50 });
        var (hero, foe, other) = (Hero(), Foe(), Foe(Resisting("none", 50), id: "other"));
        var table = Begun(spell, hero, foe, other);
        Bear(hero, For(9, new BattleEffect.SpellDamagePercent(20)));
        var happened = table.Cast(foe, Hits, Hits);
        Assert.Equal((1200, 300), (Damage(happened, foe), Damage(happened, other)));
        (hero, foe, other) = (Hero(), Foe(Resisting("none", 100)), Foe(id: "other"));
        table = Begun(spell, hero, foe, other);
        Assert.Empty(Losses(table.Cast(foe, Hits, Hits), "other"));
        // Nor does what comes with it.
        (hero, foe, other) = (Hero(), Foe(Resisting("none", 100)), Foe(id: "other"));
        Begun(spell with { Parts = [.. spell.Parts, Puts(SpellPart.OtherEnemies, "chilled")] }, hero, foe, other).Cast(foe, Hits, Hits);
        Assert.Equal("", Borne(other));
    }

    /// <summary>
    /// The First Flame: "Burning for 3 turns, each a quarter of the hit; nothing keeps it off." Whoever resists Fire wholly burns for a quarter of what the hit would have cost
    /// without that (GM7-63); everybody else for a quarter of the real one.
    /// </summary>
    [Fact]
    public void WhoResistsWhollyBurnsForWhatItWouldHaveCost()
    {
        var (hero, foe, half, warded) = (Hero(), Foe(Resisting("fire", 100)), Foe(Resisting("fire", 50), id: "half"), Foe(Resisting("fire", 150), id: "warded"));
        var table = Begun(Known("the-first-flame-fire-damage"), hero, foe, half, warded);
        Bear(warded, For(9, new BattleEffect.StatusWard(["burning"])));
        var happened = table.Cast(null, Hits, Hits, Hits, Comes, Comes, Comes);
        Assert.Equal((0, 500, 0), (Damage(happened, foe), Damage(happened, half), Damage(happened, warded)));
        Assert.Equal((250, 125, 250), (Status(foe, "burning").Amount, Status(half, "burning").Amount, Status(warded, "burning").Amount));
        Assert.Equal(250, Losses(table.UntilNextTurnOf(foe), "foe").Single().Amount);
        Assert.All(new[] { foe, half, warded }, one => Assert.Contains(one.Effects, timed => timed.Effect is BattleEffect.HealingPercent { Amount: -50 }));
        // A status that can be kept off has no such share.
        (hero, foe) = (Hero(), Foe(Resisting("fire", 100)));
        Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target), Puts(SpellPart.Target, "burning") with { SharePercent = 25 }) with { Element = "fire" }, hero, foe).Cast(foe, Hits, Comes);
        Assert.Equal("", Borne(foe));
        // Nor has it beside one that has.
        (hero, foe) = (Hero(), Foe(Resisting("fire", 100)));
        Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target), Puts(SpellPart.Target, "burning") with { SharePercent = 25, Ignores = [SpellPart.Immunity] },
            Puts(SpellPart.Target, "blessed") with { SharePercent = 25 }) with { Element = "fire" }, hero, foe).Cast(foe, Hits, Comes, Comes);
        Assert.Equal(("burning", 250), (Borne(foe), Status(foe, "burning").Amount));
        // What is said of it before goes by that too.
        var touch = new SpellTouch(new StatusChance("burning", 100, 3) { SharePercent = 25, Unpreventable = true });
        var said = table.Battle.OutlookOf(HitOf(hero, "fire"), foe, touch);
        Assert.Equal((0, 100), (said.Damage, said.Statuses.Single().Chance));
        Assert.Equal(0, table.Battle.OutlookOf(HitOf(hero, "fire"), foe, new SpellTouch(new StatusChance("burning", 100, 3) { SharePercent = 25 })).Statuses.Single().Chance);
    }

    // ---------- An attack with the weapon ----------

    /// <summary>
    /// Vulcanic Charge: an attack with the weapon in hand on every enemy, each landing by its own draws; one that lands does half of the weapon's power as Fire too. (Held to the old game, step by
    /// step: <see cref="OldVulcanicChargeTests"/>.)
    /// </summary>
    [Fact]
    public void AnAttackWithTheWeaponStrikesEveryoneAndBurnsWhomItStrikes()
    {
        var worn = new ActorEquipment { PrimaryHand = ClassScenes.Sword };
        (Fighter, Fighter, Fighter, Table) Ready()
        {
            var (hero, foe, other) = (Hero(worn: worn), Foe(), Foe(Resisting("fire", 50), id: "other"));
            var table = Begun(Known("vulcanic-charge-fire-unique"), hero, foe, other);
            foe.NaturalArmor = other.NaturalArmor = 0;
            return (hero, foe, other, table);
        }
        var (hero, foe, other, table) = Ready();
        var power = table.Battle.NumbersOf(hero, table.Battle.LoadoutOf(hero).Primary).Power;
        Assert.True(power > 20);
        var happened = table.Cast(null, 0, 0.999, 0, 0.999);
        Assert.Equal("SpellCast ManaLost StrikeLanded HpLost HpLost StrikeLanded HpLost HpLost", Told(happened));
        Assert.Equal([("foe", "physical"), ("foe", "fire"), ("other", "physical"), ("other", "fire")], happened.OfType<HpLost>().Select(lost => (lost.Fighter, lost.Element!)));
        // Their Armor of 5 lets 100 of 110 through.
        Assert.Equal((Math.Floor(power / 2 * 100 / 110), Math.Floor(power / 4 * 100 / 110)), (Losses(happened, "foe")[1].Amount, Losses(happened, "other")[1].Amount));
        Assert.Equal((0, CauseKind.Spell), (table.Battle.ActionPoints, Losses(happened, "foe")[1].Cause.Kind));
        // Whom it misses it doesn't burn; whoever the attack fells isn't there to burn.
        (_, foe, other, table) = Ready();
        Hurt(other, 1);
        happened = table.Cast(null, 0.9999, 0, 0.999, NoArtifact);
        Assert.Equal("SpellCast ManaLost StrikeMissed StrikeLanded HpLost Fell", string.Join(" ", Told(happened).Split(' ').Take(6)));
        Assert.Equal((0, 1), (Losses(happened, "foe").Count, Losses(happened, "other").Count));
    }

    /// <summary>Whoever guards another takes both blows, and a share of the damage is of all that was done.</summary>
    [Fact]
    public void WhoeverGuardsTakesTheBlowAndTheBurn()
    {
        var (hero, foe, other) = (Hero(worn: new() { PrimaryHand = ClassScenes.Sword }), Foe(), Foe(id: "other"));
        var charge = Known("vulcanic-charge-fire-unique");
        var table = Begun(charge with { Parts = [.. charge.Parts, new SpellPart.Drain { Percent = 100 }] }, hero, foe, other);
        Hurt(hero, 1000);
        Bear(foe, For(9, new BattleEffect.Guarded()) with { By = "other" });
        var happened = table.Cast(null, 0, 0.999, 0, 0.999);
        Assert.Equal((0, 4), (Losses(happened, "foe").Count, Losses(happened, "other").Count));
        // The burns are the spell's; what the weapon did is the weapon's.
        Assert.Equal(Losses(happened, "other").Where(lost => lost.Element == "fire").Sum(lost => lost.Amount), Healed(happened, "hero"));
        // Who takes the blow for the one it is meant for was settled as the cast began, once.
        (hero, foe, other) = (Hero(worn: new() { PrimaryHand = ClassScenes.Sword }), Foe(), Foe(id: "other"));
        table = Begun(Casts(Spell.Enemy, new SpellPart.WeaponAttack { To = SpellPart.Target, WeaponPercent = 50 }), hero, foe, other);
        Bear(foe, For(9, new BattleEffect.Guarded()) with { By = "other" });
        Bear(other, For(9, new BattleEffect.Guarded()) with { By = "foe" });
        happened = table.Cast(foe, Hits, 0, 0.999);
        Assert.Equal((0, 2), (Losses(happened, "foe").Count, Losses(happened, "other").Count));
    }

    /// <summary>It is an attack like any other: what makes one stronger does, also what burns; charges are let go once for all of it; it was the first attack of the battle.</summary>
    [Fact]
    public void AnAttackWithTheWeaponCountsAsOne()
    {
        const string Cycle = "armor-masterwork-seventh-cycle-40-hmmyt-hmslk-hmbor-s1", Stored = $"{Cycle}/damage-charge";
        (double Blow, double Burn, int LetGo) Of(double focus, int charges, out double power)
        {
            var (hero, foe, other) = (Hero(worn: new() { PrimaryHand = ClassScenes.Sword, Armor = Cycle }), Foe(), Foe(id: "other"));
            hero.Tally = hero.Tally with { Charges = new Dictionary<string, int> { [Stored] = charges } };
            var table = Begun(Known("vulcanic-charge-fire-unique"), hero, foe, other);
            foe.NaturalArmor = other.NaturalArmor = 0;
            power = table.Battle.NumbersOf(hero, table.Battle.LoadoutOf(hero).Primary).Power;
            if (focus > 0)
                Bear(hero, For(9, new BattleEffect.Held(new OffensePowerPercent { Amount = focus })));
            Assert.DoesNotContain(FighterTally.FirstAttackMade, hero.Tally.Once);
            var happened = table.Cast(null, 0, 0.999, 0, 0.999);
            Assert.Contains(FighterTally.FirstAttackMade, hero.Tally.Once);
            Assert.Equal(Losses(happened, "foe").Select(lost => lost.Amount), Losses(happened, "other").Select(lost => lost.Amount));
            return (Losses(happened, "foe")[0].Amount, Losses(happened, "foe")[1].Amount, happened.Count(one => one is PowerReleased));
        }
        var (blow, burn, released) = Of(0, 0, out var power);
        Assert.Equal((Math.Floor(power / 2 * 100 / 110), 0), (burn, released));
        var focused = Of(100, 0, out _);
        Assert.InRange(focused.Blow, 2 * blow, 2 * blow + 1);
        Assert.Equal(Math.Floor(power * 100 / 110), focused.Burn);
        // Three wounds are 30 % more, for both blows and both burns.
        Assert.Equal((Math.Floor(power * 1.3 / 2 * 100 / 110), 1), Of(0, 3, out _) is var charged ? (charged.Burn, charged.LetGo) : default);
    }

    /// <summary>A caster who falls by what answers the first blow burns nobody and strikes nobody else (GM5-7).</summary>
    [Fact]
    public void WhoeverFallsOnTheWayStrikesNobodyElse()
    {
        var (hero, foe, other) = (Hero(worn: new() { PrimaryHand = ClassScenes.Sword }), Foe(), Foe(id: "other"));
        var table = Begun(Known("vulcanic-charge-fire-unique"), hero, Friend(), foe, other);
        Hurt(hero, 1);
        Bear(foe, For(9, new BattleEffect.MeleeRetaliation(5000, "physical")));
        var happened = table.Cast(null, 0, 0.999);
        Assert.Equal((false, "physical", 0), (hero.Alive, string.Join(" ", Losses(happened, "foe").Select(lost => lost.Element)), Losses(happened, "other").Count));
        Assert.Single(happened.OfType<StrikeLanded>());
    }

    /// <summary>What comes after it in the spell knows whom it struck: only those it missed are told to have had nothing to lose.</summary>
    [Fact]
    public void WhomTheWeaponStruckIsStruck()
    {
        var charge = Known("vulcanic-charge-fire-unique");
        var table = Begun(charge with { Parts = [.. charge.Parts, new SpellPart.Dispel { To = SpellPart.AllEnemies, Amount = 1 }] }, Hero(worn: new() { PrimaryHand = ClassScenes.Sword }), Foe(), Foe(id: "other"));
        Assert.Equal("other", table.Cast(null, 0, 0.999, 0.9999).OfType<NothingToDispel>().Single().Fighter);
    }
}
