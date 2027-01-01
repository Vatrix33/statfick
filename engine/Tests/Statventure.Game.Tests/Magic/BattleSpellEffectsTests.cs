using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Magic;
using Statventure.Records;
using static Statventure.Game.Tests.BattleSpellHitsTests;
using static Statventure.Game.Tests.CastScenes;
using static Statventure.Game.Tests.ElementScenes;
using Spell = Statventure.Game.Data.Magic.Spell;

namespace Statventure.Game.Tests;

/// <summary>
/// What a spell does to turns and Action Points, and what it changes for some turns that no attribute says (GM7 step A24; Docs/Game/Magic.md, "Effects"): damage by its element, against one
/// alone or of the next blow, misses, the maximum HP, who may flee, cast and be chosen. A spell that is written is cast by its own record with a power of 1000 (<see cref="Known"/>); a
/// sentence of another element's draft is made here.
/// </summary>
public class BattleSpellEffectsTests
{
    static TimedEffect Bearing(string status, double amount = 0, int ends = 9) => new($"status:{status}", status, new BattleEffect.Status(status, Rules.Elements.Statuses[status], 1, 1, amount, [])) { Ends = ends };

    static SpellPart.ActionPoints Points(string to, int amount) => new() { To = to, Amount = amount };

    /// <summary>One Action Point, so that several can be cast in a turn.</summary>
    static Spell Cheap(string target, params SpellPart[] parts) => Casts(target, parts) with { ActionPoints = 1 };

    static ActorEquipment Holding(string weapon) => new() { PrimaryHand = weapon };

    /// <summary>Both have no Armor: a blow does the power it has.</summary>
    static void Bare(params Fighter[] fighters)
    {
        foreach (var fighter in fighters)
            fighter.NaturalArmor = 0;
    }

    // ---------- Action Points ----------

