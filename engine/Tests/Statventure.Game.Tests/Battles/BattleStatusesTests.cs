using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using static Statventure.Game.Tests.ElementScenes;

namespace Statventure.Game.Tests;

/// <summary>
/// The elements' statuses by hand (GM5 step A6; Docs/Port-Tasks/12_Spell_Rework/Element-Statuses.md; SP14, SP16, SP32): each
/// written rule, on an enemy by a hero and on a hero by an enemy.
/// </summary>
public class BattleStatusesTests
{
    /// <summary>A battle in which the bearer is an enemy (a hero's spell) or a hero (an enemy's), with the caster's turn first and nobody hurt.</summary>
    static (Table Table, Fighter Caster, Fighter Bearer) Against(bool hero, FighterTraits? traits = null, string? race = null)
    {
        // The bearer comes last, so what it gets in the caster's turn is there before its own.
        var caster = One("caster", hero ? BattleSide.Enemies : BattleSide.Party, 63);
        var bearer = One("bearer", hero ? BattleSide.Party : BattleSide.Enemies, 61, traits, race);
        return (new(caster, bearer), caster, bearer);
    }

    static double Share(double of, double percent) => Math.Floor(of * percent / 100);

    [Theory, InlineData(false), InlineData(true)]
    public void EachStatusChangesTheNumbersItNames(bool hero)
    {
        // Much Armor of its own, for a share of it to be seen.
        var armored = new FighterTraits { BaseArmor = 1000 };
        (double Speed, double Evasion, double Armor, double Hit, double SpellTaken, double Healed) With(string? status, int stacks = 1)
        {
            var (table, caster, bearer) = Against(hero, armored);
            for (var i = 0; i < stacks && status is not null; i++)
                table.Lay(caster, bearer, status);
            Assert.Equal(status is null ? 0 : stacks, status is null ? bearer.Effects.Count : Status(bearer, status).Stacks);
            var now = table.Battle.ValuesOf(bearer);
            Hurt(bearer, 1);
            var healed = Healed(table.Help(bearer, bearer, "none", 1000, new()), "bearer");
            Hurt(bearer, bearer.MaxHp!.Value);
            return (table.Battle.AttributesOf(bearer).Speed, now.Evasion, now.Armor, table.Battle.OutlookOf(bearer, caster)[0].HitPercent,
                Losses(table.Strike(HitOf(caster, "none"), bearer), "bearer")[0].Amount, healed);
        }
        var usual = With(null);
        // An enemy has some more by itself.
        Assert.Equal((61, hero ? 1000 : 1020, 1000, hero ? 1000 : 200), (usual.Speed, usual.Armor, usual.SpellTaken, usual.Healed));
        Assert.InRange(usual.Evasion, 50, 100);
        Assert.Equal(usual with { SpellTaken = 1050 }, With("exposed"));
        Assert.Equal(usual with { SpellTaken = 1150 }, With("exposed", 3));
        Assert.Equal(usual, With("burning"));
        Assert.Equal(usual with { Armor = Math.Floor(usual.Armor * 0.92) }, With("cracked"));
        Assert.Equal(usual with { Armor = Math.Floor(usual.Armor * 0.76) }, With("cracked", 3));
        // Accuracy A against Evasion E hits A / (A + E): 15 % less of A.
        var unsteady = With("off-balance");
        Assert.Equal(usual with { Evasion = Math.Floor(usual.Evasion * 0.85), Hit = unsteady.Hit }, unsteady);
        var ratio = usual.Hit / (100 - usual.Hit) * 0.85;
        Assert.InRange(unsteady.Hit, 100 * ratio / (1 + ratio) - 1, 100 * ratio / (1 + ratio) + 1);
        Assert.NotEqual(usual.Hit, unsteady.Hit);
        Assert.Equal(usual, With("shocked"));
        // Speed makes a part of Evasion.
        var chilled = With("chilled");
        Assert.Equal(new double[] { 54, 48, 42 }, new[] { chilled.Speed, With("chilled", 2).Speed, With("frozen").Speed });
        Assert.Equal(chilled with { Evasion = Math.Floor(chilled.Evasion * 0.9) }, With("soaked"));
        Assert.Equal(usual, With("blessed"));
        Assert.Equal(usual with { Evasion = Math.Floor(usual.Evasion * 0.5) }, With("rooted"));
        Assert.Equal(usual with { Healed = hero ? 700 : 140 }, With("withered"));
        Assert.Equal(usual, With("bleeding"));
        Assert.Equal(usual, With("hexed"));

        // Hexed: all it deals, by weapon and by spell.
        foreach (var stacks in new[] { 1, 3 })
        {
            var (table, caster, bearer) = Against(hero);
            var blow = table.Battle.OutlookOf(bearer, caster)[0].Damage;
            for (var i = 0; i < stacks; i++)
                table.Lay(caster, bearer, "hexed");
            var factor = 1 - 0.05 * stacks;
            Assert.Equal(1000 * factor, Losses(table.Strike(HitOf(bearer, "none"), caster), "caster")[0].Amount, 9);
            Assert.InRange(table.Battle.OutlookOf(bearer, caster)[0].Damage, blow * factor - 1, blow * factor);
        }
    }

