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
using At = Statventure.Game.Data.Magic.SpellPart.Trigger;
using Spell = Statventure.Game.Data.Magic.Spell;

namespace Statventure.Game.Tests;

/// <summary>
/// Guards and wards (GM7 step A11; Docs/Game/Magic.md, "A cast, in order" and "Effects"): a spell swallowed, turned back, drawn by a rod or made weaker as a whole, images, one hit, one
/// debuff, one defeat, shared and moved damage, what goes with a barrier and Speed that nothing lowers. A spell that is written is cast by its own record with a power of 1000 (<see cref="Known"/>);
/// a sentence of another element's draft is made here, and named.
/// </summary>
public class BattleSpellGuardsTests
{
    const string Ward = "ward", Attack = "attack";
    const double Misses = 0, FullHp = 37562;
    const string Reversal = "arcane-reversal-basic-support", Prism = "prism-aegis-basic-support", Lament = "weapon-masterwork-lament-50-elaqu3-hfsta-elblu", Fletcher = "weapon-masterwork-fletcher-40-abexi-abrei-rtrei-s1";

    // Holy, Ice, Blood and Dark wait for their batches: their drafts' sentences, as parts.
    static Spell Spellstop => Casts(Spell.Nobody, new SpellPart.SpellGuard { To = SpellPart.Self, Turns = 3, ManaPercent = 100 }) with { Name = "Spellstop" };
    static Spell Aegis(double percent) => Casts(Spell.Ally, new SpellPart.HitGuard { To = SpellPart.Ally, Turns = 3, OverMaxHpPercent = percent }) with { Name = "Aegis of Faith" };
    static Spell DawnShelter => Casts(Spell.Ally, new SpellPart.DeathGuard { To = SpellPart.Ally, Turns = 2, Percent = 100 }) with { Name = "Dawn Shelter" };
    static Spell IceMirror => Casts(Spell.Nobody, new SpellPart.Images { To = SpellPart.Self, Turns = 3, Uses = 2, CatchPercent = 50 }) with { Name = "Ice Mirror" };
    static Spell BloodLink => Casts(Spell.Enemy, new SpellPart.Link { To = SpellPart.Self, Onto = SpellPart.Target, Turns = 3, Percent = 30 }) with { Name = "Blood Link" };
    static Spell SanguineBond => Casts(Spell.Ally, new SpellPart.Link { To = SpellPart.Ally, Onto = SpellPart.Self, Turns = 3, Percent = 50, Moves = true }) with { Name = "Sanguine Bond" };

    static Spell Silence => Casts(Spell.Enemy, Strikes(SpellPart.Target), Puts(SpellPart.Target, "withered"), Puts(SpellPart.OtherEnemies, "withered") with { When = new() { Defeated = true } }) with { Name = "Silence at the End" };
    static Spell WardOfLight => Casts(Spell.Ally, new SpellPart.Barrier { To = SpellPart.Ally, Percent = 100, Turns = 3, While = [new SpellPart.PutStatus { To = SpellPart.Bearer, Status = "blessed", MaxHpPercent = 2 }] }) with { Name = "Ward of Light", Augments = ["power", "strength", "duration", "mana"] };

    static SpellPart.PutStatus Burns(string to) => Puts(to, "burning") with { Percent = 10 };

    static Cause By(string name) => new(CauseKind.Spell, Attack, name);

    /// <summary>A battle in which the first one knows <see cref="Ward"/> and everybody <see cref="Attack"/>.</summary>
    static Table Begun(Spell ward, Spell attack, params Fighter[] fighters) => CastScenes.Begun(RulesWith(new Dictionary<string, Spell> { [Ward] = ward, [Attack] = attack }), fighters);

    /// <summary>The first one has cast the ward, and the foe has the turn.</summary>
    static Table Behind(Spell ward, Spell attack, Fighter? target, params Fighter[] fighters)
    {
        var table = Begun(ward, attack, fighters);
        table.Do(battle => battle.Cast(Ward, target), target is { Side: BattleSide.Enemies } ? [Hits] : []);
        table.UntilNextTurnOf(table.Battle.Find("foe")!);
        return table;
    }

    static IReadOnlyList<BattleEvent> Attacks(Table table, Fighter? target, params double[] draws) => table.Do(battle => battle.Cast(Attack, target), draws);

    static T? Of<T>(Fighter fighter) where T : BattleEffect => fighter.Effects.Select(timed => timed.Effect).OfType<T>().SingleOrDefault();

    static TimedEffect Bearing(string status, double amount = 0, int ends = 9) => new($"status:{status}", status, new BattleEffect.Status(status, Rules.Elements.Statuses[status], 1, 1, amount, [])) { Ends = ends };

    // Half the damage of the next so many spells, as Arcane Intercept and Spellward Dome have it.
    static TimedEffect Warding(int spells = 1) => For(9, new BattleEffect.Held(new IncomingAttackDamagePercent { Amount = -50, AttackKinds = ["spell"], Hits = spells }, spells), "ward");

    // A guard against a spell (Spellstop's without its Mana, or Arcane Reversal's).
    static TimedEffect Guarding(double back = 0) => For(9, new BattleEffect.SpellGuard(back, 0), "guard");

    static ActorEquipment Holding(string weapon, string? other = null) => new() { PrimaryHand = weapon, OffHand = other };

    static Spell Cheap(Spell spell) => spell with { ActionPoints = 1 };

    static void Bare(params Fighter[] fighters)
    {
        foreach (var fighter in fighters)
            fighter.NaturalArmor = 0;
    }

    static string Whose(IEnumerable<BattleEvent> happened) => string.Join(" ", happened.OfType<HpLost>().Select(lost => $"{lost.Fighter} {lost.Amount}"));

    // ---------- A spell that is swallowed ----------

    /// <summary>
    /// Spellstop: "The next enemy spell that hits you within 3 turns is swallowed: it has no effect on you and you gain Mana equal to its cost." Its miss isn't drawn, and the one after it strikes.
    /// </summary>
    [Fact]
    public void ASwallowedSpellDoesNothingAndGivesItsCost()
    {
        var (hero, foe) = (Hero(), Foe());
        var bolt = Cheap(Casts(Spell.Enemy, Strikes(SpellPart.Target), Burns(SpellPart.Target), Slows(SpellPart.Target), Heals(SpellPart.Self))) with { Mana = 37 };
        var table = Behind(Spellstop, bolt, null, hero, foe);
        HasMana(hero, 5);
        Hurt(foe, 1000);
        var happened = Attacks(table, hero);
        var laid = new Cause(CauseKind.Effect, $"spell:{Ward}", "Spellstop");
        Assert.Equal([new SpellStopped("hero", "foe", By("Test Spell"), false, laid)], happened.OfType<SpellStopped>());
        Assert.Equal([new ManaRestored("hero", 37, laid)], happened.OfType<ManaRestored>());
        Assert.Equal((0, "", 42), (Damage(happened, hero), Borne(hero), hero.Sheet.Mana));
        // What the spell does to its own caster it does (an enemy's healing counts a fifth).
        Assert.Equal(200, Healed(happened, "foe"));
        happened = Attacks(table, hero, Hits, Comes);
        Assert.Equal((1000, true, 0), (Damage(happened, hero), On(hero, "burning") is not null, happened.OfType<SpellStopped>().Count()));
    }

