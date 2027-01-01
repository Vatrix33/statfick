using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;
using static Statventure.Game.Tests.BattleSpellHitsTests;
using static Statventure.Game.Tests.CastScenes;
using static Statventure.Game.Tests.ElementScenes;
using At = Statventure.Game.Data.Magic.SpellPart.Trigger;
using Spell = Statventure.Game.Data.Magic.Spell;

namespace Statventure.Game.Tests;

/// <summary>
/// Those a spell holds and those it shelters (GM7 step A13; Docs/Game/Magic.md, "Effects"): stunned, held in water, turned to stone, asleep, in the ice and afraid, a boss who resists,
/// what goes with a hold or a status and what happens as it ends, no damage and debuffs that wait. Water, Earth and Lightning are cast by their records with a power of 1000;
/// the sentences of Ice and Dark, whose records come later, are made here.
/// </summary>
public class BattleSpellHoldsTests
{
    const double Resists = 0.49, Yields = 0.5;
    static readonly FighterTraits Boss = new() { Boss = true };

    static SpellPart.Hold Holds(string way, string to = SpellPart.Target, params SpellPart[] company) => new() { To = to, As = way, Turns = 1, While = company.Length > 0 ? company : null };
    static SpellPart.Trigger AtTheEnd(params SpellPart[] parts) => new() { To = SpellPart.Bearer, At = At.Ends, Then = parts };
    static SpellPart.Lasting Meanwhile(Effect effect) => new() { To = SpellPart.Bearer, Effect = effect };

    /// <summary>"[X] Dark; asleep: it sleeps through its next turn, and the first blow that wakes it deals 30% more. A boss resists half the time."</summary>
    static Spell DarkSlumber => Casts(Spell.Enemy, Strikes(SpellPart.Target),
        Holds(SpellPart.Hold.Asleep, company: Meanwhile(new IncomingAttackDamagePercent { Amount = 30, AttackKinds = ["melee", "ranged", "spell"] })) with { BossResistsPercent = 50, EndsWhenHit = true }) with { Name = "Dark Slumber" };

    /// <summary>"[X] Dark; it has an even chance to cower and neither attack nor cast on its next turn. A boss resists half the time."</summary>
    static Spell DreadGaze => Casts(Spell.Enemy, Strikes(SpellPart.Target), Holds(SpellPart.Hold.Cowering) with { Chance = 50, BossResistsPercent = 50 }) with { Name = "Dread Gaze" };

    /// <summary>"Encase yourself in a block of ice: you take no damage until the end of your next turn, but you can't act on it", and the rule: your debuffs don't count down meanwhile.</summary>
    static Spell IceBlock => Casts(Spell.Nobody, Holds(SpellPart.Hold.Ice, SpellPart.Self, Meanwhile(new DamageImmune()), Meanwhile(new DebuffsWait()))) with { Name = "Ice Block" };

    /// <summary>"Freeze an ally in stasis: until the end of their next turn they take no damage and can't act; then they thaw with 25% of their maximum HP restored and every debuff gone."</summary>
    static Spell Cryostasis => Casts(Spell.Ally, Holds(SpellPart.Hold.Ice, SpellPart.Ally, Meanwhile(new DamageImmune()),
        AtTheEnd(new SpellPart.Heal { To = SpellPart.Bearer, MaxHpPercent = 25 }, new SpellPart.Cure { To = SpellPart.Bearer }))) with { Name = "Cryostasis" };

    /// <summary>"Seal one enemy in a frozen tomb for [X] Ice damage: it stays Frozen for 2 turns and takes half of that again as it thaws. A boss resists half the time and is Chilled twice over instead."</summary>
    static Spell FrozenTomb => Casts(Spell.Enemy, Strikes(SpellPart.Target),
        Puts(SpellPart.Target, "frozen", 2) with { BossResistsPercent = 50, While = [AtTheEnd(Strikes(SpellPart.Bearer, 50))] },
        Puts(SpellPart.Target, "chilled", 2) with { Stacks = 2, When = new() { Resisted = true } }) with { Name = "Frozen Tomb" };