    [Fact]
    public void EachNamedStatusTakesOneDraw()
    {
        var (table, caster, bearer) = Against(hero: false);
        SpellTouch Of(params StatusChance[] statuses) => new(statuses);
        var none = HitOf(caster, "none", 0);
        // Under its chance it comes, at it not; at 0 and at 100 a draw is taken too (GM5-P4).
        table.Strike(none, [bearer], Of(new StatusChance("soaked", 30, 2)), 0.3);
        table.Strike(none, [bearer], Of(new StatusChance("soaked", 0, 2)), 0);
        Assert.Empty(bearer.Effects);
        table.Strike(none, [bearer], Of(new StatusChance("soaked", 30, 2)), 0.2999);
        table.Strike(none, [bearer], Of(new StatusChance("rooted", 100, 2)), 0.9999);
        Assert.Equal("soaked, rooted", Borne(bearer));
        // Of several each its own, in the order they are named; the same one twice is a chance of a second stack.
        table.Strike(none, [bearer], Of(new("cracked", 50, 2), new("hexed", 50, 2), new("cracked", 40, 2)), 0.1, 0.9, 0.39);
        Assert.Equal("soaked, rooted, cracked x2", Borne(bearer));
        // On one who can't have it as well, so the draws that follow are the same.
        Bear(bearer, For(99, new BattleEffect.StatusWard(["withered"])));
        table.Strike(none, [bearer], Of(new("withered", 50, 2), new("bleeding", 50, 2)), 0.1, 0.1);
        Assert.Equal("soaked, rooted, cracked x2, Test, bleeding", Borne(bearer));
        // None for one that isn't there, nor for the fallen.
        table.Strike(none, [bearer], Of(new StatusChance("dazzled", 100, 2)));
        var second = Foe(id: "second");
        var wide = new Table(Hero(), Foe(), second);
        Hurt(second, 0);
        // (The one draw is for what the fallen foe leaves.)
        Assert.DoesNotContain(wide.Strike(HitOf(wide.Battle.Fighters[0], "fire"), [second], Of(new StatusChance("soaked", 100, 2)), NoArtifact), told => told is HpLost or EffectBegan);
        Assert.Empty(second.Effects);
    }

    [Theory, InlineData(false), InlineData(true)]
    public void BurningTakesAShareOfItsHitAgain(bool hero)
    {
        var (table, caster, bearer) = Against(hero);
        var burning = new SpellTouch(new StatusChance("burning", 50, 3) { SharePercent = 30 });
        var began = Assert.Single(table.Strike(HitOf(caster, "fire"), [bearer], burning, 0).OfType<EffectBegan>()).Effect;
        Assert.Equal(("status:burning", "Burning", 3, "caster", 300.0), (began.Key, began.Name, began.Ends!.Value, began.By, Status(bearer, "burning").Amount));
        // For so many of its turns' starts, as Fire damage of the caster's doing.
        for (var turn = 1; turn <= 3; turn++)
        {
            var lost = Assert.Single(Losses(table.UntilNextTurnOf(bearer), "bearer"));
            Assert.Equal((300, "fire", new Cause(CauseKind.Effect, "status:burning", "Burning"), "caster"), (lost.Amount, lost.Element, lost.Cause, lost.By));
        }
        Assert.Empty(bearer.Effects);
        Assert.Empty(Losses(table.UntilNextTurnOf(bearer), "bearer"));

        // In its own turn that one has started already: the next is the first to burn.
        table.Strike(HitOf(caster, "fire"), [bearer], burning, 0);
        Assert.Equal(new double[] { 300, 300, 300, 0 }, Enumerable.Range(0, 4).Select(_ => Losses(table.UntilNextTurnOf(bearer), "bearer").Sum(lost => lost.Amount)));
    }

    /// <summary>The share is of the HP the hit cost: what a resistance or a barrier kept off doesn't burn, and no resistance counts again.</summary>
    [Theory, InlineData(false), InlineData(true)]
    public void BurningIsAsLargeAsWhatTheHitCost(bool hero)
    {
        double? Burns(Action<Fighter> ready, double power = 1000, double share = 30, double resisting = 0, double amount = 0, double strength = 1)
        {
            var (table, caster, bearer) = Against(hero, Resisting("fire", resisting));
            ready(bearer);
            table.Strike(HitOf(caster, "fire", power), [bearer], new(new StatusChance("burning", 100, 2) { SharePercent = share, Amount = amount, Strength = strength }), 0);
            bearer.Barrier = 0;
            if (On(bearer, "burning") is null)
                return null;
            var each = Status(bearer, "burning").Amount;
            Assert.Equal(each, Losses(table.UntilNextTurnOf(bearer), "bearer")[0].Amount);
            return each;
        }
        Assert.Equal(300, Burns(_ => { }));
        Assert.Equal(150, Burns(_ => { }, resisting: 50));
        Assert.Equal(180, Burns(bearer => bearer.Barrier = 400));
        // At least 1, but nothing when nothing was lost.
        Assert.Equal(1, Burns(_ => { }, power: 2));
        Assert.Null(Burns(bearer => bearer.Barrier = 1000));
        Assert.Null(Burns(_ => { }, share: 0));
        // HP a spell names beside a share are there without a hit.
        Assert.Equal(325, Burns(_ => { }, amount: 25));
        Assert.Equal(25, Burns(_ => { }, power: 0, amount: 25));
        // Effect strength raises both, each to whole HP: 7 of 7.5, and 451 of 451.5.
        Assert.Equal(450, Burns(_ => { }, strength: 1.5));
        Assert.Equal(458, Burns(_ => { }, power: 1004, amount: 5, strength: 1.5));
    }

