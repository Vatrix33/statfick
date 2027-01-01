using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;
using Statventure.Records;
using static Statventure.Game.Tests.BattleSpellHitsTests;
using static Statventure.Game.Tests.CastScenes;
using static Statventure.Game.Tests.ElementScenes;
using At = Statventure.Game.Data.Magic.SpellPart.Trigger;
using Spell = Statventure.Game.Data.Magic.Spell;

namespace Statventure.Game.Tests;

/// <summary>
/// Fields over the whole battle (GM7 step A13; Docs/Game/Magic.md, "Effects"): what comes at a moment of everybody's, what somebody has as long as the field lies, whose turns count it down,
/// several side by side and the same one twice. Those of Fire and Lightning are cast by their records with a power of 1000; the sentences of Ice, Holy, Dark, Nature and Blood, whose records come
/// later, are made here.
/// </summary>
public class BattleSpellFieldsTests
{
    const string Burning = "burning-ground-fire-support", Static = "static-field-lightning-support";

    static Spell Lays(string name, int turns, params SpellPart[] parts) => Casts(Spell.Nobody, new SpellPart.SpellField { Turns = turns, While = parts }) with { Name = name };
    static SpellPart.Trigger When(string to, string at, params SpellPart[] parts) => new() { To = to, At = at, Then = parts };
    static SpellPart.Lasting Meanwhile(string to, Effect effect) => new() { To = to, Effect = effect };

    /// <summary>"Hallow the ground for 3 turns: every ally is Blessed, regaining 4% of their maximum HP at the start of each of their turns; Devils, Demons and Undead take [X] Holy damage at the start of each of theirs."</summary>
    static Spell HallowedGround => Lays("Hallowed Ground", 3, new SpellPart.PutStatus { To = SpellPart.AllAllies, Status = "blessed", MaxHpPercent = 4 },
        When(SpellPart.AllEnemies, At.TurnStart, Strikes(SpellPart.Bearer)) with { When = new() { Races = ["devil", "demon", "undead"] } });