    static (Table Table, Fighter Hero, Fighter Foe) Against(Spell spell, FighterTraits? traits = null, bool steadfast = false)
    {
        var (hero, foe) = (Hero(), Foe(traits));
        if (steadfast)
            Steady(foe);
        return (Begun(spell, hero, foe), hero, foe);
    }

    /// <summary>A battle in which everybody also knows a spell that cures, and one that ends what is good.</summary>
    static Table With(Spell spell, params Fighter[] fighters) => CastScenes.Begun(RulesWith(new Dictionary<string, Spell>
    {
        [Id] = spell, ["cure"] = Casts(Spell.Enemy, new SpellPart.Cure { To = SpellPart.Target }) with { ActionPoints = 0 }, ["unravel"] = Casts(Spell.Enemy, new SpellPart.Dispel { To = SpellPart.Target }) with { ActionPoints = 0 },
    }), fighters);

    // The next so many turns of a fighter: l for one it loses, a for one it has.
    static string TurnsOf(Table table, Fighter fighter, int turns) => string.Concat(Enumerable.Range(0, turns).Select(_ => table.UntilNextTurnOf(fighter).Any(one => one is TurnLost lost && lost.Fighter == fighter.Id) ? 'l' : 'a'));

    // One that no stun holds and that loses no Action Points.
    static Fighter Steady(Fighter fighter)
    {
        Bear(fighter, new TimedEffect("steady", "Steady", new BattleEffect.Steadfast()));
        return fighter;
    }

    static bool Has<T>(Fighter fighter) where T : BattleEffect => fighter.Effects.Any(timed => timed.Effect is T);

    // ---------- Stunned ----------

    /// <summary>A stun takes the next turn, once; the steadfast and those whom a stun can't hold keep it, and so does whom it finds with a longer one (GM5-8).</summary>
    [Fact]
    public void AStunTakesTheNextTurn()
    {
        var stun = Casts(Spell.Enemy, Strikes(SpellPart.Target), Holds(SpellPart.Hold.Stunned));
        var (table, _, foe) = Against(stun);
        var happened = table.Cast(foe, Hits);
        Assert.Equal((1000, "SpellCast ManaLost HpLost EffectBegan", "Stunned"), (Damage(happened, foe), Told(happened), Borne(foe)));
        Assert.Equal("laa", TurnsOf(table, foe, 3));
        (table, _, foe) = Against(stun, steadfast: true);
        happened = table.Cast(foe, Hits);
        Assert.Equal((1, "Steady"), (happened.OfType<EffectRefused>().Count(), Borne(foe)));
        Assert.Equal("a", TurnsOf(table, foe, 1));
        (table, _, foe) = Against(stun);
        Bear(foe, For(3, new BattleEffect.Stun(), "old"));
        table.Cast(foe, Hits);
        Assert.Equal("old", foe.Effects.Single().Key);
        // A shorter one gives way.
        (table, _, foe) = Against(stun with { Parts = [Holds(SpellPart.Hold.Stunned) with { Turns = 2 }] });
        Bear(foe, For(1, new BattleEffect.Stun(), "old"));
        table.Cast(foe, Hits);
        Assert.Equal($"spell:{Id}:stun", foe.Effects.Single().Key);
        Assert.Equal("lla", TurnsOf(table, foe, 3));
    }