    [Theory, InlineData(false), InlineData(true)]
    public void OfTwoBurningsTheLargerStays(bool hero)
    {
        var (table, caster, bearer) = Against(hero);
        var other = One("other", caster.Side, 62);
        table = new(One("caster", caster.Side, 63), other, bearer = One("bearer", bearer.Side, 61));
        caster = table.Battle.Fighters[0];
        IReadOnlyList<BattleEvent> Burn(Fighter by, double amount, double turns) => table.Lay(by, bearer, Sure("burning", turns) with { Amount = amount });
        Burn(caster, 300, 3);
        var first = On(bearer, "burning");
        // A weaker one does nothing, however long; nor one alike that ends sooner or at the same time.
        Assert.Empty(Burn(other, 299, 9));
        Assert.Empty(Burn(other, 300, 3));
        Assert.Empty(Burn(other, 300, 1));
        Assert.Same(first, On(bearer, "burning"));
        // One alike that lasts longer.
        Burn(other, 300, 4);
        Assert.Equal((4, "other", 300.0), (On(bearer, "burning")!.Ends, On(bearer, "burning")!.By, Status(bearer, "burning").Amount));
        // A larger one, with its own turns and its own caster.
        Burn(caster, 301, 1);
        Assert.Equal((1, "caster", 301.0), (On(bearer, "burning")!.Ends, On(bearer, "burning")!.By, Status(bearer, "burning").Amount));
        Assert.Single(bearer.Effects);
        // Of what neither stacks nor hands anything in, the stronger, then the longer.
        table.Lay(caster, bearer, Sure("soaked", 2) with { Strength = 1.5 });
        Assert.Empty(table.Lay(other, bearer, Sure("soaked", 5)));
        Assert.NotEmpty(table.Lay(other, bearer, Sure("soaked", 5) with { Strength = 1.5 }));
        Assert.Empty(table.Lay(other, bearer, Sure("soaked", 4) with { Strength = 1.5 }));
        Assert.Equal((6, 1.5), (On(bearer, "soaked")!.Ends, Status(bearer, "soaked").Strength));
        Assert.NotEmpty(table.Lay(other, bearer, Sure("soaked", 1) with { Strength = 2 }));
        Assert.Equal(2, On(bearer, "soaked")!.Ends);
    }

    [Theory, InlineData(false), InlineData(true)]
    public void StacksAddUpAndStartTheTurnsAgain(bool hero)
    {
        var (table, caster, bearer) = Against(hero);
        (int Stacks, int? Ends, double Strength) After(double turns, double strength = 1, int stacks = 1)
        {
            var happened = table.Lay(caster, bearer, Sure("cracked", turns) with { Strength = strength, Stacks = stacks });
            Assert.Same(On(bearer, "cracked"), Assert.IsType<EffectBegan>(Assert.Single(happened)).Effect);
            var status = Status(bearer, "cracked");
            return (status.Stacks, On(bearer, "cracked")!.Ends, status.Strength);
        }
        // Before the bearer's first turn: whole turns, so one of 3 ends as its fourth begins.
        Assert.Equal((1, 4, 1), After(3));
        // One that would end sooner leaves the time as it is.
        Assert.Equal((2, 4, 1), After(1));
        Assert.Equal((3, 6, 1), After(5));
        // More than there can be: the turns start again.
        Assert.Equal((3, 8, 1), After(7));
        // The strongest counts for all.
        Assert.Equal((3, 8, 1.5), After(2, 1.5));
        Assert.Equal((3, 8, 1.5), After(2, 1.2));
        table = new(caster = One("caster", caster.Side, 63), bearer = One("bearer", bearer.Side, 61, new() { BaseArmor = 1000 }));
        var armor = table.Battle.ValuesOf(bearer).Armor;
        Assert.Equal((2, 4, 1.5), After(3, 1.5, stacks: 2));
        Assert.Equal(Math.Floor(armor * (1 - 0.08 * 2 * 1.5)), table.Battle.ValuesOf(bearer).Armor);
        Assert.Equal((3, 4, 1.5), After(3, 1, stacks: 9));
        // Two at once on one that is there; more at once than there can be.
        bearer.Effects = [];
        After(3);
        Assert.Equal((3, 4, 1), After(3, stacks: 2));
        bearer.Effects = [];
        Assert.Equal((3, 4, 1), After(3, stacks: 9));
        // Three turns whole, then nothing of it.
        for (var turn = 1; turn <= 3; turn++)
        {
            table.UntilNextTurnOf(bearer);
            Assert.NotNull(On(bearer, "cracked"));
        }
        Assert.Equal("Cracked", Assert.Single(table.UntilNextTurnOf(bearer).OfType<EffectEnded>()).Effect.Name);
        Assert.Equal(armor, table.Battle.ValuesOf(bearer).Armor);
    }