    /// <summary>"[X] Nature to all enemies; for 2 turns every enemy that makes a weapon attack takes 30% of [X] Nature."</summary>
    static Spell ThornDominion => Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies), new SpellPart.SpellField { Turns = 2, While = [When(SpellPart.AllEnemies, At.Attacks, Strikes(SpellPart.Bearer, 30))] }) with { Name = "Thorn Dominion" };

    /// <summary>"For 3 turns every enemy has a 40% chance to be Chilled at the start of each of its turns."</summary>
    static Spell FrozenGround => Lays("Frozen Ground", 3, When(SpellPart.AllEnemies, At.TurnStart, Puts(SpellPart.Bearer, "chilled", 2) with { Chance = 40 }));

    /// <summary>"For 3 turns: enemies lose 20% Accuracy, and the party gains 10% Evasion."</summary>
    static Spell EndlessNight => Lays("Endless Night", 3, Meanwhile(SpellPart.AllEnemies, new WeaponHitPercent { Amount = -20 }), Meanwhile(SpellPart.AllAllies, new DefensePercent { Target = "evasion", Amount = 10 }));

    /// <summary>"For 3 turns: your side's life drains heal half again as much, and every ally's attacks and spells heal them for a tenth of the damage."</summary>
    static Spell BloodMoon => Lays("Blood Moon", 3, Meanwhile(SpellPart.AllAllies, new DrainHealingPercent { Amount = 50 }), Meanwhile(SpellPart.AllAllies, new DamageLifestealPercent { Amount = 10 }));

    static Table Begun(Spell field, Spell other, params Fighter[] fighters) => CastScenes.Begun(RulesWith(new Dictionary<string, Spell> { [Id] = field, ["other"] = other with { ActionPoints = 1 } }), fighters);

    static IReadOnlyList<BattleEvent> Other(Table table, Fighter? target, params double[] draws) => table.Do(battle => battle.Cast("other", target), draws);

    static string Lie(Table table) => string.Join(", ", table.Battle.Fields.Select(field => $"{field.Name} {table.Battle.TurnsLeft(field)}"));

    // ---------- At a moment ----------

    /// <summary>
    /// Burning Ground: "for 3 turns each enemy takes [X] Fire damage at the start of each of its turns, with a 30% chance to Burn." Three of the caster's turns, the one it is cast in first;
    /// nothing happens as it is laid, and it is a toll: no spell can miss and no reaction comes.
    /// </summary>
    [Fact]
    public void AFieldStrikesAtTheStartOfEachEnemysTurn()
    {
        var (hero, friend, foe, other) = (Hero(), Friend(), Foe(), One("other", BattleSide.Enemies, 60));
        var table = CastScenes.Begun(Known(Burning), hero, friend, foe, other);
        Bear(foe, For(99, new BattleEffect.SpellsMissPercent(100)), new TimedEffect("status:soaked", "soaked", new BattleEffect.Status("soaked", Rules.Elements.Statuses["soaked"], 1, 1, 0, [])) { Ends = 99 });
        var happened = table.Cast();
        Assert.Equal("SpellCast ManaLost FieldLaid", Told(happened));
        Assert.Equal(("Burning Ground 3", 3), (Lie(table), happened.OfType<FieldLaid>().Single().Turns));
        for (var turn = 0; turn < 3; turn++)
        {
            Assert.Equal((0, 0), (Damage(table.UntilNextTurnOf(friend), friend), friend.Effects.Count));
            happened = table.UntilNextTurnOf(foe, 0.3);
            Assert.Equal((1000, "Test, soaked", 0), (Damage(happened, foe), Borne(foe), happened.OfType<ElementsReacted>().Count()));
            happened = table.UntilNextTurnOf(other, turn == 0 ? 0.29 : 0.3);
            // (150 each turn is the Burning of the first one's share: its two turns are this one's next two starts.)
            Assert.Equal((turn == 0 ? 1000 : 1150, turn == 2 ? "" : "burning"), (Damage(happened, other), Borne(other)));
            happened = table.UntilNextTurnOf(hero);
            Assert.Equal(turn == 2 ? 1 : 0, happened.OfType<FieldOver>().Count());
            Assert.Equal(turn == 2 ? "" : $"Burning Ground {2 - turn}", Lie(table));
        }
        Assert.Equal(0, Damage(table.UntilNextTurnOf(foe), foe));
    }

    /// <summary>Static Field: "for 3 turns each enemy that casts a spell takes [X] Lightning damage, with a 50% chance to be Shocked", after its spell (GM7-70); nobody else's spell, and no attack.</summary>
    [Fact]
    public void AFieldStrikesWhoeverHasCast()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Begun(Known(Static), Casts(Spell.EnemyOrAlly, Strikes(SpellPart.Target)), hero, friend, foe);
        table.Cast();
        Assert.Equal("foe", Assert.Single(Other(table, foe, Hits).OfType<HpLost>()).Fighter);
        table.UntilNextTurnOf(foe);
        var happened = Other(table, hero, Hits, 0.49);
        Assert.Equal([("hero", 1000), ("foe", 1000)], happened.OfType<HpLost>().Select(lost => (lost.Fighter, lost.Amount)));
        Assert.Equal(("shocked", new Cause(CauseKind.Spell, Id, "Static Field")), (Borne(foe), happened.OfType<HpLost>().Last().Cause));
        happened = table.Do(battle => battle.Attack(hero), 0.99);
        Assert.Equal(0, Damage(happened, foe));
        // It may fall by its own spell, which has done its work by then.
        Hurt(foe, 1);
        happened = Other(table, friend, [Hits, .. table.Battle.Fighters.Count(one => one.Side == BattleSide.Enemies && one.Alive) == 1 ? new[] { NoArtifact } : []]);
        Assert.Equal((1000, false, BattleOutcome.Victory), (Damage(happened, friend), foe.Alive, table.Battle.Outcome));
    }

    /// <summary>Hallowed Ground: every ally regains 4 % of their maximum HP as each of their turns starts, and Undead and Devils take the spell's whole power; nobody else does.</summary>
    [Fact]
    public void AHallowedFieldHealsAlliesAndBurnsTheUnholy()
    {
        var (hero, friend, foe, undead, devil) = (Hero(), Friend(), Foe(), One("undead", BattleSide.Enemies, 60, race: "undead"), One("devil", BattleSide.Enemies, 59, race: "devil"));
        var table = CastScenes.Begun(HallowedGround, hero, friend, foe, undead, devil);
        table.Cast();
        Assert.Equal(("blessed", "blessed", ""), (Borne(hero), Borne(friend), Borne(foe)));
        Hurt(hero, 1);
        Hurt(friend, 1);
        Assert.Equal(Math.Floor(friend.MaxHp!.Value / 25), Healed(table.UntilNextTurnOf(friend), "friend"));
        Assert.Equal(0, Damage(table.UntilNextTurnOf(foe), foe));
        Assert.Equal((1000, 1000), (Damage(table.UntilNextTurnOf(undead), undead), Damage(table.UntilNextTurnOf(devil), devil)));
        Assert.Equal(Math.Floor(hero.MaxHp!.Value / 25), Healed(table.UntilNextTurnOf(hero), "hero"));
        // No cure, no dispelling and no other way takes it from them; it is over for everybody with the field.
        table.UntilNextTurnOf(hero);
        Assert.Equal(("blessed", "blessed"), (Borne(hero), Borne(friend)));
        var happened = table.UntilNextTurnOf(hero);
        Assert.Equal((Math.Floor(hero.MaxHp!.Value / 25), "", "", ""), (Healed(happened, "hero"), Borne(hero), Borne(friend), Lie(table)));
    }

    /// <summary>Thorn Dominion: for 2 turns every enemy that makes a weapon attack takes 30 % of the power, once for an attack, whether it hits or not; not for a spell, and no ally does.</summary>
    [Fact]
    public void AFieldStrikesWhoeverAttacks()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Begun(ThornDominion, Casts(Spell.Enemy, Strikes(SpellPart.Target)), hero, friend, foe);
        Assert.Equal(1000, Damage(table.Cast(null, Hits), foe));
        table.UntilNextTurnOf(friend);
        Assert.Equal(0, Damage(table.Do(battle => battle.Attack(foe), 0.99), friend));
        for (var turn = 0; turn < 3; turn++)
        {
            table.UntilNextTurnOf(foe);
            Assert.Equal(0, Damage(Other(table, hero, Hits), foe));
            var happened = table.Do(battle => battle.Attack(hero), 0.99);
            Assert.Equal((turn < 2 ? 300 : 0, 1), (Damage(happened, foe), happened.OfType<StrikeMissed>().Count()));
        }
    }

    /// <summary>Frozen Ground: a chance of 40 % at each enemy's turn, for each by itself; three chills freeze.</summary>
    [Fact]
    public void AFieldMayChillAtEachTurn()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = CastScenes.Begun(FrozenGround, hero, foe);
        table.Cast();
        foreach (var (draw, borne) in new[] { (0.39, "chilled"), (0.4, "chilled"), (0.39, "chilled") })
        {
            table.UntilNextTurnOf(foe, draw);
            Assert.Equal(borne, Borne(foe));
        }
        table.UntilNextTurnOf(foe);
    }

    // ---------- As long as it lies ----------

    /// <summary>Endless Night: 20 % less Accuracy for every enemy and 10 % more Evasion for every ally, also for one who is called later; nobody bears it, so nothing can take it away.</summary>
    [Fact]
    public void AFieldChangesEverybodysNumbers()
    {
        var wolf = new Creature("wolf", "Wolf", One("wolf", BattleSide.Party, 10).Sheet, new());
        var (hero, foe) = (Hero(), Foe());
        var table = CastScenes.Begun(RulesWith(new Dictionary<string, Spell> { [Id] = EndlessNight, ["other"] = Casts(Spell.Nobody, new SpellPart.Summon { Creature = "wolf" }) with { ActionPoints = 1 } }, creature: _ => wolf), hero, foe);
        // As if everybody bore it.
        string Numbers() => string.Join(" ", table.Battle.Fighters.Select(fighter => $"{table.Battle.ValuesOf(fighter).Evasion} {table.Battle.OutlookOf(fighter, fighter == foe ? hero : foe)[0].HitPercent}"));
        Other(table, null);
        var before = Numbers();
        foreach (var fighter in table.Battle.Fighters.ToList())
            Bear(fighter, For(99, fighter == foe ? new BattleEffect.AccuracyPercent(-20) : new BattleEffect.DefensePercent("evasion", 10)));
        var under = Numbers();
        foreach (var fighter in table.Battle.Fighters.ToList())
            fighter.Effects = [];
        Assert.NotEqual(before, under);
        table.Cast();
        Assert.Equal((under, ""), (Numbers(), string.Concat(table.Battle.Fighters.Select(Borne))));
        for (var turn = 0; turn < 3; turn++)
            table.UntilNextTurnOf(hero);
        Assert.Equal(before, Numbers());
        // Whoever is called under it has it too.
        table = CastScenes.Begun(table.Battle.Rules, Hero(), foe = Foe());
        hero = table.Battle.Fighters[0];
        table.Cast();
        Other(table, null);
        Assert.Equal(under, Numbers());
    }

    /// <summary>Blood Moon: a drain of 50 % gives 75, and every attack and spell of the side's heals a tenth of its damage beside; the enemies' don't.</summary>
    [Fact]
    public void UnderABloodMoonDrainsHealMore()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Begun(BloodMoon, Casts(Spell.Enemy, Strikes(SpellPart.Target), new SpellPart.Drain { To = SpellPart.Self, Percent = 50 }), hero, friend, foe);
        table.Cast();
        foreach (var fighter in new[] { hero, friend, foe })
            Hurt(fighter, 5000);
        Assert.Equal(750 + 100, Healed(Other(table, foe, Hits), "hero"));
        table.UntilNextTurnOf(friend);
        Assert.Equal(750 + 100, Healed(Other(table, foe, Hits), "friend"));
        table.UntilNextTurnOf(foe);
        Assert.Equal(100, Healed(Other(table, hero, Hits), "foe"));
    }

    /// <summary>Whoever is called while it lies is Blessed too, and who has lost the blessing (a fall) has it again at their next turn; who bears a greater one keeps that.</summary>
    [Fact]
    public void WhoeverComesLaterHasItToo()
    {
        var wolf = new Creature("wolf", "Wolf", One("wolf", BattleSide.Party, 10).Sheet, new());
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = CastScenes.Begun(RulesWith(new Dictionary<string, Spell> { [Id] = HallowedGround, ["other"] = Casts(Spell.Nobody, new SpellPart.Summon { Creature = "wolf" }) with { ActionPoints = 1 } }, creature: _ => wolf), hero, friend, foe);
        var greater = new TimedEffect("status:blessed", "blessed", new BattleEffect.Status("blessed", Rules.Elements.Statuses["blessed"], 1, 1, 9000, [])) { Ends = 3 };
        Bear(friend, greater);
        table.Cast();
        Other(table, null);
        Assert.Equal("Blessed", table.Battle.Fighters[^1].Effects.Single(timed => timed.With is not null).Name);
        Assert.Equal(greater, friend.Effects.Single());
        hero.Effects = [];
        Hurt(hero, 1);
        Assert.Equal(Math.Floor(hero.MaxHp!.Value / 25), Healed(table.UntilNextTurnOf(hero), "hero"));
        // The greater one's time is over, and the field's is there.
        table.UntilNextTurnOf(friend);
        table.UntilNextTurnOf(friend);
        Assert.Null(On(friend, "blessed"));
    }

    // ---------- Whose turns count ----------

    /// <summary>A field ends with its turns, though its caster has fallen (GM5-192): the first of the side who stands counts on, and it still strikes; with nobody left who could count the battle is over.</summary>
    [Fact]
    public void AFieldOutlastsItsCaster()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = CastScenes.Begun(Known(Burning), hero, friend, foe);
        table.Cast();
        Assert.Equal(1000, Damage(table.UntilNextTurnOf(foe, 0.9), foe));
        Hurt(hero, 1);
        table.Strike(HitOf(foe, "none"), hero);
        Assert.Equal((false, "Burning Ground 2", "friend"), (hero.Alive, Lie(table), table.Battle.Fields[0].By));
        Assert.Equal(1000, Damage(table.UntilNextTurnOf(foe, 0.9), foe));
        Assert.Equal(1000, Damage(table.UntilNextTurnOf(foe, 0.9), foe));
        table.UntilNextTurnOf(friend);
        Assert.Equal(("", 0), (Lie(table), Damage(table.UntilNextTurnOf(foe), foe)));
    }

    // ---------- Several ----------

    /// <summary>Different ones lie side by side, and each side has its own. Nobody can end one (a field lies on nobody).</summary>
    [Fact]
    public void FieldsLieSideBySide()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(FrozenGround, Lays("Embers", 2, When(SpellPart.AllEnemies, At.TurnStart, Strikes(SpellPart.Bearer, 10))), hero, foe);
        table.Cast();
        Other(table, null);
        Assert.Equal("Frozen Ground 3, Embers 2", Lie(table));
        var happened = table.UntilNextTurnOf(foe, 0);
        Assert.Equal((100, true), (Damage(happened, foe), On(foe, "chilled") is not null));
        table.Cast();
        // (Between its caster's turns only the whole ones to come are left.)
        Assert.Equal("Frozen Ground 2, Embers 1, Frozen Ground 3", Lie(table));
        Assert.Equal(0, Damage(table.UntilNextTurnOf(hero, 0), hero));
        Assert.NotNull(On(hero, "chilled"));
    }

    /// <summary>The same field again: of both the longer time and the greater numbers, whoever cast which; the lesser doesn't make it worse.</summary>
    [Theory]
    [InlineData(1000, 4, 30, 2000, 2, 20, 2000, 3, 30)]
    [InlineData(1000, 2, 20, 500, 4, 30, 1000, 4, 30)]
    [InlineData(1000, 4, 30, 500, 2, 20, 1000, 3, 30)]
    public void OfTheSameFieldTheLongerAndTheGreaterHold(double power, int turns, double chance, double then, int longer, double likelier, double strikes, int left, double chills)
    {
        // Two who know it with ranks of their own: the second's spell is another record under the same id.
        Spell Of(double power, int turns, double chance) => Lays("Embers", turns, When(SpellPart.AllEnemies, At.TurnStart, Strikes(SpellPart.Bearer), Puts(SpellPart.Bearer, "chilled", 2) with { Chance = chance })) with { Power = new() { Base = power } };
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Begun(Of(power, turns, chance), Of(then, longer, likelier), hero, friend, foe);
        table.Cast();
        table.UntilNextTurnOf(friend);
        var state = table.Battle.ToState();
        var battle = Battle.Open(RulesWith(new Dictionary<string, Spell> { [Id] = Of(then, longer, likelier) }), state, random: () => throw new InvalidOperationException("nothing is drawn"))!;
        battle.Cast(Id, null);
        var field = Assert.Single(battle.Fields);
        // (The first one's turns are one fewer by now.)
        Assert.Equal((strikes, left, chills), (field.Cast.Power, battle.TurnsLeft(field), ((SpellPart.Trigger)field.Part.While[0]).Then[1].Chance));
    }

    // ---------- Saved ----------

    /// <summary>Saved with a field over it, before and after its caster's fall, a battle goes on alike.</summary>
    [Fact]
    public void ABattleSavedUnderAFieldGoesOnAlike()
    {
        foreach (var spell in new[] { Known(Burning), HallowedGround, EndlessNight, BloodMoon, FrozenGround })
        {
            var (hero, friend, foe) = (Hero(), Friend(), Foe());
            var rules = RulesWith(new Dictionary<string, Spell> { [Id] = spell });
            var table = CastScenes.Begun(rules, hero, friend, foe);
            table.Cast();
            Hurt(hero, 20000);
            for (var fallen = 0; fallen < 2; fallen++)
            {
                var (draws, others) = (new System.Random(5), new System.Random(5));
                var (one, other) = (Battle.Open(rules, table.Battle.ToState(), random: draws.NextDouble)!, Battle.Open(rules, RecordSerializer.FromBinary<BattleState>(RecordSerializer.ToBinary(table.Battle.ToState())), random: others.NextDouble)!);
                Assert.Single(other.Fields);
                for (var turn = 0; turn < 12; turn++)
                {
                    one.EndTurn();
                    other.EndTurn();
                    Assert.Null(BattleWhole.Difference(BattleWhole.Of(one), BattleWhole.Of(other)));
                }
                Assert.Empty(other.Fields);
                Hurt(hero, 1);
                table.Strike(HitOf(foe, "none"), hero);
            }
        }
    }
}
