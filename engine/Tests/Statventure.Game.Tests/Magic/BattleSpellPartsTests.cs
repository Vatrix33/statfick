using System.Reflection;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;
using static Statventure.Game.Tests.CastScenes;
using static Statventure.Game.Tests.ElementScenes;
using Spell = Statventure.Game.Data.Magic.Spell;

namespace Statventure.Game.Tests;

/// <summary>
/// What the parts of a spell do (GM7 step A8; Docs/Game/Magic.md, "A cast, in order", 8 and 9): hits with what they do more to whom, statuses with them, healing,
/// barriers, cures, statuses ended and what lasts. Who is cast at and missed is <see cref="BattleCastingTests"/>'.
/// </summary>
public class BattleSpellPartsTests
{
    static TimedEffect Bearing(string status, int stacks = 1) => new($"status:{status}", status, new BattleEffect.Status(status, Rules.Elements.Statuses[status], stacks, 1, 0, [])) { Ends = 9 };

    // What a hit of 1000 does to a foe the battle is made ready for.
    static double Hit(SpellPart.Damage part, Action<Table, Fighter, Fighter>? before = null, FighterTraits? traits = null, string? race = null)
    {
        var (hero, foe) = (Hero(), Foe(traits, race));
        var table = Begun(Casts(Spell.Enemy, part), hero, foe);
        before?.Invoke(table, hero, foe);
        return Damage(table.Cast(foe, Hits), foe);
    }

    static SpellPart.Damage With(params SpellMore[] more) => Strikes(SpellPart.Target) with { More = more };

    // ---------- Hits ----------

    [Fact]
    public void AHitDoesItsShareOfThePower()
    {
        Assert.Equal((1000, 355, 2000), (Hit(Strikes(SpellPart.Target)), Hit(Strikes(SpellPart.Target, 35.5)), Hit(Strikes(SpellPart.Target, 200))));
        // Armor meets no spell, the resistance to its element does; it may be of another.
        var icy = Resisting("ice", 40);
        Assert.Equal((1000, 600, 1000), (Hit(Strikes(SpellPart.Target), traits: new() { BaseArmor = 900 }), Hit(Strikes(SpellPart.Target) with { Element = "ice" }, traits: icy), Hit(Strikes(SpellPart.Target), traits: icy)));
    }

    /// <summary>Points of the resistance it doesn't meet, never below none; what makes one more vulnerable stays.</summary>
    [Theory]
    [InlineData(40, null, 600)]
    [InlineData(40, 15.0, 750)]
    [InlineData(40, 60.0, 1000)]
    [InlineData(-20, 15.0, 1200)]
    public void PenetrationTakesPointsOffTheResistance(double resistance, double? penetration, double damage) =>
        Assert.Equal(damage, Hit(Strikes(SpellPart.Target) with { Penetration = penetration }, traits: Resisting("none", resistance)));

    [Fact]
    public void MoreDamageIsAddedUpForWhomItHolds()
    {
        Assert.Equal((1150, 900), (Hit(With(More(15))), Hit(With(More(-10)))));
        // A status, none of it, a race, few HP.
        SpellCondition burning = new() { Status = "burning" }, unburnt = new() { Without = "burning" }, devil = new() { Races = ["devil", "undead"] }, weak = new() { HpBelowPercent = 50 };
        void Burns(Table table, Fighter hero, Fighter foe) => Bear(foe, Bearing("burning"));
        Assert.Equal((1500, 1000), (Hit(With(More(50, burning)), Burns), Hit(With(More(50, burning)))));
        Assert.Equal((1000, 1500), (Hit(With(More(50, unburnt)), Burns), Hit(With(More(50, unburnt)))));
        Assert.Equal(Hit(With(More(50)), race: "undead"), Hit(With(More(50, devil)), race: "undead"));
        Assert.Equal(1000, Hit(With(More(50, devil))));
        Assert.Equal((1500, 1000), (Hit(With(More(50, weak)), (_, _, foe) => Hurt(foe, foe.MaxHp!.Value * 0.49)), Hit(With(More(50, weak)), (_, _, foe) => Hurt(foe, foe.MaxHp!.Value * 0.5 + 1))));
        // All of a condition must hold, and several are one sum.
        SpellCondition both = new() { Status = "burning", HpBelowPercent = 50 };
        Assert.Equal((1000, 1700), (Hit(With(More(50, both)), Burns), Hit(With(More(50, burning), More(20)), Burns)));
    }