    [Theory, InlineData(false), InlineData(true)]
    public void TheThirdChillFreezes(bool hero)
    {
        var (table, caster, bearer) = Against(hero);
        table.Lay(caster, bearer, "chilled");
        table.Lay(caster, bearer, "chilled");
        Assert.False(bearer.Stunned);
        Assert.Equal(["bearer", "caster"], table.Battle.Forecast(2));
        var happened = table.Lay(caster, bearer, Sure("chilled", 5));
        Assert.Equal(["Chilled", "Frozen"], [Assert.IsType<EffectEnded>(happened[0]).Effect.Name, Assert.IsType<EffectBegan>(happened[1]).Effect.Name]);
        Assert.Equal(2, happened.Count);
        Assert.Equal(("frozen", true, "caster"), (Borne(bearer), bearer.Stunned, On(bearer, "frozen")!.By));
        Assert.True(bearer.Bears<BattleEffect.Stun>());
        // The forecast passes the turn it loses by; looking ahead changes and draws nothing.
        Assert.Equal(["caster", "bearer"], table.Battle.Forecast(2));
        Assert.Equal("frozen", Borne(bearer));
        // A Chill does nothing to a Frozen one.
        Assert.Empty(table.Lay(caster, bearer, "chilled"));
        // Its next turn is lost, always one, and with it goes the cold.
        Assert.Contains(new TurnLost("bearer"), table.UntilNextTurnOf(bearer));
        Assert.Equal(("Thawed", false), (Borne(bearer), bearer.Stunned));
        Assert.Equal(61, table.Battle.AttributesOf(bearer).Speed);
        var refused = Assert.IsType<EffectRefused>(Assert.Single(table.Lay(caster, bearer, "chilled")));
        Assert.Equal(("bearer", "Chilled", Spell), (refused.Fighter, refused.Effect.Name, refused.Cause));
        // Neither can harm's immunity keep the respite off nor a cure take it.
        Assert.False(bearer.Effects[0].Curable);
        // The lost turn doesn't count: no Chill through the next one it can act in either (GM5-35).
        Assert.Contains(table.UntilNextTurnOf(bearer), told => told is TurnBegan { Fighter: "bearer" });
        Assert.IsType<EffectRefused>(Assert.Single(table.Lay(caster, bearer, "chilled")));
        table.Do(battle => battle.EndTurn());
        Assert.IsType<EffectRefused>(Assert.Single(table.Lay(caster, bearer, "chilled")));
        Assert.Equal("Thawed", Assert.Single(table.UntilNextTurnOf(bearer).OfType<EffectEnded>()).Effect.Name);
        Assert.Empty(bearer.Effects);
        table.Lay(caster, bearer, "chilled");
        Assert.Equal("chilled", Borne(bearer));
        // Three at once, whatever turns the spell says.
        table = new(caster = One("caster", caster.Side, 63), bearer = One("bearer", bearer.Side, 61));
        table.Lay(caster, bearer, Sure("chilled", 9) with { Stacks = 3, Strength = 1.5, Incurable = true });
        Assert.Equal(("frozen", 1, 33.0, false), (Borne(bearer), On(bearer, "frozen")!.Ends, table.Battle.AttributesOf(bearer).Speed, On(bearer, "frozen")!.Curable));
        // Frozen by a spell itself: one turn too, or as many as the spell says.
        bearer.Effects = [];
        table.Lay(caster, bearer, new StatusChance("frozen", 100, null));
        Assert.Equal(1, On(bearer, "frozen")!.Ends);
        bearer.Effects = [];
        table.Lay(caster, bearer, Sure("frozen", 2));
        Assert.Equal(2, On(bearer, "frozen")!.Ends);
        // A cold nothing keeps off is a frost nothing keeps off.
        bearer.Effects = [For(99, new BattleEffect.DebuffImmune())];
        table.Lay(caster, bearer, Sure("chilled") with { Stacks = 3, Unpreventable = true });
        Assert.Equal("Test, frozen", Borne(bearer));
    }