    /// <summary>Storm Dominion: "every one that is Shocked is stunned for 1 turn instead": no AP is lost beside the turn. One who can't be stunned keeps the shock (as one who can't be frozen keeps the Chill).</summary>
    [Fact]
    public void AShockBecomesAStun()
    {
        var (hero, shocked, calm, steady) = (Hero(), Foe(), Foe(id: "calm"), Steady(Foe(id: "steady")));
        var table = Begun(Known("storm-dominion-lightning-damage"), hero, shocked, calm, steady);
        foreach (var fighter in new[] { shocked, steady })
            Bear(fighter, Bearing("shocked"));
        var happened = table.Cast(null, Hits, Hits, Hits);
        Assert.Equal((1000, 1000, 1000), (Damage(happened, shocked), Damage(happened, calm), Damage(happened, steady)));
        Assert.Equal(("Stunned", "", "Steady, shocked"), (Borne(shocked), Borne(calm), Borne(steady)));
        Assert.Equal(("foe", "steady"), (Assert.Single(happened.OfType<EffectCured>()).Fighter, Assert.Single(happened.OfType<EffectRefused>()).Fighter));
    }

    // ---------- Held ----------

    /// <summary>Water Prison: "it can't act on its next turn but takes half damage while held, and it is Soaked for 3 turns." The prison's own hit isn't halved, and a stun lies beside it.</summary>
    [Fact]
    public void APrisonHoldsAndShields()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Begun(Known("water-prison-water-damage"), hero, friend, foe);
        var happened = table.Cast(foe, Hits, Comes);
        Assert.Equal((1000, true), (Damage(happened, foe), On(foe, "soaked") is not null));
        Assert.Equal(new BattleEffect.Stun { As = SpellPart.Hold.Held }, foe.Effects.Single(timed => timed.Effect is BattleEffect.Stun).Effect);
        Assert.Equal(500, Damage(table.Strike(HitOf(friend, "none"), foe), foe));
        table.Do(battle => battle.Happened(() => battle.Put(foe, For(1, new BattleEffect.Stun(), "club"))));
        Assert.Equal(2, foe.Effects.Count(timed => timed.Effect is BattleEffect.Stun));
        happened = table.UntilNextTurnOf(foe);
        Assert.Equal([new TurnLost("foe") { How = SpellPart.Hold.Held }], happened.OfType<TurnLost>());
        // The turn is lost, and with it the shield is over.
        Assert.Equal("soaked", Borne(foe));
        Assert.Equal(1000, Damage(table.Strike(HitOf(friend, "none"), foe), foe));
        // The steadfast are only wet.
        (table, _, foe) = Against(Known("water-prison-water-damage"), steadfast: true);
        table.Cast(foe, Hits, Comes);
        Assert.Equal("Steady, soaked", Borne(foe));
    }

    // ---------- Stone ----------

    const string Stone = "turn-to-stone-earth-damage";

    /// <summary>Turn to Stone: "it can't act on its next turn and wakes Cracked twice over. It can't be petrified again for 3 turns." They count from the moment it turned to stone (GM7-75): a turn in three.</summary>
    [Fact]
    public void WhoeverIsTurnedToStoneWakesCracked()
    {
        var (table, hero, foe) = Against(Known(Stone));
        var happened = table.Cast(foe, Hits);
        table.Battle.Forecast();
        Assert.Equal((1000, "Turn to Stone, Turn to Stone (immune), Turn to Stone"), (Damage(happened, foe), Borne(foe)));
        happened = table.UntilNextTurnOf(foe, Comes);
        Assert.Equal([new TurnLost("foe") { How = SpellPart.Hold.Stone }], happened.OfType<TurnLost>());
        Assert.Equal((2, 4, false), (Status(foe, "cracked").Stacks, On(foe, "cracked")!.Ends!.Value - foe.Turns + 1, Has<BattleEffect.Stun>(foe)));
        // Its next two turns are its own, and only in the third after the first can it be turned to stone again.
        var turns = "";
        for (var turn = 0; turn < 5; turn++)
        {
            var rests = foe.Effects.Any(timed => timed.Effect is BattleEffect.Rest);
            table.CastAgain(hero, foe, rests ? [Hits, Comes] : [Hits]);
            turns += table.UntilNextTurnOf(foe, rests ? [] : [Comes]).OfType<TurnLost>().Any() ? 'l' : 'a';
        }
        Assert.Equal("aalaa", turns);
    }

    /// <summary>One that can't be petrified again yet takes the damage and is Cracked twice over at once (GM7-74), a boss too, without a draw whether it resists.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhoeverCannotTurnToStoneYetIsCrackedAtOnce(bool boss)
    {
        var (table, hero, foe) = Against(Known(Stone), boss ? Boss : null);
        table.Cast(foe, boss ? [Hits, Yields] : [Hits]);
        table.UntilNextTurnOf(foe, Comes);
        foe.Effects = [.. foe.Effects.Where(timed => timed.Effect is not BattleEffect.Status)];
        var happened = table.CastAgain(hero, foe, Hits, Comes);
        Assert.Equal(1000, Damage(happened, foe));
        Assert.Equal([new HoldWaits("foe", SpellPart.Hold.Stone, new(CauseKind.Spell, Id, "Turn to Stone"))], happened.OfType<HoldWaits>());
        Assert.Equal((2, false), (Status(foe, "cracked").Stacks, Has<BattleEffect.Stun>(foe)));
        Assert.Equal(On(foe, "cracked")!.Ends, foe.Turns + 4);
    }

    /// <summary>A boss that resists is Cracked with 2 stacks for 3 turns at once and takes the damage (GM7-71), and can be petrified by the next; one that doesn't turns to stone as anybody.</summary>
    [Fact]
    public void ABossMayResistTheStone()
    {
        var (table, hero, foe) = Against(Known(Stone), Boss);
        var happened = table.Cast(foe, Hits, Resists, Comes);
        Assert.Equal((1000, "cracked x2", foe.Turns + 4), (Damage(happened, foe), Borne(foe), On(foe, "cracked")!.Ends));
        Assert.Equal([new SpellResisted("foe", new(CauseKind.Spell, Id, "Turn to Stone"))], happened.OfType<SpellResisted>());
        table.CastAgain(hero, foe, Hits, Yields);
        Assert.Single(table.UntilNextTurnOf(foe, Comes).OfType<TurnLost>());
    }

    /// <summary>A spell that misses, and whom nothing can hold: no stone, no rest, no crack.</summary>
    [Fact]
    public void WhoeverTheStoneNeverTookIsNotCracked()
    {
        var (table, _, foe) = Against(Known(Stone));
        Bear(foe, For(9, new BattleEffect.SpellsMissPercent(100)));
        Assert.Single(table.Cast(foe, Hits).OfType<SpellMissed>());
        Assert.Equal("Test", Borne(foe));
        (table, _, foe) = Against(Known(Stone), steadfast: true);
        table.Cast(foe, Hits);
        Assert.Equal("Steady", Borne(foe));
    }

    // ---------- Asleep ----------

    /// <summary>Dark Slumber: it sleeps through its next turn, and the first hit that lands deals 30 % more and wakes it: the next one is an ordinary hit, and its turn is its own.</summary>
    [Fact]
    public void TheFirstHitWakesWhoeverSleeps()
    {
        var (table, hero, foe) = Against(DarkSlumber);
        Assert.Equal(1000, Damage(table.Cast(foe, Hits), foe));
        Assert.Equal("la", TurnsOf(table, foe, 2));
        var happened = table.CastAgain(hero, foe, Hits);
        Assert.Equal((1000, true), (Damage(happened, foe), Has<BattleEffect.Stun>(foe)));
        happened = [.. table.Strike(HitOf(hero, "none"), foe)];
        Assert.Equal((1300, "HpLost EffectBroken EffectEnded EffectEnded", ""), (Damage(happened, foe), Told(happened), Borne(foe)));
        Assert.Equal(1000, Damage(table.Strike(HitOf(hero, "none"), foe), foe));
        Assert.Equal("a", TurnsOf(table, foe, 1));
    }

    /// <summary>A toll at its turn's start is no hit, nor is what a guard turns aside; a hit that a barrier takes is one.</summary>
    [Fact]
    public void WhatIsNoHitWakesNobody()
    {
        var (table, hero, foe) = Against(DarkSlumber);
        Bear(foe, Bearing("burning", 10));
        table.Cast(foe, Hits);
        Bear(foe, For(9, new BattleEffect.HitGuard(0), "guard"));
        Assert.Equal(0, Damage(table.Strike(HitOf(hero, "none"), foe), foe));
        Assert.True(Has<BattleEffect.Stun>(foe));
        var happened = table.UntilNextTurnOf(foe);
        Assert.Equal((10, SpellPart.Hold.Asleep), (Damage(happened, foe), Assert.Single(happened.OfType<TurnLost>()).How));
        (table, hero, foe) = Against(DarkSlumber);
        table.Cast(foe, Hits);
        Bear(foe, For(9, new BattleEffect.TimedBarrier(5000), "wall"));
        table.Strike(HitOf(hero, "none"), foe);
        Assert.False(Has<BattleEffect.Stun>(foe));
    }

    [Theory]
    [InlineData(Resists, "a")]
    [InlineData(Yields, "l")]
    public void ABossMayResistSleep(double draw, string turn)
    {
        var (table, _, foe) = Against(DarkSlumber, Boss);
        table.Cast(foe, Hits, draw);
        Assert.Equal((draw == Resists ? 0 : 2, turn), (foe.Effects.Count, TurnsOf(table, foe, 1)));
    }

    // ---------- Afraid ----------

    /// <summary>Dread Gaze: an even chance to cower, and a boss resists half the time: two draws, the spell's first.</summary>
    [Theory]
    [InlineData(false, new[] { 0.49 }, true)]
    [InlineData(false, new[] { 0.5 }, false)]
    [InlineData(true, new[] { 0.49, Resists }, false)]
    [InlineData(true, new[] { 0.49, Yields }, true)]
    [InlineData(true, new[] { 0.5 }, false)]
    public void AGazeMayMakeItCower(bool boss, double[] draws, bool cowers)
    {
        var (table, _, foe) = Against(DreadGaze, boss ? Boss : null);
        Assert.Equal(1000, Damage(table.Cast(foe, [Hits, .. draws]), foe));
        Assert.Equal(cowers, Has<BattleEffect.Cowering>(foe));
    }

    /// <summary>Whoever cowers can neither attack nor cast on its next turn, and the rules say by what; it defends, and uses its skills and items. After that turn all is as before.</summary>
    [Fact]
    public void WhoeverCowersNeitherAttacksNorCasts()
    {
        var (table, hero, foe) = Against(DreadGaze, steadfast: true);
        table.Cast(foe, Hits, Comes);
        Assert.Null(table.Battle.ForbiddenBy(ActionRestriction.Attack));
        Assert.Empty(table.UntilNextTurnOf(foe).OfType<TurnLost>());
        Assert.Equal((Refusal.Forbidden, Refusal.Forbidden), (table.Battle.WhyNotAttack(hero), table.Battle.WhyNotCast(Id, hero)));
        Assert.Equal("Dread Gaze", table.Battle.ForbiddenBy(ActionRestriction.Attack)!.Name);
        Assert.Equal("Dread Gaze", table.Battle.ForbiddenBy(ActionRestriction.Spell)!.Name);
        Assert.Null(table.Battle.ForbiddenBy(ActionRestriction.Item));
        table.UntilNextTurnOf(foe);
        Assert.Equal((null, null), (table.Battle.WhyNotAttack(hero), table.Battle.WhyNotCast(Id, hero)));
    }

    // ---------- In the ice ----------

    /// <summary>Ice Block: no damage until the end of the caster's next turn, Burning and Bleeding included, which don't count down meanwhile; the turn is lost, though nothing else could take it.</summary>
    [Fact]
    public void NoDamageReachesWhoeverIsInTheIce()
    {
        var (hero, foe) = (Steady(Hero()), Foe());
        var table = Begun(IceBlock, hero, foe);
        Bear(hero, Bearing("burning", 10, 3), Bearing("blessed", 0, 3), For(9, new BattleEffect.TimedBarrier(300), "wall"));
        var hp = hero.Sheet.Hp;
        table.Cast();
        var happened = table.Strike(HitOf(foe, "none"), hero);
        Assert.Equal([new DamageKeptOff("hero", new(CauseKind.Effect, $"spell:{Id}", "Ice Block"))], happened);
        happened = table.UntilNextTurnOf(hero);
        Assert.Equal([new TurnLost("hero") { How = SpellPart.Hold.Ice }], happened.OfType<TurnLost>());
        Assert.Equal((hp, 300), (hero.Sheet.Hp, hero.BarrierTotal));
        // Its turns are as many as before, those of the blessing one fewer; and it is over.
        Assert.Equal((4, 3, "Steady, burning, blessed, Test"), (On(hero, "burning")!.Ends, On(hero, "blessed")!.Ends, Borne(hero)));
        Assert.Equal(700, Damage(table.Strike(HitOf(foe, "none"), hero), hero));
        Assert.Empty(table.UntilNextTurnOf(hero).OfType<TurnLost>());
    }

    /// <summary>The block holds those whom no stun can hold and no debuff finds, for it is no harm: nobody shrugs off their own ice.</summary>
    [Fact]
    public void TheirOwnIceHoldsTheSteadfastToo()
    {
        foreach (var effect in new BattleEffect[] { new BattleEffect.Steadfast(), new BattleEffect.DebuffImmune() })
        {
            var (hero, foe) = (Hero(), Foe());
            var table = Begun(IceBlock, hero, foe);
            Bear(hero, For(9, effect));
            table.Cast();
            Assert.Equal("l", TurnsOf(table, hero, 1));
        }
    }

    /// <summary>Cryostasis: no damage and no turn for an ally, then a quarter of their maximum HP, and every debuff gone.</summary>
    [Fact]
    public void AnAllyThawsHealedAndClean()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Begun(Cryostasis, hero, friend, foe);
        Bear(friend, Bearing("burning", 10, 9), Bearing("cracked", 0, 9));
        Hurt(friend, 100);
        table.Cast(friend);
        Assert.Equal(0, Damage(table.Strike(HitOf(foe, "none"), friend), friend));
        var happened = table.UntilNextTurnOf(friend, 0, 0);
        Assert.Equal([new TurnLost("friend") { How = SpellPart.Hold.Ice }], happened.OfType<TurnLost>());
        Assert.Equal((Math.Floor(friend.MaxHp!.Value / 4), ""), (Healed(happened, "friend"), Borne(friend)));
        Assert.Equal(1000, Damage(table.Strike(HitOf(foe, "none"), friend), friend));
        Assert.Equal("a", TurnsOf(table, friend, 1));
    }

    /// <summary>
    /// Frozen Tomb: 2 turns Frozen, and half the spell's damage as it thaws: also where it thaws before its time. Of the Chill that was there nothing stays beside the Frozen. A boss that
    /// resists is Chilled twice over instead, and takes no damage later.
    /// </summary>
    [Fact]
    public void ATombFreezesForTwoTurnsAndHurtsAsItThaws()
    {
        var (table, hero, foe) = Against(FrozenTomb);
        Bear(foe, Bearing("chilled"));
        var happened = table.Cast(foe, Hits, Comes);
        Assert.Equal(1000, Damage(happened, foe));
        Assert.Equal("frozen, Frozen Tomb", Borne(foe));
        Assert.Equal("l", TurnsOf(table, foe, 1));
        happened = table.UntilNextTurnOf(foe);
        Assert.Equal((500, 1, false), (Damage(happened, foe), happened.OfType<TurnLost>().Count(), On(foe, "frozen") is not null));
        // Cured before its time.
        (hero, foe) = (Hero(), Foe());
        table = With(FrozenTomb, hero, foe);
        table.Cast(foe, Hits, Comes);
        happened = table.Do(battle => battle.Cast("cure", foe), Hits, 0);
        Assert.Equal((500, ""), (Damage(happened, foe), Borne(foe)));
        foreach (var draw in new[] { Resists, Yields })
        {
            (table, hero, foe) = Against(FrozenTomb, Boss);
            table.Cast(foe, [Hits, Comes, draw, .. draw == Resists ? [Comes] : Array.Empty<double>()]);
            Assert.Equal(draw == Resists ? "chilled x2" : "frozen, Frozen Tomb", Borne(foe));
        }
    }

    // ---------- What goes with a hold ----------

    /// <summary>Taken away before its time, a hold takes with it what held as long as it did, and what waits for its end comes: cured, or ended by a spell as a buff is (GM7-106).</summary>
    [Fact]
    public void WhatGoesWithAHoldGoesWithIt()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = With(DarkSlumber, hero, foe);
        table.Cast(foe, Hits);
        table.Do(battle => battle.Cast("cure", foe), Hits, 0);
        Assert.Equal("", Borne(foe));
        // An enemy ends the stasis.
        var friend = One("friend", BattleSide.Party, 60);
        (hero, foe) = (Hero(), Foe());
        table = With(Cryostasis, hero, friend, foe);
        Bear(friend, Bearing("cracked", 0, 9));
        table.Cast(friend);
        Hurt(friend, 100);
        table.UntilNextTurnOf(foe);
        table.Do(battle => battle.Cast("unravel", friend), Hits, 0);
        Assert.Equal((100 + Math.Floor(friend.MaxHp!.Value / 4), ""), (friend.Sheet.Hp, Borne(friend)));
    }

    /// <summary>A longer hold of the same spell keeps its own company; a shorter one that gives way takes its own along. Two spells' holds lie side by side.</summary>
    [Fact]
    public void AHoldThatStaysKeepsItsCompany()
    {
        var (hero, foe) = (Hero(), Foe());
        var (slumber, longer) = (DarkSlumber with { Parts = [DarkSlumber.Parts[1]] }, DarkSlumber with { Parts = [((SpellPart.Hold)DarkSlumber.Parts[1]) with { Turns = 2 }], ActionPoints = 1 });
        var table = CastScenes.Begun(RulesWith(new Dictionary<string, Spell> { [Id] = slumber with { ActionPoints = 1 }, ["longer"] = longer }), hero, foe);
        table.Cast(foe, Hits);
        table.Do(battle => battle.Cast("longer", foe), Hits);
        Assert.Equal(4, foe.Effects.Count);
        table.Cast(foe, Hits);
        Assert.Equal((4, 2), (foe.Effects.Count, foe.Effects.Count(timed => timed.Effect is BattleEffect.Stun)));
        Assert.Equal(1600, Damage(table.Strike(HitOf(hero, "none"), foe), foe));
        Assert.Equal("", Borne(foe));
    }

    // ---------- Drains ----------

    /// <summary>"Every life drain your side has heals 50% more": what a spell drains, and no other healing; less of it, down to nothing.</summary>
    [Theory]
    [InlineData(50, 750)]
    [InlineData(-50, 250)]
    [InlineData(-200, 0)]
    public void ADrainHealsMoreOrLess(double percent, double drained)
    {
        var (table, hero, foe) = Against(Casts(Spell.Enemy, Strikes(SpellPart.Target), new SpellPart.Drain { To = SpellPart.Self, Percent = 50 }));
        Bear(hero, For(9, new BattleEffect.Held(new DrainHealingPercent { Amount = percent })));
        Hurt(hero, 100);
        Assert.Equal(drained, Healed(table.Cast(foe, Hits), "hero"));
        (table, hero, _) = Against(Casts(Spell.Ally, Heals(SpellPart.Ally)));
        Bear(hero, For(9, new BattleEffect.Held(new DrainHealingPercent { Amount = percent })));
        Hurt(hero, 100);
        Assert.Equal(1000, Healed(table.Cast(hero), "hero"));
    }
}