    [Fact]
    public void MoreDamageIsCountedByWhatThereIs()
    {
        SpellMore Per(string what, double percent, int? every = null, double? most = null, string? status = null) => new() { Percent = percent, Per = what, Every = every, Most = most, Status = status };
        Assert.Equal((1300, 1000), (Hit(With(Per(SpellMore.Stacks, 10, status: "chilled")), (_, _, foe) => Bear(foe, Bearing("chilled", 3))), Hit(With(Per(SpellMore.Stacks, 10, status: "chilled")))));
        Assert.Equal((1100, 1200), (Hit(With(Per(SpellMore.Stacks, 10, every: 2, status: "chilled")), (_, _, foe) => Bear(foe, Bearing("chilled", 3))),
            Hit(With(Per(SpellMore.Stacks, 10, every: 2, status: "chilled")), (_, _, foe) => Bear(foe, Bearing("chilled", 4)))));
        // For its Armor, at the most so much; the same downwards.
        FighterTraits armoured = new() { BaseArmor = 40 };
        var armor = Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target)), Hero(), Foe(armoured)) is var one ? one.Battle.ValuesOf(one.Battle.Find("foe")!).Armor : 0;
        Assert.True(armor > 10);
        Assert.Equal(1000 + 10 * Math.Floor(armor), Hit(With(Per(SpellMore.TargetArmor, 1)), traits: armoured));
        Assert.Equal((1100, 900), (Hit(With(Per(SpellMore.TargetArmor, 1, most: 10)), traits: armoured), Hit(With(Per(SpellMore.TargetArmor, -1, most: 10)), traits: armoured)));
        // How much faster the caster is (63 against 61); slower is none.
        Assert.Equal((1200, 1000), (Hit(With(Per(SpellMore.SpeedAhead, 10))), Hit(With(Per(SpellMore.SpeedAhead, 10)), (_, _, foe) => Bear(foe, For(9, new BattleEffect.AttributePercent("speed", 50))))));
        // What the caster is missing of its HP.
        Assert.Equal(1250, Hit(With(Per(SpellMore.HpMissing, 1)), (_, hero, _) => Hurt(hero, hero.MaxHp!.Value * 0.75 - 1)));
    }

    /// <summary>What the first hit of a spell does is none of the conditions of its second: they ask as it was before the spell.</summary>
    [Fact]
    public void ConditionsAskAsItWasBeforeTheSpell()
    {
        SpellCondition exposed = new() { Status = "exposed" }, weak = new() { HpBelowPercent = 50 };
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target), Puts(SpellPart.Target, "exposed"), Slows(SpellPart.Target) with { When = exposed }, Slows(SpellPart.Self) with { When = weak },
            Strikes(SpellPart.Target) with { More = [More(50, weak)] }), hero, foe);
        Hurt(foe, foe.MaxHp!.Value * 0.5 + 500);
        var bare = Damage(table.Cast(foe, Hits, Comes), foe);
        Assert.Equal(("exposed", 0), (Borne(foe), hero.Effects.Count));
        // (Exposed makes the second one a tenth more; half as much again isn't in it.)
        Assert.InRange(bare, 2000, 2400);
        table.CastAgain(hero, foe, Hits, Comes);
        Assert.Equal(1, foe.Effects.Count(timed => timed.Effect is BattleEffect.AttributePercent));
        // For the caster it asks the caster.
        Assert.Empty(hero.Effects);
        // So is what a hit does more: the stack that came with the first one counts from the next cast on.
        (hero, foe) = (Hero(), Foe());
        table = Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target), Puts(SpellPart.Target, "chilled"), Strikes(SpellPart.Target) with { More = [More(50, per: SpellMore.Stacks) with { Status = "chilled" }] }), hero, foe);
        Assert.Equal((2000, 2500), (Damage(table.Cast(foe, Hits, Comes), foe), Damage(table.CastAgain(hero, foe, Hits, Comes), foe)));
    }

    [Fact]
    public void WhetherItDefeatedSomebodyIsAskedAsItIsNow()
    {
        SpellCondition defeated = new() { Defeated = true };
        var spell = Casts(Spell.Enemy, Strikes(SpellPart.Target), Heals(SpellPart.Self) with { When = defeated });
        var (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        var table = Begun(spell, hero, foe, other, Foe(id: "third"));
        Hurt(hero, 100);
        // One who lay there before is none of the spell's.
        Hurt(other, 0);
        Assert.Equal(0, Healed(table.Cast(foe, Hits, NoArtifact), "hero"));
        Hurt(foe, 1000);
        Assert.Equal(1000, Healed(table.CastAgain(hero, foe, Hits, NoArtifact), "hero"));
    }

    // ---------- Statuses ----------

    [Fact]
    public void AStatusComesWithEveryHitForTheSameOne()
    {
        var (hero, foe) = (Hero(), Foe());
        var spell = Casts(Spell.Enemy, Strikes(SpellPart.Target, 100, 3), Puts(SpellPart.Target, "burning") with { Chance = 40, SharePercent = 15 });
        // Its chance is drawn for each strike: it comes with the second. (The third's is no other than the one that burns already.)
        var happened = Begun(spell, hero, foe).Cast(foe, Hits, 0.4, 0.39, 0);
        Assert.Equal("SpellCast ManaLost HpLost HpLost EffectBegan HpLost", Told(happened));
        Assert.Equal((150, 3), (Status(foe, "burning").Amount, On(foe, "burning")!.Ends));
        // Of two hits it comes with the one right before it.
        (hero, foe) = (Hero(), Foe());
        Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target), Strikes(SpellPart.Target, 40), Puts(SpellPart.Target, "burning") with { SharePercent = 10 }), hero, foe).Cast(foe, Hits, Comes);
        Assert.Equal(40, Status(foe, "burning").Amount);
    }

    [Fact]
    public void WhatAStatusTakesIsASumOfItsShares()
    {
        double Of(SpellPart.PutStatus puts, Action<Fighter>? before = null)
        {
            var (hero, foe) = (Hero(), Foe());
            before?.Invoke(foe);
            Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target, 50), puts), hero, foe).Cast(foe, Hits, Comes);
            return Status(foe, "burning").Amount;
        }
        var burns = Puts(SpellPart.Target, "burning");
        var hp = Foe() is var foe && Begun(Casts(Spell.Nobody, Slows(SpellPart.Self)), Hero(), foe) is not null ? foe.MaxHp!.Value : 0;
        // Of the hit, of the power, of its own HP.
        Assert.Equal((75, 150, Math.Floor(hp * 0.02)), (Of(burns with { SharePercent = 15 }), Of(burns with { Percent = 15 }), Of(burns with { MaxHpPercent = 2 })));
        Assert.Equal(225, Of(burns with { SharePercent = 15, Percent = 15 }));
        Assert.Equal((225, 150), (Of(burns with { Percent = 15, More = [More(50)] }), Of(burns with { Percent = 15, More = [More(50, new() { Status = "chilled" })] })));
        Assert.Equal(150, Of(burns with { SharePercent = 15, Strength = 2 }));
    }

    [Fact]
    public void StacksTurnsAndWhatNothingHelpsAgainstAreThePartsOwn()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(Casts(Spell.Enemy, Puts(SpellPart.Target, "chilled", 4) with { Stacks = 2, Ignores = [SpellPart.Cures] }), hero, foe);
        table.Cast(foe, Hits, Comes);
        Assert.Equal((2, 5, false), (Status(foe, "chilled").Stacks, On(foe, "chilled")!.Ends, On(foe, "chilled")!.Curable));
        var elemental = Foe(new() { Resistances = new Dictionary<string, double>() });
        table = Begun(Casts(Spell.Enemy, Puts(SpellPart.Target, "frozen", null) with { Ignores = [SpellPart.Immunity] }), hero = Hero(), elemental);
        Bear(elemental, For(9, new BattleEffect.StatusWard(["frozen"])));
        Assert.DoesNotContain(table.Cast(elemental, Hits, Comes), one => one is EffectRefused);
        Assert.Contains("frozen", Borne(elemental), StringComparison.Ordinal);
    }

    /// <summary>Frozen lasts a turn by itself, and as long as a spell says that says it (Frozen Tomb, Everfrost Spike: two).</summary>
    [Fact]
    public void WhatASpellSaysOfTheTurnsHoldsForFrozenToo()
    {
        int? Of(int? turns)
        {
            var (hero, foe) = (Hero(), Foe());
            Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target), Puts(SpellPart.Target, "frozen", turns)), hero, foe).Cast(foe, Hits, Comes);
            return On(foe, "frozen")!.Ends;
        }
        Assert.Equal((1, 2), (Of(null), Of(2)));
        // A turn of its own is lost to each.
        var (caster, held) = (Hero(), Foe());
        var table = Begun(Casts(Spell.Enemy, Puts(SpellPart.Target, "frozen", 2)), caster, held);
        table.Cast(held, Hits, Comes);
        Assert.Equal((2, 0), (Enumerable.Range(0, 2).Sum(_ => table.UntilNextTurnOf(held).Count(one => one is TurnLost)), table.UntilNextTurnOf(held).Count(one => one is TurnLost)));
    }

    /// <summary>A spell that only puts statuses on somebody strikes them once with all of them, so none of them meets the one before it.</summary>
    [Fact]
    public void StatusesWithoutAHitComeTogether()
    {
        var (hero, foe) = (Hero(), Foe());
        // Lightning on Soaked is Conduction; the spell brings Soaked itself.
        var spell = Casts(Spell.Enemy, Puts(SpellPart.Target, "soaked"), Puts(SpellPart.Target, "exposed") with { Percent = null }) with { Element = "lightning" };
        var table = Begun(spell, hero, foe);
        var happened = table.Cast(foe, Hits, Comes, Comes);
        Assert.Equal(("soaked, exposed", 0), (Borne(foe), happened.Count(one => one is ElementsReacted)));
        // One that was there before is met once.
        happened = table.CastAgain(hero, foe, Hits, Comes, Comes);
        Assert.Equal(1, happened.Count(one => one is ElementsReacted));
        Assert.Equal(0, Damage(happened, foe));
    }

    [Fact]
    public void AStatusOfOnesOwnIsAShareOfAllTheHitsDid()
    {
        var (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        var table = Begun(Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies, 30), Puts(SpellPart.Self, "blessed") with { SharePercent = 10 }), hero, foe, other);
        table.Cast(null, Hits, Hits, Comes);
        Assert.Equal(60, Status(hero, "blessed").Amount);
        // Of every strike and every hit before it.
        (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target, 30, 2), Strikes(SpellPart.OtherEnemies, 10), Puts(SpellPart.Self, "blessed") with { SharePercent = 10 }), hero, foe, other).Cast(foe, Hits, Hits, Comes);
        Assert.Equal(70, Status(hero, "blessed").Amount);
        // With a healing for the same one it is of that.
        (hero, foe) = (Hero(), Foe());
        table = Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target), Heals(SpellPart.Self, 50), Puts(SpellPart.Self, "blessed") with { SharePercent = 10 }), hero, foe);
        table.Cast(foe, Hits, Comes);
        Assert.Equal(50, Status(hero, "blessed").Amount);
    }

    [Fact]
    public void AStatusOnlyForSomeComesOnlyToThem()
    {
        var (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        var table = Begun(Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies), Puts(SpellPart.AllEnemies, "exposed") with { When = new() { Status = "chilled" } }), hero, foe, other);
        Bear(other, Bearing("chilled"));
        table.Cast(null, Hits, Hits, Comes);
        Assert.Equal(("", "chilled, exposed"), (Borne(foe), Borne(other)));
        // One the hit isn't for gets it without a hit.
        (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        table = Begun(Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies) with { When = new() { Status = "chilled" } }, Puts(SpellPart.AllEnemies, "exposed")), hero, foe, other);
        Bear(other, Bearing("chilled"));
        var happened = table.Cast(null, Hits, Comes, Comes);
        Assert.Equal((0, "exposed", "chilled, exposed"), (Damage(happened, foe), Borne(foe), Borne(other)));
    }

    /// <summary>A status for one who was drawn goes to whom the hit struck, and with it.</summary>
    [Fact]
    public void AStatusWithAHitAtRandomGoesToWhomItStruck()
    {
        var (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        var table = Begun(Casts(Spell.Nobody, Strikes(SpellPart.RandomEnemy, 10, 2), Puts(SpellPart.RandomEnemy, "exposed")), hero, foe, other);
        // Whom, the miss, the status; twice.
        table.Cast(null, 0.9, Hits, Comes, 0.9, Hits, Comes);
        Assert.Equal(("", "exposed x2"), (Borne(foe), Borne(other)));
        // Without a hit one is drawn for it.
        (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        Begun(Casts(Spell.Nobody, Puts(SpellPart.RandomEnemy, "exposed")), hero, foe, other).Cast(null, 0.1, Comes);
        Assert.Equal(("exposed", ""), (Borne(foe), Borne(other)));
    }

    [Fact]
    public void ReactionsAndMoreAreOneSumAndTheirStrengthIsThePartsOwn()
    {
        double Of(SpellPart.Damage part)
        {
            var (hero, foe) = (Hero(), Foe());
            var table = Begun(Casts(Spell.Enemy, part) with { Element = "fire" }, hero, foe);
            Bear(foe, Bearing("chilled"));
            return Damage(table.Cast(foe, Hits), foe);
        }
        // Melt: 40 % more; twice the Resonance: 80.
        Assert.Equal((1400, 1900, 1800), (Of(Strikes(SpellPart.Target)), Of(With(More(50))), Of(Strikes(SpellPart.Target) with { ReactionStrength = 2 })));
    }

    /// <summary>What is said before a hit is what it does, with what it does more to this one.</summary>
    [Fact]
    public void TheOutlookCountsWhatAHitDoesMore()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target)) with { Element = "fire" }, hero, foe);
        Bear(foe, Bearing("chilled"));
        var (hit, touch) = (HitOf(hero, "fire"), new SpellTouch { DamagePercent = 15 });
        var said = table.Battle.OutlookOf(hit, foe, touch).Damage;
        Assert.Equal((1550, 1550), (said, Damage(table.Strike(hit, [foe], touch), foe)));
    }

    /// <summary>A status that is a share of what the spell did before comes without a hit of its own, or doesn't with one: what is said of it goes by that share too.</summary>
    [Fact]
    public void TheOutlookGoesByWhatAStatusIsAShareOf()
    {
        foreach (var (power, share, comes) in new (double, double?, bool)[] { (0, 1000, true), (0, null, false), (1000, 0, false), (1000, null, true) })
        {
            var (hero, foe) = (Hero(), Foe());
            var table = Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target)), hero, foe);
            var (hit, touch) = (HitOf(hero, "none", power), new SpellTouch(new StatusChance("burning", 100, 2) { SharePercent = 10 }) { ShareOf = share });
            var said = table.Battle.OutlookOf(hit, foe, touch).Statuses.Single().Chance;
            table.Strike(hit, [foe], touch, Comes);
            Assert.Equal((power, share, comes ? 100 : 0, comes ? "burning" : ""), (power, share, said, Borne(foe)));
        }
    }

    // ---------- Help ----------

    [Fact]
    public void HealingIsASumOfItsShares()
    {
        double Of(SpellPart.Heal heals)
        {
            var (hero, friend) = (Hero(), Friend());
            var table = Begun(Casts(Spell.Ally, heals), hero, friend, Foe());
            Hurt(friend, 100);
            Bear(friend, Bearing("burning"));
            return Healed(table.Cast(friend), "friend");
        }
        var hp = Friend() is var one && Begun(Casts(Spell.Nobody, Slows(SpellPart.Self)), one, Foe()) is not null ? one.MaxHp!.Value : 0;
        var heals = Heals(SpellPart.Ally, 50);
        Assert.Equal((500, 507, 500 + Math.Floor(hp * 0.02)), (Of(heals), Of(heals with { Amount = 7 }), Of(heals with { MaxHpPercent = 2 })));
        Assert.Equal((750, 500), (Of(heals with { More = [More(50, new() { Status = "burning" })] }), Of(heals with { More = [More(50, new() { Status = "chilled" })] })));
        // Rounded down once, at the end: 101.9 and half as much again are 152.85. A hair of the machine's is none (100 times 1.15). Never below none.
        Assert.Equal((101, 152), (Of(heals with { Percent = 10.19 }), Of(heals with { Percent = 10.19, More = [More(50)] })));
        Assert.Equal(Math.Floor((101.9m + (decimal)hp * 0.0205m) * 1.5m), (decimal)Of(heals with { Percent = 10.19, MaxHpPercent = 2.05, More = [More(50)] }));
        Assert.Equal((115, 0), (Of(heals with { Percent = 10, More = [More(15)] }), Of(heals with { More = [More(-150)] })));
        // Nor is a status that comes with it a share of less than none.
        var (hero, friend) = (Hero(), Friend());
        Begun(Casts(Spell.Ally, heals with { More = [More(-150)] }, Puts(SpellPart.Ally, "blessed") with { Percent = 10, SharePercent = 10 }), hero, friend, Foe()).Cast(friend, Comes);
        Assert.Equal(100, Status(friend, "blessed").Amount);
    }

    [Fact]
    public void WhateverHelpsAnAllyWashesItWithTheElement()
    {
        foreach (var part in new SpellPart[] { Heals(SpellPart.Ally), new SpellPart.Barrier { To = SpellPart.Ally, Percent = 1, Turns = 2 }, Lasts(SpellPart.Ally, new StatPercent { Target = "luck", Amount = 5 }), Puts(SpellPart.Ally, "blessed") })
        {
            var (hero, friend) = (Hero(), Friend());
            var table = Begun(Casts(Spell.Ally, part) with { Element = "water" }, hero, friend, Foe());
            Bear(friend, Bearing("burning"));
            table.Cast(friend, part is SpellPart.PutStatus ? [Comes] : []);
            Assert.DoesNotContain("burning", Borne(friend), StringComparison.Ordinal);
        }
    }

    [Fact]
    public void ABarrierIsAShareOfThePowerAndOnlyABetterOneTakesItsPlace()
    {
        var (hero, friend) = (Hero(), Friend());
        Dictionary<string, Spell> spells = new() { [Id] = Casts(Spell.Ally, new SpellPart.Barrier { To = SpellPart.Ally, Percent = 75, Turns = 3 }) };
        var table = Begun(RulesWith(spells), hero, friend, Foe());
        table.Cast(friend);
        Assert.Equal((750, 4), (friend.BarrierTotal, friend.Effects.Single().Ends));
        // A weaker caster's, of the same spell, doesn't make it worse; the same again has its turns anew.
        Bear(hero, For(99, new BattleEffect.SpellPowerPercent(-50)));
        table.CastAgain(hero, friend);
        Assert.Equal((750, 4), (friend.BarrierTotal, friend.Effects.Single().Ends));
        hero.Effects = [];
        table.CastAgain(hero, friend);
        Assert.Equal((750, 6), (friend.BarrierTotal, friend.Effects.Single().Ends));
        Bear(hero, For(99, new BattleEffect.SpellPowerPercent(50)));
        table.CastAgain(hero, friend);
        Assert.Equal((1125, 7), (friend.BarrierTotal, friend.Effects.Single().Ends));
    }

    [Fact]
    public void ACureTakesWhatItSays()
    {
        static TimedEffect Bad(string key, string attribute) => For(9, new BattleEffect.AttributePercent(attribute, -5), key) with { Name = key };
        string Of(SpellPart.Cure cure, params double[] draws)
        {
            var (hero, friend) = (Hero(), Friend());
            var table = Begun(Casts(Spell.Ally, cure with { To = SpellPart.Ally }), hero, friend, Foe());
            Bear(friend, Bad("a", "luck"), Bearing("burning"), Bad("b", "speed"), For(9, new BattleEffect.AttributePercent("mind", 5), "good") with { Name = "good" }, Bad("c", "mind"));
            table.Cast(friend, draws);
            return Borne(friend);
        }
        Assert.Equal("a, burning, good, c", Of(new() { Amount = 1 }, 0.6));
        Assert.Equal("a, good, c", Of(new() { Amount = 2 }, 0.6, 0.5));
        Assert.Equal("a, burning, b, good", Of(new() { Amount = 1, Newest = true }));
        Assert.Equal("a, burning, good", Of(new() { Amount = 2, Newest = true }));
        Assert.Equal("a, b, good, c", Of(new() { Amount = 1, First = ["burning"] }, 0));
        Assert.Equal("a, burning, good, c", Of(new() { Lowers = "speed" }, 0));
        Assert.Equal("good", Of(new(), 0, 0, 0, 0));
    }

    [Fact]
    public void OnlyACureOfEverythingGivesBackThePointsThatWait()
    {
        double Of(SpellPart.Cure cure, params double[] draws)
        {
            var (hero, friend) = (Hero(), Friend());
            var table = Begun(Casts(Spell.Ally, cure with { To = SpellPart.Ally }), hero, friend, Foe());
            Bear(friend, For(9, new BattleEffect.AttributePercent("speed", -5)));
            friend.Waiting = new(2, 0, 0);
            table.Cast(friend, draws);
            return friend.Waiting.Roots;
        }
        Assert.Equal((0, 2, 2), (Of(new(), 0), Of(new() { Lowers = "speed" }, 0), Of(new() { Amount = 1 }, 0)));
    }

    [Fact]
    public void StatusesEndOnWhomeverTheyAre()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(Casts(Spell.Enemy, new SpellPart.EndStatuses { To = SpellPart.Target, Statuses = ["burning", "blessed"] }), hero, foe);
        Bear(foe, Bearing("blessed"), Bearing("chilled"), Bearing("burning"));
        var happened = table.Cast(foe, Hits);
        Assert.Equal(("chilled", 2), (Borne(foe), happened.Count(one => one is EffectCured)));
        // One that nothing takes away stays.
        Bear(foe, Bearing("burning") with { Incurable = true });
        table.CastAgain(hero, foe, Hits);
        Assert.Equal("chilled, burning", Borne(foe));
    }

    // ---------- What lasts ----------

    [Fact]
    public void WhatLastsIsTheSpellsAndOnlyABetterOneTakesItsPlace()
    {
        var (hero, foe) = (Hero(), Foe());
        Dictionary<string, Spell> spells = new()
        {
            [Id] = Casts(Spell.Enemy, Slows(SpellPart.Target, -20)), ["weaker"] = Casts(Spell.Enemy, Slows(SpellPart.Target, -5)),
            // A tenth more against whoever is Chilled: in points.
            ["counted"] = Casts(Spell.Enemy, Lasts(SpellPart.Target, new StatPercent { Target = "luck", Amount = -10 }) with { More = [new() { Percent = -5, Per = SpellMore.Stacks, Status = "chilled" }] }),
        };
        var table = Begun(RulesWith(spells), hero, foe);
        var happened = table.Cast(foe, Hits);
        var lasting = happened.OfType<EffectBegan>().Single();
        Assert.Equal(($"spell:{Id}", "Test Spell", 2, "hero", new BattleEffect.AttributePercent("speed", -20)),
            (lasting.Effect.Key, lasting.Effect.Name, lasting.Turns, lasting.Effect.By, (BattleEffect.AttributePercent)lasting.Effect.Effect));
        Bear(foe, Bearing("chilled", 2));
        table.UntilNextTurnOf(hero);
        table.Do(battle => battle.Cast("weaker", foe), Hits);
        // Another spell's is beside it.
        Assert.Equal([-20, -5], foe.Effects.Select(timed => timed.Effect).OfType<BattleEffect.AttributePercent>().Select(change => change.Amount));
        table.UntilNextTurnOf(hero);
        hero.Sheet = hero.Sheet with { Mana = 50 };
        table.Do(battle => battle.Cast("counted", foe), Hits);
        Assert.Equal(-20, foe.Effects.Select(timed => timed.Effect).OfType<BattleEffect.AttributePercent>().Single(change => change.Attribute == "luck").Amount);
    }

    [Fact]
    public void RanksThatAreFewerMakeWhatIsThereNoWorse()
    {
        var spell = Casts(Spell.Ally, Lasts(SpellPart.Ally, new StatPercent { Target = "luck", Amount = 20 }, 3)) with { Augments = [Spell.AugmentStrength] };
        var (hero, friend) = (Hero(), Friend());
        var table = Begun(spell, hero, friend, Foe());
        Knowing(friend, new KnownSpell { Id = Id, Ranks = new Dictionary<string, int> { [Spell.AugmentStrength] = 5 } });
        double Luck() => friend.Effects.Select(timed => timed.Effect).OfType<BattleEffect.AttributePercent>().Single().Amount;
        table.Cast(friend);
        Assert.Equal(20, Luck());
        table.Do(battle => battle.EndTurn());
        table.Cast(friend);
        var better = Luck();
        Assert.True(better > 20);
        table.CastAgain(hero, friend);
        Assert.Equal(better, Luck());
        // Nor shorter, where both do as much.
        (hero, friend) = (Hero(), Friend());
        table = Begun(spell with { Augments = [Spell.AugmentDuration] }, hero, friend, Foe());
        Knowing(friend, new KnownSpell { Id = Id, Ranks = new Dictionary<string, int> { [Spell.AugmentDuration] = 5 } });
        table.Do(battle => battle.EndTurn());
        table.Cast(friend);
        var ends = friend.Effects.Single().Ends;
        Assert.True(ends > friend.Turns + 5);
        table.CastAgain(hero, friend);
        Assert.Equal((20, ends), (Luck(), friend.Effects.Single().Ends));
    }

    // What a spell that puts an effect on a friend leaves on them, who may have some of the same spell already.
    static TimedEffect Left(Effect effect, int? turns, TimedEffect? before = null)
    {
        var (hero, friend) = (Hero(), Friend());
        var table = Begun(Casts(Spell.Ally, Lasts(SpellPart.Ally, effect) with { Turns = turns }), hero, friend, Foe());
        hero.Classes = hero.Classes with { BloodSupplies = 3 };
        if (before is not null)
            Bear(friend, before);
        table.Cast(friend);
        return friend.Effects.Single();
    }

    // The effect with this number in it, and every other the same.
    static Effect With(Type kind, PropertyInfo raised, double amount)
    {
        var effect = (Effect)Activator.CreateInstance(kind)!;
        foreach (var number in kind.GetProperties().Where(number => number.PropertyType == typeof(double)))
            number.SetValue(effect, number.Name == raised.Name ? amount : 20);
        return effect;
    }

    /// <summary>
    /// Whatever a spell can put on somebody for a while is only replaced by the same spell's if that is more, or as much and longer (GM5-8): every kind that has a rule, by
    /// each of its numbers, whatever it is called. A kind that comes later has to stand here too.
    /// </summary>
    [Fact]
    public void NothingASpellPutsOnSomebodyIsMadeWorseByTheSameSpell()
    {
        var (numbers, others) = (0, new List<string>());
        foreach (var kind in AppliedEffect.Kinds.Where(kind => kind.Value).Select(kind => kind.Key).Concat(SpellPart.Lasting.OfSpells).Where(kind => !LaterSteps.Effects.ContainsKey(kind)))
        {
            // A lost turn is no part of this kind, and whom somebody fights or guards is the newest's to say (GM5's).
            if (kind == typeof(StunChance) || kind == typeof(StunFor) || kind == typeof(DuelLock) || kind == typeof(GuardAlly))
                continue;
            var name = Effect.TypeOf(kind);
            foreach (var number in kind.GetProperties().Where(number => number.PropertyType == typeof(double)).DefaultIfEmpty())
            {
                var small = number is null ? (Effect)Activator.CreateInstance(kind)! : With(kind, number, 20);
                TimedEffect longer = Left(small, 9), shorter = Left(small, 2);
                void Stays(TimedEffect there, Effect effect, int turns) => Assert.True(ReferenceEquals(there, Left(effect, turns, there)), $"{name} {number?.Name}: {there} went");
                void Comes(TimedEffect there, Effect effect, int turns)
                {
                    var (comes, now) = (Left(effect, turns), Left(effect, turns, there));
                    Assert.True(!ReferenceEquals(there, now) && (comes.Ends, $"{comes}") == (now.Ends, $"{now}"), $"{name} {number?.Name}: {now} is there, not {comes}");
                }
                // Of two alike the longer.
                Stays(longer, small, 2);
                Comes(shorter, small, 9);
                if (number is null || $"{Left(With(kind, number, 40), 9)}" == $"{longer}")
                {
                    others.Add($"{name} {number?.Name}".TrimEnd());
                    continue;
                }
                // Of two that differ the larger, also where the other is longer; below 0 as above.
                foreach (var sign in new[] { 1, -1 })
                    if (sign == 1 || $"{Left(With(kind, number, -20), 9)}" != $"{Left(With(kind, number, -40), 9)}")
                    {
                        var (little, much) = (With(kind, number, sign * 20), With(kind, number, sign * 40));
                        Stays(Left(much, 2), little, 2);
                        Stays(Left(much, 2), little, 9);
                        Comes(Left(little, 2), much, 2);
                        Comes(Left(little, 9), much, 2);
                        numbers++;
                    }
            }
        }
        // Those that have no more or less of anything, and a number that says something else.
        Assert.Equal(["control-immune", "damage-immune", "debuff-immune", "debuffs-wait", "flee-disabled", "healing-disabled", "incoming-weapon-hit-always", "speed-loss-immune", "spellcasting-disabled", "status-full-at", "status-immune",
            "turn-start-restore-percent LookbackTurns", "untargetable"], others.Order(StringComparer.Ordinal));
        Assert.Equal(87, numbers);
    }

    [Fact]
    public void WhatHasSeveralNumbersIsWorseOnlyIfNoneOfThemIsMore()
    {
        static TurnStartRestorePercent Restores(double hp, double mana) => new() { Hp = hp, Mana = mana };
        var there = Left(Restores(6, 2), 3);
        Assert.Same(there, Left(Restores(6, 1), 3, there));
        Assert.Same(there, Left(Restores(4, 1), 9, there));
        // More of one and less of the other: the newer one.
        Assert.Equal(new BattleEffect.Regeneration(4, 3), Left(Restores(4, 3), 3, there).Effect);
    }

    /// <summary>What hits use up lasts as long as it has hits left, besides its turns.</summary>
    [Fact]
    public void HitsThatAreLeftCountAsTimeDoes()
    {
        static IncomingAttackDamagePercent Halves(int hits, double amount = -50) => new() { Amount = amount, AttackKinds = ["spell"], Hits = hits };
        TimedEffect whole = Left(Halves(3), 3), used = whole with { Effect = ((BattleEffect.Held)whole.Effect) with { Hits = 1 } };
        Assert.Same(whole, Left(Halves(1), 3, whole));
        Assert.Equal((3, whole.Ends), (Hits(Left(Halves(3), 3, used)), Left(Halves(3), 3, used).Ends));
        // Fewer turns, but more hits: the newer one. Less of the damage taken off: neither.
        Assert.Equal(3, Hits(Left(Halves(3), 2, used)));
        Assert.Same(used, Left(Halves(3, -30), 9, used));
        // One that no turn ends is longer than any.
        var endless = Left(Halves(3), null);
        Assert.Null(endless.Ends);
        Assert.Same(endless, Left(Halves(3), 9, endless));
        Assert.Null(Left(Halves(3), null, whole).Ends);
        static int? Hits(TimedEffect timed) => ((BattleEffect.Held)timed.Effect).Hits;
    }

    /// <summary>A caster in a battle knows the statuses, so of one spell's two only the one the enemy gets grows by the ranks (GM7-50).</summary>
    [Fact]
    public void RanksKnowWhichStatusHarmsItsOwnSide()
    {
        var spell = Casts(Spell.Enemy, Puts(SpellPart.Target, "burning") with { Percent = 10 }, Puts(SpellPart.Self, "burning") with { Percent = 10 }) with { Augments = [Spell.AugmentStrength] };
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(spell, hero, foe);
        Knowing(hero, new KnownSpell { Id = Id, Ranks = new Dictionary<string, int> { [Spell.AugmentStrength] = 5 } });
        table.Cast(foe, Hits, Comes, Comes);
        static double Takes(Fighter fighter) => fighter.Effects.Select(timed => timed.Effect).OfType<BattleEffect.Status>().Single().Amount;
        Assert.Equal((150, 100), (Takes(foe), Takes(hero)));
    }

    [Fact]
    public void EachOfManyDrawsAChanceForItself()
    {
        var (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        Begun(Casts(Spell.Nobody, Slows(SpellPart.AllEnemies) with { Chance = 30 }), hero, foe, other).Cast(null, 0.3, 0.29);
        Assert.Equal((0, 1), (foe.Effects.Count, other.Effects.Count));
        // A hit's too, drawn after the miss.
        (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        var happened = Begun(Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies) with { Chance = 30 }), hero, foe, other).Cast(null, Hits, Hits, 0.3, 0.29);
        Assert.Equal((0, 1000), (Damage(happened, foe), Damage(happened, other)));
    }

    [Fact]
    public void WhatTheArmourGatheredGoesWithASpellThatStrikes()
    {
        const string Cycle = "armor-masterwork-seventh-cycle-40-hmmyt-hmslk-hmbor-s1", Charge = $"{Cycle}/damage-charge";
        Dictionary<string, Spell> spells = new() { [Id] = Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies, 100, 2)), ["one"] = Casts(Spell.Enemy, Strikes(SpellPart.Target)), ["help"] = Casts(Spell.Nobody, Heals(SpellPart.Self)) };
        (Table, Fighter, Fighter) Charged()
        {
            var (hero, foe) = (Hero(worn: new() { Armor = Cycle }), Foe());
            hero.Tally = hero.Tally with { Charges = new Dictionary<string, int> { [Charge] = 3 } };
            return (Begun(RulesWith(spells), hero, foe), hero, foe);
        }
        // Three wounds are 30 % more, for every strike of the spell, and gone with it.
        var (table, hero, foe) = Charged();
        var happened = table.Cast(null, Hits);
        Assert.Equal((1, 2600, 0), (happened.Count(one => one is PowerReleased), Damage(happened, foe), hero.Tally.Charges.GetValueOrDefault(Charge)));
        // Missed they are gone too, whether it was meant for all or for one; a spell that strikes nobody leaves them.
        foreach (var spell in spells.Keys.Except(["help"]))
        {
            (table, hero, foe) = Charged();
            Bear(foe, For(9, new BattleEffect.SpellsMissPercent(100)));
            Assert.Contains(table.Do(battle => battle.Cast(spell, foe), 0.5), one => one is SpellMissed);
            Assert.Equal(0, hero.Tally.Charges.GetValueOrDefault(Charge));
        }
        (table, hero, _) = Charged();
        table.Do(battle => battle.Cast("help"));
        Assert.Equal(3, hero.Tally.Charges.GetValueOrDefault(Charge));
    }

    /// <summary>A caster who falls by what its own spell does to it does nothing more (R 30).</summary>
    [Fact]
    public void ACasterWhoFallsStrikesAndHealsNoMore()
    {
        // (Nobody is drawn for the last part either.)
        var spell = Casts(Spell.Enemy, Strikes(SpellPart.Target, 100, 3), Heals(SpellPart.Self), Slows(SpellPart.Target), Puts(SpellPart.AnotherEnemy, "exposed"));
        var (hero, friend, foe) = (Hero(), Friend(), Foe(worn: new() { Armor = "armor-masterwork-hexbane-coat-50-bbmyt-hmvel-hmmoo-s1" }));
        var table = Begun(spell, hero, friend, foe, Foe(id: "other"));
        Hurt(hero, 1);
        var happened = table.Cast(foe, Hits);
        Assert.Equal((false, 1, 0, 0), (hero.Alive, Losses(happened, "foe").Count, Healed(happened, "hero"), foe.Effects.Count));
        // Nor is anybody drawn for the strikes that were left.
        (hero, foe) = (Hero(), Foe(worn: new() { Armor = "armor-masterwork-hexbane-coat-50-bbmyt-hmvel-hmmoo-s1" }));
        table = Begun(Casts(Spell.Nobody, Strikes(SpellPart.RandomEnemy, 100, 3)), hero, Friend(), foe);
        Hurt(hero, 1);
        Assert.Single(Losses(table.Cast(null, 0, Hits), "foe"));
    }
}