    /// <summary>A thawed one is spared until it has had a turn, however many it loses before; one that loses none is spared for that one. A ward of a spell's counts every turn.</summary>
    [Theory, InlineData(false), InlineData(true)]
    public void TheThawedAreSparedThroughATurnTheyCanActIn(bool hero)
    {
        var (table, caster, bearer) = Against(hero);
        void Refused(bool refused)
        {
            var before = bearer.Effects;
            Assert.Equal(refused, Assert.Single(table.Lay(caster, bearer, "chilled")) is EffectRefused);
            bearer.Effects = before;
        }
        table.Lay(caster, bearer, Sure("chilled") with { Stacks = 3 });
        Assert.Contains(new TurnLost("bearer"), table.UntilNextTurnOf(bearer));
        // Two more turns lost to a mace; a ward of a spell's is over as the second of them starts.
        Bear(bearer, For(bearer.Turns + 2, new BattleEffect.Stun()), For(bearer.Turns + 2, new BattleEffect.StatusWard(["dazzled"]), "ward"));
        foreach (var borne in new[] { "Thawed, Test, Test", "Thawed" })
        {
            Refused(true);
            Assert.Contains(new TurnLost("bearer"), table.UntilNextTurnOf(bearer));
            Assert.Equal(borne, Borne(bearer));
        }
        Refused(true);
        Assert.Contains(table.UntilNextTurnOf(bearer), told => told is TurnBegan { Fighter: "bearer" });
        Refused(true);
        table.UntilNextTurnOf(bearer);
        Refused(false);
        // One who stands fast by then loses no turn to the frost: that turn is the one.
        (table, caster, bearer) = Against(hero);
        table.Lay(caster, bearer, Sure("chilled") with { Stacks = 3 });
        Bear(bearer, For(2, new BattleEffect.Steadfast()));
        Assert.DoesNotContain(new TurnLost("bearer"), table.UntilNextTurnOf(bearer));
        Refused(true);
        table.UntilNextTurnOf(bearer);
        Refused(false);
    }

    [Theory, InlineData(false), InlineData(true)]
    public void WhoCantBeStunnedIsNeverFrozenNorShocked(bool hero)
    {
        var (table, caster, bearer) = Against(hero);
        Bear(bearer, For(99, new BattleEffect.Steadfast()));
        table.Lay(caster, bearer, "chilled");
        table.Lay(caster, bearer, "chilled");
        for (var again = 0; again < 2; again++)
        {
            var happened = table.Lay(caster, bearer, "chilled");
            Assert.Equal(["Frozen", "Chilled"], [Assert.IsType<EffectRefused>(happened[0]).Effect.Name, Assert.IsType<EffectBegan>(happened[1]).Effect.Name]);
            Assert.Equal("Test, chilled x3", Borne(bearer));
        }
        // What nothing keeps off is still a stun, a lost Action Point.
        foreach (var status in new[] { "frozen", "shocked" })
            Assert.IsType<EffectRefused>(Assert.Single(table.Lay(caster, bearer, Sure(status) with { Unpreventable = true })));
        // Slowed and soaked it can be.
        table.Lay(caster, bearer, "rooted");
        Assert.Equal("Test, chilled x3, rooted", Borne(bearer));
        // One that was Shocked before it stood fast keeps its Action Point, and the shock is over.
        table = new(caster = One("caster", caster.Side, 63), bearer = One("bearer", bearer.Side, 61));
        table.Lay(caster, bearer, "shocked");
        Bear(bearer, For(99, new BattleEffect.Steadfast()));
        var turn = table.UntilNextTurnOf(bearer);
        Assert.Contains(new FootingKept("bearer"), turn);
        Assert.Contains(new TurnBegan("bearer", 5), turn);
        Assert.Equal("Test", Borne(bearer));
    }

    [Theory, InlineData(false), InlineData(true)]
    public void ShockedCostsTwoActionPoints(bool hero)
    {
        var (table, caster, bearer) = Against(hero);
        Assert.Equal(5, table.Battle.ActionPoints);
        table.Lay(caster, bearer, Sure("shocked", 9));
        // Two are as one.
        Assert.Empty(table.Lay(caster, bearer, "shocked"));
        Assert.Null(On(bearer, "shocked")!.Ends);
        var turn = table.UntilNextTurnOf(bearer);
        Assert.Equal([new ActionPointsLost("bearer", 2, ActionPointLoss.Shock), new TurnBegan("bearer", 3)], turn.TakeLast(2));
        Assert.Equal("Shocked", Assert.Single(turn.OfType<EffectEnded>()).Effect.Name);
        Assert.Empty(bearer.Effects);
        Assert.Contains(new TurnBegan("bearer", 5), table.UntilNextTurnOf(bearer));

        // A turn it can't act in costs nothing: the shock waits for the next, as roots do.
        table.Lay(caster, bearer, "shocked");
        Bear(bearer, For(bearer.Turns + 1, new BattleEffect.Stun()));
        Assert.Contains(new TurnLost("bearer"), table.UntilNextTurnOf(bearer));
        Assert.Equal("shocked", Borne(bearer));
        Assert.Contains(new TurnBegan("bearer", 3), table.UntilNextTurnOf(bearer));

        // Whole Action Points, one at the least, and beside those roots take.
        foreach (var (strength, lost) in new[] { (0.4, 1), (0.9, 1), (1.4, 2), (1.5, 3), (2, 4) })
        {
            table.Lay(caster, bearer, Sure("shocked") with { Strength = strength });
            Assert.Contains(new TurnBegan("bearer", 5 - lost), table.UntilNextTurnOf(bearer));
        }
        table.Lay(caster, bearer, "shocked");
        bearer.Waiting = new(Roots: 2);
        Assert.Equal([new ActionPointsLost("bearer", 2, ActionPointLoss.Roots), new ActionPointsLost("bearer", 2, ActionPointLoss.Shock), new TurnBegan("bearer", 1)], table.UntilNextTurnOf(bearer).TakeLast(3));
    }