    /// <summary>Seismic Cathedral: "every one of them loses 1 AP on its next turn", that one alone, and it is told then too.</summary>
    [Fact]
    public void ALostActionPointIsMissingInTheNextTurnAlone()
    {
        var (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        var table = Begun(Known("seismic-cathedral-earth-damage"), hero, foe, other);
        table.UntilNextTurnOf(foe);
        var usual = table.Battle.ActionPoints;
        table.UntilNextTurnOf(hero);
        var happened = table.Cast(null, Hits, Hits);
        var cause = new Cause(CauseKind.Spell, Id, "Seismic Cathedral");
        Assert.Equal([new("foe", 1, ActionPointLoss.Spell, cause), new("other", 1, ActionPointLoss.Spell, cause)], happened.OfType<LossAwaits>());
        foreach (var one in new[] { foe, other })
        {
            Assert.Equal([new(one.Id, 1, ActionPointLoss.Spell)], table.UntilNextTurnOf(one).OfType<ActionPointsLost>());
            Assert.Equal(usual - 1, table.Battle.ActionPoints);
        }
        Assert.Empty(table.UntilNextTurnOf(foe).OfType<ActionPointsLost>());
        Assert.Equal(usual, table.Battle.ActionPoints);
        // Saved while it waits, it waits in the battle that is opened too.
        foe.Waiting = new(Spells: 2);
        Assert.Equal(foe.Waiting, Battle.Open(table.Battle.Rules, table.Battle.ToState())!.Find("foe")!.Waiting);
    }

    /// <summary>What several spells take from the same turn adds up, and so does all that roots, an imbalance, traps and a Shock take beside them (GM7-98).</summary>
    [Fact]
    public void WhatIsTakenFromOneTurnAddsUp()
    {
        string Of(WaitingLosses others, bool shocked, params int[] amounts)
        {
            var (hero, foe) = (Hero(), Foe());
            var table = Begun(Casts(Spell.Enemy, [.. amounts.Select(amount => Points(SpellPart.Target, amount))]), hero, foe);
            foe.Waiting = others;
            if (shocked)
                Bear(foe, Bearing("shocked"));
            table.Cast(foe, Hits);
            return string.Join(", ", table.UntilNextTurnOf(foe).OfType<ActionPointsLost>().Select(lost => $"{lost.Loss} {lost.Amount}"));
        }
        Assert.Equal("Spell 4", Of(new(), false, -1, -2, -1));
        Assert.Equal("Roots 2, Spell 1", Of(new(Roots: 2), false, -1));
        Assert.Equal("Roots 1, Spell 2", Of(new(Roots: 1), false, -2));
        Assert.Equal("Spell 1, Stagger 1, Traps 1, Shock 2", Of(new(Stagger: 1, Traps: 1), true, -1));
        // So do roots that come to roots, each beside what else there is.
        var (rooter, rooted) = (ClassScenes.Hero(ClassScenes.Skills(ClassScenes.Does(ClassScenes.Target(new RootAp { Amount = 1 })))), ClassScenes.Foe());
        var skills = ClassScenes.Begun(rooter, rooted);
        rooted.Waiting = new(Roots: 2, Stagger: 3, Spells: 1);
        skills.Use(rooted);
        Assert.Equal(new WaitingLosses(Roots: 3, Stagger: 3, Spells: 1), rooted.Waiting);
    }

    /// <summary>
    /// Avalanche: "each has a 25% chance to lose 1 AP"; Undertow Spear and Drowning Depths: whoever is Soaked; Mudslide: "each has a 30% chance (every Soaked one does), and then a 30% chance to be
    /// Soaked": a Soaked one isn't drawn for, and one the slide itself soaks has had its chance.
    /// </summary>
    [Fact]
    public void WhoLosesOneByChanceAndByWhatTheyBear()
    {
        string Of(string spell, bool one, params double[] draws)
        {
            var (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
            var table = Begun(Known(spell), hero, foe, other);
            Bear(other, Bearing("soaked"));
            return string.Join(" ", table.Cast(one ? other : null, draws).OfType<LossAwaits>().Where(lost => lost.Loss == ActionPointLoss.Spell).Select(lost => lost.Fighter));
        }
        const double Not = 0.99;
        Assert.Equal("foe", Of("avalanche-earth-damage", false, Hits, Hits, Not, Not, 0.24, 0.25));
        Assert.Equal("foe other", Of("earthquake-earth-damage", false, Hits, Hits, Comes, Comes, 0.49, 0.49));
        Assert.Equal("other", Of("drowning-depths-water-damage", false, Hits, Hits));
        Assert.Equal("other", Of("undertow-spear-water-damage", true, Hits));
        Assert.Equal("foe other", Of("mudslide-earth-damage", false, Hits, Hits, Comes, Comes, 0.29));
        Assert.Equal("other", Of("mudslide-earth-damage", false, Hits, Hits, Comes, Comes, 0.3));
    }

    [Fact]
    public void WhoCantBeBoundLosesNone()
    {
        foreach (var effect in new BattleEffect[] { new BattleEffect.DebuffImmune(), new BattleEffect.Steadfast() })
        {
            var (hero, foe) = (Hero(), Foe());
            var table = Begun(Casts(Spell.Enemy, Points(SpellPart.Target, -1)), hero, foe);
            Bear(foe, For(9, effect));
            var happened = table.Cast(foe, Hits);
            Assert.Equal([new("foe", ActionPointLoss.Spell, new(CauseKind.Spell, Id, "Test Spell"))], happened.OfType<LossRefused>());
            Assert.Equal((WaitingLosses.None, 0), (foe.Waiting, happened.Count(one => one is LossAwaits)));
        }
        // One who becomes steadfast later keeps its footing as the turn starts.
        var (caster, target) = (Hero(), Foe());
        var scene = Begun(Casts(Spell.Enemy, Points(SpellPart.Target, -1)), caster, target);
        scene.Cast(target, Hits);
        Bear(target, For(9, new BattleEffect.Steadfast()));
        var next = scene.UntilNextTurnOf(target);
        Assert.Equal((1, 0, WaitingLosses.None), (next.Count(one => one is FootingKept), next.Count(one => one is ActionPointsLost), target.Waiting));
        // And a cure of everything gives the points back, as it does those that roots take (GM5-22).
        (caster, target) = (Hero(), Foe());
        var cured = Begun(Casts(Spell.Enemy, Points(SpellPart.Target, -1), new SpellPart.Cure { To = SpellPart.Target }), caster, target).Cast(target, Hits);
        Assert.Equal([new("foe", new(Spells: 1), new(CauseKind.Spell, Id, "Test Spell"))], cured.OfType<LossesLifted>());
        Assert.Equal(WaitingLosses.None, target.Waiting);
    }

    /// <summary>Zephyr Execution: "if it falls, you regain 2 AP": at once, and no more than the turn started with.</summary>
    [Fact]
    public void ActionPointsComeBackAtOnce()
    {
        (double Points, int Told) Of(int cost, int hp)
        {
            var (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
            var table = Begun(Known("zephyr-execution-wind-damage") with { ActionPoints = cost }, hero, foe, other);
            var start = table.Battle.ActionPoints;
            Hurt(foe, hp);
            var happened = table.Cast(foe, hp <= 1000 ? [Hits, NoArtifact] : [Hits]);
            return (table.Battle.ActionPoints - start, happened.Count(one => one is ActionPointsGained));
        }
        Assert.Equal((-3.0, 0), Of(3, 5000));
        Assert.Equal((-1.0, 1), Of(3, 1000));
        Assert.Equal((0.0, 1), Of(1, 1000));
    }

    // ---------- The turn meter ----------

    /// <summary>Backwind: "their next turn comes 40% sooner"; Gale Spear and the like push it back, never below nothing; Skyfall Chorus hurries every ally. The shares are of the whole gauge.</summary>
    [Fact]
    public void ATurnComesSoonerOrLater()
    {
        (double Hero, double Friend, double Foe, string Told) Of(string spell, string? at, double friendly, double hostile, int draws)
        {
            var (hero, friend, foe) = (Hero(), Friend(), Foe());
            var table = Begun(Known(spell), hero, friend, foe);
            (hero.Meter, friend.Meter, foe.Meter) = (100, friendly, hostile);
            var happened = table.Cast(at is null ? null : table.Battle.Find(at), [.. Enumerable.Repeat(Hits, draws)]);
            return (hero.Meter, friend.Meter, foe.Meter, string.Join(" ", happened.OfType<MeterPushed>().Select(pushed => $"{pushed.Fighter} {pushed.Amount}")));
        }
        Assert.Equal((100, 700, 500, "friend 400"), Of("backwind-wind-support", "friend", 300, 500, 0));
        // A push gives no turn by itself.
        Assert.Equal((100, 999, 500), Of("backwind-wind-support", "friend", 700, 500, 0) is var far ? (far.Hero, far.Friend, far.Foe) : default);
        Assert.Equal((100, 300, 100, "foe -400"), Of("pressure-vortex-wind-damage", "foe", 300, 500, 1));
        Assert.Equal((100, 300, 0), Of("pressure-vortex-wind-damage", "foe", 300, 250, 1) is var near ? (near.Hero, near.Friend, near.Foe) : default);
        Assert.Equal((300, 500, 500, "hero 200 friend 200"), Of("skyfall-chorus-wind-damage", null, 300, 500, 1));
        Assert.Equal((400, 300, 500, "hero 300"), Of("skyward-rush-wind-damage", "foe", 300, 500, 1));
        Assert.Equal((100, 300, 300, "foe -200"), Of("tempest-wind-damage", null, 300, 500, 1));
    }

    /// <summary>Whoever is immune to harmful effects, or Steadfast, isn't pushed back, and that is told; nothing keeps anybody from being hurried (GM7-95).</summary>
    [Fact]
    public void WhoCantBeHarmedIsNotPushedBack()
    {
        foreach (var guards in new BattleEffect[] { new BattleEffect.DebuffImmune(), new BattleEffect.Steadfast() })
        {
            var (hero, friend, foe, other) = (Hero(), Friend(), Foe(), Foe(id: "other"));
            var table = Begun(Known("tempest-wind-damage"), hero, friend, foe, other);
            Bear(foe, For(9, guards));
            (foe.Meter, other.Meter) = (500, 500);
            var happened = table.Cast(null, Hits, Hits);
            Assert.Equal((500, 300), (foe.Meter, other.Meter));
            Assert.Equal([new("foe", new(CauseKind.Spell, Id, "Tempest"))], happened.OfType<PushRefused>());
            (hero, friend) = (Hero(), Friend());
            table = Begun(Known("backwind-wind-support"), hero, friend, Foe());
            Bear(friend, For(9, guards));
            friend.Meter = 300;
            Assert.DoesNotContain(table.Cast(friend), one => one is PushRefused);
            Assert.Equal(700, friend.Meter);
        }
    }

    /// <summary>A Battle Standard never has a turn: nothing is lost of its next one and nothing hurries or delays it, whoever's it is, and where there is a chance none is drawn for it.</summary>
    [Fact]
    public void AStandardHasNoNextTurn()
    {
        (string Lost, string Pushed) Of(Spell spell, bool own, bool alone, params double[] draws)
        {
            var (hero, foe, kit) = (Hero(), Foe(), ClassScenes.Skills(ClassScenes.Does(ClassScenes.Self(new RaiseStandard()))));
            var bearer = own ? hero : foe;
            var table = Begun(RulesWith(new Dictionary<string, Spell> { [Id] = spell }, classes: sheet => sheet.Attributes.Speed == bearer.Sheet.Attributes.Speed ? kit : ClassKit.None), hero, foe);
            if (!own)
                table.UntilNextTurnOf(foe);
            table.Do(battle => battle.UseSkill("test:skill"));
            table.UntilNextTurnOf(hero);
            var standard = table.Battle.Fighters.Single(one => one.CalledAs == Battle.StandardId);
            (hero.Meter, foe.Meter, standard.Meter) = (500, 500, 500);
            var happened = table.Cast(alone ? standard : null, draws);
            Assert.Equal((WaitingLosses.None, 500), (standard.Waiting, standard.Meter));
            return (string.Join(" ", happened.OfType<LossAwaits>().Select(lost => lost.Fighter)), string.Join(" ", happened.OfType<MeterPushed>().Select(pushed => $"{pushed.Fighter} {pushed.Amount}")));
        }
        Assert.Equal(("foe", ""), Of(Known("seismic-cathedral-earth-damage"), false, false, Hits, Hits));
        // The hits, the stones that crack both, and one draw for who loses a point.
        Assert.Equal(("foe", ""), Of(Known("avalanche-earth-damage"), false, false, Hits, Hits, 0.99, 0.99, 0.1));
        Assert.Equal(("", "foe -200"), Of(Known("tempest-wind-damage"), false, false, Hits, Hits));
        Assert.Equal(("", "foe -200"), Of(Casts(Spell.Nobody, new SpellPart.TurnMeter { To = SpellPart.AllEnemies, Percent = -20, Chance = 25 }), false, false, 0.1));
        Assert.Equal(("", "hero 250"), Of(Known("gale-rush-wind-support"), true, false));
        Assert.Equal(("", ""), Of(Known("backwind-wind-support"), true, true));
    }

    // ---------- Who may flee and cast ----------

    /// <summary>Pressure Vortex: "it can't flee for 2 turns". Nothing else is forbidden, and another of its side can still try for all.</summary>
    [Fact]
    public void WhoeverIsHeldCantFleeForItsTurns()
    {
        var (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        var table = Begun(Known("pressure-vortex-wind-damage"), hero, foe, other);
        table.Cast(foe, Hits);
        for (var turn = 0; turn < 2; turn++)
        {
            table.UntilNextTurnOf(foe);
            Assert.Equal((Refusal.HeldFast, null, null), (table.Battle.WhyNotRun, table.Battle.WhyNotGuard, table.Battle.WhyNotAttack(hero)));
            Assert.Throws<InvalidOperationException>(() => table.Battle.Run());
            Assert.Equal("Pressure Vortex", Battle.HeldBy(foe)!.Name);
            Assert.Null(Battle.HeldBy(other));
            table.UntilNextTurnOf(other);
            Assert.Null(table.Battle.WhyNotRun);
        }
        table.UntilNextTurnOf(foe);
        Assert.Null(table.Battle.WhyNotRun);
        // It is harmful: whoever nothing harmful takes hold of isn't held.
        Bear(foe, For(9, new BattleEffect.DebuffImmune()));
        table.UntilNextTurnOf(hero);
        HasMana(hero, 100);
        Assert.Contains(table.Cast(foe, Hits), one => one is EffectRefused);
        Assert.Null(Battle.HeldBy(foe));
        Assert.True(new BattleEffect.Held(new FleeDisabled()).Harmful && new BattleEffect.Held(new SpellcastingDisabled()).Harmful && !new BattleEffect.Held(new Untargetable()).Harmful);
    }

    /// <summary>Aether Severance: "a 50% chance that it can't cast spells on its next turn".</summary>
    [Fact]
    public void WhoeverIsCutOffCastsNoSpellsInItsNextTurn()
    {
        foreach (var draw in new[] { 0.49, 0.5 })
        {
            var (hero, foe) = (Hero(), Foe());
            var table = Begun(RulesWith(new Dictionary<string, Spell> { [Id] = Known("aether-severance-basic-damage"), ["bolt"] = Casts(Spell.Enemy, Strikes(SpellPart.Target)) }), hero, foe);
            table.Cast(foe, Hits, draw);
            table.UntilNextTurnOf(foe);
            Refusal? why = draw < 0.5 ? Refusal.Forbidden : null;
            Assert.Equal((why, null, null, null), (table.Battle.WhyNotCast("bolt", hero), table.Battle.WhyNotAttack(hero), table.Battle.WhyNotMeditate, table.Battle.WhyNotRun));
            Assert.Equal(draw < 0.5 ? "Aether Severance" : null, table.Battle.ForbiddenBy(ActionRestriction.Spell)?.Name);
            table.UntilNextTurnOf(foe);
            Assert.Null(table.Battle.WhyNotCast("bolt", hero));
        }
    }

    // ---------- Accuracy and misses ----------

    /// <summary>Deflect Missiles: "enemy ranged attacks have 30% less Accuracy"; Smoke Screen: every weapon attack; Calm Within: every one on whom it was given to, and on nobody else.</summary>
    [Fact]
    public void WeaponsHitSomebodyLess()
    {
        double Of(string spell, string weapon, bool alone = false)
        {
            var (hero, friend, foe) = (Hero(), Friend(), Foe(worn: Holding(weapon)));
            var table = Begun(RulesWith(new Dictionary<string, Spell> { [Id] = Known(spell) }), hero, friend, foe);
            table.Cast(alone ? hero : null);
            Assert.Equal(alone ? Chance(weapon, 1) : table.Battle.OutlookOf(foe, hero)[0].HitPercent, table.Battle.OutlookOf(foe, friend)[0].HitPercent);
            return table.Battle.OutlookOf(foe, hero)[0].HitPercent;
        }
        double Chance(string weapon, double factor)
        {
            var (hero, foe) = (Hero(), Foe(worn: Holding(weapon)));
            var battle = new Table(hero, foe).Battle;
            return CombatRules.HitChance(battle.NumbersOf(foe, battle.LoadoutOf(foe).Primary).Accuracy * factor, battle.ValuesOf(hero).Evasion * (weapon == ClassScenes.Bow ? 0.5 : 1));
        }
        Assert.True(Chance(ClassScenes.Bow, 0.7) < Chance(ClassScenes.Bow, 0.85) && Chance(ClassScenes.Bow, 0.85) < Chance(ClassScenes.Bow, 1) && Chance(ClassScenes.Sword, 0.85) < Chance(ClassScenes.Sword, 1));
        Assert.Equal((Chance(ClassScenes.Bow, 0.7), Chance(ClassScenes.Sword, 1)), (Of("deflect-missiles-wind-support", ClassScenes.Bow), Of("deflect-missiles-wind-support", ClassScenes.Sword)));
        Assert.Equal((Chance(ClassScenes.Bow, 0.85), Chance(ClassScenes.Sword, 0.85)), (Of("smoke-screen-fire-support", ClassScenes.Bow), Of("smoke-screen-fire-support", ClassScenes.Sword)));
        Assert.Equal((Chance(ClassScenes.Bow, 0.7), Chance(ClassScenes.Sword, 0.7)), (Of("calm-within-wind-support", ClassScenes.Bow, alone: true), Of("calm-within-wind-support", ClassScenes.Sword, alone: true)));
    }

    /// <summary>Tempest Veil: "enemy spells and ranged attacks have a 20% chance to miss them". The blow that would hit is drawn for once more; a sword's isn't.</summary>
    [Fact]
    public void AShotOrASpellThatWouldHitMayMissAllTheSame()
    {
        (Table Table, Fighter Hero, Fighter Foe) Ready(string weapon)
        {
            var (hero, foe) = (Hero(), Foe(worn: Holding(weapon)));
            var table = Begun(RulesWith(new Dictionary<string, Spell> { [Id] = Known("tempest-veil-wind-damage"), ["bolt"] = Cheap(Spell.Enemy, Strikes(SpellPart.Target)) }), hero, foe);
            var before = table.Battle.OutlookOf(foe, hero)[0].HitPercent;
            table.Cast(null, Hits);
            Assert.Equal(before * (weapon == ClassScenes.Bow ? 0.8 : 1), table.Battle.OutlookOf(foe, hero)[0].HitPercent, 9);
            table.UntilNextTurnOf(foe);
            return (table, hero, foe);
        }
        foreach (var (missed, draws) in new (int, double[])[] { (1, [0, 0.19]), (0, [0, 0.2, 0.999]), (1, [0.9999]) })
        {
            // One that misses by itself is drawn for once.
            var (scene, struck, _) = Ready(ClassScenes.Bow);
            Assert.Equal(missed, scene.Do(battle => battle.Attack(struck), draws).Count(one => one is StrikeMissed));
        }
        var (table, hero, foe) = Ready(ClassScenes.Bow);
        Assert.Equal([0, 1000], new[] { 0.19, 0.2 }.Select(draw => Damage(table.Do(battle => battle.Cast("bolt", hero), draw), hero)));
        // Two of the bearer's own turns, and it is over.
        table.UntilNextTurnOf(hero);
        table.UntilNextTurnOf(hero);
        table.UntilNextTurnOf(foe);
        Assert.Empty(table.Do(battle => battle.Attack(hero), 0, 0.999).OfType<StrikeMissed>());
        (table, hero, _) = Ready(ClassScenes.Sword);
        Assert.Empty(table.Do(battle => battle.Attack(hero), 0, 0.999).OfType<StrikeMissed>());
    }

    /// <summary>One chance for several kinds, spells among them, is spells' too; without a kind it is every weapon's. What never misses isn't asked.</summary>
    [Fact]
    public void AChanceToMissIsForTheKindsItNames()
    {
        (bool Shot, bool Blow, bool Spell) Of(params string[] kinds)
        {
            bool Missed(string weapon, bool spell)
            {
                var (hero, foe) = (Hero(worn: Holding(weapon)), Foe());
                var table = Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target)), hero, foe);
                Bear(foe, For(9, new BattleEffect.Held(new IncomingAttackMissChance { Amount = 100, AttackKinds = kinds })));
                var look = table.Battle.OutlookOf(hero, foe)[0].HitPercent;
                if (spell)
                    return table.Cast(foe, 0.99).Any(one => one is SpellMissed);
                // Whether the second draw is another chance to miss or that of a critical hit.
                var missed = table.Do(battle => battle.Attack(foe), look == 0 ? [0, 0.99] : [0, 0.999]).Any(one => one is StrikeMissed);
                Assert.Equal(missed, look == 0);
                return missed;
            }
            return (Missed(ClassScenes.Bow, false), Missed(ClassScenes.Sword, false), Missed(ClassScenes.Sword, true));
        }
        Assert.Equal((true, true, false), Of());
        Assert.Equal((false, true, false), Of("melee"));
        Assert.Equal((true, false, true), Of("ranged", "spell"));
        var (sure, target) = (Hero(worn: Holding(ClassScenes.Bow)), Foe());
        var table = Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target)), sure, target);
        Bear(target, For(9, new BattleEffect.Held(new IncomingAttackMissChance { Amount = 100 })), For(9, new BattleEffect.Held(new IncomingWeaponHitAlways())));
        Assert.Equal((100, 0), (table.Battle.OutlookOf(sure, target)[0].HitPercent, table.Do(battle => battle.Attack(target), 0.999).Count(one => one is StrikeMissed)));
    }

    // ---------- Damage of an element ----------

    static BattleEffect.Held Ward(double amount, IReadOnlyList<string>? kinds = null, params string[] elements) => new(new IncomingElementDamagePercent { Amount = amount, Elements = elements, AttackKinds = kinds ?? [] });

    /// <summary>Elemental Screen: "20% less damage from" the eleven elements' spells, Basic isn't one; Grounding: "30% less Lightning damage" of every kind.</summary>
    [Fact]
    public void ASpellOfAnElementDoesLess()
    {
        double Of(string spell, string element, bool self = true)
        {
            var (hero, foe) = (Hero(), Foe());
            var table = Begun(RulesWith(new Dictionary<string, Spell> { [Id] = Known(spell), ["bolt"] = Casts(Spell.Enemy, Strikes(SpellPart.Target)) with { Element = element } }, unfinished: true), hero, foe);
            table.Cast(Known(spell).Target == Spell.Nobody ? null : self ? hero : foe);
            table.UntilNextTurnOf(foe);
            return Damage(table.Do(battle => battle.Cast("bolt", hero), Hits), hero);
        }
        foreach (var element in ItemNames.SpellElements)
            Assert.Equal((element, element == "basic" ? 1000 : 800), (element, Of("elemental-screen-basic-support", element)));
        Assert.Equal((700, 1000), (Of("grounding-lightning-support", "lightning"), Of("grounding-lightning-support", "wind")));
        Assert.Equal((600, 1000), (Of("phoenix-mantle-fire-support", "fire"), Of("phoenix-mantle-fire-support", "ice")));
    }

    /// <summary>It is one sum with what else makes a hit smaller; no resistance, so what passes by resistance meets it. Of a two-element weapon each element has its share.</summary>
    [Fact]
    public void AWardAgainstAnElementAddsToTheOtherShares()
    {
        double Of(Hit hit, FighterTraits? traits, params BattleEffect[] effects)
        {
            var (hero, foe) = (Hero(), Foe(traits));
            var table = new Table(hero, foe);
            Bare(foe);
            Bear(foe, [.. effects.Select((effect, n) => For(9, effect, $"test {n}"))]);
            return Damage(table.Strike(hit with { By = hero }, foe), foe);
        }
        var fire = HitOf(Hero(), "fire");
        BattleEffect less = new BattleEffect.Held(new IncomingAttackDamagePercent { Amount = -10 });
        Assert.Equal((700, 600, 500), (Of(fire, null, Ward(-30, null, "fire")), Of(fire, null, Ward(-30, null, "fire"), less), Of(fire, null, Ward(-30, null, "fire"), Ward(-20, null, "fire", "ice"))));
        Assert.Equal((1200, 0), (Of(fire, null, Ward(20, null, "fire")), Of(fire, null, Ward(-100, null, "fire"))));
        Assert.Equal((350, 700), (Of(fire, Resisting("fire", 50), Ward(-30, null, "fire")), Of(fire with { Penetration = 1000 }, Resisting("fire", 50), Ward(-30, null, "fire"))));
        // A share that has the caster's bonuses in it already meets it all the same; and only the attacks it names.
        Assert.Equal((700, 1000, 700), (Of(fire with { Settled = true }, null, Ward(-30, null, "fire")), Of(fire, null, Ward(-30, ["melee"], "fire")), Of(fire, null, Ward(-30, ["melee", "spell"], "fire"))));
        // A quarter of a runed weapon's blow is Fire.
        var blow = fire with { Elements = ["dark", "fire"], SecondShare = 25 };
        Assert.Equal((900, 600, 1000), (Of(blow, null, Ward(-40, null, "fire")), Of(blow, null, Ward(-40, null, "fire", "dark")), Of(blow, null, Ward(-40, ["melee"], "fire"))));
        // Of a hit of two that tells no share, the one that is lowered least.
        Assert.Equal((1000, 900), (Of(fire with { Elements = ["ice", "fire"] }, null, Ward(-40, null, "fire")), Of(fire with { Elements = ["ice", "fire"] }, null, Ward(-40, null, "fire"), Ward(-10, null, "ice"))));
    }

    /// <summary>"Fire damage" without "from spells" is a burn's too, "Death" a Withering's, "Nature" a poison's; a loss of no element, and a ward against spells, leave them as they are.</summary>
    [Fact]
    public void DamageThatIsNoHitsIsLessTooWhereNoKindIsNamed()
    {
        double Of(BattleEffect? ward, params TimedEffect[] suffers)
        {
            var (hero, foe) = (Hero(), Foe());
            var table = new Table(hero, foe);
            Bear(foe, suffers);
            if (ward is not null)
                Bear(foe, For(9, ward, "ward"));
            return Damage(table.UntilNextTurnOf(foe), foe);
        }
        var burning = Bearing("burning", 101);
        Assert.Equal((101, 60, 101, 101, 0), (Of(null, burning), Of(Ward(-40, null, "fire"), burning), Of(Ward(-40, null, "ice"), burning), Of(Ward(-40, ["spell"], "fire"), burning), Of(Ward(-100, null, "fire"), burning)));
        // Whatever gets through at all is 1 at the least.
        Assert.Equal((1, 1), (Of(Ward(-99, null, "fire"), Bearing("burning", 20)), Of(null, Bearing("burning", 1))));
        var poison = For(9, new BattleEffect.Poison(50), "poison");
        Assert.Equal((50, 35), (Of(null, poison), Of(Ward(-30, null, "nature"), poison)));
        var burn = For(9, new BattleEffect.Burn(10, "fire"), "burn");
        var whole = Of(null, burn);
        Assert.Equal(Math.Floor(whole * 0.6), Of(Ward(-40, null, "fire"), burn));
        Assert.Equal(whole, Of(Ward(-40, null, "fire"), For(9, new BattleEffect.Burn(10, null), "burn")));
    }

    /// <summary>
    /// Taunting Stone, Tomb Ward: "takes 15% less damage" with no more said is of all damage, a burn's, a bleeding's and a poison's at a turn's start too (GM7-77), whether a spell, a class or a piece of gear says it; what
    /// is for some blows, or for so many of them, is for those.
    /// </summary>
    [Fact]
    public void LessDamageWithoutALimitIsOfAllDamage()
    {
        double Of(BattleEffect? less, TimedEffect suffers)
        {
            var (hero, foe) = (Hero(), Foe());
            var table = new Table(hero, foe);
            Bear(foe, suffers);
            if (less is not null)
                Bear(foe, For(9, less, "less"));
            return Damage(table.UntilNextTurnOf(foe), foe);
        }
        static BattleEffect.Held Less(double amount, params string[] kinds) => new(new IncomingAttackDamagePercent { Amount = amount, AttackKinds = kinds });
        foreach (var suffers in new[] { Bearing("burning", 101), For(9, new BattleEffect.Poison(50), "poison"), For(9, new BattleEffect.Burn(10, null), "burn") })
        {
            var whole = Of(null, suffers);
            foreach (var less in new BattleEffect[] { new BattleEffect.DamageTakenPercent(-15), Less(-15) })
                Assert.Equal(Math.Floor(whole * 0.85), Of(less, suffers));
            Assert.Equal((Math.Floor(whole * 1.2), whole, whole),
                (Of(Less(20), suffers), Of(Less(-15, "melee"), suffers), Of(new BattleEffect.Held(new IncomingAttackDamagePercent { Amount = -15, Hits = 2 }, 2), suffers)));
        }
        // HP given as a price are no damage.
        var price = For(9, new BattleEffect.Held(new TurnStartMaxHpLossPercent { Amount = 10, LeavesLastHp = true }), "price");
        Assert.Equal(Of(null, price), Of(new BattleEffect.DamageTakenPercent(-15), price));
    }

    /// <summary>What is left of a status that a reaction or a spell uses up is damage of its element too.</summary>
    [Fact]
    public void TheRestOfAStatusIsLessToo()
    {
        double Of(Spell spell, params BattleEffect[] wards)
        {
            var (hero, foe) = (Hero(), Foe());
            var table = Begun(spell, hero, foe);
            Bear(foe, Bearing("burning", 100, ends: 3));
            Bear(foe, [.. wards.Select(ward => For(9, ward, "ward"))]);
            return Losses(table.Cast(foe, Hits), "foe").Where(lost => lost.Element == "fire").Sum(lost => lost.Amount);
        }
        var spends = Casts(Spell.Enemy, new SpellPart.SpendStatus { To = SpellPart.Target, Status = "burning" });
        var rest = Of(spends);
        Assert.True(rest >= 100);
        Assert.Equal((Math.Floor(rest * 0.6), rest), (Of(spends, Ward(-40, null, "fire")), Of(spends, Ward(-40, ["spell"], "fire"))));
        // Water on one that burns: Steam deals what still burnt (GM5-157).
        var water = Casts(Spell.Enemy, Strikes(SpellPart.Target)) with { Element = "water" };
        rest = Of(water);
        Assert.True(rest >= 100);
        Assert.Equal((Math.Floor(rest * 0.6), rest), (Of(water, Ward(-40, null, "fire")), Of(water, Ward(-40, null, "water"))));
    }

    /// <summary>What comes back or spreads without Armor and resistances is lowered by the ward of whoever it reaches, by the element it comes in: a trap, thorns, an Arrowtip Rain, a spell turned back.</summary>
    [Fact]
    public void AShareThatIsHandedOnMeetsAWard()
    {
        (double Amount, string Element) Of(string weapon, ActorEquipment? theirs, BattleEffect? bears, string cause, string? element, bool other = false)
        {
            var (hero, foe, third) = (Hero(worn: Holding(weapon) with { Artifact1 = weapon == ClassScenes.Bow ? "artifact-arrowtip-rain-artifact" : "" }), Foe(worn: theirs), Foe(id: "third"));
            var table = new Table(hero, foe, third);
            Bare(hero, foe, third);
            if (bears is not null)
                Bear(foe, For(9, bears, "bears"));
            if (element is not null)
                Bear(other ? third : hero, For(9, Ward(-40, null, element)));
            var happened = bears is BattleEffect.Held ? table.Strike(HitOf(hero, "fire"), foe) : table.Do(battle => battle.Attack(foe), 0, 0.999);
            var handed = Losses(happened, other ? "third" : "hero").Single(lost => lost.Cause.Name == cause);
            return (handed.Amount, handed.Element!);
        }
        void Lessened(string element, Func<string?, (double Amount, string Element)> of)
        {
            var whole = of(null);
            Assert.Equal((element, true), (whole.Element, whole.Amount >= 5));
            Assert.InRange(of(element).Amount, Math.Floor(whole.Amount * 0.6), Math.Floor((whole.Amount + 1) * 0.6));
            Assert.Equal(whole, of("ice"));
        }
        Lessened("physical", element => Of(ClassScenes.Sword, null, new BattleEffect.Trap(TrapKind.Spring, 20, 1000), "Test", element));
        Lessened("physical", element => Of(ClassScenes.Greatsword, new() { Artifact1 = "artifact-thornknot-brooch-artifact" }, null, "Thornknot Brooch", element));
        // Elven strings lend a bow's arrows their Basic.
        Lessened("basic", element => Of(ClassScenes.Bow, null, null, "Arrowtip Rain", element, other: true));
        Lessened("fire", element => Of(ClassScenes.Sword, null, new BattleEffect.Held(new ReflectSpellDamagePercent { Amount = 50 }), "Test", element));
    }

    // ---------- Damage of one, to one ----------

    static readonly Spell Bolt = Cheap(Spell.Enemy, Strikes(SpellPart.Target));

    /// <summary>Contempt: "for 2 turns it deals 15% less damage to you", to nobody else; two casters' stand side by side.</summary>
    [Fact]
    public void AnEnemyDoesTheCasterLess()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var contempt = Casts(Spell.Enemy, Lasts(SpellPart.Target, new DamageDealtPercent { Amount = -15, AgainstCaster = true })) with { Name = "Contempt" };
        var table = Begun(RulesWith(new Dictionary<string, Spell> { [Id] = contempt, ["bolt"] = Bolt }), hero, friend, foe);
        table.Cast(foe, Hits);
        double On(Fighter fighter) => Damage(table.Strike(HitOf(foe, "none"), fighter), fighter);
        Assert.Equal((850, 1000), (On(hero), On(friend)));
        table.UntilNextTurnOf(friend);
        table.Cast(foe, Hits);
        Assert.Equal((850, 850, 2), (On(hero), On(friend), foe.Effects.Count));
        for (var turn = 0; turn < 2; turn++)
        {
            table.UntilNextTurnOf(foe);
            HasMana(foe, 100);
            Assert.Equal(850, Damage(table.Do(battle => battle.Cast("bolt", hero), Hits), hero));
        }
        table.UntilNextTurnOf(foe);
        Assert.Equal((1000, 0), (On(hero), foe.Effects.Count));
        Assert.True(new BattleEffect.Held(contempt.Parts.OfType<SpellPart.Lasting>().Single().Effect).Harmful);
    }

    static TimedEffect Contempt(int? hits = null) => For(9, new BattleEffect.Held(new DamageDealtPercent { Amount = -50, Hits = hits ?? 0, AgainstCaster = true }, hits), "contempt") with { By = "hero" };

    // Half as much, but for what was rounded down on the way.
    static void IsHalf(double whole, double half) => Assert.True(whole >= 8 && half >= Math.Floor(whole / 2) - 1 && half <= Math.Floor((whole + 1) / 2), $"{half} of {whole}");

    /// <summary>
    /// Whatever it does to the caster is less, also what reaches them as a share of a blow, a shot, a spell or a reaction at somebody else, which does that one as much as ever. Of a blow at the caster
    /// what spreads to others is a share of what it did (GM5-9), and so is what strikes the caster themselves once more: it isn't lessened twice.
    /// </summary>
    [Fact]
    public void WhatReachesTheCasterAsAShareIsLessToo()
    {
        const string Kugelblitz = "weapon-masterwork-kugelblitz-40-ctmyt-abrei-hmsth-s1", Rain = "artifact-arrowtip-rain-artifact";
        Dictionary<string, Spell> spells = new()
        {
            ["shares"] = Casts(Spell.Enemy, Strikes(SpellPart.Target), new SpellPart.Damage { To = SpellPart.OtherEnemies, DamagePercent = 50 }),
            ["again"] = Casts(Spell.Enemy, Strikes(SpellPart.Target), new SpellPart.Damage { To = SpellPart.Target, DamagePercent = 50 }),
            ["spark"] = Bolt with { Element = "lightning" },
        };
        (double Hero, double Friend) Of(TimedEffect? contempt, string at, ActorEquipment? worn, string? spell)
        {
            var (hero, friend, foe) = (Hero(), Friend(), Foe(worn: worn));
            var table = Begun(RulesWith(spells), hero, friend, foe);
            Bare(hero, friend);
            table.UntilNextTurnOf(foe);
            Bear(foe, contempt is null ? [] : [contempt]);
            if (spell == "spark")
            {
                Bear(hero, Bearing("soaked"));
                Bear(friend, Bearing("soaked"));
            }
            var struck = table.Battle.Find(at)!;
            var happened = spell is null ? table.Do(battle => battle.Attack(struck), 0, 0.999) : table.Do(battle => battle.Cast(spell, struck), spell == "shares" ? [Hits, Hits] : [Hits]);
            return (Damage(happened, hero), Damage(happened, friend));
        }
        foreach (var contempt in new[] { Contempt(), Contempt(hits: 1) })
            foreach (var (worn, spell) in new (ActorEquipment?, string?)[] { (Holding(Kugelblitz), null), (Holding(ClassScenes.Bow) with { Artifact1 = Rain }, null), (null, "shares"), (null, "spark") })
            {
                var (whole, less) = (Of(null, "friend", worn, spell), Of(contempt, "friend", worn, spell));
                Assert.Equal(whole.Friend, less.Friend);
                IsHalf(whole.Hero, less.Hero);
                (whole, less) = (Of(null, "hero", worn, spell), Of(contempt, "hero", worn, spell));
                IsHalf(whole.Hero, less.Hero);
                IsHalf(whole.Friend, less.Friend);
            }
        Assert.Equal((1500, 750), (Of(null, "hero", null, "again").Hero, Of(Contempt(), "hero", null, "again").Hero));
        // What lessens all it does is in the shares already too.
        var weak = For(9, new BattleEffect.Held(new DamageDealtPercent { Amount = -50 }), "weak");
        Assert.Equal(((250, 500), (500, 250)), (Of(weak, "friend", null, "shares"), Of(weak, "hero", null, "shares")));
        IsHalf(Of(null, "friend", Holding(ClassScenes.Bow) with { Artifact1 = Rain }, null).Hero, Of(weak, "friend", Holding(ClassScenes.Bow) with { Artifact1 = Rain }, null).Hero);

        // An Echo Knight's strikes the same one again.
        double Echoed(TimedEffect? contempt)
        {
            var (hero, foe) = (ClassScenes.Hero(), ClassScenes.Foe(ClassScenes.Kit(new EchoWeaponHit { Amount = 100, EveryHit = true }), worn: Holding(ClassScenes.Sword)));
            var table = ClassScenes.Begun(hero, foe);
            table.UntilTurnOf(foe);
            foe.Effects = contempt is null ? [] : [contempt];
            var lost = Losses(table.Do(battle => battle.Attack(hero), ClassScenes.Lands), "hero");
            Assert.Equal((2, lost[0].Amount), (lost.Count, lost[1].Amount));
            return lost[0].Amount;
        }
        IsHalf(Echoed(null), Echoed(Contempt()));
    }

    /// <summary>Its thorns, its trap and what it throws back do the caster less as well, and everybody else as much as ever. What changes all the damage it deals doesn't change them, a skill's as a spell's.</summary>
    [Fact]
    public void WhatComesBackToTheCasterIsLessToo()
    {
        double Of(TimedEffect? lessened, string by, string cause, ActorEquipment worn, BattleEffect? bears)
        {
            var (hero, friend, foe) = (Hero(worn: Holding(ClassScenes.Greatsword)), Friend(worn: Holding(ClassScenes.Greatsword)), Foe(worn: worn));
            var table = new Table(hero, friend, foe);
            Bare(hero, friend, foe);
            var striker = table.Battle.Find(by)!;
            if (table.Battle.Current != striker)
                table.UntilNextTurnOf(striker);
            Bear(foe, [.. lessened is null ? Array.Empty<TimedEffect>() : [lessened], .. bears is null ? [] : new[] { For(9, bears, "bears") }]);
            // The foe's artifacts have more for one who is nearly down.
            if (worn.Artifact2 is not null)
                Hurt(striker, Math.Floor(striker.MaxHp!.Value / 10));
            var happened = bears is BattleEffect.Held ? table.Strike(HitOf(striker, "fire"), foe) : table.Do(battle => battle.Attack(foe), 0, 0.999);
            return Losses(happened, by).Single(lost => lost.Cause.Name == cause).Amount;
        }
        foreach (var (cause, worn, bears) in new (string, ActorEquipment, BattleEffect?)[]
        {
            ("Thornknot Brooch", new() { Artifact1 = "artifact-thornknot-brooch-artifact" }, null), ("Test", new(), new BattleEffect.Trap(TrapKind.Spring, 20, 1000)),
            ("Test", new(), new BattleEffect.Held(new ReflectSpellDamagePercent { Amount = 50 })),
        })
        {
            var whole = Of(null, "hero", cause, worn, bears);
            IsHalf(whole, Of(Contempt(), "hero", cause, worn, bears));
            Assert.Equal((whole, whole), (Of(Contempt(), "friend", cause, worn, bears), Of(For(9, new BattleEffect.Held(new DamageDealtPercent { Amount = -50 }), "weak") with { By = "hero" }, "hero", cause, worn, bears)));
            // What its artifacts add to all it does is in none of them yet.
            Assert.True(Of(null, "hero", cause, worn with { Artifact2 = "artifact-executioners-mark-artifact" }, bears) > whole, cause);
        }
    }

    /// <summary>
    /// Reprimand: "its next attack or spell against the party deals 30% less damage": whole, however many it strikes, and only that one; a miss was one too. What lasts longer is
    /// over after its turns, and what isn't an attack or a spell of its own, a burn it left or its thorns, isn't lessened and uses nothing up.
    /// </summary>
    [Fact]
    public void TheNextAttackOrSpellDoesLess()
    {
        var reprimand = Cheap(Spell.Enemy, Lasts(SpellPart.Target, new DamageDealtPercent { Amount = -30, Hits = 1 }));
        Dictionary<string, Spell> spells = new()
        {
            [Id] = reprimand, ["bolt"] = Bolt, ["all"] = Cheap(Spell.Nobody, Strikes(SpellPart.AllEnemies)), ["twice"] = Cheap(Spell.Enemy, Strikes(SpellPart.Target, 50, 2)), ["slow"] = Cheap(Spell.Nobody, Slows(SpellPart.Self)),
            ["shares"] = Cheap(Spell.Enemy, Strikes(SpellPart.Target), new SpellPart.Damage { To = SpellPart.OtherEnemies, DamagePercent = 50 }),
        };
        (Table Table, Fighter Hero, Fighter Friend, Fighter Foe) Ready(ActorEquipment? worn = null)
        {
            var (hero, friend, foe) = (Hero(), Friend(), Foe(worn: worn));
            var table = Begun(RulesWith(spells), hero, friend, foe);
            table.Cast(foe, Hits);
            Bare(hero, friend);
            table.UntilNextTurnOf(foe);
            HasMana(foe, 1000);
            return (table, hero, friend, foe);
        }
        var (table, hero, friend, foe) = Ready();
        // What is said beforehand is what it will do; a spell that strikes nobody isn't the one.
        Assert.Equal(700, table.Battle.OutlookOf(HitOf(foe, "none"), hero, new SpellTouch()).Damage);
        table.Do(battle => battle.Cast("slow"));
        var happened = table.Do(battle => battle.Cast("all"), Hits, Hits);
        Assert.Equal((700, 700), (Damage(happened, hero), Damage(happened, friend)));
        Assert.Equal((1000, ""), (table.Battle.OutlookOf(HitOf(foe, "none"), hero, new SpellTouch()).Damage, string.Join(" ", foe.Effects.Where(timed => timed.Effect is BattleEffect.Held).Select(timed => timed.Name))));
        table.UntilNextTurnOf(foe);
        HasMana(foe, 1000);
        Assert.Equal(1000, Damage(table.Do(battle => battle.Cast("all"), Hits, Hits), hero));
        // Both strikes of one spell are its next; what spreads from a hit was lessened with it.
        (table, hero, friend, foe) = Ready();
        Assert.Equal(700, Damage(table.Do(battle => battle.Cast("twice", hero), Hits), hero));
        (table, hero, friend, foe) = Ready();
        happened = table.Do(battle => battle.Cast("shares", hero), Hits, Hits);
        Assert.Equal((700, 350), (Damage(happened, hero), Damage(happened, friend)));
        // An attack, and one that misses.
        (table, hero, friend, foe) = Ready(Holding(ClassScenes.Sword));
        var look = table.Battle.OutlookOf(foe, hero)[0].Damage;
        var struck = Damage(table.Do(battle => battle.Attack(hero), 0, 0.999), hero);
        var after = Damage(table.Do(battle => battle.Attack(hero), 0, 0.999), hero);
        Assert.Equal((look, true), (struck, struck < after * 0.72 && struck > after * 0.68));
        (table, hero, friend, foe) = Ready(Holding(ClassScenes.Sword));
        Assert.Single(table.Do(battle => battle.Attack(hero), 0.9999).OfType<StrikeMissed>());
        Assert.Equal(after, Damage(table.Do(battle => battle.Attack(hero), 0, 0.999), hero));
        // A spell that misses everybody was the next one all the same.
        (table, hero, friend, foe) = Ready();
        Bear(hero, For(9, new BattleEffect.SpellsMissPercent(50)));
        table.Do(battle => battle.Cast("bolt", hero), 0.49);
        Assert.Equal(1000, Damage(table.Do(battle => battle.Cast("bolt", hero), Hits), hero));
        // Its thorns in somebody else's turn.
        (table, hero, friend, foe) = Ready();
        Bear(foe, For(9, new BattleEffect.MeleeRetaliation(50, "fire")));
        table.UntilNextTurnOf(friend);
        var dealt = Damage(happened = table.Do(battle => battle.Attack(foe), 0, 0.999), foe);
        Assert.Equal((Math.Floor(dealt / 2 + 0.5), true), (Damage(happened, friend), foe.Effects.Any(timed => timed.Effect is BattleEffect.Held)));
    }

    /// <summary>A number of attacks and spells counts down, those of a kind alone where it names some; it is over with its turns whatever is left.</summary>
    [Fact]
    public void SeveralBlowsAreCountedDown()
    {
        var spell = Cheap(Spell.Enemy, Lasts(SpellPart.Target, new DamageDealtPercent { Amount = -30, Hits = 2, AttackKinds = ["spell"] }, 2));
        var (hero, foe) = (Hero(), Foe(worn: Holding(ClassScenes.Sword)));
        var table = Begun(RulesWith(new Dictionary<string, Spell> { [Id] = spell, ["bolt"] = Bolt }), hero, foe);
        Bare(hero);
        var plain = table.Battle.OutlookOf(foe, hero)[0].Damage;
        table.Cast(foe, Hits);
        table.UntilNextTurnOf(foe);
        int? Left() => foe.Effects.Select(timed => timed.Effect).OfType<BattleEffect.Held>().SingleOrDefault()?.Hits;
        Assert.Equal((plain, 2), (Damage(table.Do(battle => battle.Attack(hero), 0, 0.999), hero), Left()));
        Assert.Equal((700, 1), (Damage(table.Do(battle => battle.Cast("bolt", hero), Hits), hero), Left()));
        table.UntilNextTurnOf(foe);
        HasMana(foe, 1000);
        Assert.Equal((700, null), (Damage(table.Do(battle => battle.Cast("bolt", hero), Hits), hero), Left()));
        Assert.Equal(1000, Damage(table.Do(battle => battle.Cast("bolt", hero), Hits), hero));
        table.CastAgain(hero, foe, Hits);
        table.UntilNextTurnOf(foe);
        table.UntilNextTurnOf(foe);
        Assert.Equal(2, Left());
        table.UntilNextTurnOf(foe);
        Assert.Null(Left());
    }

    /// <summary>"Your next spell deals 40% more" put on oneself by a spell that strikes is for the one after it.</summary>
    [Fact]
    public void WhatASpellPutsOnItsCasterIsForTheNextOne()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(Casts(Spell.Enemy, Lasts(SpellPart.Self, new DamageDealtPercent { Amount = 40, Hits = 1 }), Strikes(SpellPart.Target)), hero, foe);
        Assert.Equal([1000, 1400, 1400], new[] { table.Cast(foe, Hits), table.CastAgain(hero, foe, Hits), table.CastAgain(hero, foe, Hits) }.Select(happened => Damage(happened, foe)));
        // What struck before it was there uses nothing up, nor does what strikes nobody after it.
        (hero, foe) = (Hero(), Foe());
        table = Begun(RulesWith(new Dictionary<string, Spell>
        {
            ["bolt"] = Bolt, ["focus"] = Cheap(Spell.Nobody, Lasts(SpellPart.Self, new DamageDealtPercent { Amount = 40, Hits = 1 })), ["slow"] = Cheap(Spell.Nobody, Slows(SpellPart.Self)),
        }), hero, foe);
        double Bolted() => Damage(table.Do(battle => battle.Cast("bolt", foe), Hits), foe);
        Assert.Equal(1000, Bolted());
        table.Do(battle => battle.Cast("focus"));
        table.Do(battle => battle.Cast("slow"));
        Assert.Equal((1400, 1000), (Bolted(), Bolted()));
    }

    static BattleEffect.Held NextLess(params string[] kinds) => new(new DamageDealtPercent { Amount = -30, Hits = 1, AttackKinds = kinds }, 1);

    /// <summary>What answers an attack is no attack of its own: a riposte isn't lessened and uses nothing up, neither its own side's nor the attacker's (whose sword misses, and whose next shot waits).</summary>
    [Fact]
    public void AnAnswerIsNotTheNextAttack()
    {
        double Of(bool lessened)
        {
            var (hero, foe) = (ClassScenes.Hero(), ClassScenes.Foe(ClassScenes.Kit(new Riposte { Amount = 60 }), worn: Holding(ClassScenes.Bow)));
            var table = ClassScenes.Begun(hero, foe);
            if (lessened)
                (hero.Effects, foe.Effects) = ([For(9, NextLess("ranged"))], [For(9, NextLess())]);
            var struck = Damage(table.Do(battle => battle.Attack(foe), ClassScenes.Misses), hero);
            Assert.Equal(lessened ? (1, 1) : (0, 0), (hero.Effects.Count, foe.Effects.Count));
            return struck;
        }
        Assert.Equal((Of(false), true), (Of(true), Of(false) > 0));
    }

    /// <summary>A skill that does damage without a weapon is the next one too.</summary>
    [Fact]
    public void ASkillsDamageIsTheNextOneToo()
    {
        var (hero, foe) = (ClassScenes.Hero(ClassScenes.Skills(ClassScenes.Does(ClassScenes.Target(new SkillDamage { Power = new() { Base = 100 }, Elements = ["fire"] })))), ClassScenes.Foe());
        var table = ClassScenes.Begun(hero, foe);
        hero.Effects = [For(9, NextLess())];
        var first = Damage(table.Use(foe), foe);
        Assert.Empty(hero.Effects);
        table.UntilTurnOf(hero);
        var second = Damage(table.Use(foe), foe);
        Assert.InRange(first / second, 0.69, 0.71);
    }

    // ---------- How it stands beside others ----------

    /// <summary>Two of one spell's effects that say different things stand side by side, and each takes its own place as it is cast again.</summary>
    [Fact]
    public void WhatSaysDifferentThingsStandsSideBySide()
    {
        IncomingElementDamagePercent fire = new() { Amount = -20, Elements = ["fire"] };
        IncomingAttackMissChance shots = new() { Amount = 20, AttackKinds = ["ranged"] };
        IncomingWeaponHitPercent blades = new() { Amount = -20, WeaponType = "melee" };
        DamageDealtPercent next = new() { Amount = 20, Hits = 1 };
        foreach (var (one, other) in new (Effect, Effect)[]
        {
            (fire, fire with { Elements = ["ice"] }), (fire, fire with { AttackKinds = ["spell"] }), (shots, shots with { AttackKinds = ["spell"] }), (blades, blades with { WeaponType = "ranged" }),
            (next, next with { AttackKinds = ["spell"] }), (next, next with { Hits = 0 }), (next, next with { AgainstCaster = true }),
        })
        {
            var hero = Hero();
            var table = Begun(Casts(Spell.Nobody, Lasts(SpellPart.Self, one, 9), Lasts(SpellPart.Self, other, 9)), hero, Foe());
            table.Cast();
            table.CastAgain(hero);
            Assert.Equal([one, other], hero.Effects.Select(timed => ((BattleEffect.Held)timed.Effect).Effect));
        }
    }

    /// <summary>What leaves more of what it leaves (a stronger reaction) leaves more of these too.</summary>
    [Fact]
    public void AStrongerReactionLeavesMoreOfThem()
    {
        var elements = new BattleElements(new Dictionary<string, BattleStatus> { ["gash"] = new() { Name = "Gash", Element = "blood" } }, new Dictionary<string, BattleReaction>
        {
            ["split"] = new()
            {
                Name = "Split", Element = "ice", Statuses = ["gash"], Turns = 3, Effects =
                [
                    new IncomingElementDamagePercent { Amount = 10, Elements = ["fire"] }, new IncomingAttackMissChance { Amount = -10, AttackKinds = ["ranged"] }, new IncomingWeaponHitPercent { Amount = 10, WeaponType = "melee" },
                    new DamageDealtPercent { Amount = -10, Hits = 1 }, new MaxHpPercent { Amount = -10 }, new TurnStartRestorePercent { Hp = 10, UnlessDamagedByElement = "fire" },
                ],
            },
        });
        var (hero, foe) = (Hero(), Foe());
        var table = new Table(new BattleRules(Rules.Items, Rules.Sheets) { Elements = elements }, hero, foe);
        table.Lay(hero, foe, "gash");
        table.Strike(HitOf(hero, "ice"), [foe], new() { ReactionStrength = 2 });
        Assert.Equal([20, -20, 20, -20, -20, 20], foe.Effects.Select(timed => timed.Effect).OfType<BattleEffect.Held>().Select(held => held.Effect is TurnStartRestorePercent heals ? heals.Hp : ItemChecks.Number(held.Effect, "amount")!.Value));
    }

    // ---------- The maximum HP ----------

    static Spell Grows(double percent, int turns = 2) => Cheap(Spell.Ally, Lasts(SpellPart.Ally, new MaxHpPercent { Amount = percent }, turns)) with { Name = "Verdant Renewal" };

    /// <summary>Verdant Renewal: "their maximum HP grows by 10% for 3 turns". HP don't grow with it; what is above the maximum as it falls back is lost, which nothing answers.</summary>
    [Fact]
    public void AMaximumGrowsForAWhile()
    {
        var (hero, friend) = (Hero(), Friend());
        var table = Begun(RulesWith(new Dictionary<string, Spell> { [Id] = Grows(10), ["heal"] = Cheap(Spell.Ally, Heals(SpellPart.Ally, 100_000)) }), hero, friend, Foe());
        var (fixedOne, raised) = (friend.MaxHp!.Value, Math.Floor(friend.MaxHp!.Value * 1.1));
        table.Cast(friend);
        Assert.Equal((raised, fixedOne, fixedOne), (friend.MaxHp!.Value, friend.Sheet.Hp, friend.FixedMaxHp!.Value));
        Assert.Equal(raised, table.Battle.ValuesOf(friend).MaxHp);
        table.Do(battle => battle.Cast("heal", friend));
        Assert.Equal(raised, friend.Sheet.Hp);
        table.UntilNextTurnOf(friend);
        table.UntilNextTurnOf(friend);
        friend.Barrier = 100;
        var sum = friend.DamageSum;
        var happened = table.UntilNextTurnOf(friend);
        Assert.Equal([new("friend", raised - fixedOne, 0, null, new(CauseKind.Effect, $"spell:{Id}", "Verdant Renewal"), null)], happened.OfType<HpLost>());
        Assert.Equal((fixedOne, fixedOne, 100.0, sum), (friend.MaxHp.Value, friend.Sheet.Hp, friend.Barrier, friend.DamageSum));
        // Whoever has no more than the maximum loses nothing.
        table.UntilNextTurnOf(hero);
        HasMana(hero, 100);
        table.Cast(friend);
        foreach (var _ in Enumerable.Range(0, 3))
            happened = table.UntilNextTurnOf(friend);
        Assert.Equal((fixedOne, 0), (friend.MaxHp.Value, happened.Count(one => one is HpLost)));
    }

    /// <summary>What lowers it takes what is above it at once; several add up, and nobody's falls below 1.</summary>
    [Fact]
    public void AMaximumCanFallForAWhile()
    {
        var (hero, friend) = (Hero(), Friend());
        var table = Begun(RulesWith(new Dictionary<string, Spell> { [Id] = Grows(-25), ["more"] = Grows(10), ["gone"] = Grows(-100) }), hero, friend, Foe());
        var most = friend.FixedMaxHp!.Value;
        var happened = table.Cast(friend);
        Assert.Equal((Math.Floor(most * 0.75), Math.Floor(most * 0.75)), (friend.MaxHp!.Value, friend.Sheet.Hp));
        Assert.Equal((most - Math.Floor(most * 0.75), "EffectBegan HpLost"), (happened.OfType<HpLost>().Single().Amount, string.Join(" ", Told(happened).Split(' ')[2..])));
        table.Do(battle => battle.Cast("more", friend));
        Assert.Equal(Math.Floor(most * 0.85), friend.MaxHp);
        HasMana(hero, 100);
        table.UntilNextTurnOf(hero);
        table.Do(battle => battle.Cast("gone", friend));
        Assert.Equal((1, 1, true), (friend.MaxHp.Value, friend.Sheet.Hp, friend.Alive));
        Assert.True(new BattleEffect.Held(new MaxHpPercent { Amount = -1 }).Harmful && !new BattleEffect.Held(new MaxHpPercent { Amount = 1 }).Harmful);
    }

    /// <summary>What a spell raised goes as the battle ends, whoever stands: nobody keeps HP above the maximum.</summary>
    [Fact]
    public void ARaisedMaximumEndsWithTheBattle()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Begun(RulesWith(new Dictionary<string, Spell> { [Id] = Grows(10), ["heal"] = Cheap(Spell.Ally, Heals(SpellPart.Ally, 100_000)), ["bolt"] = Bolt }), hero, friend, foe);
        table.Cast(friend);
        table.Do(battle => battle.Cast("heal", friend));
        Assert.True(friend.Sheet.Hp > friend.FixedMaxHp);
        Hurt(foe, 1);
        table.Do(battle => battle.Cast("bolt", foe), Hits, NoArtifact);
        Assert.Equal((BattleOutcome.Victory, 0), (table.Battle.Outcome!.Value, friend.Effects.Count));
        Assert.Equal(friend.FixedMaxHp, friend.Sheet.Hp);
        // A hero whose maximum is lower in the battle than its own (an envious Lamia's) has the battle's, as if the spell had ended a moment before.
        (hero, foe) = (Hero(), Foe());
        table = Begun(RulesWith(new Dictionary<string, Spell> { [Id] = Grows(10), ["heal"] = Cheap(Spell.Ally, Heals(SpellPart.Ally, 100_000)), ["bolt"] = Bolt }), hero, foe);
        hero.MaxHp = 30_000;
        table.Cast(hero);
        table.Do(battle => battle.Cast("heal", hero));
        Assert.Equal(33_000, hero.Sheet.Hp);
        Hurt(foe, 1);
        table.Do(battle => battle.Cast("bolt", foe), Hits, NoArtifact);
        Assert.Equal(30_000, hero.Sheet.Hp);
        // An enemy's too, from which the hero flees.
        (hero, foe) = (Hero(), Foe());
        table = Begun(Bolt, hero, foe);
        Bear(foe, For(9, new BattleEffect.Held(new MaxHpPercent { Amount = 10 })));
        Hurt(foe, foe.MaxHp!.Value);
        Assert.True(foe.Sheet.Hp > foe.FixedMaxHp);
        table.Do(battle => battle.Run(), 0);
        Assert.Equal((BattleOutcome.Escaped, foe.FixedMaxHp!.Value), (table.Battle.Outcome!.Value, foe.Sheet.Hp));
    }

    /// <summary>A battle that is saved with a raised maximum is opened with it, and falls back to the same one.</summary>
    [Fact]
    public void ARaisedMaximumIsSavedWithTheBattle()
    {
        var (hero, friend) = (Hero(), Friend());
        var table = Begun(RulesWith(new Dictionary<string, Spell> { [Id] = Grows(10), ["heal"] = Cheap(Spell.Ally, Heals(SpellPart.Ally, 100_000)) }), hero, friend, Foe());
        table.Cast(friend);
        table.Do(battle => battle.Cast("heal", friend));
        var state = table.Battle.ToState();
        Assert.Equal(friend.FixedMaxHp, state.Fighters[1].MaxHp);
        foreach (var form in new[] { state, state with { Fighters = [.. state.Fighters.Select(one => one with { MaxHp = null })] } })
        {
            var opened = new Battle(table.Battle.Rules, RecordSerializer.FromBinary<BattleState>(RecordSerializer.ToBinary(form)).Corrected(table.Battle.Rules), null);
            Assert.Null(BattleWhole.Difference(BattleWhole.Of(table.Battle), BattleWhole.Of(opened)));
            Assert.Equal((friend.MaxHp, friend.Sheet.Hp), (opened.Find("friend")!.MaxHp, opened.Find("friend")!.Sheet.Hp));
        }
    }

    // ---------- Who can be chosen ----------

    /// <summary>Shadow Step: "until your next turn, no single-target attack or spell can reach you": nobody can choose them. What strikes everybody, and what is aimed at nobody, does (GM7-94).</summary>
    [Fact]
    public void WhoeverIsOutOfReachCantBeChosen()
    {
        var step = Cheap(Spell.Nobody, Lasts(SpellPart.Self, new Untargetable(), 1)) with { Name = "Shadow Step" };
        Dictionary<string, Spell> spells = new()
        {
            [Id] = step, ["bolt"] = Bolt, ["all"] = Cheap(Spell.Nobody, Strikes(SpellPart.AllEnemies)), ["random"] = Cheap(Spell.Nobody, Strikes(SpellPart.RandomEnemy)),
            ["help"] = Cheap(Spell.Ally, Heals(SpellPart.Ally)), ["another"] = Cheap(Spell.Enemy, Strikes(SpellPart.Target), Strikes(SpellPart.AnotherEnemy)), ["others"] = Cheap(Spell.Enemy, Strikes(SpellPart.Target), Strikes(SpellPart.OtherEnemies)),
        };
        var (hero, friend, foe) = (Hero(), Friend(), Foe(worn: Holding(ClassScenes.Sword)));
        var table = Begun(RulesWith(spells), hero, friend, foe);
        table.Cast();
        // Its own side finds it.
        table.UntilNextTurnOf(friend);
        Assert.Null(table.Battle.WhyNotCast("help", hero));
        table.UntilNextTurnOf(foe);
        HasMana(foe, 1000);
        var battle = table.Battle;
        Assert.Equal((Refusal.NoTarget, Refusal.NoTarget, null, null), (battle.WhyNotAttack(hero), battle.WhyNotCast("bolt", hero), battle.WhyNotAttack(friend), battle.WhyNotCast("bolt", friend)));
        Assert.Equal(["friend"], battle.OpponentsOf(foe).Select(one => one.Id));
        Assert.Equal(["hero", "friend"], battle.WithinReachOf(foe).Select(one => one.Id));
        var happened = table.Do(on => on.Cast("all"), Hits, Hits);
        Assert.Equal((1000, 1000), (Damage(happened, hero), Damage(happened, friend)));
        // A bolt that strikes one of them, whichever, can take them too, and so can a second bolt at another than the first.
        happened = table.Do(on => on.Cast("random"), 0.0, Hits);
        Assert.Equal((1000, 0), (Damage(happened, hero), Damage(happened, friend)));
        table.UntilNextTurnOf(hero);
        // Its next turn has begun.
        Assert.Empty(hero.Effects);
        table.Cast();
        table.UntilNextTurnOf(foe);
        HasMana(foe, 1000);
        happened = table.Do(on => on.Cast("another", friend), Hits, 0.0, Hits);
        Assert.Equal((1000, 1000), (Damage(happened, hero), Damage(happened, friend)));
        happened = table.Do(on => on.Cast("others", friend), Hits, Hits);
        Assert.Equal((1000, 1000), (Damage(happened, hero), Damage(happened, friend)));
    }

    /// <summary>A Starfall Orb's star falls on "a random enemy", one in a Shadow Step too: nobody aims it (GM7-94). It passes by what never has a turn, and where there is nothing else no draw is made.</summary>
    [Fact]
    public void AFallingStarTakesWhoeverIsOutOfReachToo()
    {
        string Of(double draw, bool away, bool alone = false)
        {
            // What never has a turn stands first.
            var (thing, hero, friend, foe) = (Friend(new() { Inert = true }, id: "thing"), Hero(), Friend(), Foe(worn: new() { Artifact1 = "artifact-starfall-orb-artifact" }));
            var table = new Table(thing, hero, friend, foe);
            table.UntilNextTurnOf(friend);
            if (away)
                Bear(hero, For(9, new BattleEffect.Held(new Untargetable())));
            if (alone)
                Hurt(hero, 0);
            return string.Join(" ", table.Do(battle => battle.EndTurn(), draw).OfType<HpLost>().Select(lost => lost.Fighter));
        }
        Assert.Equal(("hero", "hero", "friend", "friend"), (Of(0, away: false), Of(0, away: true), Of(0.5, away: true), Of(0, away: false, alone: true)));
    }

    /// <summary>With nobody else to choose nothing single can be done to that side; its taunt draws nothing and it steps before nobody, and the enemies' own choice passes it by.</summary>
    [Fact]
    public void NobodyChoosesWhoeverIsOutOfReach()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe(worn: Holding(ClassScenes.Sword)));
        var table = Begun(Bolt, hero, friend, foe);
        table.UntilNextTurnOf(foe);
        Bear(hero, For(9, new BattleEffect.Held(new Untargetable()), "step"), For(9, new BattleEffect.Held(new TauntChance { Amount = 100 }), "taunt"));
        Bear(friend, For(9, new BattleEffect.Guarded()) with { By = "hero" });
        // Neither draws: the table has just the two of the blow.
        Assert.Equal((true, 0), (Damage(table.Do(battle => battle.Attack(friend), 0, 0.999), friend) > 0, table.Battle.OpponentsOf(foe).Count(one => one == hero)));
        // The hero is nearly down, and it is the friend who is struck.
        Hurt(hero, 1);
        var draws = new System.Random(5);
        for (var turn = 0; turn < 5; turn++)
        {
            var copy = new Battle(table.Battle.Rules, table.Battle.ToState(), draws.NextDouble);
            var happened = Mind.Act(copy);
            Assert.DoesNotContain(happened.OfType<HpLost>(), lost => lost.Fighter == "hero");
            Assert.True(copy.Find("hero")!.Alive);
        }
        Bear(friend, For(9, new BattleEffect.Held(new Untargetable()), "step"));
        Assert.Equal((Refusal.NoTarget, Refusal.NoTarget, 0), (table.Battle.WhyNotAttack(hero), table.Battle.WhyNotCast(Id, friend), table.Battle.OpponentsOf(foe).Count()));
    }

    /// <summary>It stands there all the same: a cleaving blow, a skill and a bomb for all strike it, it is one of those somebody faces, and the quickest one who can catch who flees.</summary>
    [Fact]
    public void WhoeverIsOutOfReachStillStandsThere()
    {
        const string Kugelblitz = "weapon-masterwork-kugelblitz-40-ctmyt-abrei-hmsth-s1", Bomb = "consumable-plague-bomb";
        void Try(Action<ClassTable, Fighter, Fighter, Fighter> what)
        {
            var kit = ClassScenes.Skills(ClassScenes.Does(ClassScenes.To(AppliedEffect.AllEnemies, new SkillDamage { Power = new() { Base = 100 } }))) with
            {
                Passives = [new() { Id = "test:alone", Name = "Alone", Effects = [new() { Effect = new OffensePowerPercent { Amount = 50 }, While = new() { EnemiesAtMost = 1 } }] }],
            };
            var (hero, foe, other) = (ClassScenes.Carrying(ClassScenes.Hero(kit, Holding(Kugelblitz)), Bomb), ClassScenes.Foe(), ClassScenes.Foe(id: "other", speed: 55));
            what(ClassScenes.Begun(hero, foe, other), hero, foe, other);
        }
        var step = For(9, new BattleEffect.Held(new Untargetable()), "step");
        Try((table, hero, foe, other) =>
        {
            (double Blow, double Escape) Now() => (table.Battle.OutlookOf(hero, foe)[0].Damage, table.Battle.EscapeChanceOf(hero));
            var before = Now();
            other.Effects = [step];
            Assert.Equal(before, Now());
            Hurt(other, 0);
            Assert.True(Now().Blow > before.Blow && Now().Escape > before.Escape);
        });
        Try((table, hero, foe, other) =>
        {
            other.Effects = [step];
            Assert.True(Damage(table.Do(battle => battle.Attack(foe), ClassScenes.Lands), other) > 0);
        });
        Try((table, hero, foe, other) =>
        {
            other.Effects = [step];
            Assert.True(Damage(table.Use(), other) > 0);
        });
        Try((table, hero, foe, other) =>
        {
            other.Effects = [step];
            table.Do(battle => battle.Use(Bomb), 0);
            Assert.Equal((2, 3), (foe.Effects.Count, other.Effects.Count));
        });
    }

    // ---------- What comes back unless damage stops it ----------

    /// <summary>"Regrows 5% of its HP each turn, unless burned": what was put for some turns had passed over the element that stops it (Magic.md, step A3).</summary>
    [Fact]
    public void WhatADamagingElementStopsIsStopped()
    {
        double Of(string stopping, string struckBy)
        {
            var (hero, friend, foe) = (Hero(), Friend(), Foe());
            var table = Begun(Casts(Spell.Ally, Lasts(SpellPart.Ally, new TurnStartRestorePercent { Hp = 5, UnlessDamagedByElement = stopping, LookbackTurns = 1 }, 1)), hero, friend, foe);
            Hurt(friend, 5000);
            table.Cast(friend);
            table.Strike(HitOf(foe, struckBy), friend);
            var healed = Healed(table.UntilNextTurnOf(friend), "friend");
            // One turn is one restoring.
            Assert.Equal(0, Healed(table.UntilNextTurnOf(friend), "friend"));
            return healed / Math.Floor(friend.MaxHp!.Value * 5 / 100);
        }
        Assert.Equal((0, 1, 1), (Of("fire", "fire"), Of("fire", "ice"), Of("", "fire")));
    }
}
