using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;
using Statventure.Records;
using static Statventure.Game.Tests.CastScenes;
using static Statventure.Game.Tests.ElementScenes;
using Spell = Statventure.Game.Data.Magic.Spell;

namespace Statventure.Game.Tests;

/// <summary>
/// Casting (GM7 step A8; Docs/Game/Magic.md, "A cast, in order"), rule by rule with given draws: who may cast what on whom, what it costs, who is missed and
/// whom each part is for. What the parts do is <see cref="BattleSpellPartsTests"/>', the old game's scenes are <see cref="OldCastingTests"/>'.
/// </summary>
public class BattleCastingTests
{
    // ---------- In its order ----------

    [Fact]
    public void ACastGoesInItsOrder()
    {
        var spell = Casts(Spell.Enemy, Strikes(SpellPart.Target), Puts(SpellPart.Target, "exposed"), Heals(SpellPart.Self, 1), Slows(SpellPart.AllEnemies)) with { HpPercent = 10 };
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(spell, hero, foe);
        var (hp, mana, points) = (hero.Sheet.Hp, hero.Sheet.Mana, table.Battle.ActionPoints);
        // The draws: whether it misses, whether the status comes.
        var happened = table.Cast(foe, Hits, Comes);
        Assert.Equal("SpellCast ManaLost HpLost HpLost EffectBegan HpRestored EffectBegan", Told(happened));
        var cause = new Cause(CauseKind.Spell, Id, "Test Spell");
        Assert.Equal(new SpellCast("hero", "foe", cause, 3, points - 3), happened[0]);
        Assert.Equal(new ManaLost("hero", 10, cause, "hero"), happened[1]);
        Assert.Equal(new HpLost("hero", Math.Floor(hero.MaxHp!.Value / 10), 0, null, cause, "hero"), happened[2]);
        Assert.Equal(new HpLost("foe", 1000, 0, "none", cause, "hero"), happened[3]);
        Assert.Equal((hp - Math.Floor(hero.MaxHp.Value / 10) + 10, mana - 10, points - 3), (hero.Sheet.Hp, hero.Sheet.Mana, table.Battle.ActionPoints));
        Assert.Equal((Id, 1, 1), (hero.Tally.LastSpell, hero.Tally.CastsInARow, hero.Tally.CastsByElement["none"]));
    }