    /// <summary>Of a spell at everybody it swallows only what is for its bearer, and several spells in a row each need a guard of their own; the foe's own side's spells and one's own leave it.</summary>
    [Fact]
    public void AGuardStopsWhatIsForItsBearerAlone()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var storm = Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies), Puts(SpellPart.AllEnemies, "chilled"));
        var table = Behind(Spellstop, storm, null, hero, friend, foe);
        var happened = Attacks(table, null, Hits, Comes);
        Assert.Equal("friend 1000", Whose(happened));
        Assert.Equal((false, true, 1), (On(hero, "chilled") is not null, On(friend, "chilled") is not null, happened.OfType<SpellStopped>().Count()));
        // A friend's spell isn't an enemy's.
        (hero, friend, foe) = (Hero(), Friend(), Foe());
        table = Begun(Spellstop, Casts(Spell.Ally, Heals(SpellPart.Ally)), hero, friend, foe);
        table.Do(battle => battle.Cast(Ward, null));
        Hurt(hero, 1000);
        table.UntilNextTurnOf(friend);
        Assert.Equal((1000, true), (Healed(Attacks(table, hero), "hero"), Of<BattleEffect.SpellGuard>(hero) is not null));
    }

    /// <summary>"Within 3 turns": the caster's own third turn from now is the last.</summary>
    [Theory]
    [InlineData(2, true)]
    [InlineData(3, false)]
    public void AGuardIsOverWithItsTurns(int turns, bool holds)
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(Spellstop, Casts(Spell.Enemy, Strikes(SpellPart.Target)), hero, foe);
        table.Do(battle => battle.Cast(Ward, null));
        for (var turn = 0; turn < turns; turn++)
            table.UntilNextTurnOf(hero);
        table.UntilNextTurnOf(foe);
        Assert.Equal(holds ? 0 : 1000, Damage(Attacks(table, hero, holds ? [] : [Hits]), hero));
    }

    /// <summary>A strike that is drawn asks the guard of the one it finds, once in a cast; later ones at the same one pass too, and one drawn for another strikes.</summary>
    [Fact]
    public void ADrawnStrikeAsksWhomItFinds()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Behind(Spellstop, Casts(Spell.Nobody, Strikes(SpellPart.RandomEnemy, times: 4), Puts(SpellPart.RandomEnemy, "soaked")), null, hero, friend, foe);
        // Whom each finds, and the miss of the one it can strike with what it brings: hero, friend, hero, friend.
        var happened = Attacks(table, null, 0, 0.9, Hits, Comes, 0, 0.9, Hits, Comes);
        Assert.Equal(("friend 1000 friend 1000", 1), (Whose(happened), happened.OfType<SpellStopped>().Count()));
        Assert.Equal((false, true), (On(hero, "soaked") is not null, On(friend, "soaked") is not null));
        // The second enemy a spell goes on to (Chain Lightning's way) is one it finds.
        (hero, friend, foe) = (Hero(), Friend(), Foe());
        table = Behind(Spellstop, Casts(Spell.Enemy, Strikes(SpellPart.Target), Strikes(SpellPart.AnotherEnemy, 50)), null, hero, friend, foe);
        Assert.Equal("friend 1000", Whose(Attacks(table, friend, Hits, 0)));
        Assert.Null(Of<BattleEffect.SpellGuard>(hero));
    }

    /// <summary>A spell at everybody that does nothing to its bearer, since its condition doesn't hold for them, leaves the guard; so does a strike that finds them and does nothing to them.</summary>
    [Fact]
    public void WhatDoesNothingToItsBearerLeavesTheGuard()
    {
        foreach (var (to, draws) in new (string, double[])[] { (SpellPart.AllEnemies, [Hits]), (SpellPart.RandomEnemy, [0]) })
        {
            var (hero, friend, foe) = (Hero(), Friend(), Foe());
            var table = Behind(Spellstop, Casts(Spell.Nobody, Strikes(to) with { When = new() { Status = "soaked" } }), null, hero, friend, foe);
            Bear(friend, Bearing("soaked"));
            var happened = Attacks(table, null, draws);
            Assert.Equal((to == SpellPart.AllEnemies ? "friend 1000" : "", 0), (Whose(happened), happened.OfType<SpellStopped>().Count()));
            Assert.NotNull(Of<BattleEffect.SpellGuard>(hero));
        }
    }

    /// <summary>One spell uses up one guard, the older, however often it asks; where a guard stopped it no image is asked, so none is lost.</summary>
    [Fact]
    public void OneSpellUsesUpOneGuard()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Behind(Spellstop, Cheap(Casts(Spell.Enemy, Strikes(SpellPart.Target), Strikes(SpellPart.RandomEnemy, 10, 2))), null, hero, friend, foe);
        BattleEffect[] others = [new BattleEffect.SpellGuard(0, 1), new BattleEffect.Images(100, 2)];
        Bear(hero, [.. others.Select((guard, at) => For(9, guard, $"own {at}"))]);
        var happened = Attacks(table, hero, 0, 0);
        Assert.Equal(("", "Spellstop"), (Whose(happened), happened.OfType<SpellStopped>().Single().By.Name));
        Assert.Equal(others, hero.Effects.Select(timed => timed.Effect));
        // The next spell takes the next one, and the one after that an image: struck once, for all that is aimed at one alone.
        Attacks(table, hero, 0.9, Hits, 0.9, Hits);
        Assert.Equal(others[1..], hero.Effects.Select(timed => timed.Effect));
        Assert.Equal("friend 100 friend 100", Whose(Attacks(table, hero, 0, 0.9, Hits, 0.9, Hits)));
        Assert.Equal(1, Of<BattleEffect.Images>(hero)!.Left);
    }

    /// <summary>What a reaction of the spell would do to the others beside whom it strikes, Electrocute's share as well as what Wildfire spreads, reaches nobody a guard keeps the spell from.</summary>
    [Fact]
    public void WhatItsReactionsDoToOthersIsStoppedToo()
    {
        string Of(Spell spell, string borne, double back, params double[] draws)
        {
            var (hero, friend, third, foe) = (Hero(), Friend(), Friend(id: "third"), Foe());
            var table = Behind(Casts(Spell.Nobody), spell, null, hero, friend, third, foe);
            foreach (var one in new[] { hero, third })
                Bear(one, Bearing(borne));
            Bear(friend, Bearing("soaked"), Guarding(back));
            var happened = Attacks(table, null, draws);
            Assert.Single(happened.OfType<SpellStopped>());
            return $"{Whose(happened)}: {Borne(friend)}";
        }
        var storm = Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies)) with { Element = "lightning" };
        Assert.Equal("hero 1000 third 500 third 1000 hero 500: soaked", Of(storm, "soaked", 0, Hits, Hits));
        Assert.Equal("foe 600 hero 1000 third 500 third 1000 hero 500: soaked", Of(storm, "soaked", 60, Hits, Hits));
        Assert.EndsWith(": soaked", Of(storm with { Element = "wind" }, "burning", 0, Hits, Hits));
    }

    /// <summary>A guard waits for a spell that is meant for its bearer: what Electrocute carries on to them from somebody else is a hit like another (GM7-108).</summary>
    [Fact]
    public void AGuardWaitsForASpellAtItsBearer()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Behind(Casts(Spell.Nobody), Casts(Spell.Enemy, Strikes(SpellPart.Target)) with { Element = "lightning" }, null, hero, friend, foe);
        Bear(hero, Bearing("soaked"));
        Bear(friend, Bearing("soaked"), Guarding());
        Assert.Equal(("hero 1000 friend 500", true), (Whose(Attacks(table, hero, Hits)), Of<BattleEffect.SpellGuard>(friend) is not null));
        // So is what comes after a spell it swallowed.
        (hero, friend, foe) = (Hero(), Friend(), Foe());
        table = Behind(Casts(Spell.Nobody), Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies)) with { Element = "lightning" }, null, hero, friend, foe);
        Bear(hero, Bearing("soaked"));
        Bear(friend, Bearing("soaked"), Guarding());
        Assert.Equal("hero 1000", Whose(Attacks(table, null, Hits)));
        Assert.Equal("hero 1000 friend 500", Whose(table.Strike(HitOf(foe, "lightning"), hero)));
    }

    /// <summary>
    /// Silence at the End: "if it dies, every other enemy is Withered for 3 turns": their guards are asked when one has died, and no sooner. One that swallows it is spared, one that turns it back has
    /// its caster Withered.
    /// </summary>
    [Fact]
    public void WhatComesWithADefeatAsksTheOthersGuards()
    {
        (string, string, string, int) Of(double back, bool falls, params double[] draws)
        {
            var (hero, friend, third, foe) = (Hero(), Friend(), Friend(id: "third"), Foe());
            var table = Behind(Casts(Spell.Nobody), Silence, null, hero, friend, third, foe);
            Bear(friend, Guarding(back));
            if (falls)
                Hurt(hero, 500);
            var happened = Attacks(table, hero, draws);
            Assert.Equal(falls && back > 0, happened.OfType<SpellStopped>().Any(stopped => stopped.TurnedBack));
            return (Borne(friend), Borne(third), Borne(foe), happened.OfType<SpellStopped>().Count());
        }
        Assert.Equal(("Test", "", "", 0), Of(0, falls: false, Hits, Comes));
        Assert.Equal(("", "withered", "", 1), Of(0, falls: true, Hits, Comes));
        Assert.Equal(("", "withered", "withered", 1), Of(60, falls: true, Hits, Comes, Comes));
    }

    /// <summary>One whose guard was asked before, as the spell came, isn't asked again: what the defeat brings goes the way of the rest.</summary>
    [Fact]
    public void WhatComesWithADefeatGoesTheWayOfTheRest()
    {
        foreach (var (back, struck) in new[] { (0, "hero 500"), (60, "foe 300 hero 500 foe 120") })
        {
            var (hero, friend, foe) = (Hero(), Friend(), Foe());
            var spell = Casts(Spell.Enemy, Strikes(SpellPart.Target), Strikes(SpellPart.OtherEnemies, 50), Strikes(SpellPart.OtherEnemies, 20) with { When = new() { Defeated = true } });
            var table = Behind(Casts(Spell.Nobody), spell, null, hero, friend, foe);
            Bear(friend, Guarding(back), Guarding(back) with { Key = "another" });
            Hurt(hero, 500);
            var happened = Attacks(table, hero, Hits);
            Assert.Equal((struck, 1, 1), (Whose(happened), happened.OfType<SpellStopped>().Count(), friend.Effects.Count));
        }
    }

    /// <summary>
    /// What comes with a defeat comes back once with all it brings, and not from the one the spell was aimed at where it is for the others; once its caster has fallen by it nobody else's guard is asked.
    /// </summary>
    [Fact]
    public void WhatComesBackWithADefeatIsWhatWasForItsBearer()
    {
        static T Late<T>(T part) where T : SpellPart => part with { When = new() { Defeated = true } };
        var spell = Casts(Spell.Enemy, Strikes(SpellPart.Target), Late(Strikes(SpellPart.OtherEnemies, 20)), Late(Burns(SpellPart.OtherEnemies)));
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Behind(Casts(Spell.Nobody), spell, null, hero, friend, foe);
        Bear(friend, Guarding(60));
        Hurt(hero, 500);
        Assert.Equal(("hero 500 foe 120", "burning"), (Whose(Attacks(table, hero, Hits, Comes)), Borne(foe)));
        (hero, friend, var third, foe) = (Hero(), Friend(), Friend(id: "third"), Foe());
        table = Behind(Casts(Spell.Nobody), spell, null, hero, friend, third, foe);
        Bear(friend, Guarding(60));
        Bear(third, Guarding(60));
        Hurt(hero, 500);
        Hurt(foe, 100);
        var happened = Attacks(table, hero, Hits, NoArtifact);
        Assert.Equal(("hero 500 foe 100", 1), (Whose(happened), happened.OfType<SpellStopped>().Count()));
        // Another than the one it is aimed at falls.
        (hero, friend, foe) = (Hero(), Friend(), Foe());
        table = Behind(Casts(Spell.Nobody), Casts(Spell.Enemy, Strikes(SpellPart.AllEnemies), Late(Strikes(SpellPart.OtherEnemies, 20))), null, hero, friend, foe);
        Bear(hero, Guarding(60));
        Hurt(friend, 500);
        Assert.Equal("foe 600 friend 500", Whose(Attacks(table, hero, Hits)));
    }

    /// <summary>One whom a spell at everybody reaches only as it goes on, since the one its caster duelled has fallen, is asked then.</summary>
    [Fact]
    public void WhomASpellReachesLateIsAskedThen()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Behind(Casts(Spell.Nobody), Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies), Strikes(SpellPart.AllEnemies, 50)), null, hero, friend, foe);
        Bear(hero, For(9, new BattleEffect.Duel("foe"), "duel"));
        Bear(foe, For(9, new BattleEffect.Duel("hero"), "duel"));
        Bear(friend, Guarding());
        Hurt(hero, 500);
        var happened = Attacks(table, null, Hits);
        Assert.Equal(("hero 500", 1), (Whose(happened), happened.OfType<SpellStopped>().Count()));
    }

    /// <summary>A spell that Lament carries on is one spell still: where both it is meant for taunt their way to one, that one's guard keeps both off.</summary>
    [Fact]
    public void ASpellCarriedOnIsOneSpell()
    {
        string Of(TimedEffect bearing, params double[] draws)
        {
            var (hero, friend, third, foe) = (Hero(), Friend(), Friend(id: "third"), Foe(worn: Holding(Lament)));
            var table = Behind(Casts(Spell.Nobody), Casts(Spell.Enemy, Strikes(SpellPart.Target)), null, hero, friend, third, foe);
            Bare(foe);
            Bear(third, For(9, new BattleEffect.Held(new TauntChance { Amount = 100 }), "taunt"), bearing);
            var happened = table.Do(battle => battle.Cast(Attack, hero, friend), draws);
            Assert.Equal("taunt", string.Join(" ", third.Effects.Select(timed => timed.Key)));
            // (The staff makes its bearer's spells stronger.)
            var whole = table.Battle.NumbersFor(foe, Attack)!.Power;
            return string.Join(" ", happened.OfType<HpLost>().Select(lost => $"{lost.Fighter} {lost.Amount / whole:0.00}"));
        }
        Assert.Equal(("", "foe 0.60 foe 0.60"), (Of(Guarding(), 0, 0), Of(Guarding(60), 0, 0)));
        Assert.Equal("third 0.50 third 0.50", Of(Warding(), 0, 0, Hits, Hits));
    }


    // ---------- One that is turned back ----------

    /// <summary>
    /// Arcane Reversal: "The next enemy spell that targets you within 3 turns is turned back on its caster with 60% of its power": the hit, and what it brings at the share of that hit. It
    /// always arrives and it is the bearer's; what the spell gives its own caster stays the caster's.
    /// </summary>
    [Fact]
    public void ASpellTurnedBackDoesToItsCasterWhatItWouldHaveDone()
    {
        var (hero, foe) = (Hero(), Foe());
        var bolt = Casts(Spell.Enemy, Strikes(SpellPart.Target), Puts(SpellPart.Target, "burning") with { SharePercent = 10 }, Slows(SpellPart.Target), Lasts(SpellPart.Self, new DefensePercent { Target = "armor", Amount = 10 }));
        var table = Behind(Known(Reversal), bolt, null, hero, foe);
        HasMana(hero, 5);
        var happened = Attacks(table, hero, Comes);
        Assert.Equal([new SpellStopped("hero", "foe", By("Test Spell"), true, new(CauseKind.Effect, $"spell:{Ward}", "Arcane Reversal"))], happened.OfType<SpellStopped>());
        Assert.Equal([new HpLost("foe", 600, 0, "none", By("Test Spell"), "hero")], happened.OfType<HpLost>());
        Assert.Equal((60, "hero"), (Status(foe, "burning").Amount, On(foe, "burning")!.By));
        Assert.Equal((0, "", 5), (Damage(happened, hero), Borne(hero), hero.Sheet.Mana));
        Assert.Equal("burning, Test Spell, Test Spell", Borne(foe));
        Assert.Equal(-10, Of<BattleEffect.AttributePercent>(foe)!.Amount);
        Assert.Equal(10, Of<BattleEffect.DefensePercent>(foe)!.Amount);
        Assert.Null(Of<BattleEffect.SpellGuard>(hero));
    }

    /// <summary>What comes back asks no guard: two who have the same can't throw one to and fro. The caster's own waits for a spell that is cast at them.</summary>
    [Fact]
    public void WhatComesBackMeetsNoGuard()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Behind(Known(Reversal), Casts(Spell.Enemy, Strikes(SpellPart.Target)), null, hero, foe);
        BattleEffect[] guards = [new BattleEffect.SpellGuard(60, 0), new BattleEffect.Images(100, 1), new BattleEffect.SpellGuard(0, 100)];
        Bear(foe, [.. guards.Select((guard, at) => For(9, guard, $"own {at}"))]);
        var happened = Attacks(table, hero);
        Assert.Equal(("foe 600", 1), (Whose(happened), happened.OfType<SpellStopped>().Count()));
        Assert.Equal(guards, foe.Effects.Select(timed => timed.Effect));
    }

    /// <summary>Of a spell at everybody what was for the bearer comes back, before the others are struck; a caster who falls by it does nothing more (GM5-7).</summary>
    [Fact]
    public void WhatWasForTheBearerComesBackFirst()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var storm = Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies), Strikes(SpellPart.RandomEnemy, 20));
        var table = Behind(Known(Reversal), storm, null, hero, friend, foe);
        Assert.Equal("foe 600 friend 1000 foe 120", Whose(Attacks(table, null, Hits, 0)));
        (hero, friend, foe) = (Hero(), Friend(), Foe());
        table = Behind(Known(Reversal), storm, null, hero, friend, foe);
        Bear(friend, For(9, new BattleEffect.SpellGuard(60, 0), "theirs"));
        Hurt(foe, 600);
        // (A foe's fall draws what it leaves.)
        var happened = Attacks(table, null, NoArtifact);
        Assert.Equal(("foe 600", BattleOutcome.Victory), (Whose(happened), table.Battle.Outcome));
        Assert.Equal(("hero", 1), (happened.OfType<Fell>().Single().By, happened.OfType<SpellStopped>().Count()));
        // Nor is its miss drawn any more for the one it was aimed at, if it came back from another.
        (hero, friend, foe) = (Hero(), Friend(), Foe());
        table = Behind(Casts(Spell.Nobody), Casts(Spell.Enemy, Strikes(SpellPart.Target), Strikes(SpellPart.OtherEnemies)), null, hero, friend, foe);
        Bear(friend, Guarding(60));
        Hurt(foe, 600);
        Assert.Equal("foe 600", Whose(Attacks(table, hero, NoArtifact)));
    }

    /// <summary>Of several strikes at whoever they find each that finds the bearer comes back alone, with what the strike brings.</summary>
    [Fact]
    public void ADrawnStrikeComesBackAlone()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Behind(Known(Reversal), Casts(Spell.Nobody, Strikes(SpellPart.RandomEnemy, 100, 3), Puts(SpellPart.RandomEnemy, "burning") with { SharePercent = 10 }), null, hero, friend, foe);
        var happened = Attacks(table, null, 0, Comes, 0.9, Hits, Comes, 0, Comes);
        Assert.Equal(("foe 600 friend 1000 foe 600", 1), (Whose(happened), happened.OfType<SpellStopped>().Count()));
        Assert.Equal((60, 100), (Status(foe, "burning").Amount, Status(friend, "burning").Amount));
    }

    /// <summary>GM7-P9: what comes back is an answer, and "an answer to a blow and what a worn thing casts set off no reaction"; it lays what it brings all the same, which a later one meets.</summary>
    [Fact]
    public void WhatComesBackSetsOffNoReaction()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Behind(Known(Reversal), Casts(Spell.Enemy, Strikes(SpellPart.Target), Puts(SpellPart.Target, "burning") with { SharePercent = 10 }) with { Element = "fire" }, null, hero, foe);
        Bear(foe, Bearing("chilled"));
        var happened = Attacks(table, hero, Comes);
        Assert.Equal(("foe 600", 0), (Whose(happened), happened.OfType<ElementsReacted>().Count()));
        Assert.Equal((true, true), (On(foe, "burning") is not null, On(foe, "chilled") is not null));
    }

    /// <summary>Only what was for its bearer comes back: of a spell for one and the others around them not the others' part, and the others have theirs.</summary>
    [Fact]
    public void OnlyWhatWasForTheBearerComesBack()
    {
        var bolt = Casts(Spell.Enemy, Strikes(SpellPart.Target), Strikes(SpellPart.OtherEnemies, 50), Strikes(SpellPart.AllEnemies, 10));
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Behind(Known(Reversal), bolt, null, hero, friend, foe);
        Assert.Equal("foe 600 foe 60 friend 500 friend 100", Whose(Attacks(table, hero, Hits)));
        // Aimed at the friend: the bearer is one of the others.
        (hero, friend, foe) = (Hero(), Friend(), Foe());
        table = Behind(Known(Reversal), bolt, null, hero, friend, foe);
        Assert.Equal("foe 300 foe 60 friend 1000 friend 100", Whose(Attacks(table, friend, Hits)));
    }

    /// <summary>
    /// What comes back is what would have struck the bearer: its conditions, and what it does more, are asked of them, not of the caster it strikes now (GM7-102). Tidal Lash "also strikes every other
    /// Soaked enemy for 40%", Flame Spiral strikes the Burning harder.
    /// </summary>
    [Fact]
    public void WhatComesBackAsksItsBearer()
    {
        string Of(Spell spell, string bearer, string status, bool aimed = false)
        {
            var (hero, friend, foe) = (Hero(), Friend(), Foe());
            var table = Behind(Known(Reversal), spell, null, hero, friend, foe);
            Bear(table.Battle.Find(bearer)!, Bearing(status));
            var happened = Attacks(table, aimed ? friend : null, Hits);
            Assert.Equal(happened.OfType<HpLost>().Any(lost => lost.Fighter == "foe"), happened.OfType<SpellStopped>().Any(stopped => stopped.TurnedBack));
            return Whose(happened);
        }
        Assert.Equal(("foe 240 friend 1000", "friend 1000"), (Of(Known("tidal-lash-water-damage"), "hero", "soaked", aimed: true), Of(Known("tidal-lash-water-damage"), "foe", "soaked", aimed: true)));
        Assert.Equal(("foe 600 foe 240 friend 1000", "foe 600 friend 1000"), (Of(Known("flame-spiral-fire-damage"), "hero", "burning"), Of(Known("flame-spiral-fire-damage"), "foe", "burning")));
        var more = Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies) with { More = [More(50, new() { Status = "burning" })] });
        Assert.Equal(("foe 900 friend 1000", "foe 600 friend 1000"), (Of(more, "hero", "burning"), Of(more, "foe", "burning")));
    }

    /// <summary>One that is aimed at its bearer and does nothing to them, or strikes with a weapon alone, is swallowed: nothing comes back, and nothing is told as turned back.</summary>
    [Fact]
    public void WhatHasNothingToComeBackIsSwallowed()
    {
        foreach (var part in new SpellPart[] { new SpellPart.WeaponAttack { To = SpellPart.Target, WeaponPercent = 50 }, Strikes(SpellPart.Target) with { When = new() { Status = "soaked" } } })
        {
            var (hero, foe) = (Hero(), Foe(worn: Holding(ClassScenes.Sword)));
            var happened = Attacks(Behind(Known(Reversal), Casts(Spell.Enemy, part), null, hero, foe), hero);
            Assert.Equal(("", false, 0), (Whose(happened), happened.OfType<SpellStopped>().Single().TurnedBack, hero.Effects.Count));
        }
    }

    /// <summary>The weapon a spell strikes with (Vulcanic Charge's way) stays in its bearer's hand: the spell's own parts come back alone.</summary>
    [Fact]
    public void AWeaponDoesNotComeBack()
    {
        var (hero, foe) = (Hero(worn: Holding(ClassScenes.Sword)), Foe(worn: Holding(ClassScenes.Sword)));
        var table = Behind(Known(Reversal), Casts(Spell.Enemy, new SpellPart.WeaponAttack { To = SpellPart.Target, WeaponPercent = 50 }, Strikes(SpellPart.Target, 50)), null, hero, foe);
        var happened = Attacks(table, hero);
        Assert.Equal(("foe 300", 0), (Whose(happened), happened.Count(one => one is StrikeLanded or StrikeMissed)));
    }

    /// <summary>A Hexbane Coat on the caster sends nothing on of what comes back; one on somebody else the same spell strikes does its work afterwards.</summary>
    [Fact]
    public void NoCoatSendsOnWhatComesBack()
    {
        const string coat = "armor-masterwork-hexbane-coat-50-bbmyt-hmvel-hmmoo-s1";
        var (hero, foe) = (Hero(), Foe(worn: new() { Armor = coat }));
        var table = Behind(Known(Reversal), Casts(Spell.Enemy, Strikes(SpellPart.Target)), null, hero, foe);
        var happened = Attacks(table, hero);
        Assert.Equal((true, 0, 1), (Damage(happened, foe) > 0, Damage(happened, hero), happened.OfType<HpLost>().Count()));
        (hero, var friend, foe) = (Hero(), Friend(worn: new() { Armor = coat }), Foe());
        table = Behind(Known(Reversal), Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies)), null, hero, friend, foe);
        happened = Attacks(table, null, Hits);
        Assert.Equal("foe friend foe", string.Join(" ", happened.OfType<HpLost>().Select(lost => lost.Fighter)));
        Assert.Equal(CauseKind.Item, happened.OfType<HpLost>().Last().Cause.Kind);
    }

    /// <summary>All that comes back of a spell is one for a ward against so many of them, its caster's too, each of its drawn strikes as well; and the spell goes on as one for the others' wards (L3).</summary>
    [Fact]
    public void WhatComesBackIsOneSpell()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Behind(Known(Reversal), Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies, times: 2)), null, hero, friend, foe);
        Bear(friend, Warding());
        Bear(foe, Warding());
        Assert.Equal("foe 300 foe 300 friend 500 friend 500", Whose(Attacks(table, null, Hits)));
        Assert.Equal((0, 0), (friend.Effects.Count, foe.Effects.Count));
        (hero, friend, foe) = (Hero(), Friend(), Foe());
        table = Behind(Known(Reversal), Casts(Spell.Nobody, Strikes(SpellPart.RandomEnemy, times: 4)), null, hero, friend, foe);
        Bear(friend, Warding());
        Bear(foe, Warding(2));
        Assert.Equal("foe 300 friend 500 foe 300 friend 500", Whose(Attacks(table, null, 0, 0.9, Hits, 0, 0.9, Hits)));
        Assert.Equal((0, 1), (friend.Effects.Count, ((BattleEffect.Held)foe.Effects.Single().Effect).Hits));
    }

    /// <summary>A drawn strike that comes back brings what it would have brought, not what comes with a later one. One that is a share of the damage before it is that share, at the power it comes back with.</summary>
    [Fact]
    public void ADrawnStrikeBringsItsOwnAlone()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Behind(Known(Reversal), Casts(Spell.Nobody, Strikes(SpellPart.RandomEnemy), Strikes(SpellPart.RandomEnemy, 50), Burns(SpellPart.RandomEnemy)), null, hero, foe);
        Assert.Equal(("foe 600 foe 300", "burning"), (Whose(Attacks(table, null, 0, 0, Comes)), Borne(foe)));
        (hero, var friend, foe) = (Hero(), Friend(), Foe());
        table = Behind(Known(Reversal), Casts(Spell.Enemy, Strikes(SpellPart.Target), new SpellPart.Damage { To = SpellPart.RandomEnemy, DamagePercent = 50 }), null, hero, friend, foe);
        Assert.Equal("friend 1000 foe 300", Whose(Attacks(table, friend, Hits, 0)));
    }


    // ---------- Images ----------

    /// <summary>Ice Mirror: "The next 2 single-target attacks or spells aimed at you within 3 turns each have a 50% chance to strike the mirror instead": two of them, struck or not.</summary>
    [Fact]
    public void AnImageMayTakeWhatIsAimedAtOneAlone()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var bolt = Cheap(Casts(Spell.Enemy, Strikes(SpellPart.Target), Burns(SpellPart.Target), Strikes(SpellPart.OtherEnemies, 10)));
        var table = Behind(IceMirror, bolt, null, hero, friend, foe);
        var laid = new Cause(CauseKind.Effect, $"spell:{Ward}", "Ice Mirror");
        // Caught: nothing for the one it is aimed at, its miss isn't drawn; the others have theirs.
        var happened = Attacks(table, hero, 0.49, Hits);
        Assert.Equal([new ImageStruck("hero", "foe", By("Test Spell"), laid)], happened.OfType<ImageStruck>());
        Assert.Equal(("friend 100", "", 1), (Whose(happened), Borne(hero).Replace("Ice Mirror", ""), Of<BattleEffect.Images>(hero)!.Left));
        // Not caught, and that was the second.
        happened = Attacks(table, hero, 0.5, Hits, Hits, Comes);
        Assert.Equal(("hero 1000 friend 100", 0, null), (Whose(happened), happened.OfType<ImageStruck>().Count(), Of<BattleEffect.Images>(hero)));
        Assert.Equal("hero 1000 friend 100", Whose(Attacks(table, hero, Hits, Hits, Comes)));
    }

    /// <summary>A spell at everybody and one at a friend leave the images as they are.</summary>
    [Fact]
    public void ASpellThatIsNotAimedAtOneIsNotCaught()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Behind(IceMirror, Cheap(Casts(Spell.EnemyOrAlly, Strikes(SpellPart.AllEnemies))), null, hero, friend, foe);
        Assert.Equal("hero 1000 friend 1000", Whose(Attacks(table, foe, Hits, Hits)));
        Assert.Equal(2, Of<BattleEffect.Images>(hero)!.Left);
    }

    /// <summary>An attack that strikes one strikes nobody: neither hand lands, no artifact answers; its Action Points are spent.</summary>
    [Fact]
    public void AnAttackIsCaughtWithBothHands()
    {
        const string blade = "weapon-forged-dagger-30-abdam-hfoak-hfque-s0";
        var (hero, foe) = (Hero(), Foe(worn: Holding(blade, blade)));
        var table = Behind(IceMirror, Casts(Spell.Enemy), null, hero, foe);
        var points = table.Battle.ActionPoints;
        var happened = table.Do(battle => battle.Attack(hero), 0.49);
        Assert.Equal((0, 0, 1), (happened.Count(one => one is StrikeLanded or StrikeMissed or HpLost), hero.DamageSum, happened.OfType<ImageStruck>().Count()));
        Assert.True(table.Battle.ActionPoints < points);
        Assert.Equal(CauseKind.Item, happened.OfType<ImageStruck>().Single().Attack.Kind);
        Assert.Equal(1, Of<BattleEffect.Images>(hero)!.Left);
    }

    /// <summary>A skill's strike at one alone may be caught as an attack; a sweep over all enemies isn't aimed at one and leaves the images.</summary>
    [Theory]
    [InlineData(AppliedEffect.Target, 0, 1)]
    [InlineData(AppliedEffect.AllEnemies, 1, 2)]
    public void ASkillsStrikeAtOneMayBeCaught(string recipient, int struck, int left)
    {
        var (hero, foe) = (ClassScenes.Hero(ClassScenes.Skills(ClassScenes.Does(ClassScenes.To(recipient, new WeaponStrike())))), ClassScenes.Foe());
        var table = ClassScenes.Begun(hero, foe);
        foe.Effects = [For(9, new BattleEffect.Images(50, 2), "mirror")];
        var happened = table.Use(recipient == AppliedEffect.Target ? foe : null, struck == 0 ? [0.49] : ClassScenes.Lands);
        Assert.Equal((struck, 1 - struck), (ClassScenes.Losses(happened, "foe").Count, happened.OfType<ImageStruck>().Count()));
        Assert.Equal(left, Of<BattleEffect.Images>(foe)!.Left);
        Assert.Equal(struck == 0 ? CauseKind.Class : null, happened.OfType<ImageStruck>().SingleOrDefault()?.Attack.Kind);
    }

    /// <summary>
    /// An attack at an image is made all the same, with a weapon as by a skill: it is the "next attack or spell" a Reprimand waits for, as one that misses is (GM7-97), and one of those a weapon
    /// counts; and what its armour has gathered for it is gone.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnAttackAtAnImageIsMade(bool skill)
    {
        const string Moneyshot = "weapon-masterwork-moneyshot-40-olmyt-abrei-hmsth-s1", Cycle = "armor-masterwork-seventh-cycle-40-hmmyt-hmslk-hmbor-s1", Charge = $"{Cycle}/damage-charge";
        foreach (var (draws, struck) in new (double[], bool)[] { ([0.49], false), (ClassScenes.Lands, true) })
        {
            var (hero, foe) = (ClassScenes.Hero(ClassScenes.Skills(ClassScenes.Does(ClassScenes.To(AppliedEffect.Target, new WeaponStrike()))), worn: Holding(Moneyshot) with { Armor = Cycle }), ClassScenes.Foe());
            hero.Tally = hero.Tally with { Charges = new Dictionary<string, int> { [Charge] = 3 } };
            var table = ClassScenes.Begun(hero, foe);
            hero.Effects = [For(9, new BattleEffect.Held(new DamageDealtPercent { Amount = -30, Hits = 1 }, 1), "reprimand")];
            foe.Effects = struck ? [] : [For(9, new BattleEffect.Images(50, 1), "mirror")];
            var happened = skill ? table.Use(foe, draws) : table.Do(battle => battle.Attack(foe), draws);
            Assert.Equal((struck, !struck), (happened.OfType<StrikeLanded>().Any(), happened.OfType<ImageStruck>().Any()));
            Assert.Equal((0, 1, 0), (hero.Effects.Count, hero.Tally.CountedAttacks, hero.Tally.Charges.GetValueOrDefault(Charge)));
        }
    }


    // ---------- The rod ----------

    /// <summary>
    /// Lightning Rod: "For 3 turns, enemy Lightning spells aimed at your side strike them instead, for 50% less, and they regain Mana equal to 20% of the damage." L6: one at the whole party strikes the
    /// rod alone, once.
    /// </summary>
    [Fact]
    public void ARodDrawsEverySpellOfItsElement()
    {
        var (hero, friend, third, foe) = (Hero(), Minded(Friend()), Friend(id: "third"), Foe());
        var storm = Cheap(Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies), Puts(SpellPart.AllEnemies, "shocked"))) with { Element = "lightning" };
        var table = Behind(Known("lightning-rod-lightning-support"), storm, friend, hero, friend, third, foe);
        HasMana(friend, 5);
        var happened = Attacks(table, null, Hits, Comes);
        var laid = new Cause(CauseKind.Effect, $"spell:{Ward}", "Lightning Rod");
        Assert.Equal([new SpellDrawn("friend", null, "foe", By("Test Spell"), laid)], happened.OfType<SpellDrawn>());
        Assert.Equal("friend 500", Whose(happened));
        Assert.Equal((false, true, false), (On(hero, "shocked") is not null, On(friend, "shocked") is not null, On(third, "shocked") is not null));
        Assert.Equal([new ManaRestored("friend", 100, laid)], happened.OfType<ManaRestored>());
        Assert.Equal(105, friend.Sheet.Mana);
        // It stays for its turns, and draws the next too.
        Assert.Equal("friend 500", Whose(Attacks(table, null, Hits, Comes)));
    }

    /// <summary>One aimed at somebody else goes to the rod, one aimed at the rod is weakened as well and not told as drawn; the strikes that would find others find the rod, one after another.</summary>
    [Fact]
    public void ARodDrawsWhatIsAimedAtAnother()
    {
        (string, string?, int) Of(Spell spell, Func<Fighter, Fighter, Fighter?> aims, params double[] draws)
        {
            var (hero, friend, foe) = (Hero(), Friend(), Foe());
            var table = Behind(Known("lightning-rod-lightning-support"), spell, friend, hero, friend, foe);
            var happened = Attacks(table, aims(hero, friend), draws);
            return (Whose(happened), happened.OfType<SpellDrawn>().SingleOrDefault()?.Meant, happened.OfType<SpellDrawn>().Count());
        }
        var bolt = Casts(Spell.Enemy, Strikes(SpellPart.Target), Strikes(SpellPart.OtherEnemies, 50), Strikes(SpellPart.AnotherEnemy, 30)) with { Element = "lightning" };
        Assert.Equal(("friend 500", "hero", 1), Of(bolt, (hero, _) => hero, Hits));
        Assert.Equal(("friend 500", null, 0), Of(bolt, (_, friend) => friend, Hits));
        Assert.Equal(("friend 500 friend 500", null, 1), Of(Casts(Spell.Nobody, Strikes(SpellPart.RandomEnemy, 100, 2)) with { Element = "lightning" }, (_, _) => null, 0.9, Hits, 0, Hits));
        // Another element's, and one that does nothing to an enemy, go where they were going.
        Assert.Equal(("hero 1000", null, 0), Of(Casts(Spell.Enemy, Strikes(SpellPart.Target)) with { Element = "fire" }, (hero, _) => hero, Hits));
        Assert.Equal(("", null, 0), Of(Casts(Spell.Nobody, Heals(SpellPart.Self)) with { Element = "lightning" }, (_, _) => null));
    }

    /// <summary>A rod with a guard has it asked: what it drew is swallowed. One who can't be chosen, or has fallen, draws nothing, and the rod's own side's spells go where they were meant.</summary>
    [Fact]
    public void WhatARodDrewMeetsTheRodsGuards()
    {
        var bolt = Casts(Spell.Enemy, Strikes(SpellPart.Target)) with { Element = "lightning" };
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Behind(Known("lightning-rod-lightning-support"), bolt, friend, hero, friend, foe);
        Bear(friend, For(9, new BattleEffect.SpellGuard(0, 0), "guard"));
        var happened = Attacks(table, hero);
        Assert.Equal(("", 1, 1), (Whose(happened), happened.OfType<SpellDrawn>().Count(), happened.OfType<SpellStopped>().Count()));
        (hero, friend, foe) = (Hero(), Friend(), Foe());
        table = Behind(Known("lightning-rod-lightning-support"), bolt, friend, hero, friend, foe);
        Bear(friend, For(9, new BattleEffect.Held(new Untargetable()), "hidden"));
        Assert.Equal("hero 1000", Whose(Attacks(table, hero, Hits)));
        (hero, friend, foe) = (Hero(), Friend(), Foe());
        table = Behind(Known("lightning-rod-lightning-support"), bolt, friend, hero, friend, foe);
        table.UntilNextTurnOf(hero);
        Assert.Equal("foe 1000", Whose(Attacks(table, foe, Hits)));
    }

    /// <summary>Nothing of it goes past the rod to the others (L6): not what Electrocute would carry on to them, nor what comes with a defeat; so their guards aren't asked.</summary>
    [Fact]
    public void NothingGoesPastARod()
    {
        foreach (var (spell, hp, struck) in new[]
        {
            (Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies)), 5000, "friend 500"),
            (Casts(Spell.Enemy, Strikes(SpellPart.Target), Strikes(SpellPart.OtherEnemies, 50) with { When = new() { Defeated = true } }), 300, "friend 300"),
        })
        {
            var (hero, friend, foe) = (Hero(), Friend(), Foe());
            var table = Behind(Casts(Spell.Nobody), spell with { Element = "lightning" }, null, hero, friend, foe);
            Bear(hero, Bearing("soaked"), Guarding());
            Bear(friend, Bearing("soaked"), For(9, new BattleEffect.DrawSpells(["lightning"], -50, 0), "rod"));
            Hurt(friend, hp);
            Assert.Equal((struck, "soaked, Test"), (Whose(Attacks(table, spell.Target == Spell.Enemy ? hero : null, Hits)), Borne(hero)));
        }
    }

    /// <summary>Of two rods the one a spell is aimed at has it, else the first in the battle's order. Lament's second enemy is none then: all of it strikes the rod, once.</summary>
    [Fact]
    public void OneRodHasItAll()
    {
        var bolt = Casts(Spell.Enemy, Strikes(SpellPart.Target)) with { Element = "lightning" };
        string Of(Func<Fighter, Fighter, Fighter, Fighter> aims, out int drawn)
        {
            var (hero, friend, third, foe) = (Hero(), Friend(), Friend(id: "third"), Foe());
            var table = Behind(Casts(Spell.Nobody), bolt, null, hero, friend, third, foe);
            foreach (var rod in new[] { friend, third })
                Bear(rod, For(9, new BattleEffect.DrawSpells(["lightning"], -50, 0), "rod"));
            var happened = Attacks(table, aims(hero, friend, third), Hits);
            drawn = happened.OfType<SpellDrawn>().Count();
            return Whose(happened);
        }
        Assert.Equal(("friend 500", 1), (Of((hero, _, _) => hero, out var drawn), drawn));
        Assert.Equal(("third 500", 0), (Of((_, _, third) => third, out drawn), drawn));
        var (hero, friend, third, foe) = (Hero(), Friend(), Friend(id: "third"), Foe(worn: Holding(Lament)));
        var table = Behind(Known("lightning-rod-lightning-support"), bolt, friend, hero, friend, third, foe);
        var happened = table.Do(battle => battle.Cast(Attack, hero, third), Hits);
        Assert.Equal(("friend", 0, 1), (string.Join(" ", happened.OfType<HpLost>().Select(lost => lost.Fighter)), happened.OfType<SpellCarried>().Count(), happened.OfType<SpellDrawn>().Count()));
    }

    /// <summary>A rod that names no element draws every spell. What isn't the spell's own damage is as it was: the blow of a weapon the spell strikes with.</summary>
    [Fact]
    public void ARodLessensTheSpellAlone()
    {
        foreach (var element in new[] { "none", "fire" })
        {
            var (hero, friend, foe) = (Hero(), Friend(), Foe());
            var table = Behind(Casts(Spell.Ally, new SpellPart.DrawSpells { To = SpellPart.Ally, Turns = 3, Percent = -20 }), Casts(Spell.Enemy, Strikes(SpellPart.Target)) with { Element = element }, friend, hero, friend, foe);
            Assert.Equal("friend 800", Whose(Attacks(table, hero, Hits)));
        }
        var (one, rod, striker) = (Hero(), Friend(), Foe(worn: Holding(ClassScenes.Sword)));
        var charged = Behind(Known("lightning-rod-lightning-support"), Casts(Spell.Enemy, new SpellPart.WeaponAttack { To = SpellPart.Target, WeaponPercent = 100 }) with { Element = "lightning" }, rod, one, rod, striker);
        Bare(rod);
        var power = charged.Battle.NumbersOf(striker, charged.Battle.LoadoutOf(striker).Primary).Power;
        double Dealt(double part) => CombatRules.Damage(power * part, charged.Battle.ValuesOf(rod).Armor);
        Assert.Equal($"friend {Dealt(1)} friend {Dealt(0.5)}", Whose(Attacks(charged, one, Hits, 0, 0.999)));
    }


    // ---------- One spell made weaker as a whole ----------

    /// <summary>
    /// Arcane Intercept: "The next enemy spell that targets them deals 50% less; lasts 3 turns or until it intercepts one": three missiles are one spell. A spell that misses leaves the ward (GM7-4's
    /// "does nothing").
    /// </summary>
    [Fact]
    public void AWardAgainstTheNextSpellHoldsForAllItsHits()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var missiles = Cheap(Casts(Spell.Enemy, Strikes(SpellPart.Target, times: 3)));
        var table = Behind(Known("arcane-intercept-basic-support"), missiles, friend, hero, friend, foe);
        Bear(friend, For(9, new BattleEffect.SpellsMissPercent(100), "hidden"));
        Assert.Equal("", Whose(Attacks(table, friend, Misses)));
        friend.Effects = [.. friend.Effects.Where(timed => timed.Key != "hidden")];
        Assert.Equal("hero 1000 hero 1000 hero 1000", Whose(Attacks(table, hero, Hits)));
        Assert.Equal("friend 500 friend 500 friend 500", Whose(Attacks(table, friend, Hits)));
        Assert.Equal((0, "friend 1000 friend 1000 friend 1000"), (friend.Effects.Count, Whose(Attacks(table, friend, Hits))));
    }

    /// <summary>Spellward Dome on every ally; L3: an enemy's spell at everybody uses up each ally's. A blow leaves it, and one for two spells holds for two.</summary>
    [Fact]
    public void ASpellAtEverybodyUsesUpEachOnesWard()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe(worn: Holding("weapon-forged-dagger-30-abdam-hfoak-hfque-s0")));
        var storm = Cheap(Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies), Strikes(SpellPart.AllEnemies, 50)));
        var table = Behind(Known("spellward-dome-basic-support"), storm, null, hero, friend, foe);
        table.Do(battle => battle.Happened(() => battle.StrikeWith(new(100, ["physical"], HitKind.Melee, foe, new(CauseKind.Item, "x", "Blade")), [hero], new())));
        Assert.Equal((1, 1), (hero.Effects.Count, friend.Effects.Count));
        Assert.Equal("hero 500 friend 500 hero 250 friend 250", Whose(Attacks(table, null, Hits, Hits)));
        Assert.Equal((0, 0), (hero.Effects.Count, friend.Effects.Count));
        (hero, foe) = (Hero(), Foe());
        table = Behind(Casts(Spell.Nobody, Lasts(SpellPart.Self, new IncomingAttackDamagePercent { Amount = -50, AttackKinds = ["spell"], Hits = 2 }, 3)), Cheap(Casts(Spell.Enemy, Strikes(SpellPart.Target, times: 2))), null, hero, foe);
        Assert.Equal(["hero 500 hero 500", "hero 500 hero 500", "hero 1000 hero 1000"], Enumerable.Range(0, 3).Select(_ => Whose(Attacks(table, hero, Hits))));
    }

    /// <summary>
    /// What a reaction of the spell carries on to the others is the spell's too (Electrocute's half to every other Soaked one): the ward lessens it, and has met one spell with all of it (L3); so
    /// where a spell is carried on by Lament.
    /// </summary>
    [Fact]
    public void WhatItsReactionsCarryOnIsTheSameSpell()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Behind(Known("spellward-dome-basic-support"), Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies)) with { Element = "lightning" }, null, hero, friend, foe);
        foreach (var one in new[] { hero, friend })
            Bear(one, Bearing("soaked"));
        // Each one's share is a half of what the other took, and half of that.
        Assert.Equal("hero 500 friend 125 friend 500 hero 125", Whose(Attacks(table, null, Hits, Hits)));
        Assert.Equal(("soaked, shocked", "soaked, shocked"), (Borne(hero), Borne(friend)));
        (hero, friend, foe) = (Hero(), Friend(), Foe(worn: Holding(Lament)));
        table = Behind(Casts(Spell.Nobody), Casts(Spell.Enemy, Strikes(SpellPart.Target)) with { Element = "lightning" }, null, hero, friend, foe);
        Bear(hero, Bearing("soaked"));
        Bear(friend, Bearing("soaked"), Warding());
        var happened = table.Do(battle => battle.Cast(Attack, hero, friend), Hits, Hits);
        var whole = Losses(happened, "hero")[0].Amount;
        Assert.Equal([whole / 4, whole / 2], Losses(happened, "friend").Select(lost => lost.Amount));
        Assert.Equal("soaked, shocked", Borne(friend));
    }

    /// <summary>A hit of a spell that nobody casts now (what a coat or a worn thing throws) is a spell of its own; a spell that does no damage at all leaves the ward, and so does a weapon a spell strikes with.</summary>
    [Fact]
    public void WhatASpellWardCounts()
    {
        static int? Left(Fighter fighter) => Of<BattleEffect.Held>(fighter)?.Hits;
        var (hero, foe) = (Hero(), Foe());
        var table = CastScenes.Begun(Casts(Spell.Enemy), hero, foe);
        Bear(hero, Warding(2));
        Assert.Equal(("hero 500", 1), (Whose(table.Strike(HitOf(foe, "none"), hero)), Left(hero)));
        Assert.Equal(("hero 500", null), (Whose(table.Strike(HitOf(foe, "none"), hero)), Left(hero)));
        // Somebody whom Fire can't hurt.
        (hero, foe) = (Hero(Resisting("fire", 100)), Foe());
        table = Behind(Casts(Spell.Nobody), Casts(Spell.Enemy, Strikes(SpellPart.Target)) with { Element = "fire" }, null, hero, foe);
        Bear(hero, Warding(1));
        Assert.Equal((0, 1), (Damage(Attacks(table, hero, Hits), hero), Left(hero)));
        (hero, foe) = (Hero(), Foe(worn: Holding(ClassScenes.Sword)));
        table = Behind(Casts(Spell.Nobody), Casts(Spell.Enemy, new SpellPart.WeaponAttack { To = SpellPart.Target, WeaponPercent = 50 }), null, hero, foe);
        Bear(hero, Warding(1));
        Assert.Equal((2, 1), (Attacks(table, hero, Hits, 0, 0.999).OfType<HpLost>().Count(), Left(hero)));
    }


    // ---------- One hit, one debuff, one defeat ----------

    /// <summary>
    /// Aegis of Faith: "For 3 turns, the next hit that would deal more than 20% of their maximum HP deals nothing", "is turned aside entirely": nothing that comes with the hit takes hold either (GM7-103), and
    /// no chance is drawn for it. One that does so much and no more passes, and a barrier counts first and isn't spent.
    /// </summary>
    [Fact]
    public void AGreatHitDoesNothingOnce()
    {
        // The share of the maximum that a hit of 1000 is, and a little less.
        (string, int, double, bool) Of(double share, bool stops, double barrier = 0, bool again = false)
        {
            var (hero, foe) = (Hero(), Foe());
            Assert.Equal(FullHp, new Battle(Rules, [hero, foe]).ValuesOf(hero).MaxHp);
            var table = Behind(Aegis(100_000 / FullHp * share), Cheap(Casts(Spell.Enemy, Strikes(SpellPart.Target), Burns(SpellPart.Target))), hero, hero, foe);
            if (barrier > 0)
                Bear(hero, For(9, new BattleEffect.TimedBarrier(barrier), "barrier"));
            var happened = Attacks(table, hero, stops ? [Hits] : [Hits, Comes]);
            if (again)
                happened = Attacks(table, hero, Hits, Comes);
            var stopped = happened.OfType<HitStopped>().Count();
            Assert.Equal(stopped == 0, On(hero, "burning") is not null);
            return (Whose(happened), stopped, hero.BarrierTotal, Of<BattleEffect.HitGuard>(hero) is not null);
        }
        Assert.Equal(("", 1, 0, false), Of(0.99, true));
        Assert.Equal(("hero 1000", 0, 0, false), Of(0.99, true, again: true));
        Assert.Equal(("hero 1000", 0, 0, true), Of(1, false));
        Assert.Equal(("", 1, 0, false), Of(0, true));
        // 100 are taken by the barrier: 900 would be lost.
        Assert.Equal(("hero 900", 0, 0, true), Of(0.95, false, 100));
        Assert.Equal(("", 1, 100, false), Of(0.85, true, 100));
    }

    /// <summary>
    /// What a spell does to somebody after its hit on them comes with that hit: a slow, lost Action Points, a push, a buff ended, a status for everybody. Another hit of the spell strikes (the guard is used up),
    /// and what comes after that one takes hold. The others have all that is for them.
    /// </summary>
    [Fact]
    public void WhatComesWithAStoppedHitDoesNotTakeHold()
    {
        (string, string, string, int) Of(Spell spell, params double[] draws)
        {
            var (hero, friend, foe) = (Hero(), Friend(), Foe());
            var table = Behind(Casts(Spell.Nobody), spell, null, hero, friend, foe);
            Bear(hero, For(9, new BattleEffect.AttributePercent("luck", 10), "luck"), For(9, new BattleEffect.HitGuard(1), "aegis"));
            hero.Meter = friend.Meter = 500;
            var happened = Attacks(table, spell.Target == Spell.Enemy ? hero : null, draws);
            Assert.Single(happened.OfType<HitStopped>());
            string Has(Fighter one) => string.Join(" ", one.Effects.Where(timed => timed.Key != "luck").Select(timed => timed.Name).Prepend($"{one.Meter}").Concat(happened.OfType<LossAwaits>().Where(lost => lost.Fighter == one.Id).Select(lost => $"{lost.Amount} AP")));
            return (Whose(happened), Has(hero), Has(friend), hero.Effects.Count(timed => timed.Key == "luck"));
        }
        SpellPart[] Follow(string to) => [Slows(to), new SpellPart.ActionPoints { To = to, Amount = -1 }, new SpellPart.TurnMeter { To = to, Percent = -10 }, new SpellPart.Dispel { To = to }, Puts(to, "chilled")];
        Assert.Equal(("", "500", "500", 1), Of(Casts(Spell.Enemy, [Strikes(SpellPart.Target), .. Follow(SpellPart.Target)]), Hits));
        Assert.Equal(("friend 1000", "500", "400 Chilled Test Spell 1 AP", 1), Of(Casts(Spell.Nobody, [Strikes(SpellPart.AllEnemies), .. Follow(SpellPart.AllEnemies)]), Hits, Hits, Comes));
        // For everybody, after a hit at one alone.
        Assert.Equal(("", "500", "500 Chilled", 1), Of(Casts(Spell.Enemy, Strikes(SpellPart.Target), Puts(SpellPart.AllEnemies, "chilled")), Hits, Comes));
        // What came before the hit has taken hold, and the slow after the second of two comes with that.
        Assert.Equal(("", "500 Chilled", "500", 1), Of(Casts(Spell.Enemy, Puts(SpellPart.Target, "chilled"), Strikes(SpellPart.Target), Puts(SpellPart.Target, "soaked")), Hits, Comes));
        Assert.Equal(("hero 1000 hero 1000", "500 Test Spell", "500", 1), Of(Casts(Spell.Enemy, Strikes(SpellPart.Target, times: 3), Slows(SpellPart.Target)), Hits));
        Assert.Equal(("hero 500", "500 Chilled", "500", 1), Of(Casts(Spell.Enemy, Strikes(SpellPart.Target), Slows(SpellPart.Target), Strikes(SpellPart.Target, 50), Puts(SpellPart.Target, "chilled")), Hits, Comes));
        // A link onto somebody is for them as well.
        foreach (var guarded in new[] { false, true })
        {
            var (hero, foe) = (Hero(), Foe());
            var table = CastScenes.Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target), new SpellPart.Link { To = SpellPart.Self, Onto = SpellPart.Target, Turns = 3, Percent = 30 }), hero, foe);
            if (guarded)
                Bear(foe, For(9, new BattleEffect.HitGuard(1), "aegis"));
            table.Cast(foe, Hits);
            Assert.Equal(!guarded, Of<BattleEffect.Link>(hero) is not null);
        }
        // The caster gains by what was done, which is nothing, and by nothing else less.
        Assert.Equal(("foe 100", "500", "500", 1), Of(Casts(Spell.Enemy, Strikes(SpellPart.Target), new SpellPart.Drain { Percent = 50 }, Slows(SpellPart.Target)) with { HpPercent = 100.0 * 100 / FullHp }, Hits));
    }

    /// <summary>A hit turned aside sets off no reaction: none is told, the status it would have met stays, and nothing of it reaches the others.</summary>
    [Fact]
    public void AStoppedHitSetsOffNoReaction()
    {
        string Of(string element, string borne, bool guarded, params double[] draws)
        {
            var (hero, friend, foe) = (Hero(), Friend(), Foe());
            var table = Behind(Casts(Spell.Nobody), Casts(Spell.Enemy, Strikes(SpellPart.Target)) with { Element = element }, null, hero, friend, foe);
            foreach (var one in new[] { hero, friend })
                Bear(one, Bearing(borne));
            if (guarded)
                Bear(hero, For(9, new BattleEffect.HitGuard(1), "aegis"));
            var happened = Attacks(table, hero, draws);
            return $"{Whose(happened)}: {string.Join(" ", happened.OfType<ElementsReacted>().Select(reacted => reacted.Reaction.Name))}: {Borne(hero)}: {Borne(friend)}";
        }
        Assert.Equal("hero 1000 friend 500: Electrocute: soaked, shocked: soaked, shocked", Of("lightning", "soaked", false, Hits));
        Assert.Equal(": : soaked: soaked", Of("lightning", "soaked", true, Hits));
        Assert.Equal("hero 1400: Melt: : chilled", Of("fire", "chilled", false, Hits));
        Assert.Equal(": : chilled: chilled", Of("fire", "chilled", true, Hits));
        // What the reaction makes of the hit counts for its size.
        Assert.Equal((": : chilled", "hero 1000: : "), (Large(1400 - 1, "chilled"), Large(1400, null)));

        string Large(double most, string? borne)
        {
            var (hero, foe) = (Hero(), Foe());
            var table = Behind(Casts(Spell.Nobody), Casts(Spell.Enemy, Strikes(SpellPart.Target)) with { Element = "fire" }, null, hero, foe);
            Bear(hero, For(9, new BattleEffect.HitGuard(most * 100 / FullHp), "aegis"));
            if (borne is not null)
                Bear(hero, Bearing(borne));
            var happened = Attacks(table, hero, Hits);
            return $"{Whose(happened)}: {string.Join(" ", happened.OfType<ElementsReacted>().Select(reacted => reacted.Reaction.Name))}: {string.Join(" ", hero.Effects.Where(timed => timed.Key != "aegis").Select(timed => timed.Name))}";
        }
    }

    /// <summary>A spell that is turned aside has struck at somebody all the same: they answer it, and nothing comes that waits for its caster's hits. Another strike of it comes, one with the weapon too.</summary>
    [Theory]
    [InlineData(false, "foe 1000 foe 50 hero 70 foe 5 foe 50 hero 70")]
    [InlineData(true, "hero 70 foe 5 foe 50 hero 70")]
    public void AStoppedHitIsAnswered(bool guarded, string lost)
    {
        var (hero, foe) = (Hero(), Foe());
        var table = CastScenes.Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target), new SpellPart.WeaponAttack { To = SpellPart.Target }), hero, foe);
        Bear(hero, Laid(Waits(At.Hits, Strikes(SpellPart.Other, 5)), "hero"));
        Bear(foe, Laid(Waits(At.Struck, Strikes(SpellPart.Other, 7)), "foe"));
        if (guarded)
            Bear(foe, For(9, new BattleEffect.HitGuard(1), "aegis"));
        Assert.Equal(lost, Whose(table.Cast(foe, Hits, 0, 0.999)));
    }

    /// <summary>What a reaction carries on is a hit of its own on each: Electrocute's share that is turned aside Shocks nobody, and the spell does to them what else it does.</summary>
    [Fact]
    public void AReactionsShareMayBeTurnedAside()
    {
        foreach (var guarded in new[] { false, true })
        {
            var (hero, friend, foe) = (Hero(), Friend(), Foe());
            var table = Behind(Casts(Spell.Nobody), Casts(Spell.Enemy, Strikes(SpellPart.Target), Slows(SpellPart.AllEnemies)) with { Element = "lightning" }, null, hero, friend, foe);
            foreach (var one in new[] { hero, friend })
                Bear(one, Bearing("soaked"));
            if (guarded)
                Bear(friend, For(9, new BattleEffect.HitGuard(1), "aegis"));
            Assert.Equal(guarded ? "hero 1000" : "hero 1000 friend 500", Whose(Attacks(table, hero, Hits)));
            Assert.Equal((true, !guarded, true), (On(hero, "shocked") is not null, On(friend, "shocked") is not null, friend.Effects.Any(timed => timed.Effect is BattleEffect.AttributePercent)));
        }
    }

    /// <summary>
    /// A blow that is turned aside brings nothing of its weapon, of what its striker wears and is, and of a charge, which waits for the next that hits. Whoever was struck at answers. The off hand's is a blow of
    /// its own.
    /// </summary>
    [Fact]
    public void AStoppedBlowBringsNothingOfItsWeapon()
    {
        // Each does something with a blow that hits, hurt or not: the weapon takes Armor, a passive poisons the one struck and gives its bearer a Blood Supply, a spell waits for the striker's hits.
        ClassKit kit = new()
        {
            Passives = [new() { Id = "test:venom", Name = "Venom", Triggers = [new() { When = ClassTrigger.Hit, Effects =
                [new() { Recipient = AppliedEffect.Target, Effect = new ClassPoison { Amount = 10 }, DurationTurns = 2 }, new() { Recipient = AppliedEffect.Self, Effect = new GainBloodSupplies { Amount = 1 } }] }] }],
        };
        foreach (var guarded in new[] { false, true })
        {
            var (hero, foe) = (Hero(worn: Holding(Fletcher)), Foe());
            var table = CastScenes.Begun(RulesWith(new Dictionary<string, Spell>(), classes: sheet => sheet.GearOrEmpty.Equipment.PrimaryHand is null ? ClassKit.None : kit), hero, foe);
            Bear(hero, new TimedEffect("edge", "Edge", new BattleEffect.Charge(new() { To = SpellPart.Self, Percent = 100, Attacks = 1 }, new("none", 1000, 10, 0)) { Left = 1 }), Laid(Waits(At.Hits, Strikes(SpellPart.Other)), "hero") with { Key = "hits" });
            // It has struck, so nobody answers a miss.
            Bear(foe, Laid(Waits(At.Struck, Strikes(SpellPart.Other, 7)), "foe"), Laid(Waits(At.Missed, Strikes(SpellPart.Other, 3)), "foe") with { Key = "missed" }, new TimedEffect("trap", "Gravity Well", new BattleEffect.Trap(TrapKind.GravityWell, 1)));
            if (guarded)
                Bear(foe, For(9, new BattleEffect.HitGuard(0), "aegis"));
            var happened = table.Do(battle => battle.Attack(foe), 0, 0.999);
            Assert.Equal((guarded ? 1 : 0, guarded ? 0 : 1, guarded), (happened.OfType<HitStopped>().Count(), hero.Classes.BloodSupplies, Of<BattleEffect.Charge>(hero) is not null));
            Assert.Single(happened.OfType<TrapSprung>());
            Assert.Equal(guarded ? "Waiting, Waiting" : "Waiting, Waiting, Exalted Fletcher, Venom", Borne(foe));
            Assert.Equal(guarded ? ["hero 70"] : ["foe 1000", "foe 1000", "hero 70"], happened.OfType<HpLost>().Where(lost => lost.Cause.Kind == CauseKind.Spell).Select(lost => $"{lost.Fighter} {lost.Amount}"));
            if (guarded)
                Assert.Equal(2, table.Do(battle => battle.Attack(foe), 0, 0.999).OfType<HpLost>().Count(lost => lost is { Fighter: "foe", Cause.Kind: CauseKind.Spell }));
        }
    }

    /// <summary>A spell that strikes with the weapon: what it adds to the blow, and what it does to the one struck after it, come with the blow. What it adds may be turned aside by itself.</summary>
    [Fact]
    public void WhatASpellAddsToAStoppedBlowDoesNotCome()
    {
        (List<double> Lost, string Borne) Of(double? guard)
        {
            var (hero, foe) = (Hero(), Foe());
            var table = CastScenes.Begun(Casts(Spell.Enemy, new SpellPart.WeaponAttack { To = SpellPart.Target, WeaponPercent = 1000 }, Slows(SpellPart.Target)), hero, foe);
            if (guard is { } most)
                Bear(foe, For(9, new BattleEffect.HitGuard(most), "aegis"));
            return ([.. table.Cast(foe, Hits, 0, 0.999).OfType<HpLost>().Select(lost => lost.Amount)], Borne(foe));
        }
        var (lost, borne) = Of(null);
        Assert.Equal((2, true, "Test Spell"), (lost.Count, lost[1] > lost[0], borne));
        var (none, both) = (Of(0), Of(lost[0] * 100 / FullHp));
        Assert.Equal((0, ""), (none.Lost.Count, none.Borne));
        // One that lets the blow pass and no more.
        Assert.Equal((lost[0], ""), (both.Lost.Single(), both.Borne));
    }

    /// <summary>A later strike of a spell may be turned aside with what it brings, and a spell that was carried on by Lament burns whom it struck, not the one it was turned aside from.</summary>
    [Fact]
    public void WhatComesLaterMayBeTurnedAsideToo()
    {
        var (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        var table = CastScenes.Begun(Casts(Spell.Nobody, Waits(At.TurnStart, Strikes(SpellPart.AllEnemies), Slows(SpellPart.AllEnemies), Puts(SpellPart.AllEnemies, "soaked"))), hero, foe, other);
        table.Cast();
        Bear(foe, For(9, new BattleEffect.HitGuard(1), "aegis"));
        Assert.Equal("other 1000", Whose(table.UntilNextTurnOf(hero, Hits, Hits, Comes)));
        Assert.Equal(("", "soaked, Test Spell"), (Borne(foe), Borne(other)));

        (hero, foe, other) = (Hero(worn: Holding(Lament)), Foe(), Foe(id: "other"));
        table = CastScenes.Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target), Puts(SpellPart.AllEnemies, "burning") with { SharePercent = 10 }), hero, foe, other);
        hero.Effects = [];
        Bear(foe, For(9, new BattleEffect.HitGuard(1), "aegis"));
        table.Do(battle => battle.Cast(Id, foe, other), Hits, Hits, Comes);
        Assert.Equal(("", "burning"), (Borne(foe), Borne(other)));
    }

    /// <summary>What isn't a hit, and a friend's, doesn't meet it: burning at the start of the turn is lost.</summary>
    [Fact]
    public void AGreatHitsGuardWaitsForAnEnemysHit()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Behind(Aegis(0), Casts(Spell.Enemy, Strikes(SpellPart.Target)), hero, hero, foe);
        Bear(hero, Bearing("burning", 500) with { By = "foe" });
        Assert.Equal(500, Damage(table.UntilNextTurnOf(hero), hero));
        Assert.NotNull(Of<BattleEffect.HitGuard>(hero));
        Assert.Equal("hero 1000", Whose(table.Strike(HitOf(hero, "none"), hero)));
        Assert.NotNull(Of<BattleEffect.HitGuard>(hero));
    }

    /// <summary>"Would deal": what the bearer itself would lose. A barrier counts only where the hit meets it, and what a Connected Balancer hands on isn't among it; as much as the share is no more.</summary>
    [Fact]
    public void WhatAHitWouldTakeIsTheBearersOwnLoss()
    {
        string Of(double most, double power = 1000, bool past = false, double barrier = 0, string? armor = null, bool cord = false, double bond = 0)
        {
            var (hero, friend, foe) = (Hero(worn: new() { Armor = armor, Artifact1 = cord ? "artifact-warding-cord-artifact" : null }), Friend(), Foe());
            var table = Behind(Casts(Spell.Nobody), Casts(Spell.Enemy, Strikes(SpellPart.Target, power / 10) with { Ignores = past ? [SpellPart.Barriers] : null }), null, hero, friend, foe);
            Bear(hero, For(9, new BattleEffect.HitGuard(most * 100 / hero.MaxHp!.Value), "guard"));
            if (barrier > 0)
                Bear(hero, For(9, new BattleEffect.TimedBarrier(barrier), "barrier"));
            if (bond > 0)
                Bear(hero, For(9, new BattleEffect.Link("friend", bond, null, true), "bond"));
            var happened = Attacks(table, hero, Hits);
            Assert.Equal(cord && happened.OfType<HpLost>().Any(), hero.Tally.Once.Contains(FighterTally.FirstHitSoftened));
            return Whose(happened);
        }
        Assert.Equal(("hero 600", ""), (Of(950, barrier: 400), Of(950, past: true, barrier: 400)));
        const string Balancer = "armor-masterwork-connected-balancer-40-bbmyt-abslk-abbor-s1";
        Assert.Equal(("friend 500 hero 500", ""), (Of(500, armor: Balancer), Of(499, armor: Balancer)));
        // Nor is what a Warding Cord softens, nor what a bond moves to an ally; where the hit does nothing the cord keeps for the next.
        Assert.Equal(("hero 750", ""), (Of(750, cord: true), Of(749, cord: true)));
        Assert.Equal(("hero 500 friend 500", ""), (Of(500, bond: 50), Of(499, bond: 50)));
        Assert.Equal(("hero 375 friend 375", ""), (Of(375, cord: true, bond: 50), Of(374, cord: true, bond: 50)));
        // 101 are 0.26888…% of the maximum, which a computer makes 100.99999999999999 of.
        Assert.Equal(FullHp * (101 * 100 / FullHp) / 100, 100.99999999999999);
        Assert.Equal(("hero 101", ""), (Of(101, 101), Of(100.9, 101)));
    }

    /// <summary>Tide Ward: "Washes away one debuff and, for 3 turns, the next one that would take hold."</summary>
    [Fact]
    public void TheNextDebuffIsWashedAway()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Begun(Known("tide-ward-water-support"), Cheap(Casts(Spell.Enemy, Puts(SpellPart.Target, "chilled"), Slows(SpellPart.Target), Puts(SpellPart.Target, "blessed") with { Percent = 10 })), hero, friend, foe);
        Bear(friend, Bearing("bleeding"), Bearing("burning"));
        var happened = table.Do(battle => battle.Cast(Ward, friend));
        Assert.Equal(("burning", "bleeding, Tide Ward"), (happened.OfType<EffectCured>().Single().Effect.Name, Borne(friend)));
        table.UntilNextTurnOf(foe);
        happened = Attacks(table, friend, Hits, Comes, Comes);
        var washed = happened.OfType<EffectCured>().Single();
        Assert.Equal(("friend", "Chilled", new Cause(CauseKind.Effect, $"spell:{Ward}", "Tide Ward")), (washed.Fighter, washed.Effect.Name, washed.Cause));
        // The one after it takes hold, and what is good never met it.
        Assert.Equal("bleeding, blessed, Test Spell", Borne(friend));
    }

    /// <summary>Whatever does harm is a debuff: a stun, less Armor, a mark. One a cure can't take holds and leaves the ward; one the immune are spared doesn't use it up.</summary>
    [Fact]
    public void WhatACureTakesIsWashedAway()
    {
        (string, bool) Of(SpellPart part, params BattleEffect[] bearing)
        {
            var (hero, foe) = (Hero(), Foe());
            var table = Behind(Known("tide-ward-water-support"), Casts(Spell.Enemy, part), hero, hero, foe);
            Bear(hero, [.. bearing.Select((effect, at) => For(9, effect, $"own {at}"))]);
            Attacks(table, hero, part is SpellPart.PutStatus ? [Hits, Comes] : [Hits]);
            return (string.Join(", ", hero.Effects.Where(timed => timed.Key == $"spell:{Attack}" || timed.Effect is BattleEffect.Status).Select(timed => timed.Name)), Of<BattleEffect.DebuffGuard>(hero) is not null);
        }
        Assert.Equal(("", false), Of(Lasts(SpellPart.Target, new StunFor(), 1)));
        Assert.Equal(("", false), Of(Lasts(SpellPart.Target, new HealingDisabled(), 1)));
        Assert.Equal(("", false), Of(Lasts(SpellPart.Target, new DefensePercent { Target = "armor", Amount = -5 }, 1)));
        Assert.Equal(("", false), Of(new SpellPart.Link { To = SpellPart.Target, Onto = SpellPart.OtherEnemies, Percent = 30, Turns = 3 }));
        Assert.Equal(("", true), Of(Burns(SpellPart.Target), new BattleEffect.StatusWard(["burning"])));
        Assert.Equal(("Burning", true), Of(Burns(SpellPart.Target) with { Ignores = [SpellPart.Cures] }));
        Assert.Equal(("Test Spell", true), Of(Lasts(SpellPart.Target, new DefensePercent { Target = "armor", Amount = 5 }, 1)));
    }

    /// <summary>A Chill that would be the third, which makes Frozen of them, is washed away as the Chill it is: the two that are there stay.</summary>
    [Fact]
    public void AStatusIsWashedAwayBeforeItBecomesAnother()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Behind(Known("tide-ward-water-support"), Casts(Spell.Enemy, Puts(SpellPart.Target, "chilled")), hero, hero, foe);
        Bear(hero, new TimedEffect("status:chilled", "Chilled", new BattleEffect.Status("chilled", Rules.Elements.Statuses["chilled"], 2, 1, 0, [])) { Ends = 9 });
        var happened = Attacks(table, hero, Hits, Comes);
        Assert.Equal(("Chilled", "chilled x2"), (happened.OfType<EffectCured>().Single().Effect.Name, Borne(hero)));
    }


    /// <summary>Dawn Shelter: "For 2 turns, the first blow that would defeat them leaves them at 1 HP instead and heals them for [X]", for its caster's doing.</summary>
    [Fact]
    public void OneDefeatIsKeptOff()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Behind(DawnShelter, Cheap(Casts(Spell.Enemy, Strikes(SpellPart.Target))), friend, hero, friend, foe);
        Hurt(friend, 300);
        var happened = Attacks(table, friend, Hits);
        var laid = new Cause(CauseKind.Effect, $"spell:{Ward}", "Dawn Shelter");
        Assert.Equal([new Saved("friend", 1, laid)], happened.OfType<Saved>());
        Assert.Equal([new HpRestored("friend", 1000, laid, "hero")], happened.OfType<HpRestored>());
        Assert.Equal((1001, 0), (friend.Sheet.Hp, friend.Effects.Count));
        // Once.
        Hurt(friend, 300);
        happened = Attacks(table, friend, Hits);
        Assert.Equal((false, 1), (friend.Alive, happened.OfType<Fell>().Count()));
    }

    /// <summary>An Undying Draught saves before it and isn't used up, so the ward waits; a Phoenix Tonic only comes after it. What burns kills no more than a blow (GM7-109).</summary>
    [Fact]
    public void WhatSavesFirstLeavesTheRest()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Behind(DawnShelter, Cheap(Casts(Spell.Enemy, Strikes(SpellPart.Target))), hero, hero, foe);
        Bear(hero, For(9, new BattleEffect.Undying(0), "draught"));
        Hurt(hero, 300);
        Attacks(table, hero, Hits);
        Assert.Equal((1, true), (hero.Sheet.Hp, Of<BattleEffect.DeathGuard>(hero) is not null));
        hero.Effects = [.. hero.Effects.Where(timed => timed.Key != "draught"), For(9, new BattleEffect.RiseAgain(50), "tonic"), Bearing("burning", 700)];
        Assert.Equal([1], table.UntilNextTurnOf(hero).OfType<Saved>().Select(saved => saved.Hp));
        Assert.Equal((1001, false, true), (hero.Sheet.Hp, Of<BattleEffect.DeathGuard>(hero) is not null, Of<BattleEffect.RiseAgain>(hero) is not null));
    }

    // ---------- Damage that goes to others ----------

    /// <summary>
    /// Sunfire Brand: "for 3 turns it Burns, and every time it takes Fire damage, every other enemy takes 30% of it": its Burning's too, lowered by each one's own resistance (GM5-9), and
    /// not by its caster's bonuses again; no other element's.
    /// </summary>
    [Fact]
    public void ABrandCarriesFireDamageToTheOthers()
    {
        var (hero, foe, other, third) = (Hero(), Foe(), Foe(id: "other"), Foe(new() { Resistances = new Dictionary<string, double> { ["fire"] = 50 } }, id: "third"));
        var table = CastScenes.Begun(Known("sunfire-brand-fire-damage"), hero, foe, other, third);
        Bear(hero, For(99, new BattleEffect.DamagePercent(100), "stronger"));
        // Its own hit comes before the brand.
        Assert.Equal("foe 2000", Whose(table.Cast(foe, Hits, Comes)));
        Assert.Equal((new BattleEffect.Link(null, 30, null, false) { Linked = false } with { Elements = Of<BattleEffect.Link>(foe)!.Elements }, "fire"), (Of<BattleEffect.Link>(foe), string.Join(" ", Of<BattleEffect.Link>(foe)!.Elements!)));
        var burns = table.UntilNextTurnOf(foe).OfType<HpLost>().ToList();
        Assert.Equal("foe 300 other 90 third 45", string.Join(" ", burns.Select(lost => $"{lost.Fighter} {lost.Amount}")));
        Assert.Equal(("hero", "Sunfire Brand", "fire"), (burns[1].By, burns[1].Cause.Name, burns[1].Element));
        // Another's hit is carried as well, of its element alone.
        double[] Struck(string element) => [.. table.Strike(HitOf(hero, element), foe).OfType<HpLost>().Select(lost => lost.Amount)];
        Assert.Equal([2000, 600, 300], Struck("fire"));
        Assert.Equal([2000], Struck("none"));
        // The others' own losses go nowhere.
        Assert.Equal([2000], table.Strike(HitOf(hero, "fire"), other).OfType<HpLost>().Select(lost => lost.Amount));
        // A share is whole, and of the HP that were there to lose: one who falls by it passes on no more.
        foe.Effects = [.. foe.Effects.Where(timed => timed.Effect is BattleEffect.Link)];
        Assert.Equal("foe 666 other 199 third 99", Whose(table.Strike(HitOf(hero, "fire", 333), foe)));
        Hurt(foe, 500);
        Assert.Equal("foe 500 other 150 third 75", Whose(table.Strike(HitOf(hero, "fire"), foe, NoArtifact)));
    }

    /// <summary>
    /// A share of a blow meets the others' Armor, one of a spell their resistance; of a weapon's two elements each has its part, in what is shared as in what is resisted. The weather is in the
    /// share already.
    /// </summary>
    [Fact]
    public void AShareMeetsWhatTheWholeWouldMeet()
    {
        string Of(Hit hit, IReadOnlyList<string>? elements, FighterTraits? traits = null, double armor = 0, string? weather = null)
        {
            var (hero, foe, other) = (Hero(), Foe(new() { BaseArmor = 0 }), Foe((traits ?? new()) with { BaseArmor = 0 }, id: "other"));
            var table = new Table(Rules, weather is null ? null : TestWeatherInBattle.Of(weather), hero, foe, other);
            Bare(foe);
            other.NaturalArmor = armor;
            Bear(foe, For(9, new BattleEffect.Link(null, 30, elements, false)) with { By = "hero" });
            return Whose(table.Strike(hit with { By = hero }, foe));
        }
        var (by, blade) = (Hero(), new Cause(CauseKind.Item, "x", "Blade"));
        Hit Blow(double second = 0) => new(1000, second > 0 ? ["physical", "fire"] : ["physical"], HitKind.Melee, by, blade) { SecondShare = second };
        Assert.Equal(("foe 1000 other 150", "foe 1000 other 300"), (Of(Blow(), null, armor: 50), Of(HitOf(by, "fire"), null, armor: 50)));
        // 40% of it is Fire: of that alone a Fire link shares, and a half of that is resisted in a share of all.
        Assert.Equal(("foe 1000 other 120", "foe 1000 other 240"), (Of(Blow(40), ["fire"]), Of(Blow(40), null, Resisting("fire", 50))));
        Assert.Equal("foe 1150 other 345", Of(HitOf(by, "fire"), ["fire"], weather: "drought"));
    }

    /// <summary>One that an ally laid on an ally, or nobody who is known, goes to their own side.</summary>
    [Theory]
    [InlineData("hero")]
    [InlineData(null)]
    public void ALinkAmongAlliesStaysAmongThem(string? by)
    {
        var (hero, friend, foe, other) = (Hero(), Friend(), Foe(), Foe(id: "other"));
        var table = new Table(hero, friend, foe, other);
        Bear(friend, For(9, new BattleEffect.Link(null, 30, null, false)) with { By = by });
        Assert.Equal("friend 1000 hero 300", Whose(table.Strike(HitOf(foe, "none"), friend)));
    }

    /// <summary>
    /// Superconductor: "Lightning damage to any of them also strikes all the others for 30%". GM7-69: every hit of a spell at all of them spreads, by the letter: with four of them each takes
    /// 90% more, with eight 210%. What was spread spreads no further, and its own first hit isn't shared.
    /// </summary>
    [Theory]
    [InlineData(4, 1900)]
    [InlineData(8, 3100)]
    public void ASuperconductorSharesEveryHit(int foes, double each)
    {
        var (hero, all) = (Hero(), Enumerable.Range(1, foes).Select(i => Foe(id: $"foe-{i}")).ToList());
        var table = CastScenes.Begun(RulesWith(new Dictionary<string, Spell> { [Ward] = Known("superconductor-lightning-damage"), [Attack] = Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies)) with { Element = "lightning" } }), [hero, .. all]);
        double[] none = [.. all.Select(_ => Hits)];
        var happened = table.Do(battle => battle.Cast(Ward, null), none);
        Assert.All(all, foe => Assert.Equal((1000, true), (Damage(happened, foe), Of<BattleEffect.Link>(foe)!.Linked)));
        table.UntilNextTurnOf(hero);
        happened = Attacks(table, null, none);
        Assert.All(all, foe => Assert.Equal(each, Damage(happened, foe)));
        Assert.Equal(foes * foes, happened.OfType<HpLost>().Count());
    }

    /// <summary>"Any of them": one who came later, or whose link is gone, is none of the linked; and one alone has nobody to pass it to.</summary>
    [Fact]
    public void OnlyTheLinkedShareWithEachOther()
    {
        var (hero, foe, other, third) = (Hero(), Foe(), Foe(id: "other"), Foe(id: "third"));
        var table = CastScenes.Begun(Known("superconductor-lightning-damage"), hero, foe, other, third);
        table.Cast(null, Hits, Hits, Hits);
        third.Effects = [];
        Assert.Equal("foe 1000 other 300", Whose(table.Strike(HitOf(hero, "lightning"), foe)));
        Assert.Equal("third 1000", Whose(table.Strike(HitOf(hero, "lightning"), third)));
        // Nor is one whom another spell linked with somebody else.
        Bear(third, For(9, new BattleEffect.Link(null, 30, null, false) { Linked = true }, "another"));
        Assert.Equal("foe 1000 other 300", Whose(table.Strike(HitOf(hero, "lightning"), foe)));
        // (The fall draws what it leaves.)
        Hurt(other, 0);
        Assert.Equal("foe 1000", Whose(table.Strike(HitOf(hero, "lightning"), foe, NoArtifact)));
    }

    /// <summary>Blood Link: "for 3 turns: 30% of the damage you take is also dealt to it": of the HP that are lost (what a barrier takes isn't), whoever does it; what that one takes doesn't come back.</summary>
    [Fact]
    public void ALinkDealsAShareToTheEnemyItIsTiedTo()
    {
        var (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        var table = Begun(BloodLink, Casts(Spell.Enemy, Strikes(SpellPart.Target)), hero, foe, other);
        table.Do(battle => battle.Cast(Ward, foe), Hits);
        Bear(hero, For(9, new BattleEffect.TimedBarrier(400), "barrier"));
        Bear(foe, For(9, new BattleEffect.Link("hero", 30, null, false), "their own"));
        table.UntilNextTurnOf(other);
        var happened = Attacks(table, hero, Hits);
        Assert.Equal("hero 600 foe 180", Whose(happened));
        Assert.Equal(("hero", $"spell:{Ward}"), (Losses(happened, "foe")[0].By, Losses(happened, "foe")[0].Cause.Id));
        // One that misses ties nobody, and a fallen one takes nothing.
        Hurt(foe, 0);
        Assert.Equal("hero 1000", Whose(table.Strike(HitOf(other, "none"), hero, NoArtifact)));
        var (caster, target) = (Hero(), Foe());
        Bear(target, For(9, new BattleEffect.SpellsMissPercent(100), "hidden"));
        Begun(BloodLink, Casts(Spell.Enemy), caster, target).Do(battle => battle.Cast(Ward, target), Misses);
        Assert.Empty(caster.Effects);
        // Nor does one a guard swallows.
        (caster, target) = (Hero(), Foe());
        Bear(target, For(9, new BattleEffect.SpellGuard(0, 0), "guard"));
        Begun(BloodLink, Casts(Spell.Enemy), caster, target).Do(battle => battle.Cast(Ward, target));
        Assert.Empty(caster.Effects);
    }

    /// <summary>A share says that it is one, of a brand as of a bond, also where it ends the battle and the link is gone with it; what the one struck loses says nothing of it.</summary>
    [Fact]
    public void AShareSaysThatItIsOne()
    {
        static string Shares(IEnumerable<BattleEvent> happened) => string.Join(" ", happened.OfType<HpLost>().Select(lost => $"{lost.Fighter} {lost.Shared}"));
        var (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        var table = new Table(hero, foe, other);
        Bear(foe, For(9, new BattleEffect.Link(null, 30, null, false)) with { By = "hero" });
        Assert.Equal("foe False other True", Shares(table.Strike(HitOf(hero, "none"), foe)));
        Hurt(foe, 1000);
        Hurt(other, 200);
        Assert.Equal("foe False other True", Shares(table.Strike(HitOf(hero, "none"), foe, NoArtifact, NoArtifact)));
        Assert.Equal((BattleOutcome.Victory, 0), (table.Battle.Outcome, foe.Effects.Count));
        (hero, var friend, foe) = (Hero(), Friend(), Foe());
        table = new Table(hero, friend, foe);
        Bear(friend, For(9, new BattleEffect.Link("hero", 50, null, true)));
        Assert.Equal("friend False hero True", Shares(table.Strike(HitOf(foe, "none"), friend)));
    }

    /// <summary>One who has fallen takes no share and doesn't fall a second time.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NoShareGoesToTheFallen(bool moves)
    {
        var (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        var table = new Table(hero, foe, other);
        Bear(hero, For(9, new BattleEffect.Link("foe", 30, null, moves)));
        Hurt(foe, 1);
        Assert.Single(table.Strike(HitOf(hero, "none"), foe, NoArtifact).OfType<Fell>());
        var happened = table.Strike(HitOf(other, "none"), hero);
        Assert.Equal(("hero 1000", 0), (Whose(happened), happened.OfType<Fell>().Count()));
    }

    /// <summary>The others a brand strikes are those its caster reaches with what is for all enemies: not one who duels somebody else.</summary>
    [Fact]
    public void ABrandStrikesWhomItsCasterReaches()
    {
        var (hero, friend, foe, other, third) = (Hero(), Friend(), Foe(), Foe(id: "other"), Foe(id: "third"));
        var table = new Table(hero, friend, foe, other, third);
        Bear(foe, For(9, new BattleEffect.Link(null, 30, null, false)) with { By = "hero" });
        Bear(friend, For(9, new BattleEffect.Duel("other"), "duel"));
        Bear(other, For(9, new BattleEffect.Duel("friend"), "duel"));
        Assert.Equal("foe 1000 third 300", Whose(table.Strike(HitOf(hero, "none"), foe)));
    }

    /// <summary>A brand that comes back lies on its caster: one for a single enemy burns the others of their side, one that links all it reaches with each other reaches nobody else there.</summary>
    [Theory]
    [InlineData(Spell.Enemy, SpellPart.Target, "foe 1000 other 300")]
    [InlineData(Spell.Nobody, SpellPart.AllEnemies, "foe 1000")]
    public void ABrandThatComesBackLiesOnItsCaster(string target, string to, string struck)
    {
        var (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        var table = Behind(Known(Reversal), Casts(target, new SpellPart.Link { To = to, Onto = SpellPart.OtherEnemies, Turns = 3, Percent = 30 }), null, hero, foe, other);
        Attacks(table, target == Spell.Enemy ? hero : null);
        Assert.Equal((0, "Test Spell"), (hero.Effects.Count, Borne(foe)));
        Assert.Equal(struck, Whose(table.Strike(HitOf(hero, "none"), foe)));
    }

    /// <summary>A link onto somebody helps its bearer: no ward against debuffs washes it away. Two of one spell stand side by side if they go to others.</summary>
    [Fact]
    public void ALinkOntoSomebodyHelps()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Begun(Casts(Spell.Enemy, new SpellPart.Link { To = SpellPart.Self, Onto = SpellPart.Target, Turns = 3, Percent = 30 }, new SpellPart.Link { To = SpellPart.Self, Onto = SpellPart.OtherEnemies, Turns = 3, Percent = 10 }),
            Casts(Spell.Enemy), hero, friend, foe);
        Bear(hero, For(9, new BattleEffect.DebuffGuard(), "guard"));
        // (The one that goes to the bearer's own side does harm, and is washed away.)
        var washed = table.Do(battle => battle.Cast(Ward, foe), Hits).OfType<EffectCured>().Single();
        Assert.Equal((null, "foe"), (((BattleEffect.Link)washed.Effect.Effect).Onto, Of<BattleEffect.Link>(hero)!.Onto));
        table.UntilNextTurnOf(hero);
        table.Do(battle => battle.Cast(Ward, foe), Hits);
        Assert.Equal(["foe", null], hero.Effects.Select(timed => ((BattleEffect.Link)timed.Effect).Onto));
    }

    /// <summary>
    /// Sanguine Bond: "for 3 turns: half of the damage they take is moved to you instead": it arrives as it is, from whoever struck, and saves the one it was for if the rest doesn't kill. To one
    /// who has fallen nothing is moved, and one can't be bound to oneself.
    /// </summary>
    [Fact]
    public void ABondMovesDamage()
    {
        var (hero, friend, foe) = (Hero(new() { Resistances = new Dictionary<string, double> { ["fire"] = 50 } }), Friend(), Foe());
        var table = Behind(SanguineBond, Cheap(Casts(Spell.Enemy, Strikes(SpellPart.Target)) with { Element = "fire" }), friend, hero, friend, foe);
        Hurt(friend, 501);
        var happened = Attacks(table, friend, Hits);
        Assert.Equal(("friend 500 hero 500", 1), (Whose(happened), friend.Sheet.Hp));
        Assert.Equal(("foe", "Sanguine Bond", "fire"), (Losses(happened, "hero")[0].By, Losses(happened, "hero")[0].Cause.Name, Losses(happened, "hero")[0].Element));
        Hurt(friend, 5000);
        Hurt(hero, 0);
        Assert.Equal("friend 1000", Whose(Attacks(table, friend, Hits)));
        var alone = Hero();
        Begun(SanguineBond, Casts(Spell.Enemy), alone, Foe()).Do(battle => battle.Cast(Ward, alone));
        Assert.Empty(alone.Effects);
    }

    /// <summary>Two who are bound to each other, a Balancer's sharing among them, end: a share goes no further. All of a damage is the most that can be moved.</summary>
    [Fact]
    public void NoShareGoesFurther()
    {
        var (hero, friend, third, foe) = (Hero(), Friend(), Friend(id: "third"), Foe());
        var table = Begun(SanguineBond, Casts(Spell.Enemy, Strikes(SpellPart.Target)), hero, friend, third, foe);
        Bear(hero, For(9, new BattleEffect.Link("friend", 70, null, true), "a"), For(9, new BattleEffect.Link("third", 70, null, true), "b"), For(9, new BattleEffect.Link("foe", 10, null, false), "c"));
        Bear(friend, For(9, new BattleEffect.Link("hero", 70, null, true), "a"), For(9, new BattleEffect.Link(null, 50, null, false), "d"));
        Bear(third, For(9, new BattleEffect.Link("hero", 100, null, false), "a"));
        table.UntilNextTurnOf(foe);
        // 700 and what is left of the thousand: nothing is lost by the one struck, so nothing is passed on either.
        Assert.Equal("hero 0 friend 700 third 300", Whose(Attacks(table, hero, Hits)));
    }

    // ---------- What goes with a barrier ----------

    /// <summary>Bubble Shield: "no Burning while it holds": gone with the last of the barrier, or with its time.</summary>
    [Theory]
    [InlineData(400, true)]
    [InlineData(1000, false)]
    public void WhatABarrierBringsGoesWithIt(double strikes, bool holds)
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var bolt = Cheap(Casts(Spell.Enemy, Strikes(SpellPart.Target, strikes / 10), Burns(SpellPart.Target)));
        var table = Behind(Known("bubble-shield-water-support"), bolt, friend, hero, friend, foe);
        Assert.Equal((1000, true), (friend.BarrierTotal, friend.Effects.Select(timed => timed.With).SequenceEqual([null, $"friend spell:{Ward}"])));
        var happened = Attacks(table, friend, Hits, Comes);
        Assert.Equal((holds, !holds), (Of<BattleEffect.StatusWard>(friend) is not null, On(friend, "burning") is not null));
        Assert.Equal(holds ? [] : new[] { "Bubble Shield" }, happened.OfType<EffectEnded>().Select(ended => ended.Effect.Name));
        // Its time: both are over at the same turn.
        if (holds)
        {
            for (var turn = 0; turn < 2; turn++)
                table.UntilNextTurnOf(friend);
            Assert.Equal(2, friend.Effects.Count);
            table.UntilNextTurnOf(foe);
            table.UntilNextTurnOf(friend);
            Assert.Empty(friend.Effects);
        }
    }

    /// <summary>A second one stands beside it only where the rules have it so (the larger stays): the lesser brings nothing, the greater takes the place with all it has.</summary>
    [Fact]
    public void ALesserBarrierBringsNothing()
    {
        var (hero, foe) = (Hero(), Foe());
        SpellPart.Barrier With(double percent, string status) => new() { To = SpellPart.Self, Percent = percent, Turns = 3, While = [Lasts(SpellPart.Bearer, new StatusImmune { Statuses = [status] }) with { Turns = null }] };
        var table = CastScenes.Begun(Cheap(Casts(Spell.Nobody, With(100, "burning"), With(50, "chilled"))), hero, foe);
        table.Cast();
        Assert.Equal((1000, "burning"), (hero.BarrierTotal, string.Join(" ", hero.Effects.Select(timed => timed.Effect).OfType<BattleEffect.StatusWard>().SelectMany(ward => ward.Statuses))));
    }

    /// <summary>
    /// What it brings is laid by its own condition and chance, and for turns of its own where it says some, but never longer than the barrier stands. What the spell does beside it stands by itself.
    /// </summary>
    [Fact]
    public void WhatABarrierBringsIsAPartLikeAnother()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        static SpellPart.Lasting Gives(string attribute, int? turns = null) => Lasts(SpellPart.Bearer, new StatPercent { Target = attribute, Amount = 10 }) with { Turns = turns };
        static string Has(Fighter fighter) => string.Join(" ", fighter.Effects.Select(timed => timed.Effect).OfType<BattleEffect.AttributePercent>().Select(its => its.Attribute));
        var table = CastScenes.Begun(Casts(Spell.Nobody, new SpellPart.Barrier
        {
            To = SpellPart.AllAllies, Percent = 50, Turns = 2,
            While = [Gives("strength", 9), Gives("dexterity", 1), Gives("mind") with { When = new() { Status = "soaked" } }, Gives("luck") with { Chance = 50 }],
        }, Lasts(SpellPart.AllAllies, new DefensePercent { Target = "armor", Amount = 10 }, 9)), hero, friend, foe);
        Bear(friend, Bearing("soaked"));
        table.Cast(null, 0.49, 0.5);
        Assert.Equal(("strength dexterity luck", "strength dexterity mind"), (Has(hero), Has(friend)));
        Assert.Equal([null, null], new[] { hero, friend }.Select(one => one.Effects.Single(timed => timed.Effect is BattleEffect.DefensePercent).With));
        // One barrier is used up, and the other's company stays.
        table.Strike(HitOf(foe, "none", 500), friend);
        Assert.Equal(("strength dexterity luck", ""), (Has(hero), Has(friend)));
        table.UntilNextTurnOf(hero);
        Assert.Equal("strength luck", Has(hero));
        table.UntilNextTurnOf(hero);
        Assert.Equal((0, "Test Spell"), (hero.BarrierTotal, Borne(hero)));
    }

    /// <summary>What a barrier brings that waits for a step is passed over, and asks no luck: the barrier is given with all the rest.</summary>
    [Fact]
    public void WhatWaitsInABarrierIsPassedOver()
    {
        var (hero, foe) = (Hero(), Foe());
        SpellPart[] inside = [Lasts(SpellPart.Bearer, new DrainHealingPercent { Amount = 20 }) with { Chance = 50 }, Lasts(SpellPart.Bearer, new StatusImmune { Statuses = ["burning"] })];
        var table = CastScenes.Begun(RulesWith(new Dictionary<string, Spell> { [Id] = Casts(Spell.Nobody, new SpellPart.Barrier { To = SpellPart.Self, Percent = 50, Turns = 3, While = inside }) }, unfinished: true), hero, foe);
        table.Cast();
        Assert.Equal([new BattleEffect.TimedBarrier(500), hero.Effects[^1].Effect], hero.Effects.Select(timed => timed.Effect));
        Assert.IsType<BattleEffect.StatusWard>(hero.Effects[^1].Effect);
    }

    /// <summary>
    /// Ward of Light: "A barrier of [X] for 3 turns; while it holds they are Blessed, regaining 2% of their maximum HP at the start of each of their turns." Ranks in its strength and its duration count
    /// for what it brings as for itself, and with the last of it the blessing is over.
    /// </summary>
    [Theory]
    [InlineData(0, 0, "751 751 751 0")]
    [InlineData(5, 1, "1126 1126 1126 1126 0")]
    public void ABarrierThatBlesses(int strength, int duration, string healed)
    {
        (Table, Fighter, Fighter) Warded()
        {
            var (hero, friend, foe) = (Hero(), Friend(), Foe());
            Dictionary<string, Spell> spells = new() { [Ward] = WardOfLight, [Attack] = Casts(Spell.Enemy, Strikes(SpellPart.Target)) };
            var table = CastScenes.Begun(RulesWith(spells), hero, friend, foe);
            Knowing(hero, new KnownSpell { Id = Ward, Ranks = new Dictionary<string, int> { ["strength"] = strength, ["duration"] = duration } });
            Hurt(friend, 10000);
            table.Do(battle => battle.Cast(Ward, friend));
            Assert.Equal((1000, "Ward of Light, blessed"), (friend.BarrierTotal, Borne(friend)));
            return (table, friend, foe);
        }
        var (table, friend, foe) = Warded();
        Assert.Equal(healed, string.Join(" ", healed.Split(' ').Select(_ => Healed(table.UntilNextTurnOf(friend), "friend"))));
        Assert.Empty(friend.Effects);
        (table, friend, foe) = Warded();
        table.UntilNextTurnOf(foe);
        Attacks(table, friend, Hits);
        Assert.Equal((0, "", 0), (friend.BarrierTotal, Borne(friend), Healed(table.UntilNextTurnOf(friend), "friend")));
    }

    /// <summary>What a barrier brings may be on others too, and be a status: the barrier's end ends it on all. A dispel can't take it from the barrier.</summary>
    [Fact]
    public void WhatABarrierBringsMayBeOnOthers()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var ward = Casts(Spell.Nobody, new SpellPart.Barrier { To = SpellPart.Self, Percent = 50, Turns = 3, While = [Puts(SpellPart.AllAllies, "blessed", null) with { Percent = 10 }, Lasts(SpellPart.OtherAllies, new DefensePercent { Target = "armor", Amount = 10 }) with { Turns = null }] });
        var table = Behind(ward, Cheap(Casts(Spell.Enemy, new SpellPart.Dispel { To = SpellPart.Target, Amount = 9 }, Strikes(SpellPart.Target))), null, hero, friend, foe);
        Assert.Equal((2, 2), (hero.Effects.Count, friend.Effects.Count));
        Assert.All(friend.Effects.Concat(hero.Effects.Skip(1)), timed => Assert.Equal($"hero spell:{Ward}", timed.With));
        Assert.Empty(Attacks(table, friend, Hits).OfType<EffectDispelled>());
        Assert.Equal(2, friend.Effects.Count);
        Attacks(table, hero, Hits);
        Assert.Equal((0, 0), (hero.Effects.Count, friend.Effects.Count));
    }

    // ---------- No loss of Speed, and statuses that can't be put on somebody ----------

    /// <summary>
    /// Eye of the Gale: "For 3 turns every ally's Speed +15% and no effect can lower their Speed". GM7-24: Chilled, Soaked and Frozen take hold and take no Speed, laid before it as after it, and a slow that is there counts for
    /// nothing while it lasts; Frozen still stuns. Before it ends the Speed is what it was, after it the slow counts.
    /// </summary>
    [Theory]
    [InlineData("chilled", false)]
    [InlineData("chilled", true)]
    [InlineData("soaked", false)]
    [InlineData("soaked", true)]
    [InlineData("frozen", false)]
    [InlineData("frozen", true)]
    public void NothingSlowsWhoKeepsTheirSpeed(string status, bool before)
    {
        double SpeedOf(Battle battle, Fighter fighter) => battle.ValuesOf(fighter).Attributes.Speed;
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Begun(Known("eye-of-the-gale-wind-support"), Casts(Spell.Enemy), hero, friend, foe);
        var usual = SpeedOf(table.Battle, friend);
        if (before)
            table.Lay(foe, friend, status);
        var slowed = SpeedOf(table.Battle, friend);
        Assert.Equal(before, slowed < usual);
        table.Do(battle => battle.Cast(Ward, null));
        if (!before)
            table.Lay(foe, friend, status);
        Assert.NotNull(On(friend, status));
        var fast = SpeedOf(table.Battle, friend);
        Assert.Equal(Math.Ceiling(usual * 1.15), fast);
        // A slow, an attribute's own loss and a loss of all of them take nothing of it either; what is lost of the rest is lost.
        var strength = table.Battle.ValuesOf(friend).Attributes.Strength;
        Bear(friend, For(9, new BattleEffect.AttributePercent("speed", -30), "slow"), For(9, new BattleEffect.AttributePercent(null, -20), "all"));
        Assert.Equal(fast, SpeedOf(table.Battle, friend));
        Assert.True(table.Battle.ValuesOf(friend).Attributes.Strength < strength);
        Assert.Equal(status == "frozen" ? 1 : 0, table.UntilNextTurnOf(friend).OfType<TurnLost>().Count(lost => lost.Fighter == "friend"));
        friend.Effects = [.. friend.Effects.Where(timed => timed.Effect is not BattleEffect.Held)];
        Assert.InRange(SpeedOf(table.Battle, friend), 1, usual * 0.65);
    }

    /// <summary>Nor does what an enemy's presence lowers it by.</summary>
    [Fact]
    public void NoEnemysPresenceSlowsWhoKeepsTheirSpeed()
    {
        var hero = ClassScenes.Hero();
        var table = ClassScenes.Begun(hero, ClassScenes.Foe(ClassScenes.Aura(StandingEffect.AllEnemies, new StatPercent { Target = "speed", Amount = -50 })));
        double Speed() => table.Battle.ValuesOf(hero).Attributes.Speed;
        var slowed = Speed();
        hero.Effects = [For(9, new BattleEffect.Held(new SpeedLossImmune()), "gale")];
        Assert.Equal((30, 60), (slowed, Speed()));
    }

    /// <summary>Phoenix Mantle: "can't be set Burning, and any Chill or Frozen on them ends at once and can't return"; Cauterize, Grounding, Eternal Spring, Calm Within and Bubble Shield, each its own; every other status takes hold.</summary>
    [Theory]
    [InlineData("phoenix-mantle-fire-support", "burning chilled frozen")]
    [InlineData("cauterize-fire-support", "bleeding")]
    [InlineData("eternal-spring-water-support", "burning")]
    [InlineData("grounding-lightning-support", "shocked")]
    [InlineData("calm-within-wind-support", "off-balance")]
    [InlineData("bubble-shield-water-support", "burning")]
    public void SomeStatusesCantBePutOnSomebody(string spell, string none)
    {
        var refused = new List<string>();
        foreach (var status in Rules.Elements.Statuses.Keys)
        {
            var (hero, friend, foe) = (Hero(), Friend(), Foe());
            var table = Begun(Known(spell), Casts(Spell.Enemy, Puts(SpellPart.Target, status) with { Percent = 10 }), hero, friend, foe);
            table.Do(battle => battle.Cast(Ward, table.Battle.Rules.Spells.Spells[Ward].Target == Spell.Nobody ? null : friend));
            table.UntilNextTurnOf(foe);
            var happened = Attacks(table, friend, Hits, Comes);
            Assert.Equal(On(friend, status) is null, happened.OfType<EffectRefused>().Any());
            if (On(friend, status) is null)
                refused.Add(status);
        }
        Assert.Equal(none.Split(' ').Order(StringComparer.Ordinal), refused.Order(StringComparer.Ordinal));
    }

    /// <summary>A ward against a status ends none that is there (GM7-24's way): what a spell says it ends it ends by a part of its own.</summary>
    [Fact]
    public void AWardAgainstAStatusEndsNone()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = CastScenes.Begun(Casts(Spell.Nobody, Lasts(SpellPart.Self, new StatusImmune { Statuses = ["burning"] })), hero, foe);
        Bear(hero, Bearing("burning", 50));
        table.Cast();
        Assert.Equal("burning, Test Spell", Borne(hero));
    }

    // ---------- With what waits (step A10) and those who are called (step A14) ----------

    static At Waits(string at, params SpellPart[] then) => new() { To = SpellPart.Self, At = at, Turns = 9, Then = then };

    // Something that waits on somebody already, of a spell with a power of 1000.
    static TimedEffect Laid(At waits, string by, string element = "none", bool harms = false) =>
        new("waits", "Waiting", new BattleEffect.Trigger(waits, new(element, 1000, 10, 0)) { Harms = harms }) { Ends = 99, By = by };

    /// <summary>The first one's next spell is cast twice (Recursion), the second time with 60 % of its power.</summary>
    static Table Twice(Spell spell, params Fighter[] fighters)
    {
        var table = CastScenes.Begun(RulesWith(new Dictionary<string, Spell> { [Attack] = spell }), fighters);
        Bear(fighters[0], new TimedEffect("spell:recursion", "Recursion", new BattleEffect.NextSpell(new() { To = SpellPart.Self, RepeatPercent = 60, Turns = 2 }, 0)) { By = fighters[0].Id });
        return table;
    }

    /// <summary>
    /// To what guards somebody the second cast of a spell is a spell of its own: the first uses the guard up and the second strikes, or the second meets another. Two of a ward against two spells
    /// are gone, and the ward against one holds for the first alone.
    /// </summary>
    [Fact]
    public void TheSecondCastIsASpellOfItsOwn()
    {
        (string, int) Of(double[] draws, params TimedEffect[] bearing)
        {
            var (hero, foe) = (Hero(), Foe());
            var table = Twice(Casts(Spell.Enemy, Strikes(SpellPart.Target)), hero, foe);
            Bear(foe, bearing);
            var happened = Attacks(table, foe, draws);
            Assert.Single(happened.OfType<SpellRepeated>());
            return (Whose(happened), foe.Effects.Count);
        }
        Assert.Equal(("foe 600", 0), Of([Hits], Guarding()));
        Assert.Equal(("hero 600 foe 600", 0), Of([Hits], Guarding(60)));
        Assert.Equal(("hero 600 hero 360", 0), Of([], Guarding(60), Guarding(60) with { Key = "another" }));
        Assert.Equal(("foe 600", 0), Of([0.49, 0.5, Hits], For(9, new BattleEffect.Images(50, 2), "mirror")));
        Assert.Equal(("foe 500 foe 600", 0), Of([Hits, Hits], Warding()));
        Assert.Equal(("foe 500 foe 300", 0), Of([Hits, Hits], Warding(2)));
        Assert.Equal(("foe 500 foe 300", 1), Of([Hits, Hits], Warding(3)));
    }

    /// <summary>The rod draws each of the two casts that it stands for, and once it has fallen by the first the second goes where it was meant for. What nobody is left for isn't cast.</summary>
    [Fact]
    public void TheSecondCastLooksForTheRodAnew()
    {
        string Of(Spell spell, bool falls, bool another, params double[] draws)
        {
            var (hero, foe, rod, third) = (Hero(), Foe(), Foe(id: "rod"), Foe(id: "third"));
            var table = Twice(spell, hero, foe, rod, third);
            foreach (var one in another ? new[] { rod, third } : [rod])
                Bear(one, For(9, new BattleEffect.DrawSpells(null, 0, 0), "rod"));
            if (falls)
                Hurt(rod, 10);
            return string.Join(" ", Attacks(table, spell.Target == Spell.Enemy ? foe : null, draws).Select(one => one switch
            {
                SpellDrawn drawn => $"drawn:{drawn.Fighter}", SpellRepeated again => $"again:{again.Target}", HpLost lost => $"{lost.Fighter}:{lost.Amount}", _ => "",
            }).Where(told => told.Length > 0));
        }
        var (bolt, storm) = (Casts(Spell.Enemy, Strikes(SpellPart.Target)), Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies)));
        // What is aimed at somebody is aimed at the rod from then on.
        Assert.Equal("drawn:rod rod:1000 again:rod rod:600", Of(bolt, false, false, Hits, Hits));
        Assert.Equal("drawn:rod rod:10", Of(bolt, true, false, Hits, NoArtifact));
        Assert.Equal("drawn:rod rod:1000 drawn:rod again: rod:600", Of(storm, false, false, Hits, Hits));
        Assert.Equal("drawn:rod rod:10 again: foe:600 third:600", Of(storm, true, false, Hits, NoArtifact, Hits, Hits));
        Assert.Equal("drawn:rod rod:10 drawn:third again: third:600", Of(storm, true, true, Hits, NoArtifact, Hits));
        // The others are struck although the one it was aimed at has fallen; whom another rod has, alone.
        var spread = Casts(Spell.Enemy, Strikes(SpellPart.Target), Strikes(SpellPart.OtherEnemies, 50));
        Assert.Equal("drawn:rod rod:10 again:rod foe:300 third:300", Of(spread, true, false, Hits, NoArtifact, Hits, Hits));
        Assert.Equal("drawn:rod rod:10 drawn:third again:rod third:300", Of(spread, true, true, Hits, NoArtifact, Hits));
        // A strike that is drawn finds the rod alone, and nobody who doesn't meet its condition.
        var drawn = Casts(Spell.Enemy, Strikes(SpellPart.Target), Strikes(SpellPart.RandomEnemy, 50) with { When = new() { HpBelowPercent = 1 } });
        Assert.Equal("drawn:rod rod:10", Of(drawn, true, true, Hits, NoArtifact));
    }

    /// <summary>A spell that may be for an enemy or for an ally, and does nothing to enemies as it is cast at an ally, is no rod's.</summary>
    [Fact]
    public void ARodLeavesWhatIsForAnAlly()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = CastScenes.Begun(Casts(Spell.EnemyOrAlly, Strikes(SpellPart.Target), Heals(SpellPart.Ally)), hero, friend, foe);
        Bear(foe, For(9, new BattleEffect.DrawSpells(null, 0, 0), "rod"));
        Assert.DoesNotContain(table.Cast(friend), one => one is SpellDrawn);
    }

    /// <summary>
    /// GM7-82 with a guard: what the caster gets by the damage to both counts what the one who was struck lost; only where the spell misses both is there nothing. One that is kept off somebody gives them
    /// nothing of what comes by it either.
    /// </summary>
    [Fact]
    public void WhatComesByBothCountsWhomNoGuardKeptItFrom()
    {
        (string Lost, double Healed, string Borne) Of(Spell spell, bool first, bool second, params double[] draws)
        {
            var (hero, foe, other, third) = (Hero(worn: Holding(Lament)), Foe(), Foe(id: "other"), Foe(id: "third"));
            var table = CastScenes.Begun(spell, hero, foe, other, third);
            hero.Effects = [];
            Hurt(hero, 100);
            if (first)
                Bear(foe, Guarding());
            if (second)
                Bear(other, Guarding());
            var whole = table.Battle.NumbersFor(hero, Id)!.Power;
            var happened = table.Do(battle => battle.Cast(Id, foe, other), draws);
            return (string.Join(" ", happened.OfType<HpLost>().Select(lost => $"{lost.Fighter} {lost.Amount / whole:0.0}")), Math.Round(Healed(happened, "hero") / whole, 1), $"{Borne(foe)}|{Borne(other)}|{Borne(third)}");
        }
        var drinks = Casts(Spell.Enemy, Strikes(SpellPart.Target), new SpellPart.Heal { To = SpellPart.Self, DamagePercent = 50 });
        Assert.Equal(("foe 1.0 other 1.0", 1, "||"), Of(drinks, false, false, Hits, Hits));
        Assert.Equal(("other 1.0", 0.5, "||"), Of(drinks, true, false, Hits));
        Assert.Equal(("foe 1.0", 0.5, "||"), Of(drinks, false, true, Hits));
        Assert.Equal(("", 0, "||"), Of(drinks, true, true));
        // What it gives beside the share comes if only it hasn't missed them both.
        Assert.Equal(("", 1, "||"), Of(Casts(Spell.Enemy, Strikes(SpellPart.Target), new SpellPart.Heal { To = SpellPart.Self, DamagePercent = 50, Percent = 100 }), true, true));
        // A share of it that everybody burns for, but the one it was kept from.
        var burns = Casts(Spell.Enemy, Strikes(SpellPart.Target), Puts(SpellPart.AllEnemies, "burning") with { SharePercent = 10 });
        Assert.Equal("|burning|burning", Of(burns, true, false, Hits, Comes, Comes).Borne);
    }

    /// <summary>
    /// What a charge on the weapon adds is no spell cast at anybody: what its reaction carries on (GM7-90, GM7-93) reaches them though a guard of theirs has swallowed the spell that strikes with the weapon.
    /// That one's own reaction doesn't.
    /// </summary>
    [Fact]
    public void WhatAChargeCarriesOnPassesTheGuardOfASpell()
    {
        var (hero, foe, other, third) = (Hero(), Foe(), Foe(id: "other"), Foe(id: "third"));
        var table = CastScenes.Begun(Casts(Spell.Enemy, Strikes(SpellPart.OtherEnemies), new SpellPart.WeaponAttack { To = SpellPart.Target }) with { Element = "lightning" }, hero, foe, other, third);
        Bear(hero, new TimedEffect("edge", "Edge", new BattleEffect.Charge(new() { To = SpellPart.Self, Percent = 100, Attacks = 1 }, new("lightning", 1000, 10, 0)) { Left = 1 }));
        foreach (var one in new[] { foe, other, third })
            Bear(one, Bearing("soaked"));
        Bear(other, Guarding());
        // The spell strikes the third, whose reaction reaches the foe; then the weapon strikes the foe, and the charge, and its reaction both of the others.
        var happened = table.Cast(foe, Hits, Hits, 0, 0.999);
        Assert.Equal("third 1000 foe 500 foe 1000 other 500 third 500", string.Join(" ", happened.OfType<HpLost>().Where(lost => lost.Element == "lightning").Select(lost => $"{lost.Fighter} {lost.Amount}")));
        Assert.Equal((1, "soaked, shocked"), (happened.OfType<SpellStopped>().Count(), Borne(other)));
    }

    /// <summary>Nor is what bursts as somebody falls a spell cast at anybody (GM7-104): it strikes whom a guard kept from the spell that felled them, and so does its reaction. The guard isn't asked.</summary>
    [Theory]
    [InlineData(1, "third 10 foe 1000 other 500 other 1000 foe 500")]
    [InlineData(2, "third 10 foe 1000 other 500 other 1000 foe 500")]
    public void WhatBurstsPassesTheGuardOfASpell(int guards, string lost)
    {
        var (hero, third, foe, other) = (Hero(), Foe(id: "third"), Foe(), Foe(id: "other"));
        var table = CastScenes.Begun(Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies)), hero, third, foe, other, Foe(id: "last"));
        Hurt(third, 10);
        Bear(third, Laid(Waits(At.Falls, Strikes(SpellPart.AllEnemies)), "hero", "lightning", harms: true));
        foreach (var one in new[] { foe, other })
            Bear(one, [Bearing("soaked"), .. Enumerable.Range(0, guards).Select(at => Guarding() with { Key = $"guard {at}" })]);
        var happened = table.Cast(null, Hits, Hits, NoArtifact);
        Assert.Equal($"{lost} last 1000 last 1000", Whose(happened));
        Assert.Equal((guards - 1, guards - 1), (foe.Effects.Count(timed => timed.Effect is BattleEffect.SpellGuard), other.Effects.Count(timed => timed.Effect is BattleEffect.SpellGuard)));
    }

    /// <summary>What goes with a barrier goes with it (GM7-81): a dispel, a spell's or the Nullblade's, ends it with the barrier, on whomever it is, and never by itself.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhatGoesWithABarrierIsDispelledWithIt(bool skill)
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        ClassSkill unravels = new()
        {
            Id = "test:unravels", Name = "Unravel", Target = ClassSkill.Enemy, ActionPoints = 1,
            Triggers = [new() { When = ClassTrigger.Use, Effects = [new() { Recipient = AppliedEffect.Target, Effect = new Dispel { Amount = 1 } }] }],
        };
        var table = CastScenes.Begun(RulesWith(new Dictionary<string, Spell> { [Ward] = Hardens, [Attack] = Cheap(Casts(Spell.Enemy, new SpellPart.Dispel { To = SpellPart.Target, Amount = 1 })) },
            classes: _ => new() { Skills = [unravels] }), hero, friend, foe);
        table.Do(battle => battle.Cast(Ward, null));
        table.UntilNextTurnOf(foe);
        Assert.Equal((2, 1), (hero.Effects.Count, friend.Effects.Count));
        IReadOnlyList<BattleEvent> Ends(Fighter one) => skill ? table.Do(battle => battle.UseSkill(unravels.Id, one)) : Attacks(table, one, Hits);
        Assert.Empty(Ends(friend).OfType<EffectDispelled>());
        Assert.Single(friend.Effects);
        Assert.Equal(new BattleEffect.TimedBarrier(500), Ends(hero).OfType<EffectDispelled>().Single().Effect.Effect);
        Assert.Equal((0, 0), (hero.Effects.Count, friend.Effects.Count));
    }

    // A barrier of 500 that gives all its caster's side Armor as long as it stands.
    static Spell Hardens => Casts(Spell.Nobody, new SpellPart.Barrier { To = SpellPart.Self, Percent = 50, Turns = 3, While = [Lasts(SpellPart.AllAllies, new DefensePercent { Target = "armor", Amount = 10 }) with { Turns = null }] });

    /// <summary>
    /// Stolen, it is the thief's with the barrier, for the turns the barrier had left, and ends with it there; what it gave to others is over. A thief who keeps a better barrier of the same spell gets nothing
    /// of what went with the other.
    /// </summary>
    [Fact]
    public void WhatGoesWithABarrierIsStolenWithIt()
    {
        var steals = Cheap(Casts(Spell.Enemy, new SpellPart.Dispel { To = SpellPart.Target, Amount = 1, Steals = true }));
        foreach (var better in new[] { false, true })
        {
            var (hero, friend, foe) = (Hero(), Friend(), Foe());
            var table = Behind(Hardens, steals, null, hero, friend, foe);
            if (better)
                Bear(foe, For(9, new BattleEffect.TimedBarrier(600), $"spell:{Ward}"));
            Attacks(table, hero, Hits);
            Assert.Equal((0, 0), (hero.Effects.Count, friend.Effects.Count));
            if (better)
            {
                Assert.Equal(new BattleEffect.TimedBarrier(600), foe.Effects.Single().Effect);
                continue;
            }
            Assert.Equal([(null, foe.Turns + 2, "foe"), ($"foe spell:{Ward}", foe.Turns + 2, "foe")], foe.Effects.Select(timed => (timed.With, timed.Ends!.Value, timed.By!)));
            table.Strike(HitOf(hero, "none", 499), foe);
            Assert.Equal(2, foe.Effects.Count);
            table.Strike(HitOf(hero, "none", 1), foe);
            Assert.Empty(foe.Effects);
        }
    }

    /// <summary>A guard, images, a rod, a link that helps and a ward against a spell are buffs like any other (GM7-81): a spell ends them, and who steals one has what it does. (One laid against spells meets that
    /// spell first, if it is aimed at its bearer: here it isn't a cast.)</summary>
    [Fact]
    public void EveryGuardCanBeEndedAndStolen()
    {
        BattleEffect[] helpful = [new BattleEffect.SpellGuard(60, 0), new BattleEffect.HitGuard(20), new BattleEffect.DebuffGuard(), new BattleEffect.DeathGuard(100), new BattleEffect.Images(50, 2),
            new BattleEffect.DrawSpells(["lightning"], -50, 20), new BattleEffect.Link("friend", 50, null, true), Warding().Effect];
        foreach (var effect in helpful)
            foreach (var steals in new[] { false, true })
            {
                var (hero, foe) = (Hero(), Foe());
                var table = CastScenes.Begun(Casts(Spell.Nobody, Waits(At.Attacks, new SpellPart.Dispel { To = SpellPart.AllEnemies, Amount = 1, Steals = steals })), hero, foe);
                table.Cast();
                Bear(foe, For(9, effect, "laid") with { By = "foe" });
                var ended = table.Do(battle => battle.Attack(foe), effect is BattleEffect.Images ? [0.99, 0.999] : [0.999]).OfType<EffectDispelled>().Single();
                Assert.Equal(("laid", steals ? "hero" : null), (ended.Effect.Key, ended.StolenBy));
                Assert.Equal((0, steals), (foe.Effects.Count, hero.Effects.Any(timed => timed.Key == "laid" && timed.By == "hero")));
            }
        // A link that takes from its bearer is none.
        Assert.True(new BattleEffect.Link(null, 30, null, false).Harmful);
    }

    /// <summary>A strike that is drawn finds one in a Shadow Step (GM7-94), whose guard swallows it like any other's.</summary>
    [Fact]
    public void WhoeverIsOutOfReachHasTheirGuardAsked()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = CastScenes.Begun(Casts(Spell.Nobody, Strikes(SpellPart.RandomEnemy, times: 2)) with { ActionPoints = 1 }, hero, foe);
        Bear(foe, For(99, new BattleEffect.Held(new Untargetable())), Guarding());
        // Both of its strikes find the same one, and one guard is used.
        var stopped = table.Cast(null, 0, 0);
        Assert.Equal((1, ""), (stopped.OfType<SpellStopped>().Count(), Whose(stopped)));
        Assert.Equal("foe 1000 foe 1000", Whose(table.Cast(null, 0, Hits, 0, Hits)));
    }

    /// <summary>A share that is moved to somebody meets what they take less of everything, like a Connected Balancer's (step A24), and no Armor or resistance; they may fall by it (GM7-76).</summary>
    [Fact]
    public void AMovedShareMeetsWhatLessensEverything()
    {
        foreach (var falls in new[] { false, true })
        {
            var (hero, friend, foe) = (Hero(new() { Resistances = new Dictionary<string, double> { ["fire"] = 50 } }), Friend(), Foe());
            var table = new Table(hero, friend, foe);
            Bear(friend, For(9, new BattleEffect.Link("hero", 50, null, true), "bond"));
            Bear(hero, For(9, new BattleEffect.DamageTakenPercent(-20), "less"));
            if (falls)
                Hurt(hero, 400);
            Assert.Equal(("friend 500 hero 400", !falls), (Whose(table.Strike(HitOf(foe, "fire"), friend)), hero.Alive));
        }
    }

    /// <summary>A strike of a skill, as of an attack, that hits an image is no miss: nobody answers it, and the charge on the weapon waits for the next.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnImageKeepsTheCharge(bool skill)
    {
        var strikes = new ClassSkill
        {
            Id = "test:strike", Name = "Strike", Target = ClassSkill.Enemy, ActionPoints = 1, Triggers = [new() { When = ClassTrigger.Use, Effects = [new() { Recipient = AppliedEffect.Target, Effect = new WeaponStrike { PowerPercent = 0 } }] }],
        };
        var (hero, foe) = (Hero(), Foe());
        var table = CastScenes.Begun(RulesWith(new Dictionary<string, Spell>(), classes: _ => new() { Skills = [strikes] }), hero, foe);
        Bear(hero, new TimedEffect("edge", "Edge", new BattleEffect.Charge(new() { To = SpellPart.Self, Percent = 100, Attacks = 1 }, new("none", 1000, 10, 0)) { Left = 1 }));
        Bear(foe, For(9, new BattleEffect.Images(50, 1), "mirror"), Laid(Waits(At.Missed, Strikes(SpellPart.Other)), "foe"));
        var happened = table.Do(battle => skill ? battle.UseSkill(strikes.Id, foe) : battle.Attack(foe), 0.49);
        Assert.Equal((1, 0, 1), (happened.OfType<ImageStruck>().Count(), happened.OfType<HpLost>().Count(), Of<BattleEffect.Charge>(hero)?.Left));
        Assert.Contains("1000", Whose(table.Do(battle => skill ? battle.UseSkill(strikes.Id, foe) : battle.Attack(foe), 0, 0.999)), StringComparison.Ordinal);
        Assert.Null(Of<BattleEffect.Charge>(hero));
    }

    /// <summary>What a charge adds is a part of the blow (GM7-90): a guard against one great hit asks for the blow alone and isn't asked again, and no ward against a spell has to do with it.</summary>
    [Fact]
    public void WhatAChargeAddsMeetsNoGuardOfItsOwn()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = CastScenes.Begun(Casts(Spell.Nobody), hero, foe);
        Bear(hero, new TimedEffect("edge", "Edge", new BattleEffect.Charge(new() { To = SpellPart.Self, Percent = 100, Attacks = 1 }, new("none", 1000, 10, 0)) { Left = 1 }));
        Bear(foe, For(9, new BattleEffect.HitGuard(100_000 / FullHp * 0.9), "aegis"), Warding(), Guarding());
        Assert.Equal(1000, Losses(table.Do(battle => battle.Attack(foe), 0, 0.999), "foe").Single(lost => lost.Cause.Kind == CauseKind.Spell).Amount);
        Assert.Equal("Test, Test, Test", Borne(foe));
    }

    /// <summary>A status that a Tide Ward washes away at once was put on nobody: what waits for it doesn't come (GM7-98).</summary>
    [Fact]
    public void WhatIsWashedAwayWasNotPut()
    {
        foreach (var washed in new[] { true, false })
        {
            var (hero, foe) = (Hero(), Foe());
            var table = CastScenes.Begun(Casts(Spell.Enemy, Burns(SpellPart.Target)), hero, foe);
            Bear(hero, Laid(Waits(At.PutsStatus, Strikes(SpellPart.Other)) with { Status = "burning" }, "hero"));
            if (washed)
                Bear(foe, For(9, new BattleEffect.DebuffGuard(), "tide"));
            Assert.Equal(washed ? "" : "foe 1000", Whose(table.Cast(foe, Hits, Comes)));
        }
    }

    /// <summary>
    /// What a spell leaves waiting comes back like all else it would have done: on its caster, as the doing of whoever turned it back, and as a toll. What the same spell leaves on its caster lies
    /// beside it.
    /// </summary>
    [Fact]
    public void WhatWaitsComesBackToo()
    {
        var (hero, foe) = (Hero(), Foe());
        var spell = Casts(Spell.Enemy, Waits(At.TurnStart, Heals(SpellPart.Self, 5)), Waits(At.TurnStart, Strikes(SpellPart.Target, 10)) with { To = SpellPart.Target });
        var table = Behind(Casts(Spell.Nobody), spell, null, hero, foe);
        Hurt(foe, 5000);
        Bear(hero, Guarding(60));
        Attacks(table, hero);
        Assert.Equal((0, 2), (hero.Effects.Count, foe.Effects.Count));
        var lies = foe.Effects.Select(timed => (timed.By, ((BattleEffect.Trigger)timed.Effect).Harms, ((BattleEffect.Trigger)timed.Effect).Cast.Place)).ToList();
        Assert.Equal([("hero", true, 1), ("foe", false, 0)], lies);
        var happened = table.UntilNextTurnOf(foe);
        Assert.Equal(("foe 60", 10), (Whose(happened), Healed(happened, "foe")));
        Assert.Equal("hero", Losses(happened, "foe")[0].By);
    }

    /// <summary>A spell's later strike is no spell cast at anybody: it asks no guard. To a ward against so many spells it is one by itself, as what a coat sends back is.</summary>
    [Fact]
    public void ALaterStrikeAsksNoGuard()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = CastScenes.Begun(Casts(Spell.Nobody, Waits(At.TurnStart, Strikes(SpellPart.AllEnemies))), hero, foe);
        table.Cast();
        Bear(foe, Warding(), Guarding(60));
        var happened = table.UntilNextTurnOf(hero, Hits);
        Assert.Equal(("foe 500", true, 1), (Whose(happened), Of<BattleEffect.SpellGuard>(foe) is not null, foe.Effects.Count));
    }

    /// <summary>What happens at a moment while a barrier is given goes with no barrier, and what a burst costs is shared although it comes of a share.</summary>
    [Fact]
    public void WhatHappensAtAMomentStandsByItself()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = CastScenes.Begun(Casts(Spell.Nobody, new SpellPart.Barrier { To = SpellPart.Self, Percent = 50, Turns = 3, While = [Puts(SpellPart.AllEnemies, "withered", null)] }), hero, foe);
        Bear(hero, Laid(Waits(At.PutsStatus, Lasts(SpellPart.Self, new DefensePercent { Target = "armor", Amount = 10 })) with { Status = "withered" }, "hero"));
        table.Cast();
        Assert.Equal((null, $"hero spell:{Id}"), (hero.Effects.Single(timed => timed.Effect is BattleEffect.DefensePercent).With, On(foe, "withered")!.With));

        // The bond moves half to the other, who falls by it; what bursts then strikes the one with the bond, and half of that too would be moved, but nobody is left for it: another bond is there.
        var (one, two, three, by) = (Hero(), Friend(), Friend(id: "third"), Foe());
        table = new Table(one, two, three, by);
        Bear(one, For(9, new BattleEffect.Link("friend", 50, null, true), "bond"), For(9, new BattleEffect.Link("third", 50, null, true), "second"));
        Hurt(two, 10);
        Bear(two, Laid(Waits(At.Falls, Strikes(SpellPart.AllEnemies)), "foe", harms: true));
        Assert.Equal("hero 0 friend 10 hero 500 third 500 third 1000 third 500", Whose(table.Strike(HitOf(by, "none"), one)));
    }

    // ---------- What happens as a barrier ends ----------

    // A barrier of 1000 that bursts on all enemies for half as it ends, as Prism Aegis does, without what it does against spells meanwhile.
    static Spell Bursting => Casts(Spell.Ally, new SpellPart.Barrier { To = SpellPart.Ally, Percent = 100, Turns = 3, While = [new At { To = SpellPart.Bearer, At = At.Ends, Then = [Strikes(SpellPart.AllEnemies, 50)] }] }) with { Name = "Bursting" };

    static Spell Bolt(double percent = 100) => Cheap(Casts(Spell.Enemy, Strikes(SpellPart.Target, percent)));

    static BattleEffect.Trigger? Bursts(Fighter fighter) => Of<BattleEffect.Trigger>(fighter);

    /// <summary>
    /// Prism Aegis: "absorbs the next [X] damage within 3 turns and cuts spell damage by 30% while it holds; when it ends, it bursts on all enemies for half of [X] Basic damage". The hit that breaks it takes
    /// what the barrier leaves, then it bursts: once, and the next hit takes all.
    /// </summary>
    [Fact]
    public void ABrokenBarrierBursts()
    {
        var (hero, friend, foe, other) = (Hero(), Friend(), Foe(), Foe(id: "other"));
        var table = Behind(Known(Prism), Bolt(), friend, hero, friend, foe, other);
        Assert.Equal((1000, 3), (friend.BarrierTotal, friend.Effects.Count));
        Assert.Equal(("friend 0", 300), (Whose(Attacks(table, friend, Hits)), friend.BarrierTotal));
        var happened = Attacks(table, friend, Hits, Hits, Hits);
        Assert.Equal(("friend 400 foe 500 other 500", 0), (Whose(happened), friend.Effects.Count));
        Assert.All(happened.OfType<HpLost>().Skip(1), lost => Assert.Equal(("hero", "basic", CauseKind.Spell, Ward), (lost.By, lost.Element, lost.Cause.Kind, lost.Cause.Id)));
        Assert.Equal("friend 1000", Whose(Attacks(table, friend, Hits)));
    }

    /// <summary>It bursts too if nothing of the hit is left for its bearer, and not before all of it is used up, whatever the damage comes from.</summary>
    [Fact]
    public void ItBurstsWithTheLastOfTheBarrier()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Behind(Bursting, Bolt(99.9), friend, hero, friend, foe);
        Assert.Equal("friend 0", Whose(Attacks(table, friend, Hits)));
        Assert.Equal((1, true), (friend.BarrierTotal, Bursts(friend) is not null));
        // A share of what somebody else takes is damage like any other.
        Bear(hero, For(9, new BattleEffect.Link("friend", 1, null, true), "link"));
        Assert.Equal(("hero 990 friend 8 foe 500", false), (Whose(Attacks(table, hero, Hits, Hits)), Bursts(friend) is not null));
        // None left over.
        (hero, friend, foe) = (Hero(), Friend(), Foe());
        table = Behind(Bursting, Bolt(), friend, hero, friend, foe);
        Assert.Equal("friend 0 foe 500", Whose(Attacks(table, friend, Hits, Hits)));
    }

    /// <summary>"When it breaks or fades": by its time, at the start of the bearer's turn, after all else that ends then.</summary>
    [Fact]
    public void AFadingBarrierBursts()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Behind(Known(Prism), Bolt(), friend, hero, friend, foe);
        Bear(friend, For(friend.Effects[0].Ends!.Value, new BattleEffect.Undying(10), "draught"));
        Hurt(friend, 5000);
        foreach (var _ in Enumerable.Range(0, 2))
            Assert.Equal("", Whose(table.UntilNextTurnOf(friend)));
        Assert.Equal(1000, friend.BarrierTotal);
        var happened = table.UntilNextTurnOf(friend, Hits);
        Assert.Equal(("foe 500", 0), (Whose(happened), friend.Effects.Count));
        Assert.Equal([typeof(EffectEnded), typeof(EffectEnded), typeof(EffectEnded), typeof(HpRestored), typeof(HpLost)], happened.Where(one => one is EffectEnded or HpRestored or HpLost).Select(one => one.GetType()));
        // On oneself the turn of the cast is the first.
        table = Begun(Known(Prism), Bolt(), hero = Hero(), foe = Foe());
        table.Do(battle => battle.Cast(Ward, hero));
        Assert.Equal(["", "", "foe 500", ""], new[] { Whose(table.UntilNextTurnOf(hero)), Whose(table.UntilNextTurnOf(hero)), Whose(table.UntilNextTurnOf(hero, Hits)), Whose(table.UntilNextTurnOf(hero)) });
    }

    /// <summary>Dispelled it has ended, by a spell and by a class's skill: it bursts for its caster, once all that is dispelled is gone.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ADispelledBarrierBursts(bool skill)
    {
        var (hero, friend, foe, other) = (Hero(), Friend(), Foe(), Foe(id: "other"));
        ClassSkill unravels = new()
        {
            Id = "test:unravels", Name = "Unravel", Target = ClassSkill.Enemy, ActionPoints = 1,
            Triggers = [new() { When = ClassTrigger.Use, Effects = [new() { Recipient = AppliedEffect.Target, Effect = new Dispel { Amount = 3 } }] }],
        };
        var table = CastScenes.Begun(RulesWith(new Dictionary<string, Spell> { [Ward] = Bursting, [Attack] = Cheap(Casts(Spell.Enemy, new SpellPart.Dispel { To = SpellPart.Target, Amount = 3 }, Slows(SpellPart.Target))) },
            classes: _ => new() { Skills = [unravels] }), hero, friend, foe, other);
        // One before it and one after it, so that one goes later than the barrier, whichever go first: the newest by a spell, the oldest by a skill.
        Bear(friend, For(9, new BattleEffect.AttributePercent("luck", 10), "luck"));
        table.Do(battle => battle.Cast(Ward, friend));
        Bear(friend, For(9, new BattleEffect.AttributePercent("mind", 10), "mind"));
        table.UntilNextTurnOf(foe);
        var happened = skill ? table.Do(battle => battle.UseSkill(unravels.Id, friend), Hits, Hits) : Attacks(table, friend, Hits, Hits, Hits);
        Assert.Equal((skill ? "" : "Test Spell", "foe 500 other 500"), (Borne(friend), Whose(happened)));
        Assert.Equal([typeof(EffectDispelled), typeof(EffectDispelled), typeof(EffectDispelled), typeof(HpLost), typeof(HpLost)], happened.Where(one => one is EffectDispelled or HpLost).Select(one => one.GetType()));
        Assert.All(happened.OfType<HpLost>(), lost => Assert.Equal("hero", lost.By));
    }

    /// <summary>Stolen it hasn't ended: it bursts for the thief, when it ends there. A thief who keeps a better one of their own has ended it.</summary>
    [Fact]
    public void AStolenBarrierBurstsForTheThief()
    {
        var steals = Cheap(Casts(Spell.Enemy, new SpellPart.Dispel { To = SpellPart.Target, Amount = 1, Steals = true }));
        var (hero, friend, foe, other) = (Hero(), Friend(), Foe(), Foe(id: "other"));
        var table = Behind(Known(Prism), steals, friend, hero, friend, foe, other);
        var happened = Attacks(table, friend, Hits);
        Assert.Equal(("", 0, 1000, 3), (Whose(happened), friend.Effects.Count, foe.BarrierTotal, foe.Effects.Count));
        Assert.Equal(3, happened.OfType<EffectDispelled>().Count(ended => ended.StolenBy == "foe"));
        var broken = table.Strike(HitOf(hero, "none", 2000), foe, Hits, Hits);
        Assert.Equal(("foe 400 hero 500 friend 500", "foe", 0), (Whose(broken), Losses(broken, "hero")[0].By, foe.Effects.Count));

        // (Theirs has more left.)
        (hero, friend, foe, other) = (Hero(), Friend(), Foe(), Foe(id: "other"));
        table = CastScenes.Begun(RulesWith(new Dictionary<string, Spell> { [Ward] = Bursting, [Attack] = steals }), hero, friend, foe, other);
        table.Do(battle => battle.Cast(Ward, hero));
        table.UntilNextTurnOf(foe);
        Bear(foe, For(9, new BattleEffect.TimedBarrier(5000), $"spell:{Ward}"));
        Assert.Equal(("foe 0 other 500", 0, 4500, 1), (Whose(Attacks(table, hero, Hits, Hits, Hits)), hero.Effects.Count, foe.BarrierTotal, foe.Effects.Count));
    }

    /// <summary>The fallen do nothing (GM5-7): the hit that breaks the barrier and fells its bearer ends it without a burst, though they rise again. Saved, they stand, and it bursts.</summary>
    [Fact]
    public void NothingBurstsWithTheFallen()
    {
        string Of(BattleEffect? saves, double percent = 200)
        {
            var (hero, friend, foe) = (Hero(), Friend(), Foe());
            var table = Behind(Bursting, Bolt(percent), friend, hero, friend, foe);
            Hurt(friend, 1000);
            if (saves is not null)
                Bear(friend, For(9, saves, "saves"));
            var bursts = saves is BattleEffect.DeathGuard || percent < 200;
            var happened = Attacks(table, friend, bursts ? [Hits, Hits] : [Hits]);
            Assert.Null(Bursts(friend));
            return $"{Whose(happened)}, {happened.OfType<Fell>().Count()} fell";
        }
        Assert.Equal("friend 1000, 1 fell", Of(null));
        Assert.Equal("friend 999 foe 500, 0 fell", Of(null, 199.9));
        Assert.Equal("friend 999 foe 500, 0 fell", Of(new BattleEffect.DeathGuard(0)));
        Assert.Equal("friend 1000, 0 fell", Of(new BattleEffect.RiseAgain(50)));
        // One whom an Undead's gift leaves at 1 HP was at 0 as well: they answer that hit with nothing else either.
        var (hero, friend, foe) = (Hero(), Friend(race: "undead"), Foe());
        var table = Behind(Bursting, Bolt(200), friend, hero, friend, foe);
        Hurt(friend, 1000);
        var happened = Attacks(table, friend, Hits, 0);
        Assert.Equal(("friend 1000", 1, 1), (Whose(happened), happened.OfType<Saved>().Count(), friend.Sheet.Hp));
        // One who falls behind it, by what passes barriers, takes it with them: no turn of theirs ends it any more.
        (hero, friend, foe) = (Hero(), Friend(), Foe());
        table = Behind(Bursting, Casts(Spell.Enemy, Strikes(SpellPart.Target) with { Ignores = [SpellPart.Barriers] }), friend, hero, friend, foe);
        Hurt(friend, 1000);
        Assert.Equal("friend 1000", Whose(Attacks(table, friend, Hits)));
        foreach (var _ in Enumerable.Range(0, 5))
            Assert.Equal("", Whose(table.UntilNextTurnOf(hero)));
    }

    /// <summary>It is its caster's, as long as they stand, then its bearer's own. It knows nothing of the spell that broke it: a guard of its caster's enemies, asked about that one, isn't asked.</summary>
    [Fact]
    public void WhoseBurstItIs()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Behind(Bursting, Bolt(150), friend, hero, friend, foe);
        Bear(foe, Guarding());
        Hurt(hero, 0);
        var lost = Losses(Attacks(table, friend, Hits, Hits), "foe").Single();
        Assert.Equal((500, "friend", 1), (lost.Amount, lost.By, foe.Effects.Count));
    }

    /// <summary>It is a strike of the spell's own (GM7-23): it may miss, sets off reactions (GM7-104), and those it strikes answer it.</summary>
    [Fact]
    public void ABurstIsAStrikeOfTheSpell()
    {
        var (hero, friend, foe, other, third) = (Hero(), Friend(), Foe(), Foe(id: "other"), Foe(id: "third"));
        var table = Behind(Bursting with { Element = "fire" }, Bolt(150), friend, hero, friend, foe, other, third);
        Bear(foe, Bearing("chilled"));
        Bear(other, For(9, new BattleEffect.SpellsMissPercent(50)));
        Bear(third, Laid(Waits(At.Struck, Strikes(SpellPart.Other, 7)), "third"));
        var happened = Attacks(table, friend, Hits, Misses, Misses, Misses);
        Assert.Equal(("friend 500 foe 700 third 500 hero 70", "Melt", "other"), (Whose(happened), happened.OfType<ElementsReacted>().Single().Reaction.Name, happened.OfType<SpellMissed>().Single().Target));
        Assert.Equal("", Borne(foe));
    }

    /// <summary>Put up again it hasn't ended: what waited goes with the old barrier, and the new one bursts once. One of another spell stands by itself.</summary>
    [Fact]
    public void ARenewedBarrierBurstsOnce()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Begun(Bursting, Bolt(150), hero, friend, foe);
        table.Do(battle => battle.Cast(Ward, friend));
        table.UntilNextTurnOf(hero);
        Assert.Equal("", Whose(table.Do(battle => battle.Cast(Ward, friend))));
        table.UntilNextTurnOf(foe);
        Bear(friend, For(friend.Turns + 1, new BattleEffect.TimedBarrier(100), "other"));
        Assert.Equal("friend 0", Whose(table.Strike(HitOf(foe, "none", 100), friend)));
        Assert.Equal((1000, 1), (friend.BarrierTotal, friend.Effects.Count(timed => timed.Effect is BattleEffect.Trigger)));
        Assert.Equal("friend 500 foe 500", Whose(Attacks(table, friend, Hits, Hits)));
        Assert.Empty(friend.Effects);
    }

    /// <summary>A burst that breaks another's barrier sets that one's off, and each is over by then.</summary>
    [Fact]
    public void BurstsSetEachOtherOff()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Behind(Bursting, Bursting, hero, hero, foe);
        Attacks(table, foe);
        Bear(foe, For(9, new BattleEffect.DamageTakenPercent(100), "weak"));
        // 2500 break the hero's; 1000 of it break the foe's, whose burst finds no barrier any more.
        Assert.Equal("hero 1500 foe 0 hero 500", Whose(table.Strike(HitOf(foe, "none", 2500), hero, Hits, Hits)));
        Assert.Equal((0, 1), (hero.Effects.Count, foe.Effects.Count));
    }

    /// <summary>The last of a side falls by it, and the battle is over; one that is over with the barrier standing ends without a burst.</summary>
    [Fact]
    public void ABurstMayEndTheBattle()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Behind(Bursting, Bolt(150), friend, hero, friend, foe);
        Hurt(foe, 500);
        var happened = Attacks(table, friend, Hits, Hits, NoArtifact);
        Assert.Equal(("friend 500 foe 500", BattleOutcome.Victory), (Whose(happened), table.Battle.Outcome));
        table = Begun(Bursting, Bolt(), hero = Hero(), foe = Foe());
        table.Do(battle => battle.Cast(Ward, hero));
        Hurt(foe, 1);
        happened = table.Strike(HitOf(hero, "none"), foe, NoArtifact);
        Assert.Equal(("foe 1", BattleOutcome.Victory), (Whose(happened), table.Battle.Outcome));
    }

    /// <summary>Several parts that wait in one barrier lie side by side, and beside what the spell leaves without it: each has its moment.</summary>
    [Fact]
    public void SeveralWaitInOneBarrier()
    {
        static At Inside(string at, double percent) => new() { To = SpellPart.Bearer, At = at, Then = [Strikes(SpellPart.AllEnemies, percent)] };
        var (hero, foe) = (Hero(), Foe());
        var table = CastScenes.Begun(Casts(Spell.Nobody, new SpellPart.Barrier { To = SpellPart.Self, Percent = 100, Turns = 5, While = [Inside(At.TurnStart, 10), Inside(At.Ends, 50)] }, Waits(At.TurnStart, Strikes(SpellPart.AllEnemies, 1))), hero, foe);
        table.Cast();
        Assert.Equal([0, 1, 2], hero.Effects.Select(timed => timed.Effect).OfType<BattleEffect.Trigger>().Select(waits => waits.Cast.Place));
        Assert.Equal("foe 100 foe 10", Whose(table.UntilNextTurnOf(hero, Hits, Hits)));
        Assert.Equal("hero 0 foe 500", Whose(table.Strike(HitOf(foe, "none"), hero, Hits)));
        Assert.Equal("foe 10", Whose(table.UntilNextTurnOf(hero, Hits)));
    }

    /// <summary>What waits on somebody as long as a barrier stands has no more turns than that: also where the one behind it has fallen by what passes barriers, so that nothing ends it any more.</summary>
    [Fact]
    public void WhatWaitsOutlastsNoBarrier()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = CastScenes.Begun(Casts(Spell.Nobody, new SpellPart.Barrier { To = SpellPart.Self, Percent = 100, Turns = 2, While = [new At { To = SpellPart.OtherAllies, At = At.TurnStart, Then = [Strikes(SpellPart.AllEnemies, 10)] }] }), hero, friend, foe);
        table.Cast();
        Hurt(hero, 10);
        // It falls in its own turn, so the friend's first begins.
        Assert.Equal("hero 10 foe 100", Whose(table.Strike(HitOf(foe, "none") with { PastBarriers = true }, hero, Hits)));
        Assert.Equal(["foe 100", "", ""], Enumerable.Range(0, 3).Select(at => Whose(table.UntilNextTurnOf(friend, at == 0 ? [Hits] : []))).ToArray());
    }

    /// <summary>Until then it is in the battle that is opened again, and bursts there.</summary>
    [Fact]
    public void WhatWaitsForTheEndIsSaved()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Behind(Known(Prism), Bolt(200), friend, hero, friend, foe);
        var state = RecordSerializer.FromBinary<BattleState>(RecordSerializer.ToBinary(table.Battle.ToState()));
        var opened = Battle.Open(table.Battle.Rules, state, null, () => Hits)!;
        Assert.Null(BattleWhole.Difference(friend.Effects, opened.Find("friend")!.Effects));
        Assert.Equal("friend 400 foe 500", Whose(opened.Cast(Attack, opened.Find("friend"))));
        // Without its barrier it is gone.
        var broken = state with { Fighters = [.. state.Fighters.Select(fighter => fighter with { Effects = [.. fighter.Effects.Where(timed => timed.Effect is not BattleEffect.TimedBarrier)] })] };
        Assert.Empty(Battle.Open(table.Battle.Rules, broken)!.Find("friend")!.Effects);
    }

    // ---------- Kept ----------

    /// <summary>What waits is in the battle that is opened again as it was (GM7-P12), a barrier's company with its barrier; without the barrier it is gone, and images that are none.</summary>
    [Fact]
    public void WhatWaitsIsSaved()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(Known("bubble-shield-water-support"), Casts(Spell.Enemy), hero, foe);
        table.Do(battle => battle.Cast(Ward, hero));
        BattleEffect[] laid = [new BattleEffect.SpellGuard(60, 100), new BattleEffect.HitGuard(20), new BattleEffect.DebuffGuard(), new BattleEffect.DeathGuard(50), new BattleEffect.Images(50, 2),
            new BattleEffect.DrawSpells(["lightning"], -50, 20), new BattleEffect.Link("foe", 30, ["fire"], true) { Linked = true }];
        Bear(hero, [.. laid.Select((effect, at) => For(9, effect, $"laid {at}"))]);
        var state = RecordSerializer.FromBinary<BattleState>(RecordSerializer.ToBinary(table.Battle.ToState()));
        var opened = Battle.Open(table.Battle.Rules, state)!;
        Assert.Null(BattleWhole.Difference(hero.Effects, opened.Find("hero")!.Effects));
        Assert.Equal(9, opened.Find("hero")!.Effects.Count);
        var broken = state with { Fighters = [.. state.Fighters.Select(fighter => fighter with { Effects = [.. fighter.Effects.Where(timed => timed.Effect is not BattleEffect.TimedBarrier).Append(For(9, new BattleEffect.Images(50, 0), "none"))] })] };
        Assert.Equal(laid.Length, Battle.Open(table.Battle.Rules, broken)!.Find("hero")!.Effects.Count);
    }

    /// <summary>The larger guard stays (GM5-8), whatever its turns say of the other; the same source's own is laid anew.</summary>
    [Fact]
    public void TheBetterGuardStays()
    {
        string Of(SpellPart first, SpellPart second)
        {
            var hero = Hero();
            CastScenes.Begun(Casts(Spell.Nobody, first, second), hero, Foe()).Cast();
            return string.Join(" ", hero.Effects.Select(timed => timed.Effect is BattleEffect.Images images ? $"{images.Left} for {timed.Ends}" : $"{((BattleEffect.SpellGuard)timed.Effect).ReflectPercent} for {timed.Ends}"));
        }
        SpellPart Guard(double back, int turns) => new SpellPart.SpellGuard { To = SpellPart.Self, Turns = turns, ReflectPercent = back };
        SpellPart Images(int uses, int turns) => new SpellPart.Images { To = SpellPart.Self, Turns = turns, CatchPercent = 50, Uses = uses };
        Assert.Equal(["80 for 3", "80 for 3", "60 for 4"], new[] { Of(Guard(60, 3), Guard(80, 2)), Of(Guard(80, 2), Guard(60, 3)), Of(Guard(60, 3), Guard(60, 2)) });
        Assert.Equal(["2 for 4", "2 for 4", "1 for 4"], new[] { Of(Images(1, 3), Images(2, 3)), Of(Images(2, 3), Images(1, 3)), Of(Images(2, 2), Images(1, 3)) });
    }
}
