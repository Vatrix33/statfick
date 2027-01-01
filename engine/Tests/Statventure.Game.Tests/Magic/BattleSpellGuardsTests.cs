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
/// Guards and wards (GM7 step A11; Docs/Game/Magic.md, "A cast, in order" and "Effects"): a spell swallowed, turned back, drawn by a rod or made weaker as a whole, images, one hit, one
/// debuff, one defeat, shared and moved damage, what goes with a barrier and Speed that nothing lowers. A spell that is written is cast by its own record with a power of 1000 (<see cref="Known"/>);
/// a sentence of another element's draft is made here, and named.
/// </summary>
public class BattleSpellGuardsTests
{
    const string Ward = "ward", Attack = "attack";
    const double Misses = 0, FullHp = 37562;

    // Holy, Ice, Blood and Dark wait for their batches: their drafts' sentences, as parts.
    static Spell Spellstop => Casts(Spell.Nobody, new SpellPart.SpellGuard { To = SpellPart.Self, Turns = 3, ManaPercent = 100 }) with { Name = "Spellstop" };
    static Spell Aegis(double percent) => Casts(Spell.Ally, new SpellPart.HitGuard { To = SpellPart.Ally, Turns = 3, OverMaxHpPercent = percent }) with { Name = "Aegis of Faith" };
    static Spell DawnShelter => Casts(Spell.Ally, new SpellPart.DeathGuard { To = SpellPart.Ally, Turns = 3, Percent = 50 }) with { Name = "Dawn Shelter" };
    static Spell IceMirror => Casts(Spell.Nobody, new SpellPart.Images { To = SpellPart.Self, Turns = 3, Uses = 2, CatchPercent = 50 }) with { Name = "Ice Mirror" };
    static Spell BloodLink => Casts(Spell.Enemy, new SpellPart.Link { To = SpellPart.Self, Onto = SpellPart.Target, Turns = 3, Percent = 30 }) with { Name = "Blood Link" };
    static Spell SanguineBond => Casts(Spell.Ally, new SpellPart.Link { To = SpellPart.Ally, Onto = SpellPart.Self, Turns = 3, Percent = 50, Moves = true }) with { Name = "Sanguine Bond" };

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
        var table = Behind(Known("arcane-reversal-basic-support"), bolt, null, hero, foe);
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
        var table = Behind(Known("arcane-reversal-basic-support"), Casts(Spell.Enemy, Strikes(SpellPart.Target)), null, hero, foe);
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
        var table = Behind(Known("arcane-reversal-basic-support"), storm, null, hero, friend, foe);
        Assert.Equal("foe 600 friend 1000 foe 120", Whose(Attacks(table, null, Hits, 0)));
        (hero, friend, foe) = (Hero(), Friend(), Foe());
        table = Behind(Known("arcane-reversal-basic-support"), storm, null, hero, friend, foe);
        Bear(friend, For(9, new BattleEffect.SpellGuard(60, 0), "theirs"));
        Hurt(foe, 600);
        // (A foe's fall draws what it leaves.)
        var happened = Attacks(table, null, NoArtifact);
        Assert.Equal(("foe 600", BattleOutcome.Victory), (Whose(happened), table.Battle.Outcome));
        Assert.Equal(("hero", 1), (happened.OfType<Fell>().Single().By, happened.OfType<SpellStopped>().Count()));
    }

    /// <summary>Of several strikes at whoever they find each that finds the bearer comes back alone, with what the strike brings.</summary>
    [Fact]
    public void ADrawnStrikeComesBackAlone()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Behind(Known("arcane-reversal-basic-support"), Casts(Spell.Nobody, Strikes(SpellPart.RandomEnemy, 100, 3), Puts(SpellPart.RandomEnemy, "burning") with { SharePercent = 10 }), null, hero, friend, foe);
        var happened = Attacks(table, null, 0, Comes, 0.9, Hits, Comes, 0, Comes);
        Assert.Equal(("foe 600 friend 1000 foe 600", 1), (Whose(happened), happened.OfType<SpellStopped>().Count()));
        Assert.Equal((60, 100), (Status(foe, "burning").Amount, Status(friend, "burning").Amount));
    }

    /// <summary>GM7-P9: "What is thrown back … sets off no reaction", though it lays what it brings, which a later one meets.</summary>
    [Fact]
    public void WhatComesBackSetsOffNoReaction()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Behind(Known("arcane-reversal-basic-support"), Casts(Spell.Enemy, Strikes(SpellPart.Target), Puts(SpellPart.Target, "burning") with { SharePercent = 10 }) with { Element = "fire" }, null, hero, foe);
        Bear(foe, Bearing("chilled"));
        var happened = Attacks(table, hero, Comes);
        Assert.Equal(("foe 600", 0), (Whose(happened), happened.OfType<ElementsReacted>().Count()));
        Assert.Equal((true, true), (On(foe, "burning") is not null, On(foe, "chilled") is not null));
    }

    /// <summary>
    /// Only what was for its bearer comes back: of a spell for one and the others around them not the others' part, and the others have theirs. What asks something asks it of the caster, whom it
    /// strikes now: one that isn't Soaked suffers no more.
    /// </summary>
    [Fact]
    public void OnlyWhatWasForTheBearerComesBack()
    {
        var reversal = Known("arcane-reversal-basic-support");
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Behind(reversal, Casts(Spell.Enemy, Strikes(SpellPart.Target), Strikes(SpellPart.OtherEnemies, 50), Strikes(SpellPart.AllEnemies, 10)), null, hero, friend, foe);
        Assert.Equal("foe 600 foe 60 friend 500 friend 100", Whose(Attacks(table, hero, Hits)));
        // Aimed at the friend: the bearer is one of the others.
        (hero, friend, foe) = (Hero(), Friend(), Foe());
        table = Behind(reversal, Casts(Spell.Enemy, Strikes(SpellPart.Target), Strikes(SpellPart.OtherEnemies, 50), Strikes(SpellPart.AllEnemies, 10)), null, hero, friend, foe);
        Assert.Equal("foe 300 foe 60 friend 1000 friend 100", Whose(Attacks(table, friend, Hits)));
        foreach (var (wet, struck) in new[] { ("hero", "foe 600"), ("foe", "foe 600 foe 300") })
        {
            (hero, foe) = (Hero(), Foe());
            table = Behind(reversal, Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies), Strikes(SpellPart.AllEnemies, 50) with { When = new() { Status = "soaked" } }), null, hero, foe);
            Bear(table.Battle.Find(wet)!, Bearing("soaked"));
            Assert.Equal(struck, Whose(Attacks(table, null)));
        }
    }

    /// <summary>The weapon a spell strikes with (Vulcanic Charge's way) stays in its bearer's hand: the spell's own parts come back alone.</summary>
    [Fact]
    public void AWeaponDoesNotComeBack()
    {
        var (hero, foe) = (Hero(worn: Holding(ClassScenes.Sword)), Foe(worn: Holding(ClassScenes.Sword)));
        var table = Behind(Known("arcane-reversal-basic-support"), Casts(Spell.Enemy, new SpellPart.WeaponAttack { To = SpellPart.Target, WeaponPercent = 50 }, Strikes(SpellPart.Target, 50)), null, hero, foe);
        var happened = Attacks(table, hero);
        Assert.Equal(("foe 300", 0), (Whose(happened), happened.Count(one => one is StrikeLanded or StrikeMissed)));
    }

    /// <summary>A Hexbane Coat on the caster sends nothing on of what comes back; one on somebody else the same spell strikes does its work afterwards.</summary>
    [Fact]
    public void NoCoatSendsOnWhatComesBack()
    {
        const string coat = "armor-masterwork-hexbane-coat-50-bbmyt-hmvel-hmmoo-s1";
        var (hero, foe) = (Hero(), Foe(worn: new() { Armor = coat }));
        var table = Behind(Known("arcane-reversal-basic-support"), Casts(Spell.Enemy, Strikes(SpellPart.Target)), null, hero, foe);
        var happened = Attacks(table, hero);
        Assert.Equal((true, 0, 1), (Damage(happened, foe) > 0, Damage(happened, hero), happened.OfType<HpLost>().Count()));
        (hero, var friend, foe) = (Hero(), Friend(worn: new() { Armor = coat }), Foe());
        table = Behind(Known("arcane-reversal-basic-support"), Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies)), null, hero, friend, foe);
        happened = Attacks(table, null, Hits);
        Assert.Equal("foe friend foe", string.Join(" ", happened.OfType<HpLost>().Select(lost => lost.Fighter)));
        Assert.Equal(CauseKind.Item, happened.OfType<HpLost>().Last().Cause.Kind);
    }

    /// <summary>What comes back is one spell for a ward against so many of them, its caster's too; and the spell goes on as one for the others' wards (L3).</summary>
    [Fact]
    public void WhatComesBackIsOneSpell()
    {
        static TimedEffect Warding() => For(9, new BattleEffect.Held(new IncomingAttackDamagePercent { Amount = -50, AttackKinds = ["spell"], Hits = 1 }, 1), "ward");
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Behind(Known("arcane-reversal-basic-support"), Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies, times: 2)), null, hero, friend, foe);
        Bear(friend, Warding());
        Bear(foe, Warding());
        Assert.Equal("foe 300 foe 300 friend 500 friend 500", Whose(Attacks(table, null, Hits)));
        Assert.Equal((0, 0), (friend.Effects.Count, foe.Effects.Count));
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


    // ---------- The rod ----------

    /// <summary>
    /// Lightning Rod: "For 3 turns, enemy Lightning spells at the party strike them instead for 50% less damage, and 20% of it returns as Mana." L6: one at the whole party strikes the rod alone, once.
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

    /// <summary>Of two rods the one a spell is aimed at has it, else the first in the battle's order. Lament's second enemy is none then: all of it strikes the rod, once.</summary>
    [Fact]
    public void OneRodHasItAll()
    {
        const string Lament = "weapon-masterwork-lament-50-elaqu3-hfsta-elblu";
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
    /// Arcane Intercept: "The next enemy spell that hits the target within 3 turns deals 50% less damage to them": three missiles are one spell. A spell that misses leaves the ward (GM7-4's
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

    /// <summary>Spellward Dome on every ally; L3: "an enemy spell at everybody uses it up on each". A blow leaves it, and one for two spells holds for two.</summary>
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

    /// <summary>A hit of a spell that nobody casts now (what a coat or a worn thing throws) is a spell of its own; a spell that does no damage at all leaves the ward, and so does a weapon a spell strikes with.</summary>
    [Fact]
    public void WhatASpellWardCounts()
    {
        static TimedEffect Warding(int spells) => For(9, new BattleEffect.Held(new IncomingAttackDamagePercent { Amount = -50, AttackKinds = ["spell"], Hits = spells }, spells), "ward");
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
    /// Aegis of Faith: "For 3 turns, the next hit that would deal more than 20% of the target's max HP deals none". One that does so much and no more passes, a barrier counts first and isn't
    /// spent, and what the hit brings takes hold.
    /// </summary>
    [Fact]
    public void AGreatHitDoesNothingOnce()
    {
        // The share of the maximum that a hit of 1000 is, and a little less.
        (string, int, double, bool) Of(double share, double barrier = 0, bool again = false)
        {
            var (hero, foe) = (Hero(), Foe());
            Assert.Equal(FullHp, new Battle(Rules, [hero, foe]).ValuesOf(hero).MaxHp);
            var table = Behind(Aegis(100_000 / FullHp * share), Cheap(Casts(Spell.Enemy, Strikes(SpellPart.Target), Burns(SpellPart.Target))), hero, hero, foe);
            if (barrier > 0)
                Bear(hero, For(9, new BattleEffect.TimedBarrier(barrier), "barrier"));
            var happened = Attacks(table, hero, Hits, Comes);
            if (again)
                happened = Attacks(table, hero, Hits, Comes);
            Assert.True(On(hero, "burning") is not null);
            return (Whose(happened), happened.OfType<HitStopped>().Count(), hero.BarrierTotal, Of<BattleEffect.HitGuard>(hero) is not null);
        }
        Assert.Equal(("", 1, 0, false), Of(0.99));
        Assert.Equal(("hero 1000", 0, 0, false), Of(0.99, again: true));
        Assert.Equal(("hero 1000", 0, 0, true), Of(1));
        Assert.Equal(("", 1, 0, false), Of(0));
        // 100 are taken by the barrier: 900 would be lost.
        Assert.Equal(("hero 900", 0, 0, true), Of(0.95, 100));
        Assert.Equal(("", 1, 100, false), Of(0.85, 100));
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
        string Of(double most, double power = 1000, bool past = false, double barrier = 0, string? armor = null)
        {
            var (hero, friend, foe) = (Hero(worn: new() { Armor = armor }), Friend(), Foe());
            var table = Behind(Casts(Spell.Nobody), Casts(Spell.Enemy, Strikes(SpellPart.Target, power / 10) with { Ignores = past ? [SpellPart.Barriers] : null }), null, hero, friend, foe);
            Bear(hero, For(9, new BattleEffect.HitGuard(most * 100 / hero.MaxHp!.Value), "guard"));
            if (barrier > 0)
                Bear(hero, For(9, new BattleEffect.TimedBarrier(barrier), "barrier"));
            return Whose(Attacks(table, hero, Hits));
        }
        Assert.Equal(("hero 600", ""), (Of(950, barrier: 400), Of(950, past: true, barrier: 400)));
        const string Balancer = "armor-masterwork-connected-balancer-40-bbmyt-abslk-abbor-s1";
        Assert.Equal(("friend 500 hero 500", ""), (Of(500, armor: Balancer), Of(499, armor: Balancer)));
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


    /// <summary>Dawn Shelter: "For 3 turns, the target cannot fall below 1 HP the next time it would; they are then healed for …", for its caster's doing.</summary>
    [Fact]
    public void OneDefeatIsKeptOff()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Behind(DawnShelter, Cheap(Casts(Spell.Enemy, Strikes(SpellPart.Target))), friend, hero, friend, foe);
        Hurt(friend, 300);
        var happened = Attacks(table, friend, Hits);
        var laid = new Cause(CauseKind.Effect, $"spell:{Ward}", "Dawn Shelter");
        Assert.Equal([new Saved("friend", 1, laid)], happened.OfType<Saved>());
        Assert.Equal([new HpRestored("friend", 500, laid, "hero")], happened.OfType<HpRestored>());
        Assert.Equal((501, 0), (friend.Sheet.Hp, friend.Effects.Count));
        // Once.
        happened = Attacks(table, friend, Hits);
        Assert.Equal((false, 1), (friend.Alive, happened.OfType<Fell>().Count()));
    }

    /// <summary>An Undying Draught saves before it and isn't used up, so the ward waits; a Phoenix Tonic only comes after it. What burns kills no more than a blow.</summary>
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
        Assert.Equal((501, false, true), (hero.Sheet.Hp, Of<BattleEffect.DeathGuard>(hero) is not null, Of<BattleEffect.RiseAgain>(hero) is not null));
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

    /// <summary>Blood Link: "For 3 turns, 30% of the damage you take is also dealt to it": of the HP that are lost (what a barrier takes isn't), whoever does it; what that one takes doesn't come back.</summary>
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
        var table = Behind(Known("arcane-reversal-basic-support"), Casts(target, new SpellPart.Link { To = to, Onto = SpellPart.OtherEnemies, Turns = 3, Percent = 30 }), null, hero, foe, other);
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
    /// Sanguine Bond: "For 3 turns, half of the damage they take is moved to you instead": it arrives as it is, from whoever struck, and saves the one it was for if the rest doesn't kill. To one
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

    /// <summary>What happens as a barrier ends is step A10's: until then the barrier is given with all the rest it brings. What waits for a step asks no luck.</summary>
    [Fact]
    public void WhatWaitsInABarrierIsPassedOver()
    {
        var (hero, foe) = (Hero(), Foe());
        SpellPart[] inside = [new SpellPart.Trigger { To = SpellPart.Bearer, At = SpellPart.Trigger.Ends, Then = [Strikes(SpellPart.AllEnemies)] }, Lasts(SpellPart.Bearer, new HealingGivenPercent { Amount = 20 }) with { Chance = 50 }, Lasts(SpellPart.Bearer, new StatusImmune { Statuses = ["burning"] })];
        var table = CastScenes.Begun(RulesWith(new Dictionary<string, Spell> { [Id] = Casts(Spell.Nobody, new SpellPart.Barrier { To = SpellPart.Self, Percent = 50, Turns = 3, While = inside }) }, unfinished: true), hero, foe);
        table.Cast();
        Assert.Equal([new BattleEffect.TimedBarrier(500), hero.Effects[^1].Effect], hero.Effects.Select(timed => timed.Effect));
        Assert.IsType<BattleEffect.StatusWard>(hero.Effects[^1].Effect);
    }

    /// <summary>What a barrier brings may be on others too (Ward of Light's way), and be a status: the barrier's end ends it on all. A dispel can't take it from the barrier.</summary>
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
    /// Eye of the Gale: "+15% Speed and nothing can slow them". GM7-24: Chilled, Soaked and Frozen take hold and take no Speed, laid before it as after it, and a slow that is there counts for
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

    /// <summary>Phoenix Mantle: "cannot be Burning, Chilled or Frozen"; Cauterize, Grounding, Eternal Spring, Calm Within and Bubble Shield, each its own; every other status takes hold.</summary>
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