    [Theory]
    [InlineData(1, null)]
    [InlineData(2, 1)]
    [InlineData(30, 1)]
    [InlineData(int.MaxValue, null)]
    public void AShareOfTheHpIsPaidButNeverTheLast(int hp, int? left)
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(Casts(Spell.Nobody, Slows(SpellPart.Self)) with { HpPercent = 5 }, hero, foe);
        Hurt(hero, Math.Min(hp, hero.MaxHp!.Value));
        var before = hero.Sheet.Hp;
        if (hp == 1)
        {
            Assert.Equal(Refusal.TooFewHp, table.Battle.WhyNotCast(Id));
            return;
        }
        table.Cast();
        Assert.Equal(left ?? before - Math.Floor(hero.MaxHp.Value * 5 / 100), hero.Sheet.Hp);
    }

    // ---------- Refused ----------

    /// <summary>Every reason, each first where a later one would hold too; and one that is refused draws nothing, pays nothing and changes nothing (GM7-P6).</summary>
    [Fact]
    public void WhatCannotBeCastIsRefusedAndNothingHappens()
    {
        Dictionary<string, Spell> spells = new()
        {
            ["bolt"] = Casts(Spell.Enemy, Strikes(SpellPart.Target)), ["help"] = Casts(Spell.Ally, Heals(SpellPart.Ally)), ["other"] = Casts(Spell.OtherAlly, Heals(SpellPart.Ally)),
            ["raise"] = Casts(Spell.FallenAlly, new SpellPart.Revive { To = SpellPart.FallenAlly, MaxHpPercent = 20 }), ["any"] = Casts(Spell.AnyAlly, Heals(SpellPart.Ally)),
            ["either"] = Casts(Spell.EnemyOrAlly, Strikes(SpellPart.Target)), ["dear"] = Casts(Spell.Nobody, Slows(SpellPart.Self)) with { Mana = 100_000, HpPercent = 1 },
            ["long"] = Casts(Spell.Nobody, Slows(SpellPart.Self)) with { ActionPoints = 90, Mana = 100_000 }, ["theirs"] = Casts(Spell.Enemy, Strikes(SpellPart.Target)) with { Casters = ["talos", "juila"] },
            ["bodies"] = Casts(Spell.Nobody, Slows(SpellPart.Self)) with { UsesFallen = 2 }, ["thrall"] = Casts(Spell.Nobody, new SpellPart.Summon { Creature = "wolf", FromFallen = true, MostActive = 1 }),
            ["wolf"] = Casts(Spell.Nobody, new SpellPart.Summon { Creature = "wolf", MostActive = 2 }), ["ghost"] = Casts(Spell.Nobody, new SpellPart.Summon { Creature = "ghost" }),
            ["later"] = Casts(Spell.Enemy, Strikes(SpellPart.Target), Lasts(SpellPart.Target, new DrainHealingPercent { Amount = 20 })), ["blood"] = Casts(Spell.Nobody, Slows(SpellPart.Self)) with { HpPercent = 10 },
        };
        var wolf = new Creature("wolf", "Wolf", One("wolf", BattleSide.Party, 10).Sheet, new());
        var (hero, friend, fallen, foe, other) = (Hero(), Friend(), Friend(id: "fallen"), Foe(), Foe(id: "other"));
        Fighter called = new("called", "Called", BattleSide.Party, wolf.Sheet) { SummonedBy = "friend", CalledAs = "wolf", CalledWith = "thrall" };
        var table = Begun(RulesWith(spells, creature: id => id == "wolf" ? wolf : null), hero, friend, fallen, foe, other, called);
        var battle = table.Battle;
        Hurt(fallen, 0);
        void Is(Refusal? why, string spell, Fighter? target = null, Fighter? second = null)
        {
            Assert.Equal(why, battle.WhyNotCast(spell, target, second));
            if (why is null)
                return;
            var whole = BattleWhole.Of(battle);
            // (A draw would fail: the table has none.)
            Assert.Throws<InvalidOperationException>(() => battle.Cast(spell, target, second));
            Assert.Null(BattleWhole.Difference(whole, BattleWhole.Of(battle)));
        }

        Is(null, "bolt", foe);
        Is(Refusal.NoTarget, "bolt");
        foreach (var no in new[] { hero, friend, fallen })
            Is(Refusal.NoTarget, "bolt", no);
        Is(null, "help", hero);
        Is(null, "help", friend);
        Is(Refusal.NoTarget, "help", foe);
        Is(Refusal.NoTarget, "help", fallen);
        Is(null, "other", friend);
        Is(Refusal.NoTarget, "other", hero);
        Is(Refusal.NoTarget, "raise", friend);
        // Whom it can be cast on it can; that it waits for its step comes after.
        Is(Refusal.SpellUnfinished, "raise", fallen);
        Is(null, "any", fallen);
        Is(null, "any", hero);
        Is(Refusal.NoTarget, "any", foe);
        Is(null, "either", friend);
        Is(null, "either", foe);
        Is(Refusal.NoTarget, "either", fallen);
        Is(Refusal.NotItsSpell, "none-such");
        Is(Refusal.OthersSpell, "theirs", foe);
        Is(Refusal.OthersSpell, "theirs");
        Is(Refusal.SpellUnfinished, "later", foe);
        Is(Refusal.NoTarget, "later");
        Is(Refusal.TooFewActionPoints, "long");
        Is(Refusal.TooLittleMana, "dear");
        // Weapons that carry a spell on nobody holds here.
        Is(Refusal.NoSecondTarget, "bolt", foe, other);
        // Two bodies, and one lies there; one of its own side is none.
        Is(Refusal.NoFallenEnemy, "bodies");
        Is(Refusal.NoFallenEnemy, "thrall");
        Is(Refusal.NoSuchCreature, "ghost");
        // (The wolf that stands there is another spell's.)
        Is(null, "wolf");
        Hurt(other, 0);
        Is(Refusal.NoFallenEnemy, "bodies");
        // One of the spell's wolves is there, whoever of the side called it.
        Is(Refusal.TooManySummons, "thrall");
        Hurt(called, 0);
        Is(Refusal.SpellUnfinished, "thrall");
        Hurt(hero, 1);
        Is(Refusal.TooFewHp, "blood");
        Hurt(hero, 2);
        Is(null, "blood");
        // Not one that is taken for one of the others by its file.
        Is(Refusal.OthersSpell, "theirs", foe);
        // Nor while an answer is waited for, or once the battle is over: as with every action.
        table.Do(on => on.EndTurn(), NoArtifact);
        foreach (var foes in new[] { foe, other })
            Hurt(foes, 0);
        table.Do(on => on.Happened(() => { }), NoArtifact);
        Assert.Equal((BattleOutcome.Victory, Refusal.NotItsTurn), (battle.Outcome, battle.WhyNotCast("blood")));
    }

    /// <summary>The limit counts the side's living creatures that this very spell called (R 26, table L9): not another spell's of the same kind, and none that something else called.</summary>
    [Fact]
    public void OneMoreOfTheSidesCreaturesIsRefusedWhoeverCalledThem()
    {
        var wolf = new Creature("wolf", "Wolf", One("wolf", BattleSide.Party, 10).Sheet, new());
        Fighter Called(string id, string by, BattleSide side = BattleSide.Party, string? with = Id, string what = "wolf") => new(id, id, side, wolf.Sheet) { SummonedBy = by, CalledAs = what, CalledWith = with };
        var spell = Casts(Spell.Nobody, new SpellPart.Summon { Creature = "wolf", MostActive = 2 });
        Refusal? Why(params Fighter[] called) => Begun(RulesWith(new Dictionary<string, Spell> { [Id] = spell }, creature: _ => wolf), [Hero(), Friend(), Foe(), .. called]).Battle.WhyNotCast(Id);
        Assert.Null(Why(Called("a", "hero")));
        Assert.Equal(Refusal.TooManySummons, Why(Called("a", "hero"), Called("b", "friend")));
        Assert.Null(Why(Called("a", "hero"), Called("b", "foe", BattleSide.Enemies)));
        Assert.Null(Why(Called("a", "hero"), Called("b", "hero", with: "another-spell")));
        Assert.Null(Why(Called("a", "hero"), Called("b", "hero", with: null)));
        Assert.Null(Why(Called("a", "hero"), Called("b", "hero", what: "bear")));
    }

    /// <summary>The fallen a spell uses up are the other side's: no hero, no companion, and nothing that never lived.</summary>
    [Fact]
    public void ABodyIsNoHeroAndLived()
    {
        var spell = Casts(Spell.Nobody, Slows(SpellPart.Self)) with { UsesFallen = 1 };
        Refusal? With(Fighter caster, Fighter fallen, Fighter other)
        {
            var battle = Begun(spell, caster, fallen, other).Battle;
            Hurt(fallen, 0);
            return battle.WhyNotCast(Id);
        }
        // (One that has its body waits for the step that uses them up.)
        Assert.Equal((Refusal.SpellUnfinished, Refusal.NoFallenEnemy), (With(Hero(), Foe(), Foe(id: "other")), With(Hero(), Foe(new() { Inert = true }), Foe(id: "other"))));
        var wolf = Friend(id: "wolf");
        Assert.Equal((Refusal.NoFallenEnemy, Refusal.SpellUnfinished), (With(Foe(), Friend(), Hero()), With(Foe(), new("wolf", "Wolf", BattleSide.Party, wolf.Sheet) { SummonedBy = "hero", CalledAs = "wolf" }, Hero())));
        Assert.Equal(Refusal.NoFallenEnemy, With(Foe(), Foe(id: "other"), Hero()));
    }

    [Fact]
    public void OnlyWhomASpellNamesCastsIt()
    {
        var spell = Casts(Spell.Enemy, Strikes(SpellPart.Target)) with { Casters = ["talos", "juila"] };
        Refusal? Of(string? file)
        {
            var (hero, foe) = (One("foe", BattleSide.Enemies, 90), Hero());
            Fighter named = new(hero.Id, hero.Name, hero.Side, hero.Sheet) { CalledAs = file };
            return Begun(spell, named, foe).Battle.WhyNotCast(Id, foe);
        }
        Assert.Equal((null, null, Refusal.OthersSpell, Refusal.OthersSpell), (Of("talos"), Of("juila"), Of("orc"), Of(null)));
        // A list without a name shuts nobody out.
        Assert.Null(Begun(spell with { Casters = [] }, Hero(), Foe()) is var table ? table.Battle.WhyNotCast(Id, table.Battle.Find("foe")) : null);
    }

    [Fact]
    public void AnUndeadCastsNothingButByTheOldArt()
    {
        var spell = Casts(Spell.Nobody, Slows(SpellPart.Self));
        Refusal? Of(FighterTraits traits) => Begun(spell, Hero(traits, "undead"), Foe()).Battle.WhyNotCast(Id);
        Assert.Equal((Refusal.RaceCannotCast, null), (Of(new()), Of(new() { CastsDespiteRace = true })));
        // First of all: also one it doesn't know.
        Assert.Equal(Refusal.RaceCannotCast, Begun(spell, Hero(race: "undead"), Foe()).Battle.WhyNotCast("none-such"));
    }

    /// <summary>A cast is an action like any other: a class may forbid it, before anything else is asked, and somebody may have foretold it.</summary>
    [Fact]
    public void AClassMayForbidItAndSomebodyMayForetellIt()
    {
        Dictionary<string, Spell> spells = new() { [Id] = Casts(Spell.Nobody, Slows(SpellPart.Self)) };
        Refusal? With(string spell, params string[] allowed) =>
            Begun(RulesWith(spells, classes: _ => ClassScenes.Kit(new ActionRestriction { AllowedActions = allowed })), Hero(), Foe()).Battle.WhyNotCast(spell);
        Assert.Equal((null, Refusal.Forbidden, Refusal.Forbidden), (With(Id, "attack", "spell"), With(Id, "attack", "skill"), With("none-such", "attack")));
        foreach (var (foretold, right) in new[] { (ActionRestriction.Spell, true), (ActionRestriction.Skill, false) })
        {
            var (hero, foe) = (Hero(), Foe());
            var table = Begun(RulesWith(spells), hero, foe);
            Bear(hero, For(9, new BattleEffect.Foretold(foretold, 50, -20, 2, 10)) with { By = "foe" });
            Assert.Equal(("foe", "hero", ActionRestriction.Spell, right), table.Cast().OfType<ForetellingTold>().Select(told => (told.Foreteller, told.Fighter, told.Action, told.Right)).Single());
        }
    }

    // ---------- Misses ----------

    static TimedEffect Missing(double percent) => For(99, new BattleEffect.SpellsMissPercent(percent));

    [Fact]
    public void AMissedTargetLosesTheWholeSpellWhichIsPaidAndCounted()
    {
        var spell = Casts(Spell.Enemy, Strikes(SpellPart.Target), Puts(SpellPart.Target, "exposed"), Slows(SpellPart.Self), Strikes(SpellPart.OtherEnemies));
        var (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        var table = Begun(spell, hero, foe, other);
        Bear(foe, Missing(30));
        var mana = hero.Sheet.Mana;
        // One draw, and no other is taken.
        Assert.Equal("SpellCast ManaLost SpellMissed", Told(table.Cast(foe, 0.29)));
        Assert.Equal((mana - 10, Id, 1), (hero.Sheet.Mana, hero.Tally.LastSpell, hero.Tally.CastsInARow));
        // At its chance it hits: the other one's draw comes before anything happens.
        Assert.Equal("SpellCast ManaLost HpLost EffectBegan EffectBegan HpLost", Told(table.CastAgain(hero, foe, 0.3, Hits, Comes)));
    }

    [Fact]
    public void OfManyEachIsMissedByItselfBeforeAnythingHappens()
    {
        var spell = Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies), Slows(SpellPart.AllEnemies), Strikes(SpellPart.AllEnemies, 50), Slows(SpellPart.Self));
        var (hero, foe, other, third) = (Hero(), Foe(), Foe(id: "other"), Foe(id: "third"));
        var table = Begun(spell, hero, foe, other, third);
        foreach (var one in new[] { foe, other, third })
            Bear(one, Missing(50));
        var happened = table.Cast(null, 0.9, 0.1, 0.9);
        Assert.Equal("SpellCast ManaLost SpellMissed HpLost HpLost EffectBegan EffectBegan HpLost HpLost EffectBegan", Told(happened));
        // Nothing of it is for the one it missed.
        Assert.Equal((1500, 0, 1500), (Damage(happened, foe), Damage(happened, other), Damage(happened, third)));
        Assert.Equal((2, 1, 2, 1), (foe.Effects.Count, other.Effects.Count, third.Effects.Count, hero.Effects.Count));
        // Nor what comes before the hit.
        (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        table = Begun(Casts(Spell.Nobody, Slows(SpellPart.AllEnemies), Strikes(SpellPart.AllEnemies)), hero, foe, other);
        Bear(foe, Missing(50));
        Assert.Equal("SpellCast ManaLost SpellMissed EffectBegan HpLost", Told(table.Cast(null, 0.1, Hits)));
        Assert.Equal((1, 1), (foe.Effects.Count, other.Effects.Count));
    }

    [Fact]
    public void OneThatOnlyWeakensManyIsNeverMissed()
    {
        var (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        var table = Begun(Casts(Spell.Nobody, Slows(SpellPart.AllEnemies), Puts(SpellPart.AllEnemies, "exposed")), hero, foe, other);
        Bear(foe, Missing(100));
        // Two draws, both the status's.
        Assert.Equal("SpellCast ManaLost EffectBegan EffectBegan EffectBegan EffectBegan", Told(table.Cast(null, Comes, Comes)));
    }

    [Fact]
    public void AHarpysOwnLuckAddsToWhatLastsOnIt()
    {
        var chance = SheetCases.ShippedRaces.Single(race => race.Id == "harpy").Race.Passive.Effects.OfType<IncomingSpellMissChance>().Sum(misses => misses.Amount);
        Assert.InRange(chance, 1, 50);
        var (hero, foe) = (Hero(), Foe(race: "harpy"));
        var table = Begun(Casts(Spell.Enemy, Slows(SpellPart.Target)), hero, foe);
        Bear(foe, Missing(20));
        Assert.Contains(table.Cast(foe, (20 + chance) / 100 - 0.001), one => one is SpellMissed);
        Assert.DoesNotContain(table.CastAgain(hero, foe, (20 + chance) / 100), one => one is SpellMissed);
    }

    // ---------- Whom it is for ----------

    // Whom a part heals or strikes in a battle of three against three: everybody by a draw of a middle luck.
    static string Reached(string to, string target = Spell.Nobody, string? picked = null, double[]? draws = null, Action<Battle>? before = null)
    {
        SpellPart part = to is SpellPart.Target or SpellPart.AllEnemies or SpellPart.OtherEnemies or SpellPart.RandomEnemy or SpellPart.AnotherEnemy ? Strikes(to) : new SpellPart.Barrier { To = to, Percent = 1, Turns = 2 };
        var table = Begun(Casts(target, part), Hero(), Friend(), Friend(id: "second"), Foe(), Foe(id: "other"), Foe(id: "third"));
        before?.Invoke(table.Battle);
        var happened = table.Cast(picked is null ? null : table.Battle.Find(picked), draws ?? []);
        return string.Join(" ", happened.Select(one => one is HpLost { Cause.Kind: CauseKind.Spell } lost ? lost.Fighter : one is EffectBegan began ? began.Fighter : null).OfType<string>());
    }

    [Fact]
    public void EveryPartReachesThoseItIsFor()
    {
        static void Wounded(Battle battle, params (string Id, double Share)[] all)
        {
            foreach (var (id, share) in all)
                Hurt(battle.Find(id)!, battle.Find(id)!.MaxHp!.Value * share);
        }
        Assert.Equal("other", Reached(SpellPart.Target, Spell.Enemy, "other", [Hits]));
        Assert.Equal("foe other third", Reached(SpellPart.AllEnemies, draws: [Hits, Hits, Hits]));
        // The picked one's draw is taken too: missed, it is spared by nobody else's.
        Assert.Equal("foe third", Reached(SpellPart.OtherEnemies, Spell.Enemy, "other", [Hits, Hits, Hits]));
        // One drawn, then whether it is missed.
        Assert.Equal("other", Reached(SpellPart.RandomEnemy, draws: [0.34, Hits]));
        Assert.Equal("third", Reached(SpellPart.RandomEnemy, draws: [0.99, Hits]));
        Assert.Equal("third", Reached(SpellPart.AnotherEnemy, Spell.Enemy, "other", [Hits, 0.5, Hits]));
        Assert.Equal("friend", Reached(SpellPart.Ally, Spell.Ally, "friend"));
        Assert.Equal("hero", Reached(SpellPart.Ally, Spell.Ally, "hero"));
        Assert.Equal("hero", Reached(SpellPart.Self));
        Assert.Equal("hero friend second", Reached(SpellPart.AllAllies));
        Assert.Equal("friend second", Reached(SpellPart.OtherAllies));
        Assert.Equal("friend", Reached(SpellPart.MostWoundedAlly, before: battle => Wounded(battle, ("hero", 0.5), ("friend", 0.2), ("second", 0.3))));
        // By their share, not by the points; of several alike the first.
        Assert.Equal("friend", Reached(SpellPart.MostWoundedAlly, before: battle =>
        {
            (battle.Find("second")!.MaxHp, var most) = (1000, battle.Find("friend")!.MaxHp!.Value);
            Assert.True(most > 10_000);
            Wounded(battle, ("friend", 0.5), ("second", 0.9));
        }));
        Assert.Equal("hero", Reached(SpellPart.MostWoundedAlly));
        Assert.Equal("second", Reached(SpellPart.MostWoundedOtherAlly, Spell.Ally, "friend", before: battle => Wounded(battle, ("hero", 0.5), ("friend", 0.2), ("second", 0.3))));
        Assert.Equal("second", Reached(SpellPart.MostAfflictedAlly, before: battle =>
        {
            Bear(battle.Find("friend")!, For(9, new BattleEffect.AttributePercent("luck", -5), "a"));
            Bear(battle.Find("second")!, For(9, new BattleEffect.AttributePercent("luck", -5), "a"), For(9, new BattleEffect.AttributePercent("mind", -5), "b"));
            Bear(battle.Find("hero")!, For(9, new BattleEffect.AttributePercent("luck", 5), "a"), For(9, new BattleEffect.AttributePercent("mind", 5), "b"), For(9, new BattleEffect.AttributePercent("speed", 5), "c"));
        }));
    }

    [Fact]
    public void NothingReachesTheFallen()
    {
        static void Falls(Battle battle)
        {
            foreach (var id in new[] { "second", "other" })
                Hurt(battle.Find(id)!, 0);
        }
        // (The last draw is an artifact on the one who lies there.)
        Assert.Equal("foe third", Reached(SpellPart.AllEnemies, draws: [Hits, Hits, NoArtifact], before: Falls));
        Assert.Equal("hero friend", Reached(SpellPart.AllAllies, draws: [NoArtifact], before: Falls));
        Assert.Equal("friend", Reached(SpellPart.OtherAllies, draws: [NoArtifact], before: Falls));
        Assert.Equal("third", Reached(SpellPart.RandomEnemy, draws: [0.5, Hits, NoArtifact], before: Falls));
    }

    [Fact]
    public void StrikesAtRandomDrawAndMissEachAnew()
    {
        var (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        var table = Begun(Casts(Spell.Nobody, Strikes(SpellPart.RandomEnemy, 20, 4)), hero, foe, other);
        Bear(foe, Missing(50));
        // Whom, then whether it is missed: the first is missed once and struck the next time.
        var happened = table.Cast(null, 0.1, 0.4, 0.1, 0.6, 0.9, Hits, 0.1, 0.4);
        Assert.Equal("SpellCast ManaLost SpellMissed HpLost HpLost SpellMissed", Told(happened));
        Assert.Equal((200, 200), (Damage(happened, foe), Damage(happened, other)));
        // "Another" is none the spell has struck.
        (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        happened = Begun(Casts(Spell.Nobody, Strikes(SpellPart.RandomEnemy), Strikes(SpellPart.AnotherEnemy)), hero, foe, other).Cast(null, 0.1, Hits, 0.1, Hits);
        Assert.Equal((1000, 1000), (Damage(happened, foe), Damage(happened, other)));
    }

    [Fact]
    public void StrikesGoOnAtOneWhoStillStands()
    {
        var (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        var table = Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target, 100, 5)), hero, foe, other);
        Hurt(foe, 2500);
        // One draw for the miss; the third strike fells it, which leaves nothing.
        var happened = table.Cast(foe, Hits, NoArtifact);
        Assert.Equal([1000, 1000, 500], Losses(happened, "foe").Select(lost => lost.Amount));
        Assert.Equal((false, 0), (foe.Alive, Damage(happened, other)));
        // At random they go on among those who stand.
        (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        table = Begun(Casts(Spell.Nobody, Strikes(SpellPart.RandomEnemy, 100, 3)), hero, foe, other);
        Hurt(foe, 500);
        happened = table.Cast(null, 0.1, Hits, NoArtifact, 0.1, Hits, 0.1, Hits);
        Assert.Equal((500, 2000), (Damage(happened, foe), Damage(happened, other)));
    }

    // ---------- Who steps in ----------

    [Fact]
    public void AnEnemysTauntDrawsASpellButNoHelp()
    {
        var (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        Dictionary<string, Spell> spells = new() { [Id] = Casts(Spell.Enemy, Strikes(SpellPart.Target)), ["help"] = Casts(Spell.Ally, Heals(SpellPart.Ally)) };
        var table = Begun(RulesWith(spells), hero, foe, other);
        Bear(other, For(99, new BattleEffect.Held(new TauntChance { Amount = 60 })));
        // The taunt's draw, then the miss of whom it strikes.
        var happened = table.Cast(foe, 0.59, Hits);
        Assert.Equal((0, 1000), (Damage(happened, foe), Damage(happened, other)));
        Assert.Equal("other", happened.OfType<SpellCast>().Single().Target);
        table.UntilNextTurnOf(hero);
        table.Do(battle => battle.Cast("help", hero));
        Assert.Equal(1000, Damage(table.CastAgain(hero, foe, 0.6, Hits), foe));
    }

    // ---------- Two targets ----------

    const string Lament = "weapon-masterwork-lament-50-elaqu3-hfsta-elblu";

    [Fact]
    public void LamentCarriesASpellForOneToASecondTarget()
    {
        Dictionary<string, Spell> spells = new()
        {
            [Id] = Casts(Spell.Enemy, Slows(SpellPart.Self), Strikes(SpellPart.Target), Puts(SpellPart.Target, "exposed")), ["help"] = Casts(Spell.Ally, Heals(SpellPart.Ally)), ["any"] = Casts(Spell.AnyAlly, Heals(SpellPart.Ally)),
            ["other"] = Casts(Spell.OtherAlly, Heals(SpellPart.Ally)), ["many"] = Casts(Spell.Enemy, Strikes(SpellPart.Target), Strikes(SpellPart.OtherEnemies, 50)), ["all"] = Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies)),
            ["self"] = Casts(Spell.Enemy, Slows(SpellPart.Self)), ["either"] = Casts(Spell.EnemyOrAlly, Strikes(SpellPart.Target), Heals(SpellPart.Ally)),
        };
        var (hero, friend, fallen, foe, other, third) = (Hero(worn: new() { PrimaryHand = Lament }), Friend(), Friend(id: "fallen"), Foe(), Foe(id: "other"), Foe(id: "third"));
        var table = Begun(RulesWith(spells), hero, friend, fallen, foe, other, third);
        var battle = table.Battle;
        Hurt(fallen, 0);
        Assert.Null(battle.WhyNotCast("any", hero, friend));
        Assert.Null(battle.WhyNotCast(Id, foe, other));
        Assert.Null(battle.WhyNotCast("help", hero, friend));
        Assert.Null(battle.WhyNotCast("either", foe, other));
        Assert.Null(battle.WhyNotCast("either", friend, hero));
        foreach (var (spell, target, second) in new[]
        {
            (Id, foe, foe), (Id, foe, friend), ("help", hero, foe), ("help", hero, hero), ("many", foe, other), ("all", foe, other), ("self", foe, other), ("other", friend, hero),
            // Never from one side to the other.
            ("either", foe, friend), ("either", friend, foe),
            // Neither from one who lies there nor to one.
            ("any", fallen, hero), ("any", hero, fallen),
        })
            Assert.Equal((spell, Refusal.NoSecondTarget), (spell, battle.WhyNotCast(spell, target, second)));
        Hurt(third, 0);
        Assert.Equal(Refusal.NoSecondTarget, battle.WhyNotCast(Id, foe, third));
        Hurt(third, 1000);
        // Half as much Mana again, and only with a second one. (The staff itself takes a fifth off.)
        Assert.Equal((8, 12), (battle.NumbersFor(hero, Id)!.Mana, battle.NumbersFor(hero, Id, second: true)!.Mana));
        hero.Sheet = hero.Sheet with { Mana = 11 };
        Assert.Equal((null, Refusal.TooLittleMana), (battle.WhyNotCast(Id, foe), battle.WhyNotCast(Id, foe, other)));
        hero.Sheet = hero.Sheet with { Mana = 12 };

        var power = battle.NumbersFor(hero, Id)!.Power;
        var happened = table.Do(on => on.Cast(Id, foe, other), Hits, Comes, Hits, Comes);
        // What is for the caster comes once.
        Assert.Equal("SpellCast ManaLost EffectBegan HpLost EffectBegan SpellCarried HpLost EffectBegan", Told(happened));
        Assert.Equal((power, power, 0, 1), (Damage(happened, foe), Damage(happened, other), hero.Sheet.Mana, hero.Tally.CastsInARow));
        Assert.Equal(("hero", "other", Id, Lament), happened.OfType<SpellCarried>().Single() is var carried ? (carried.Fighter, carried.Target, carried.Spell.Id, carried.By.Id) : default);
    }

    /// <summary>
    /// What the caster or another ally gets by the damage, a fall or a healing's surplus counts for both of Lament's targets together, once (GM7-82): Obsidian Pillar's barrier, Phoenix Spear's Mana, Mending
    /// Spring's surplus. Where both are missed there is nothing of it.
    /// </summary>
    [Fact]
    public void WhatLamentsCasterGetsIsForBothTogetherOnce()
    {
        static ActorEquipment Staff() => new() { PrimaryHand = Lament };
        (double Dealt, double Barrier, int Times, double Healed) Of(double first, double second)
        {
            var (hero, foe, other) = (Hero(worn: Staff()), Foe(), Foe(id: "other"));
            var table = Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target), new SpellPart.Barrier { To = SpellPart.Self, DamagePercent = 30, Turns = 2 }, new SpellPart.Heal { To = SpellPart.Self, Percent = 5, DamagePercent = 10 }), hero, foe, other);
            Hurt(hero, 1);
            Bear(foe, Missing(50));
            Bear(other, Missing(50));
            var happened = table.Do(on => on.Cast(Id, foe, other), first, second);
            return (Damage(happened, foe) + Damage(happened, other), hero.BarrierTotal, happened.OfType<EffectBegan>().Count(), Healed(happened, "hero"));
        }
        const double Lands = 0.9, Past = 0.1;
        var (dealt, barrier, times, healed) = Of(Lands, Lands);
        var one = dealt / 2;
        Assert.True(one >= 1000);
        Assert.Equal((Math.Floor(dealt * 0.3), 1, Math.Floor(one * 0.05 + dealt * 0.1)), (barrier, times, healed));
        foreach (var (first, second) in new[] { (Lands, Past), (Past, Lands) })
            Assert.Equal((one, Math.Floor(one * 0.3), 1, Math.Floor(one * 0.15)), Of(first, second));
        Assert.Equal((0, 0, 0, 0), Of(Past, Past));

        // Phoenix Spear: "If it defeats the target, you regain half of its Mana cost": whichever falls, and once if both do.
        double Regained(bool first, bool second)
        {
            var (hero, foe, other) = (BattleSpellHitsTests.Minded(Hero(worn: Staff())), Foe(), Foe(id: "other"));
            var table = Begun(BattleSpellHitsTests.Known("phoenix-spear-fire-damage"), hero, foe, other, Foe(id: "third"));
            foreach (var (fighter, falls) in new[] { (foe, first), (other, second) })
                if (falls)
                    Hurt(fighter, 1);
            List<double> draws = [Hits, .. first ? [NoArtifact] : Array.Empty<double>(), Hits, .. second ? [NoArtifact] : Array.Empty<double>()];
            var told = table.Do(on => on.Cast(Id, foe, other), [.. draws]).OfType<ManaRestored>().ToList();
            Assert.InRange(told.Count, 0, 1);
            return told.Sum(restored => restored.Amount);
        }
        var back = Regained(true, false);
        Assert.True(back > 0);
        Assert.Equal((back, back, 0), (Regained(false, true), Regained(true, true), Regained(false, false)));

        // Mending Spring: what both had too much heals the most wounded of the others, once, and never either of the two.
        var (caster, friend, next, third) = (Hero(worn: Staff()), Friend(), Friend(id: "next"), Friend(id: "third"));
        var spring = Begun(BattleSpellHitsTests.Known("mending-spring-water-support"), caster, friend, next, third, Foe());
        var power = spring.Battle.NumbersFor(caster, Id)!.Power;
        Hurt(friend, friend.MaxHp!.Value - 300);
        Hurt(next, next.MaxHp!.Value - 100);
        Hurt(third, 1);
        Assert.Equal($"friend 300, next 100, third {2 * power - 400}", string.Join(", ", spring.Do(on => on.Cast(Id, friend, next)).OfType<HpRestored>().Select(one => $"{one.Fighter} {one.Amount}")));
        // Not even where the second of them is still the most wounded.
        (caster, friend, next, third) = (Hero(worn: Staff()), Friend(), Friend(id: "next"), Friend(id: "third"));
        spring = Begun(BattleSpellHitsTests.Known("mending-spring-water-support"), caster, friend, next, third, Foe());
        Hurt(friend, friend.MaxHp!.Value - 300);
        Hurt(next, 1);
        Hurt(third, third.MaxHp!.Value - power);
        var told = spring.Do(on => on.Cast(Id, friend, next)).OfType<HpRestored>().Select(one => $"{one.Fighter} {one.Amount}").ToList();
        Assert.True(next.Sheet.Hp < third.Sheet.Hp - power);
        Assert.Equal($"friend 300, next {power}, third {power - 300}", string.Join(", ", told));

        // And a barrier by what both had too much.
        (caster, friend, next) = (Hero(worn: Staff()), Friend(), Friend(id: "next"));
        var shield = Begun(Casts(Spell.Ally, Heals(SpellPart.Ally), new SpellPart.Barrier { To = SpellPart.Self, SurplusPercent = 100, Turns = 2 }), caster, friend, next, Foe());
        Hurt(friend, friend.MaxHp!.Value - 300);
        Hurt(next, next.MaxHp!.Value - 100);
        shield.Do(on => on.Cast(Id, friend, next));
        Assert.Equal(2 * shield.Battle.NumbersFor(caster, Id)!.Power - 400, caster.BarrierTotal);
    }

    [Fact]
    public void EachOfTheTwoIsMissedByItselfAndTheFallenIsLeftOut()
    {
        static (Table Table, Fighter Hero, Fighter Foe, Fighter Other, Fighter Third) Four()
        {
            var (hero, foe, other, third) = (Hero(worn: new() { PrimaryHand = Lament }), Foe(), Foe(id: "other"), Foe(id: "third"));
            return (Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target)), hero, foe, other, third), hero, foe, other, third);
        }
        var (table, hero, foe, other, third) = Four();
        Bear(foe, Missing(50));
        Bear(other, Missing(50));
        var happened = table.Do(on => on.Cast(Id, foe, other), 0.1, 0.9);
        Assert.Equal("SpellCast ManaLost SpellMissed SpellCarried HpLost", Told(happened));
        Assert.Equal(0, Damage(happened, foe));
        // The first one's fall doesn't end it; a second one who fell gets nothing, and nobody is told that it is carried on.
        (table, hero, foe, other, third) = Four();
        Hurt(foe, 1);
        happened = table.Do(on => on.Cast(Id, foe, other), Hits, NoArtifact, Hits);
        Assert.Contains(happened, one => one is SpellCarried);
        // Both drawn to the same one, which falls by the first.
        (table, hero, foe, other, third) = Four();
        Bear(third, For(99, new BattleEffect.Held(new TauntChance { Amount = 100 })));
        Hurt(third, 1);
        happened = table.Do(on => on.Cast(Id, foe, other), 0, 0, Hits, NoArtifact);
        Assert.Equal((1, 0), (Damage(happened, third), happened.OfType<SpellCarried>().Count()));
    }

    // ---------- In a row ----------

    [Fact]
    public void ARowOfCastsMakesASpellStrongerAndDearer()
    {
        Dictionary<string, Spell> spells = new()
        {
            [Id] = Casts(Spell.Enemy, Strikes(SpellPart.Target) with { More = [More(25, per: SpellMore.CastsInARow)] }) with { RepeatManaPercent = 20 }, ["other"] = Casts(Spell.Nobody, Slows(SpellPart.Self)),
        };
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(RulesWith(spells), hero, foe);
        (double, double) Next(params double[] draws)
        {
            var happened = table.CastAgain(hero, foe, draws);
            return (Damage(happened, foe), happened.OfType<ManaLost>().Single().Amount);
        }
        Assert.Equal((1000, 10), Next(Hits));
        Assert.Equal((1250, 12), Next(Hits));
        // A missed one counts, and so does what is between them but another spell.
        Bear(foe, Missing(50));
        Assert.Equal((0, 14), Next(0.1));
        table.UntilNextTurnOf(hero);
        table.Do(battle => battle.Attack(foe), 0.999);
        Assert.Equal((1750, 16), Next(0.6));
        Assert.Equal(16 + 2, table.Battle.NumbersFor(hero, Id)!.Mana);
        table.UntilNextTurnOf(hero);
        table.Do(battle => battle.Cast("other"));
        Assert.Equal((1000, 10), Next(0.6));
        Assert.Equal((6, 0), (hero.Tally.CastsByElement["none"], foe.Tally.CastsByElement.Count));
    }

    /// <summary>A battle that is written and opened again in the middle of a row goes on alike.</summary>
    [Fact]
    public void ARowGoesOnInABattleThatWasSaved()
    {
        var spell = Casts(Spell.Enemy, Strikes(SpellPart.Target) with { More = [More(25, per: SpellMore.CastsInARow), More(1, per: SpellMore.ElementCasts)] }) with { RepeatManaPercent = 20 };
        var rules = RulesWith(new Dictionary<string, Spell> { [Id] = spell });
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(rules, hero, foe);
        table.Cast(foe, Hits);
        table.CastAgain(hero, foe, Hits);
        table.UntilNextTurnOf(hero);
        var state = RecordSerializer.FromBinary<BattleState>(RecordSerializer.ToBinary(table.Battle.ToState(["hero"])));
        var opened = Battle.Open(rules, state, new Dictionary<string, ActorSheet> { ["hero"] = hero.Sheet }, () => Hits)!;
        Assert.Null(BattleWhole.Difference(BattleWhole.Of(table.Battle), BattleWhole.Of(opened)));
        var (kept, again) = (table.Cast(foe, Hits), opened.Cast(Id, opened.Find("foe")));
        Assert.Null(BattleWhole.Difference(kept, again));
        Assert.Equal((1520, 14), (Damage(kept, foe), kept.OfType<ManaLost>().Single().Amount));
        Assert.Null(BattleWhole.Difference(BattleWhole.Of(table.Battle), BattleWhole.Of(opened)));
        Assert.Equal((Id, 3, 3), (opened.Find("hero")!.Tally.LastSpell, opened.Find("hero")!.Tally.CastsInARow, opened.Find("hero")!.Tally.CastsByElement["none"]));
    }

    // ---------- Ranks ----------

    [Fact]
    public void TheRanksBoughtForItCount()
    {
        var spell = Casts(Spell.Enemy, Strikes(SpellPart.Target)) with { Augments = [Spell.AugmentPower, Spell.AugmentMana] };
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(spell, hero, foe);
        var plain = table.Cast(foe, Hits);
        Knowing(hero, new KnownSpell { Id = Id, Ranks = new Dictionary<string, int> { [Spell.AugmentPower] = 5, [Spell.AugmentMana] = 5 } });
        var (numbers, raised) = (table.Battle.NumbersFor(hero, Id)!, table.CastAgain(hero, foe, Hits));
        Assert.Equal((1000, 10), (Damage(plain, foe), plain.OfType<ManaLost>().Single().Amount));
        Assert.Equal((numbers.Power, (double)numbers.Mana), (Damage(raised, foe), raised.OfType<ManaLost>().Single().Amount));
        Assert.True(numbers is { Power: > 1000, Mana: < 10 });
    }

    // ---------- What waits for its step ----------

    [Fact]
    public void ASpellWithAPartNoRuleKnowsIsRefusedAndTheTestsMayCastTheRest()
    {
        var spells = new Dictionary<string, Spell> { [Id] = Casts(Spell.Enemy, Strikes(SpellPart.Target), Lasts(SpellPart.Target, new DrainHealingPercent { Amount = 20 }), Slows(SpellPart.Target)) };
        var (hero, foe) = (Hero(), Foe());
        Assert.Equal(Refusal.SpellUnfinished, Begun(RulesWith(spells), hero, foe).Battle.WhyNotCast(Id, foe));
        (hero, foe) = (Hero(), Foe());
        Hurt(hero, 100);
        Assert.Equal("SpellCast ManaLost HpLost EffectBegan", Told(Begun(RulesWith(spells, unfinished: true), hero, foe).Cast(foe, Hits)));
    }

    // ---------- The season's ----------

    [Fact]
    public void ASpellOfTheSeasonsIsCastInTheFirst()
    {
        SpellSeason In(string season, string name, params SpellPart[] parts) => new() { Season = season, Name = name, Parts = parts };
        var spell = Casts(Spell.Nobody) with { Seasons = [In("summer", "Blaze", Strikes(SpellPart.AllEnemies)), In("autumn", "Wither", new SpellPart.Drain { Percent = 1 })] };
        var (hero, foe) = (Hero(), Foe());
        var happened = Begun(spell, hero, foe).Cast(null, Hits);
        Assert.Equal("SpellCast ManaLost SeasonTurned HpLost", Told(happened));
        Assert.Equal(new SeasonTurned("hero", "Blaze", new(CauseKind.Spell, Id, "Test Spell: Blaze")), happened[2]);
    }
}