    [Fact]
    public void RootedOnesCantFlee()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = new Table(hero, friend, foe);
        table.Lay(foe, hero, Sure("rooted", 1));
        Assert.Equal(Refusal.HeldFast, table.Battle.WhyNotRun);
        Assert.Contains("HeldFast", Assert.Throws<InvalidOperationException>(() => table.Battle.Run()).Message);
        Assert.Null(table.Battle.WhyNotGuard);
        // Another of the side can still try for all.
        table.UntilNextTurnOf(friend);
        Assert.Null(table.Battle.WhyNotRun);
        // Put on in its own turn, that turn was the one it lasted.
        table.UntilNextTurnOf(hero);
        Assert.Empty(hero.Effects);
        Assert.Null(table.Battle.WhyNotRun);
        // Whose turn it isn't is told first.
        Assert.Equal(Refusal.NotItsTurn, new Battle(Rules, [Hero(), Foe()]).WhyNotRun);
    }

    [Theory, InlineData(false), InlineData(true)]
    public void BleedingFeedsItsCaster(bool hero)
    {
        var (table, caster, bearer) = Against(hero);
        var each = Share(bearer.MaxHp!.Value, 3);
        Assert.True(each > 100);
        Hurt(caster, 1000);
        table.Lay(caster, bearer, Sure("bleeding", 2));
        for (var turn = 0; turn < 2; turn++)
        {
            var happened = table.UntilNextTurnOf(bearer);
            var lost = Assert.Single(Losses(happened, "bearer"));
            Assert.Equal((each, "blood", "Bleeding", "caster"), (lost.Amount, lost.Element, lost.Cause.Name, lost.By));
            // Half of it; an enemy is healed for a fifth of any healing.
            var healed = Assert.Single(happened.OfType<HpRestored>());
            Assert.Equal((hero ? Math.Floor(Math.Floor(each / 2) / 5) : Math.Floor(each / 2), "caster", "Bleeding", "caster"), (healed.Amount, healed.Fighter, healed.Cause.Name, healed.By));
        }
        Assert.Empty(bearer.Effects);
        // Twice as strong, twice the share; of what a barrier takes nobody drinks.
        table.Lay(caster, bearer, Sure("bleeding", 2) with { Strength = 2 });
        bearer.Barrier = each;
        var next = table.UntilNextTurnOf(bearer);
        var left = Share(bearer.MaxHp!.Value, 6) - each;
        Assert.Equal(left, Losses(next, "bearer")[0].Amount);
        Assert.Equal(hero ? Math.Floor(Math.Floor(left / 2) / 5) : Math.Floor(left / 2), Healed(next, "caster"));
        // The half is whole HP before anything makes the healing larger.
        Bear(caster, For(99, new BattleEffect.HealingPercent(100)));
        bearer.Barrier = Share(bearer.MaxHp!.Value, 6) - 105;
        next = table.UntilNextTurnOf(bearer);
        Assert.Equal((105, hero ? 104 / 5 : 104.0), (Losses(next, "bearer")[0].Amount, Healed(next, "caster")));
        // A caster who has fallen drinks nothing more; the wound bleeds on.
        var other = One("other", caster.Side, 62);
        table = new(caster = One("caster", caster.Side, 63), other, bearer = One("bearer", bearer.Side, 61));
        table.Lay(caster, bearer, "bleeding");
        Hurt(caster, 0);
        var last = table.UntilNextTurnOf(bearer, hero ? [NoArtifact] : []);
        Assert.Equal((each, 0), (Losses(last, "bearer")[0].Amount, Healed(last, "caster")));
        // One that nobody put on feeds nobody.
        (table, caster, bearer) = Against(hero);
        Hurt(caster, 1000);
        table.Lay(caster, bearer, "bleeding");
        bearer.Effects = [On(bearer, "bleeding")! with { By = null }];
        last = table.UntilNextTurnOf(bearer);
        Assert.Equal((each, null, 0), (Losses(last, "bearer")[0].Amount, Losses(last, "bearer")[0].By, Healed(last, "caster")));
    }

    [Theory, InlineData(false), InlineData(true)]
    public void BlessedGivesAShareOfTheHealingAgain(bool hero)
    {
        var (table, _, bearer) = Against(hero);
        var blessing = new SpellTouch(new StatusChance("blessed", 40, 2) { SharePercent = 25 });
        // Of the healing's size, though nothing was missing.
        Assert.IsType<EffectBegan>(Assert.Single(table.Help(bearer, bearer, "holy", 1000, blessing, 0.39)));
        Assert.Equal((250.0, false), (Status(bearer, "blessed").Amount, On(bearer, "blessed")!.Curable));
        Hurt(bearer, 1000);
        for (var turn = 0; turn < 2; turn++)
        {
            var healed = Assert.Single(table.UntilNextTurnOf(bearer).OfType<HpRestored>());
            Assert.Equal((hero ? 250 : 50, "Blessed", "bearer"), (healed.Amount, healed.Cause.Name, healed.By));
        }
        Assert.Empty(bearer.Effects);
        table.Help(bearer, bearer, "holy", 1000, blessing, 0.4);
        Assert.Empty(bearer.Effects);
        // The larger stays.
        table.Help(bearer, bearer, "holy", 1000, blessing, 0);
        table.Help(bearer, bearer, "holy", 900, blessing, 0);
        Assert.Equal(250, Status(bearer, "blessed").Amount);
        table.Help(bearer, bearer, "holy", 1100, blessing, 0);
        Assert.Equal(275, Status(bearer, "blessed").Amount);
    }

    /// <summary>At a turn's start: burns, then poisons, then what the statuses take, in the order they came, then what they give, then the healing that lasts.</summary>
    [Theory, InlineData(false), InlineData(true)]
    public void StatusesActAfterPoisonsAndBeforeHealing(bool hero)
    {
        var (table, caster, bearer) = Against(hero);
        Hurt(caster, 1000);
        table.Lay(caster, bearer, "blessed", "bleeding", "burning");
        Bear(bearer, For(9, new BattleEffect.Regeneration(10, 0), "regeneration"), For(9, new BattleEffect.Poison(5), "poison"), For(9, new BattleEffect.Burn(1, null), "burn"));
        Hurt(bearer, 2000);
        string[] Order(IEnumerable<BattleEvent> happened) => [.. happened.Select(told => told switch
        {
            HpLost lost => $"{lost.Cause.Id} hurts {lost.Fighter}",
            HpRestored restored => $"{restored.Cause.Id} heals {restored.Fighter}",
            _ => "",
        }).Where(line => line.Length > 0)];
        Assert.Equal(["burn hurts bearer", "poison hurts bearer", "status:bleeding hurts bearer", "status:bleeding heals caster", "status:burning hurts bearer", "status:blessed heals bearer", "regeneration heals bearer"],
            Order(table.UntilNextTurnOf(bearer)));
        // Whoever falls by one of them gets nothing after it, and the caster made them fall (GM5-7).
        Hurt(bearer, 5);
        bearer.Effects = [.. bearer.Effects.Where(timed => timed.Effect is BattleEffect.Status)];
        Assert.DoesNotContain("bearer", table.Battle.Forecast());
        Assert.Equal(5, bearer.Sheet.Hp);
        var end = table.UntilNextTurnOf(bearer, hero ? [] : [NoArtifact]);
        Assert.Contains(new Fell("bearer", "caster"), end);
        Assert.DoesNotContain(end, told => told is HpRestored { Fighter: "bearer" });
        Assert.Equal(hero ? BattleOutcome.Defeat : BattleOutcome.Victory, table.Battle.Outcome);
    }

    [Theory, InlineData(false), InlineData(true)]
    public void WhoResistsAnElementWhollyHasNotItsStatus(bool hero)
    {
        foreach (var (id, status) in Rules.Elements.Statuses)
            Resists(id, status.Element, hero);
    }

    static void Resists(string id, string element, bool hero)
    {
        var laid = Sure(id) with { Amount = 10 };
        bool Takes(FighterTraits? traits, StatusChance status, params TimedEffect[] borne)
        {
            var (table, caster, bearer) = Against(hero, traits);
            Bear(bearer, borne);
            var told = Assert.Single(table.Lay(caster, bearer, status));
            if (On(bearer, id) is { } there)
            {
                Assert.Same(there, Assert.IsType<EffectBegan>(told).Effect);
                Assert.Equal(status.Unpreventable, there.Unpreventable);
                return true;
            }
            var refused = Assert.IsType<EffectRefused>(told);
            Assert.Equal((bearer.Id, $"status:{id}", Spell), (refused.Fighter, refused.Effect.Key, refused.Cause));
            Assert.Equal(borne, bearer.Effects);
            return false;
        }
        // What does good is never kept off by a resistance (GM5-29).
        var helps = id == "blessed";
        Assert.True(Takes(null, laid));
        Assert.True(Takes(Resisting(element, 99.9), laid));
        Assert.Equal(helps, Takes(Resisting(element, 100), laid));
        Assert.Equal(helps, Takes(Resisting(element, 250), laid));
        Assert.True(Takes(Resisting("another", 100), laid));
        // An elixir's ward is as good; what makes spells hurt more opens nothing, what makes them hurt less adds up.
        Assert.Equal(helps, Takes(null, laid, For(9, new BattleEffect.ResistancePercent([element], 100))));
        Assert.Equal(helps, Takes(Resisting(element, 100), laid, For(9, new BattleEffect.SpellDamageTakenPercent(15, null)), For(9, new BattleEffect.SpellDamageTakenPercent(10, element), "own")));
        Assert.Equal(helps, Takes(Resisting(element, 60), laid, For(9, new BattleEffect.SpellDamageTakenPercent(-40, element)), For(9, new BattleEffect.SpellDamageTakenPercent(50, "another"), "other")));
        Assert.True(Takes(Resisting(element, 60), laid, For(9, new BattleEffect.SpellDamageTakenPercent(-39, element))));
        Assert.True(Takes(Resisting(element, 60), laid, For(9, new BattleEffect.SpellDamageTakenPercent(50, "another"))));
        // Whoever nothing harmful holds on: only what does good. A ward keeps off what it names, that too.
        Assert.Equal(helps, Takes(null, laid, For(9, new BattleEffect.DebuffImmune())));
        Assert.False(Takes(null, laid, For(9, new BattleEffect.StatusWard(["dazzled", id]))));
        Assert.True(Takes(null, laid, For(9, new BattleEffect.StatusWard(["dazzled"]))));
        // What nothing can keep off.
        Assert.True(Takes(Resisting(element, 100), laid with { Unpreventable = true }, For(9, new BattleEffect.DebuffImmune()), For(9, new BattleEffect.StatusWard([id]), "ward")));
    }

    /// <summary>By race too: a Demon takes nothing by Dark, a Satyr nothing harmful.</summary>
    [Theory, InlineData(false), InlineData(true)]
    public void ARaceKeepsStatusesOff(bool hero)
    {
        var (table, caster, demon) = Against(hero, race: "demon");
        Assert.Empty(Losses(table.Strike(HitOf(caster, "dark"), demon), "bearer"));
        table.Lay(caster, demon, Sure("exposed") with { Stacks = 3 });
        // Dark hurts it now, but hexes it no more than before.
        Assert.Equal(85, table.Battle.ResistanceOf(demon, "dark", spell: true));
        Assert.IsType<EffectRefused>(Assert.Single(table.Lay(caster, demon, "hexed")));
        table.Lay(caster, demon, "burning");
        Assert.Equal("exposed x3, burning", Borne(demon));
        (table, caster, var satyr) = Against(hero, race: "satyr");
        foreach (var id in Rules.Elements.Statuses.Keys)
            table.Lay(caster, satyr, id);
        Assert.Equal("blessed", Borne(satyr));
    }

    /// <summary>What removes harmful effects removes a status with all its stacks, as one; what does good stays, and what no cure takes.</summary>
    [Fact]
    public void ACureTakesAStatusWhole()
    {
        var hero = Hero();
        hero.Sheet = hero.Sheet with { Gear = hero.Sheet.Gear! with { Items = [.. Enumerable.Repeat("consumable-antidote", 4)] } };
        var table = new Table(hero, Foe());
        var foe = table.Battle.Fighters[1];
        table.Lay(foe, hero, Sure("blessed") with { Amount = 10 });
        table.Lay(foe, hero, Sure("withered") with { Incurable = true });
        table.Lay(foe, hero, Sure("cracked") with { Stacks = 3 });
        table.Lay(foe, hero, "shocked");
        Assert.Equal("blessed, withered, cracked x3, shocked", Borne(hero));
        List<string> cured = [];
        // One draw for the item kept, one for which it is while there is one.
        foreach (var draws in new double[][] { [0, 0], [0, 0], [0] })
            cured.AddRange(table.Do(battle => battle.Use("consumable-antidote", hero), draws).OfType<EffectCured>().Select(told => told.Effect.Name));
        Assert.Equal(["Cracked", "Shocked"], cured.Order());
        Assert.Equal("blessed, withered", Borne(hero));
        // Cured before its time, a Frozen one has its turn, and gets no respite.
        table.Lay(foe, hero, Sure("chilled") with { Stacks = 3 });
        table.Do(battle => battle.Use("consumable-antidote", hero), 0, 0);
        Assert.Equal(("blessed, withered", false), (Borne(hero), hero.Stunned));
        table.Lay(foe, hero, "chilled");
        Assert.Equal("blessed, withered, chilled", Borne(hero));
    }

    /// <summary>Without the game's statuses a battle has none, and a record's bad values do no harm (the game's own loading checks nothing).</summary>
    [Fact]
    public void ARecordsValuesAreTakenAsTheyAre()
    {
        var (hero, foe) = (Hero(), Foe());
        var bare = new Table(OldScenes.Rules, hero, foe);
        Assert.Empty(bare.Strike(HitOf(hero, "none", 0), [foe], new(Sure("soaked"))));
        Assert.Empty(foe.Effects);

        using var folder = new ScratchFolder();
        Directory.CreateDirectory(folder["data/battle/statuses"]);
        void Write(string id, BattleStatus status) => File.WriteAllText(folder[$"data/battle/statuses/{id}.json"], Records.RecordSerializer.ToJson(typeof(BattleStatus), status));
        // No stacks at all, a poison among its effects, and one that becomes itself.
        Write("odd", new() { Name = "Odd", MostStacks = 0, Effects = [new PoisonDot { Amount = 5 }, new StatPercent { Target = "speed", Amount = -10 }] });
        Write("again", new() { Name = "Again", Becomes = "again" });
        using var data = new Packs.VirtualFileSystem([Packs.Mount.Folder(folder.Root)]);
        var rules = new BattleRules(OldScenes.Rules.Items, OldScenes.Rules.Sheets) { Elements = BattleElements.Load(data) };
        var table = new Table(rules, hero = Hero(), foe = Foe());
        table.Lay(hero, foe, "odd", "again");
        table.Lay(hero, foe, "odd", "again");
        Assert.Equal("odd, again", Borne(foe));
        Assert.Equal((54, 1), (table.Battle.AttributesOf(foe).Speed, Status(foe, "odd").Parts.Count));
    }
}
