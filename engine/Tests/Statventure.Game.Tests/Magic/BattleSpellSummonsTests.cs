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
/// Whom a spell calls (GM7 step A14; Docs/Game/Magic.md, "Summons"): how they grow with its power, how many there can be, what they do as they strike or fall, and what holds while they stand.
/// The creatures are made here, for their files are GM9's (GM7-10); the spells the game has are cast by their own records with a power of 1000 (<see cref="BattleSpellHitsTests.Known"/>).
/// </summary>
public class BattleSpellSummonsTests
{
    // ---------- What the tests share ----------

    /// <summary>The draws of a blow that lands and is no critical one.</summary>
    const double Lands = 0, Plain = 0.999;

    /// <summary>A chance that doesn't come.</summary>
    const double Fails = 0.999;

    /// <summary>What the creature here has of itself: its HP, and what a blow of its bare hands does to one without Armor.</summary>
    const int OwnHp = 1518, OwnBlow = 8;

    const string Beast = "beast";

    /// <summary>A creature of 1,518 HP, as the Stone Giant of SP29, with Speed 40 and bare hands.</summary>
    static Creature Made(string id = Beast, Func<ActorSheet, ActorSheet>? also = null, FighterTraits? traits = null)
    {
        var sheet = One(id, BattleSide.Party, 40).Sheet;
        sheet = sheet with { Attributes = sheet.Attributes.With(AttributeKeys.Vitality, 50) };
        return new(id, "Beast", also?.Invoke(sheet) ?? sheet, traits ?? new() { AttackElement = "none", MaxHpPercent = MoreHp });
    }

    // (With Vitality 50 a creature has 156 HP: this makes them 1,518.)
    const double MoreHp = 873.1;

    /// <summary>A foe with as much Armor as its traits say, else with none: the hide that enemies of its level grow is taken off.</summary>
    static Fighter Foe(FighterTraits? traits = null, string id = "foe") =>
        ElementScenes.Foe((traits ?? new()) with { BaseArmor = (traits?.BaseArmor ?? 0) - CombatRules.NaturalArmor(40) }, id: id);

    static SpellPart.Summon Calls(params SpellPart[] held) => new() { Creature = Beast, MostActive = 1, MaxHpOfPower = 200, HitsOfPower = 25, While = held };

    static Spell Summons(params SpellPart[] held) => Casts(Spell.Nobody, Calls(held)) with { Augments = [Spell.AugmentVitality, Spell.AugmentMight, Spell.AugmentSpeed] };

    static At Waits(string at, params SpellPart[] then) => new() { To = SpellPart.Summoned, At = at, Then = then };

    static SpellPart.Lasting Holds(string to, Effect effect) => new() { To = to, Effect = effect };

    static KnownSpell Ranked(params (string Kind, int Rank)[] ranks) => new() { Id = Id, Ranks = ranks.ToDictionary(one => one.Kind, one => one.Rank) };

    /// <summary>A battle whose fighters know these spells, every creature there is the one made here.</summary>
    static Table Begins(IReadOnlyDictionary<string, Spell> spells, Creature? creature, params Fighter[] fighters) =>
        Begun(RulesWith(spells, creature: id => (creature ?? Made()) with { Id = id }), fighters);

    static Table Begins(Spell spell, params Fighter[] fighters) => Begins(new Dictionary<string, Spell> { [Id] = spell }, null, fighters);

    /// <summary>Casts the spell and gives whom it called.</summary>
    static Fighter Called(Table table, params double[] draws) => table.Battle.Find(table.Cast(draws: draws).OfType<Summoned>().Single().Fighter)!;

    static IReadOnlyList<BattleEvent> Swing(Table table, Fighter target, params double[] draws) => table.Do(battle => battle.Attack(target), draws);

    static IReadOnlyList<BattleEvent> Casting(Table table, string spell, Fighter? target = null, params double[] draws) => table.Do(battle => battle.Cast(spell, target), draws);

    /// <summary>Somebody falls by a blow of somebody else's, whoever has the turn.</summary>
    static IReadOnlyList<BattleEvent> Fells(Table table, Fighter by, Fighter fighter, params double[] draws) => table.Strike(HitOf(by, "none", 1_000_000), fighter, draws);

    static double[] BySpells(IEnumerable<BattleEvent> happened, Fighter fighter) => [.. Losses(happened, fighter.Id).Where(lost => lost.Cause.Kind == CauseKind.Spell).Select(lost => lost.Amount)];

    static double Blow(IEnumerable<BattleEvent> happened, Fighter fighter) => Losses(happened, fighter.Id).First(lost => lost.Cause.Kind != CauseKind.Spell).Amount;

    static double SpeedOf(Table table, Fighter fighter) => table.Battle.ValuesOf(fighter).Attributes.Speed;

    // ---------- Growth ----------

    /// <summary>
    /// Its maximum HP rise by twice the power, then all of them by the ranks of Vitality; each of its hits by a quarter of the power, then all it does by those of Might; its Speed by those of
    /// Speed (GM7-25, table L7): 10 % a rank, once and for good.
    /// </summary>
    [Theory]
    [InlineData(0, 3518, 258, 40)]
    [InlineData(5, 5277, 387, 60)]
    public void ItGrowsWithThePowerAndTheRanks(int rank, double hp, double blow, double speed)
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begins(Summons(), hero, foe);
        Knowing(hero, Ranked((Spell.AugmentVitality, rank), (Spell.AugmentMight, rank), (Spell.AugmentSpeed, rank)));
        var beast = Called(table);
        Assert.Equal((hp, (int)hp, speed), (beast.MaxHp!.Value, beast.Sheet.Hp, SpeedOf(table, beast)));
        table.UntilNextTurnOf(beast);
        Assert.Equal(blow, Blow(Swing(table, foe, Lands, Plain), foe));
        Assert.Equal(blow, Blow(Swing(table, foe, Lands, Plain), foe));
    }

    /// <summary>Each rank gives its own and nothing else; and a creature that grows by nothing is as its file says.</summary>
    [Fact]
    public void EachRankGivesItsOwn()
    {
        (double Hp, double Blow, double Speed) Of(Spell spell, params (string, int)[] ranks)
        {
            var (hero, foe) = (Hero(), Foe());
            var table = Begins(spell, hero, foe);
            Knowing(hero, Ranked(ranks));
            var beast = Called(table);
            table.UntilNextTurnOf(beast);
            return (beast.MaxHp!.Value, Blow(Swing(table, foe, Lands, Plain), foe), SpeedOf(table, beast));
        }
        Assert.Equal((4221, 258, 40), Of(Summons(), (Spell.AugmentVitality, 2)));
        Assert.Equal((3518, 309, 40), Of(Summons(), (Spell.AugmentMight, 2)));
        Assert.Equal((3518, 258, 48), Of(Summons(), (Spell.AugmentSpeed, 2)));
        var plain = Casts(Spell.Nobody, new SpellPart.Summon { Creature = Beast, MostActive = 1 });
        Assert.Equal((OwnHp, OwnBlow, 40), Of(plain));
        Assert.Equal((OwnHp + 1000, OwnBlow, 40), Of(plain with { Parts = [Calls() with { MaxHpOfPower = 100, HitsOfPower = null }] }));
        Assert.Equal((OwnHp, OwnBlow + 500, 40), Of(plain with { Parts = [Calls() with { MaxHpOfPower = null, HitsOfPower = 50 }] }));
    }

    /// <summary>The Stone Giant of SP29's table: with the power its three casters have. (The draft's first is 2,519, of a power of 500.5 that isn't rounded; a cast's is whole.)</summary>
    [Theory]
    [InlineData(500, 2518, 125)]
    [InlineData(651, 2820, 163)]
    [InlineData(802, 3122, 200)]
    public void TheStoneGiantIsTheDrafts(int power, double hp, double more)
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begins(Known("summon-stone-giant-earth-summon") with { Power = new() { Base = power } }, hero, foe);
        var giant = Called(table);
        Assert.Equal(hp, giant.MaxHp);
        table.UntilNextTurnOf(giant);
        Assert.InRange(Blow(Swing(table, foe, Lands, Plain, Fails), foe) - OwnBlow, more - 1, more);
        // It grew as it was called: that its caster's power changes later changes nothing.
        Bear(hero, For(99, new BattleEffect.SpellPowerPercent(500)));
        Assert.Equal(hp, giant.MaxHp);
        Assert.InRange(Blow(Swing(table, foe, Lands, Plain, Fails), foe) - OwnBlow, more - 1, more);
    }

    /// <summary>Every hit and every healing of its own is larger, whatever share of its power or its weapon it has; none that is only a share of a hit, nor a barrier, nor what others do (table L7).</summary>
    [Fact]
    public void EveryHitAndHealingOfItsOwnIsLarger()
    {
        var spells = new Dictionary<string, Spell>
        {
            [Id] = Summons(), ["bolt"] = Casts(Spell.Enemy, Strikes(SpellPart.Target, 10), Strikes(SpellPart.AllEnemies, 20)), ["mend"] = Casts(Spell.Ally, Heals(SpellPart.Ally, 10)),
            ["drain"] = Casts(Spell.Enemy, Strikes(SpellPart.Target, 10), new SpellPart.Drain { Percent = 50 }), ["again"] = Casts(Spell.Enemy, Strikes(SpellPart.Target, 10, 3)),
            ["share"] = Casts(Spell.Enemy, Strikes(SpellPart.Target, 10), new SpellPart.Damage { To = SpellPart.AnotherEnemy, DamagePercent = 50 }),
            ["rest"] = Casts(Spell.Ally, new SpellPart.Heal { To = SpellPart.Ally, Amount = 70 }, new SpellPart.Barrier { To = SpellPart.Self, Percent = 10, Turns = 2 }),
        };
        var (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        var table = Begins(spells, null, hero, foe, other);
        var beast = Called(table);
        Knowing(beast, [.. spells.Keys.Select(id => new KnownSpell { Id = id })]);
        beast.MaxMana = 10_000;
        void Next()
        {
            table.UntilNextTurnOf(beast);
            beast.Sheet = beast.Sheet with { Mana = 10_000, Hp = 1000 };
            Hurt(hero, 1000);
        }
        Next();
        var struck = Casting(table, "bolt", foe, Hits, Hits);
        Assert.Equal([350, 450], BySpells(struck, foe));
        Assert.Equal([450], BySpells(struck, other));
        Next();
        Assert.Equal(350, Healed(Casting(table, "mend", hero), "hero"));
        Next();
        var drained = Casting(table, "drain", foe, Hits);
        Assert.Equal((350, 175), (Damage(drained, foe), Healed(drained, beast.Id)));
        Next();
        Assert.Equal([350, 350, 350], BySpells(Casting(table, "again", foe, Hits), foe));
        Next();
        var shared = Casting(table, "share", foe, Hits, Hits, Hits);
        Assert.Equal((350, 175), (Damage(shared, foe), Damage(shared, other)));
        Next();
        Assert.Equal(70, Healed(Casting(table, "rest", hero), "hero"));
        Assert.Equal(100, beast.BarrierTotal);
        // Not its caller's.
        table.UntilNextTurnOf(hero);
        hero.Sheet = hero.Sheet with { Mana = (int)hero.MaxMana!.Value };
        Assert.Equal(100, BySpells(Casting(table, "bolt", foe, Hits, Hits), foe)[0]);
        Assert.Equal(OwnBlow, Blow(Swing(table, foe, Lands, Plain), foe), 8.0);
    }

    /// <summary>What a spell of its own strikes at the start of its later turns is as its cast's (GM7-23), and so as much larger: the three spells the game has that do so, each from its record.</summary>
    [Theory]
    [InlineData("ball-lightning-lightning-damage", 0, 1000, Hits, Hits, Fails)]
    [InlineData("null-star-basic-damage", 1000, 550, Hits, Comes)]
    [InlineData("arcane-cataclysm-basic-damage", 1000, 500, Hits)]
    public void ItsSpellsLaterStrikesAreLargerToo(string spell, double atOnce, double later, params double[] draws)
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begins(new Dictionary<string, Spell> { [Id] = Summons(), ["later"] = Known(spell) }, null, hero, foe);
        var beast = Called(table);
        Knowing(beast, new KnownSpell { Id = "later" });
        HasMana(beast, 10);
        table.UntilNextTurnOf(beast);
        Assert.Equal(atOnce > 0 ? atOnce + 250 : 0, Damage(Casting(table, "later", null, atOnce > 0 ? [Hits] : []), foe));
        table.UntilNextTurnOf(hero);
        Assert.Equal((later + 250, beast.Id), Losses(table.UntilNextTurnOf(beast, draws), "foe").Select(lost => (lost.Amount, lost.By)).Single());
    }

    /// <summary>So is its healing at its turns' start. Not what somebody else's spell does there, though the creature does it in their stead once they have fallen; nor what an enemy loses by its spell at their own turns, nor an answer.</summary>
    [Fact]
    public void OnlyItsOwnLaterStrikesAre()
    {
        static At Later(string to, params SpellPart[] then) => new() { To = to, At = At.TurnStart, Turns = 9, Then = then };
        var spells = new Dictionary<string, Spell>
        {
            [Id] = Summons(), ["own"] = Casts(Spell.Nobody, Later(SpellPart.Self, Heals(SpellPart.Self, 10))), ["given"] = Casts(Spell.Ally, Later(SpellPart.Ally, Strikes(SpellPart.AllEnemies, 20))),
            ["toll"] = Casts(Spell.Enemy, Later(SpellPart.Target, Strikes(SpellPart.Bearer, 30))), ["ward"] = Casts(Spell.Nobody, new At { To = SpellPart.Self, At = At.Struck, Turns = 9, Then = [Strikes(SpellPart.Other, 40)] }),
        }.ToDictionary(one => one.Key, one => one.Value with { ActionPoints = 1 });
        var (hero, foe) = (Hero(), Foe());
        var table = Begins(spells, null, hero, Friend(), foe);
        var beast = Called(table);
        Casting(table, "given", beast);
        Knowing(beast, new KnownSpell { Id = "own" }, new KnownSpell { Id = "toll" }, new KnownSpell { Id = "ward" });
        HasMana(beast, 30);
        var start = table.UntilNextTurnOf(beast, Hits);
        Assert.Equal((200, "hero"), Losses(start, "foe").Select(lost => (lost.Amount, lost.By)).Single());
        foreach (var (spell, target) in new[] { ("own", null), ("toll", foe), ("ward", null) })
            Casting(table, spell, target, target is null ? [] : [Hits]);
        Assert.Equal(300, Damage(table.UntilNextTurnOf(foe), foe));
        Assert.Equal(400, Damage(Swing(table, beast, Lands, Plain), foe));
        Fells(table, foe, hero);
        Hurt(beast, 1000);
        start = table.UntilNextTurnOf(beast, Hits);
        // (At the foe's turn the toll once more, then at the creature's own its caller's strike and its healing.)
        Assert.Equal([(300, beast.Id), (200, beast.Id)], Losses(start, "foe").Select(lost => (lost.Amount, lost.By)));
        Assert.Equal(350, Healed(start, beast.Id));
    }

    // ---------- How many ----------

    /// <summary>As many of its spell's as it says, on the caster's side, whoever called them and whoever still stands (R 26, table L9); at its limit it can't be cast.</summary>
    [Fact]
    public void ThereAreNeverMoreThanTheSpellSays()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var spells = new Dictionary<string, Spell> { [Id] = Summons(), ["other"] = Summons(), ["two"] = Casts(Spell.Nobody, Calls() with { MostActive = 2 }) }.ToDictionary(one => one.Key, one => one.Value with { ActionPoints = 1 });
        var table = Begins(spells, null, hero, friend, foe);
        Refusal? Why(string spell = Id) => table.Battle.WhyNotCast(spell);
        void Turn(Fighter fighter)
        {
            table.UntilNextTurnOf(fighter);
            fighter.Sheet = fighter.Sheet with { Mana = (int)fighter.MaxMana!.Value };
        }

        var first = Called(table);
        Assert.Equal((BattleSide.Party, "hero", Beast, Id), (first.Side, first.SummonedBy, first.CalledAs, first.CalledWith));
        Turn(friend);
        Assert.Equal(Refusal.TooManySummons, Why());
        // Another spell's creature is its own, though it is the same beast.
        Assert.Single(Casting(table, "other").OfType<Summoned>());
        Turn(foe);
        Assert.Null(Why());
        Assert.Equal(BattleSide.Enemies, table.Battle.Find(table.Cast().OfType<Summoned>().Single().Fighter)!.Side);
        Turn(hero);
        Assert.Equal((Refusal.TooManySummons, Refusal.TooManySummons), (Why(), Why("other")));
        // One that falls makes room, and those of a caller who fell count on.
        Hurt(friend, 0);
        Assert.Equal(Refusal.TooManySummons, Why("other"));
        Fells(table, foe, first);
        Assert.Null(Why());

        Assert.Single(Casting(table, "two").OfType<Summoned>());
        Assert.Null(Why("two"));
        Turn(hero);
        Assert.Single(Casting(table, "two").OfType<Summoned>());
        Turn(hero);
        Assert.Equal(Refusal.TooManySummons, Why("two"));
        // Refused before anything is drawn or paid.
        Assert.Throws<InvalidOperationException>(() => table.Battle.Cast("two"));
        Assert.Equal(hero.MaxMana, hero.Sheet.Mana);
    }

    /// <summary>Danse Macabre's four and the three imps: each comes by itself as long as there is room.</summary>
    [Fact]
    public void OfThreeAsManyComeAsThereIsRoomFor()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begins(Casts(Spell.Nobody, Calls() with { Count = 3, MostActive = 4 }), hero, foe);
        Assert.Equal(["summon-1", "summon-2", "summon-3"], table.Cast().OfType<Summoned>().Select(one => one.Fighter));
        Assert.Equal(["summon-4"], table.CastAgain(hero).OfType<Summoned>().Select(one => one.Fighter));
        table.UntilNextTurnOf(hero);
        Assert.Equal(Refusal.TooManySummons, table.Battle.WhyNotCast(Id));
        foreach (var fallen in new[] { "summon-1", "summon-3" })
            Hurt(table.Battle.Find(fallen)!, 0);
        Assert.Equal(["summon-5", "summon-6"], table.CastAgain(hero).OfType<Summoned>().Select(one => one.Fighter));
    }

    /// <summary>In a crowd of a hundred nobody comes any more: the cast is made and paid for all the same (the old rule).</summary>
    [Fact]
    public void NobodyComesIntoACrowdOfAHundred()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begins(Casts(Spell.Nobody, Calls() with { Count = 3, MostActive = 50 }), [hero, foe, .. Enumerable.Range(0, 96).Select(i => Foe(id: $"more-{i}"))]);
        Assert.Equal(["summon-1", "summon-2"], table.Cast().OfType<Summoned>().Select(one => one.Fighter));
        Assert.Equal(100, table.Battle.Fighters.Count);
        var happened = table.CastAgain(hero);
        Assert.Equal((0, 1, 10), (happened.OfType<Summoned>().Count(), happened.OfType<SpellCast>().Count(), hero.MaxMana - hero.Sheet.Mana));
    }

    /// <summary>Nor by a second cast: Recursion casts it again only where somebody can still come, and nothing is told where nobody can.</summary>
    [Theory]
    [InlineData(98, 2, 1)]
    [InlineData(99, 1, 0)]
    [InlineData(100, 0, 0)]
    public void NoSecondCastCallsInACrowdOfAHundred(int stand, int come, int again)
    {
        var (hero, foe) = (Minded(Hero()), Foe());
        var table = Begins(new Dictionary<string, Spell> { [Id] = Known("recursion-basic-support"), ["beast"] = Casts(Spell.Nobody, Calls() with { MostActive = 5 }) }, null, [hero, foe, .. Enumerable.Range(0, stand - 2).Select(i => Foe(id: $"more-{i}"))]);
        Assert.Equal(stand, table.Battle.Fighters.Count);
        table.Cast();
        table.UntilNextTurnOf(hero);
        var happened = Casting(table, "beast");
        Assert.Equal((1, come, again), (happened.OfType<SpellCast>().Count(), happened.OfType<Summoned>().Count(), happened.OfType<SpellRepeated>().Count()));
    }

    /// <summary>A chance to come is drawn for nobody who can't: the hundredth is the last.</summary>
    [Fact]
    public void NoChanceIsDrawnWhereNobodyCanCome()
    {
        var table = Begins(Casts(Spell.Nobody, Calls() with { Count = 4, MostActive = 50, Chance = 40 }), [Hero(), Foe(), .. Enumerable.Range(0, 97).Select(i => Foe(id: $"more-{i}"))]);
        // (The table has no draw more than these.)
        Assert.Single(table.Cast(draws: [Fails, 0]).OfType<Summoned>());
        Assert.Equal(100, table.Battle.Fighters.Count);
    }

    /// <summary>A spell that calls two kinds can have as many of each as it says; a chance to come is each one's own.</summary>
    [Fact]
    public void EachKindASpellCallsHasItsOwnLimitAndChance()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begins(Casts(Spell.Nobody, Calls(), Calls() with { Creature = "other" }, Calls() with { Creature = "third", Count = 3, MostActive = 3, Chance = 40 }), hero, foe);
        Assert.Equal([Beast, "other", "third", "third"], table.Cast(draws: [0.39, 0.41, 0.39]).OfType<Summoned>().Select(one => table.Battle.Find(one.Fighter)!.CalledAs));
        // Where one kind is at its limit, the spell can't be cast.
        table.UntilNextTurnOf(hero);
        Assert.Equal(Refusal.TooManySummons, table.Battle.WhyNotCast(Id));
    }

    /// <summary>Recursion casts it twice only where there is room for a second.</summary>
    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    public void ASecondCastCallsNoneTooMany(int most, int come)
    {
        var (hero, foe) = (Minded(Hero()), Foe());
        var table = Begins(new Dictionary<string, Spell> { [Id] = Known("recursion-basic-support"), ["beast"] = Casts(Spell.Nobody, Calls() with { MostActive = most }) }, null, hero, foe);
        table.Cast();
        table.UntilNextTurnOf(hero);
        var happened = Casting(table, "beast");
        Assert.Equal((come, come - 1), (happened.OfType<Summoned>().Count(), happened.OfType<SpellRepeated>().Count()));
    }

    // ---------- What its hits bring ----------

    /// <summary>The spells of the game whose creatures bring a status with each of their hits: which, how likely, for how many turns, and how much of it (N1, N3).</summary>
    public static TheoryData<string, string, double, int?, double> Bringing => new()
    {
        { "summon-fire-spirit-fire-summon", "burning", 30, 2, 38 }, { "summon-greater-fire-spirit-fire-summon", "burning", 50, 2, 38 }, { "summon-fire-elemental-fire-summon", "burning", 40, 2, 38 },
        { "summon-water-spirit-water-summon", "soaked", 30, 2, 0 }, { "summon-greater-water-spirit-water-summon", "soaked", 40, 2, 0 }, { "summon-water-elemental-water-summon", "soaked", 40, 2, 0 },
        { "summon-greater-earth-spirit-earth-summon", "cracked", 40, 3, 0 }, { "summon-earth-elemental-earth-summon", "cracked", 40, 3, 0 }, { "summon-stone-giant-earth-summon", "cracked", 40, 3, 0 },
        { "summon-wind-elemental-wind-summon", "off-balance", 40, 2, 0 }, { "summon-storm-roc-wind-summon", "off-balance", 40, 2, 0 },
        { "summon-lightning-elemental-lightning-summon", "shocked", 40, null, 0 }, { "summon-storm-elemental-lightning-summon", "shocked", 40, null, 0 },
        { "summon-mana-golem-basic-summon", "exposed", 40, 2, 0 }, { "summon-ice-elemental-ice-summon", "chilled", 40, 2, 0 },
    };

    [Theory]
    [MemberData(nameof(Bringing))]
    public void EachOfItsHitsMayBringTheSpellsStatus(string spell, string status, double chance, int? turns, double amount)
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begins(new Dictionary<string, Spell> { [Id] = Known(spell), ["bolt"] = Casts(Spell.Enemy, Strikes(SpellPart.Target)) }, null, hero, foe);
        var beast = Called(table);
        Assert.Equal((3518, 258), (beast.MaxHp, OwnBlow + 250));
        Knowing(beast, new KnownSpell { Id = "bolt" });
        beast.MaxMana = 1000;
        table.UntilNextTurnOf(beast);
        Assert.Equal(258, Blow(Swing(table, foe, Lands, Plain, chance / 100), foe));
        Assert.Null(On(foe, status));
        Swing(table, foe, Lands, Plain, chance / 100 - 0.001);
        Assert.Equal((status, beast.Id), (Status(foe, status).Id, On(foe, status)!.By));
        Assert.Equal(amount, status == "burning" ? Status(foe, status).Amount : 0);
        if (turns is { } ends)
            Assert.Equal(foe.Turns + ends + (status == "burning" ? 0 : 1), On(foe, status)!.Ends);
        // Its own spells' hits too (table L7). A blow that misses brings none.
        foe.Effects = [];
        table.UntilNextTurnOf(beast);
        beast.Sheet = beast.Sheet with { Mana = 1000 };
        foe.Effects = [];
        Assert.Equal(1250, Damage(Casting(table, "bolt", foe, Hits, chance / 100 - 0.001), foe));
        Assert.NotNull(On(foe, status));
        // Not those of whoever called it.
        foe.Effects = [];
        table.UntilNextTurnOf(hero);
        foe.Effects = [];
        Swing(table, foe, Lands, Plain);
        Assert.Empty(foe.Effects);
    }

    /// <summary>The Storm Roc: 30 % Evasion of its own, and each blow pushes its target's next turn back.</summary>
    [Fact]
    public void TheStormRocFliesAndPushes()
    {
        double Evasion(Spell spell, out Table table, out Fighter bird)
        {
            table = Begins(spell, Hero(), Foe());
            bird = Called(table);
            return table.Battle.ValuesOf(bird).Evasion;
        }
        var plain = Evasion(Summons(), out _, out _);
        Assert.Equal(Math.Ceiling(plain * 1.3), Evasion(Known("summon-storm-roc-wind-summon"), out var battle, out var roc));
        battle.UntilNextTurnOf(roc);
        var happened = Swing(battle, battle.Battle.Find("foe")!, Lands, Plain, Fails);
        Assert.Equal(("foe", -150), happened.OfType<MeterPushed>().Select(one => (one.Fighter, one.Amount)).Single());
    }

    /// <summary>
    /// The Lightning Elemental's arc: half of the blow on another enemy, who may be Shocked by themselves. Of two foes it is always the other one, of one nobody, and an arc sets off none
    /// (step A5).
    /// </summary>
    [Fact]
    public void TheLightningElementalArcs()
    {
        (Table Table, Fighter Foe) Of(params string[] more)
        {
            var (hero, foe) = (Hero(), Foe());
            var table = Begins(Known("summon-lightning-elemental-lightning-summon"), [hero, foe, .. more.Select(id => Foe(id: id))]);
            table.UntilNextTurnOf(Called(table));
            return (table, foe);
        }
        var (alone, only) = Of();
        Assert.Equal(258, Damage(Swing(alone, only, Lands, Plain, Fails), only));

        var (two, first) = Of("other");
        var other = two.Battle.Find("other")!;
        Bear(other, Bearing("soaked"));
        var happened = Swing(two, first, Lands, Plain, Fails, Hits, Comes);
        // An arc is an answer to the blow: it sets off no reaction (GM7-104).
        Assert.Empty(happened.OfType<ElementsReacted>());
        Assert.Equal(new[] { ("foe", 258.0), ("other", 129) }, happened.OfType<HpLost>().Select(lost => (lost.Fighter, lost.Amount)));
        Assert.Equal((false, true), (On(first, "shocked") is not null, On(other, "shocked") is not null));
        Assert.Equal("summon-1", Losses(happened, "other").Single().By);

        // Which of three is drawn, never the one struck.
        foreach (var (draw, whom) in new[] { (0.0, "other"), (0.999, "third") })
        {
            var (three, struck) = Of("other", "third");
            Assert.Equal(["foe", whom], Swing(three, struck, Lands, Plain, Fails, draw, Fails).OfType<HpLost>().Select(lost => lost.Fighter));
        }
    }

    // ---------- What holds while they stand ----------

    /// <summary>The Earth Elemental: everybody of its side has a tenth more Armor, whoever comes later too, and nobody has it any more as it falls.</summary>
    [Fact]
    public void WhatItHoldsForItsSideEndsWithIt()
    {
        var plated = new FighterTraits { BaseArmor = 1000 };
        var (hero, friend, foe) = (Hero(plated), Friend(plated), Foe(plated));
        var table = Begins(new Dictionary<string, Spell> { [Id] = Known("summon-earth-elemental-earth-summon"), ["later"] = Summons() }, Made(traits: plated), hero, friend, foe);
        double[] Armor() => [.. table.Battle.Fighters.Where(fighter => fighter.Alive).Select(fighter => Math.Round(table.Battle.ValuesOf(fighter).Armor, 6))];
        var before = Armor();
        Assert.Equal([before[0], before[0], before[0]], before);
        var (more, less) = (Math.Round(before[0] * 1.1, 6), before[0]);
        var elemental = Called(table);
        Assert.Equal([more, more, less, more], Armor());
        // Nobody bears it: nothing began, and nothing on them can be taken.
        Assert.Empty(hero.Effects);
        table.UntilNextTurnOf(friend);
        Assert.Single(Casting(table, "later").OfType<Summoned>());
        Assert.Equal([more, more, less, more, more], Armor());
        // It holds though its caster falls (told, not asked), and until it does itself.
        Fells(table, foe, hero);
        Assert.Equal([more, less, more, more], Armor());
        Fells(table, foe, elemental);
        Assert.Equal([less, less, less], Armor());
    }

    /// <summary>The Fire Elemental: a tenth more power for the side's Fire spells; the Wind Elemental: a tenth more Speed for all of them, itself too.</summary>
    [Fact]
    public void ItsSidesFireSpellsAndItsSpeedAreHigher()
    {
        var spells = new Dictionary<string, Spell>
        {
            [Id] = Known("summon-fire-elemental-fire-summon"), ["fire"] = Casts(Spell.Enemy, Strikes(SpellPart.Target)) with { Element = "fire" }, ["none"] = Casts(Spell.Enemy, Strikes(SpellPart.Target)),
        };
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Begins(spells, null, hero, friend, foe);
        var elemental = Called(table);
        double Power(Fighter fighter, string spell) => table.Battle.NumbersFor(fighter, spell)!.Power;
        Assert.Equal((1100, 1000, 1100, 1000), (Power(hero, "fire"), Power(hero, "none"), Power(friend, "fire"), Power(foe, "fire")));
        table.UntilNextTurnOf(friend);
        Assert.Equal(1100, Damage(Casting(table, "fire", foe, Hits), foe));
        Fells(table, foe, elemental);
        Assert.Equal(1000, Power(hero, "fire"));

        table = Begins(Known("summon-wind-elemental-wind-summon"), Hero(), Friend(), Foe());
        elemental = Called(table);
        double[] Speeds() => [.. table.Battle.Fighters.Where(fighter => fighter.Alive).Select(fighter => SpeedOf(table, fighter))];
        Assert.Equal([70, 69, 61, 44], Speeds());
        Fells(table, table.Battle.Find("foe")!, elemental);
        Assert.Equal([63, 62, 61], Speeds());
    }

    /// <summary>The Greater Earth Spirit steps in front of a weapon's attack on whoever called it, and on nobody else, nor of a spell.</summary>
    [Fact]
    public void TheGreaterEarthSpiritStepsInForItsCallerAlone()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Begins(new Dictionary<string, Spell> { [Id] = Known("summon-greater-earth-spirit-earth-summon"), ["bolt"] = Casts(Spell.Enemy, Strikes(SpellPart.Target)) }, null, hero, friend, foe);
        var spirit = Called(table);
        table.UntilNextTurnOf(foe);
        var happened = Swing(table, hero, 0.249, Lands, Plain);
        Assert.Equal((spirit.Id, "hero"), happened.OfType<SteppedIn>().Select(one => (one.Fighter, one.Meant)).Single());
        Assert.Equal((0, 1), (Losses(happened, "hero").Count, Losses(happened, spirit.Id).Count));
        Assert.Single(Losses(Swing(table, hero, 0.251, Lands, Plain), "hero"));
        Assert.Single(Losses(Swing(table, friend, Lands, Plain), "friend"));
        table.UntilNextTurnOf(foe);
        Assert.Equal(1000, Damage(Casting(table, "bolt", hero, Hits), hero));
        Fells(table, foe, spirit);
        Assert.Single(Losses(Swing(table, hero, Lands, Plain), "hero"));
    }

    /// <summary>The Water Elemental washes a debuff off an ally as each of its turns starts.</summary>
    [Fact]
    public void TheWaterElementalWashesADebuffOffAnAlly()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Begins(Known("summon-water-elemental-water-summon"), hero, friend, foe);
        var elemental = Called(table);
        foreach (var (fighter, at) in new[] { (friend, 1), (friend, 2), (hero, 3), (foe, 4), (foe, 5), (foe, 6) })
            Bear(fighter, For(99, new BattleEffect.AttributePercent(AttributeKeys.Strength, -at), $"test:{at}"));
        var happened = table.UntilNextTurnOf(elemental, 0);
        Assert.Equal(["friend"], happened.OfType<EffectCured>().Select(one => one.Fighter));
        Assert.Equal((1, 1, 3), (friend.Effects.Count, hero.Effects.Count, foe.Effects.Count));
    }

    /// <summary>
    /// The Storm Elemental: every Lightning spell of its side calls a bolt from it on a random enemy, for a quarter of the power it was called with; its own does too. Not the spell that calls
    /// it, not another element's, not the other side's (step A5).
    /// </summary>
    [Fact]
    public void TheStormElementalAnswersItsSidesLightning()
    {
        var spells = new Dictionary<string, Spell>
        {
            [Id] = Known("summon-storm-elemental-lightning-summon"), ["lightning"] = Casts(Spell.Enemy, Strikes(SpellPart.Target)) with { Element = "lightning", ActionPoints = 1 },
            ["none"] = Casts(Spell.Enemy, Strikes(SpellPart.Target)) with { ActionPoints = 1 },
        };
        var (hero, friend, foe, other) = (Hero(), Friend(), Foe(), Foe(id: "other"));
        var table = Begins(spells, null, hero, friend, foe, other);
        Bear(other, For(99, Bearing("soaked").Effect));
        // (The table has no draws: a bolt would ask for one.)
        var elemental = Called(table);
        Knowing(elemental, new KnownSpell { Id = "lightning" });
        elemental.MaxMana = 1000;
        elemental.Sheet = elemental.Sheet with { Mana = 1000 };
        foreach (var caster in new[] { friend, hero })
        {
            table.UntilNextTurnOf(caster);
            var happened = Casting(table, "lightning", foe, Hits, 0.999);
            var bolt = Losses(happened, "other").Single();
            Assert.Equal((250, elemental.Id, Id, "lightning"), (bolt.Amount, bolt.By, bolt.Cause.Id, bolt.Element));
            Assert.Equal((1000, caster.Id), (Damage(happened, foe), Losses(happened, "foe").Single().By));
            // It answers somebody's spell, so it sets off no reaction (GM7-104).
            Assert.Equal(("soaked", 0), (Borne(other), happened.OfType<ElementsReacted>().Count()));
            Assert.Empty(Losses(Casting(table, "none", foe, Hits), "other"));
        }
        table.UntilNextTurnOf(elemental);
        var own = Casting(table, "lightning", foe, Hits, Fails, 0);
        Assert.Equal([1250, 250], Losses(own, "foe").Select(lost => lost.Amount));
        table.UntilNextTurnOf(foe);
        Assert.Equal(1000, Damage(Casting(table, "lightning", hero, Hits), hero));
        // No more as it has fallen; and none by its caller's fall.
        Fells(table, foe, hero);
        table.UntilNextTurnOf(friend);
        friend.Sheet = friend.Sheet with { Mana = (int)friend.MaxMana!.Value };
        Assert.Equal(250, Damage(Casting(table, "lightning", foe, Hits, 0.999), other));
        Fells(table, foe, elemental);
        table.UntilNextTurnOf(friend);
        friend.Sheet = friend.Sheet with { Mana = (int)friend.MaxMana!.Value };
        Assert.Equal(0, Damage(Casting(table, "lightning", foe, Hits), other));
    }

    // ---------- As one falls ----------

    /// <summary>The Greater Fire Spirit bursts on all enemies for half of the power, the Greater Water Spirit heals all allies for half of it.</summary>
    [Fact]
    public void AsOneFallsItBurstsOrHeals()
    {
        var (hero, friend, foe, other) = (Hero(), Friend(), Foe(), Foe(id: "other"));
        var table = Begins(Known("summon-greater-fire-spirit-fire-summon"), hero, friend, foe, other);
        var spirit = Called(table);
        // It goes on though its caller has fallen, strikes everybody and is nobody's to miss.
        Fells(table, foe, hero);
        var happened = Fells(table, foe, spirit);
        Assert.Equal(("500", "500", 0), (string.Join(" ", BySpells(happened, foe)), string.Join(" ", BySpells(happened, other)), Losses(happened, "friend").Count));
        Assert.Equal((spirit.Id, Id, "fire"), Losses(happened, "foe").Select(lost => (lost.By, lost.Cause.Id, lost.Element)).Single());
        // Once: it can't fall again.
        Assert.Empty(Losses(Fells(table, foe, friend), "foe"));

        (hero, friend, foe) = (Hero(), Friend(), Foe());
        table = Begins(Known("summon-greater-water-spirit-water-summon"), hero, friend, foe);
        spirit = Called(table);
        foreach (var fighter in new[] { hero, friend, foe })
            Hurt(fighter, 1000);
        happened = Fells(table, foe, spirit);
        Assert.Equal((500, 500, 0, 0), (Healed(happened, "hero"), Healed(happened, "friend"), Healed(happened, "foe"), Healed(happened, spirit.Id)));
    }

    /// <summary>The burst sets off reactions as a strike of the spell does, and nothing that waits for a hit answers it: whoever burst has fallen (GM7-104).</summary>
    [Fact]
    public void ABurstReacts()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begins(Known("summon-greater-fire-spirit-fire-summon"), hero, foe);
        var spirit = Called(table);
        Bear(foe, Bearing("chilled"), For(99, new BattleEffect.Trigger(Waits(At.Struck, Strikes(SpellPart.Other, 20)), new("none", 1000, 0, 0))));
        var happened = Fells(table, foe, spirit);
        Assert.Equal(("Melt", 700, 0), (happened.OfType<ElementsReacted>().Single().Reaction.Name, Damage(happened, foe), Losses(happened, "hero").Count));
        Assert.DoesNotContain("chilled", Borne(foe), StringComparison.Ordinal);
    }

    /// <summary>What a burst's reaction does beside follows, though whoever burst has fallen: Electrocute's share strikes the other who is Soaked and Shocks them, as a toll too, which a Stormcatcher Coil gets nothing of.</summary>
    [Fact]
    public void WhatABurstSetsOffFollows()
    {
        var spell = Summons(Waits(At.Falls, Strikes(SpellPart.AllEnemies, 50))) with { Element = "lightning" };
        var bare = new FighterTraits { BaseArmor = -CombatRules.NaturalArmor(40) };
        var (hero, foe, other, third) = (Hero(), Foe(), Minded(ElementScenes.Foe(bare, worn: new() { Artifact1 = "artifact-stormcatcher-coil-artifact" }, id: "other")), Foe(id: "third"));
        var table = Begins(spell, hero, foe, other, third);
        var beast = Called(table);
        HasMana(other, 0);
        foreach (var fighter in new[] { foe, other })
            Bear(fighter, Bearing("soaked"));
        var happened = Fells(table, foe, beast);
        Assert.Equal(("500 250", "250 500", "500"), (string.Join(" ", BySpell(foe)), string.Join(" ", BySpell(other)), string.Join(" ", BySpell(third))));
        Assert.Equal((true, true, false), (On(foe, "shocked") is not null, On(other, "shocked") is not null, On(third, "shocked") is not null));
        Assert.Empty(happened.OfType<ManaRestored>());

        IEnumerable<double> BySpell(Fighter fighter) => Losses(happened, fighter.Id).Select(lost => lost.Amount);
    }

    /// <summary>The Mana Golem gives whoever called it Mana, a tenth of its maximum HP; nobody, where that one has fallen.</summary>
    [Fact]
    public void TheManaGolemGivesItsCallerMana()
    {
        foreach (var stands in new[] { true, false })
        {
            var (hero, friend, foe) = (Minded(Hero()), Minded(Friend()), Foe());
            var table = Begins(Known("summon-mana-golem-basic-summon"), hero, friend, foe);
            var golem = Called(table);
            HasMana(hero, 100);
            HasMana(friend, 100);
            if (!stands)
                Fells(table, foe, hero);
            var happened = Fells(table, foe, golem);
            Assert.Equal(stands ? [("hero", 351.0)] : [], happened.OfType<ManaRestored>().Select(one => (one.Fighter, one.Amount)));
        }
    }

    /// <summary>What makes all the damage of the one who bursts larger makes the burst larger: the ranks of Might, the staff, a class of its own. What each of its hits has more doesn't: the burst has its own share of the power.</summary>
    [Fact]
    public void WhatRaisesAllItsDamageRaisesItsBurst()
    {
        double Burst(ClassKit? kit = null, int might = 0, string? held = null)
        {
            var (hero, foe) = (Hero(worn: new() { PrimaryHand = held }), Foe());
            var spirits = new Dictionary<string, Spell> { [Id] = Known("summon-greater-fire-spirit-fire-summon") };
            var table = Begun(RulesWith(spirits, creature: id => Made(id), classes: sheet => sheet.Attributes.Vitality == 50 && kit is not null ? kit : ClassKit.None), hero, foe);
            Knowing(hero, Ranked((Spell.AugmentMight, might)));
            return Damage(Fells(table, foe, Called(table)), foe) / table.Battle.NumbersFor(hero, Id)!.Power;
        }
        Assert.Equal((0.5, 0.75, 0.65), (Burst(), Burst(might: 5), Math.Round(Burst(held: Guild), 3)));
        Assert.Equal((0.75, 0.75), (Burst(ClassScenes.Kit(new OutgoingAttackDamagePercent { Amount = 50 })), Burst(ClassScenes.Kit(new OutgoingAttackDamagePercent { Amount = 50, AttackKinds = ["spell"] }))));
    }

    /// <summary>The burst may fell the last of them, and wins the battle.</summary>
    [Fact]
    public void ABurstMayWinTheBattle()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begins(Known("summon-greater-fire-spirit-fire-summon"), hero, foe);
        var spirit = Called(table);
        Hurt(foe, 500);
        var happened = Fells(table, foe, spirit, NoArtifact);
        Assert.Equal((BattleOutcome.Victory, spirit.Id), (table.Battle.Outcome, happened.OfType<Fell>().Single(one => one.Fighter == "foe").By));
    }

    /// <summary>One whose turns are over goes home: it hasn't fallen, so it does nothing of what it does as it falls; what it held is over all the same.</summary>
    [Fact]
    public void OneThatGoesHomeHasNotFallen()
    {
        var (hero, foe) = (Hero(), Foe());
        var spell = Summons(Waits(At.Falls, Strikes(SpellPart.AllEnemies, 50)), Holds(SpellPart.AllAllies, new StatPercent { Target = "speed", Amount = 100 }));
        var table = Begins(new Dictionary<string, Spell> { [Id] = spell }, Made(traits: new() { AttackElement = "none", MaxHpPercent = MoreHp, StaysTurns = 1 }), hero, foe);
        var beast = Called(table);
        var speed = SpeedOf(table, hero);
        table.UntilNextTurnOf(beast);
        var happened = new List<BattleEvent>();
        for (var turn = 0; turn < 20 && beast.Alive; turn++)
            happened.AddRange(table.Do(battle => battle.EndTurn()));
        Assert.Equal((beast.Id, 0, 0), (happened.OfType<WentHome>().Single().Fighter, happened.OfType<Fell>().Count(), happened.OfType<HpLost>().Count()));
        Assert.Equal((true, null, speed / 2), (foe.Alive, table.Battle.Outcome, SpeedOf(table, hero)));
    }

    /// <summary>It answers for others as well, with its spell's power: whoever strikes its caller with a melee weapon, and nobody else, nor one who strikes somebody else. What it gives "self" is its caller's.</summary>
    [Fact]
    public void ItAnswersForWhomItWatches()
    {
        var spells = new Dictionary<string, Spell>
        {
            [Id] = Summons(Waits(At.Struck, Strikes(SpellPart.Other, 10), Heals(SpellPart.Self, 5)) with { To = SpellPart.Self, AttackKinds = ["melee"] }), ["bolt"] = Casts(Spell.Enemy, Strikes(SpellPart.Target)),
        };
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Begins(spells, null, hero, friend, foe);
        var beast = Called(table);
        Hurt(hero, 1000);
        table.UntilNextTurnOf(foe);
        var happened = Swing(table, hero, Lands, Plain);
        var answered = Losses(happened, "foe").Single();
        Assert.Equal((100, beast.Id, 50), (answered.Amount, answered.By, Healed(happened, "hero")));
        Assert.Empty(Losses(Swing(table, friend, Lands, Plain), "foe"));
        table.UntilNextTurnOf(foe);
        Assert.Empty(Losses(Casting(table, "bolt", hero, Hits), "foe"));
        // Nor one who has fallen by then.
        Hurt(foe, 100);
        Bear(hero, For(99, new BattleEffect.Trigger(Waits(At.Struck, Strikes(SpellPart.Other, 20)), new("none", 1000, 0, 0))));
        table.UntilNextTurnOf(foe);
        happened = Swing(table, hero, Lands, Plain, NoArtifact);
        Assert.Equal(("hero", 0), (Assert.Single(Losses(happened, "foe")).By, Healed(happened, "hero")));
    }

    /// <summary>What it does for one of them may be what it waits for itself: each of its answers is one by itself, and none sets off itself.</summary>
    [Fact]
    public void OneOfItsAnswersMayBringAnother()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begins(Summons(Waits(At.Hits, Heals(SpellPart.Self, 5)) with { To = SpellPart.Self }, Waits(At.Heals, Strikes(SpellPart.AllEnemies, 10), Heals(SpellPart.Self, 7)) with { To = SpellPart.AllAllies }), hero, foe);
        Called(table);
        Hurt(hero, 1000);
        table.UntilNextTurnOf(hero);
        var happened = Swing(table, foe, Lands, Plain);
        Assert.Equal([100], BySpells(happened, foe));
        Assert.Equal([50, 70], happened.OfType<HpRestored>().Select(one => one.Amount));
    }

    /// <summary>"Other allies" are all but whoever called it, itself among them.</summary>
    [Fact]
    public void OtherAlliesAreAllButItsCaller()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Begins(Summons(Holds(SpellPart.OtherAllies, new StatPercent { Target = "speed", Amount = 100 })), hero, friend, foe);
        var before = new[] { hero, friend, foe }.Select(one => SpeedOf(table, one)).ToList();
        var beast = Called(table);
        Assert.Equal([before[0], before[1] * 2, before[2], 80], new[] { hero, friend, foe, beast }.Select(one => SpeedOf(table, one)));
    }

    /// <summary>What holds for some turns or so many times is over by then, though the creature stands on (no spell of the game says so).</summary>
    [Fact]
    public void WhatHoldsForATimeIsOverThen()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begins(Summons(Waits(At.Hits, Heals(SpellPart.Self, 1)) with { Uses = 1 }, Holds(SpellPart.AllAllies, new StatPercent { Target = "speed", Amount = 100 }) with { Turns = 2 }), hero, foe);
        var beast = Called(table);
        Assert.Equal((126, 80), (SpeedOf(table, hero), SpeedOf(table, beast)));
        Hurt(hero, 1000);
        table.UntilNextTurnOf(beast);
        Assert.Equal((10, 0), (Healed(Swing(table, foe, Lands, Plain), "hero"), Healed(Swing(table, foe, Lands, Plain), "hero")));
        table.UntilNextTurnOf(beast);
        Assert.Equal(126, SpeedOf(table, hero));
        table.UntilNextTurnOf(beast);
        Assert.Equal((63, 40), (SpeedOf(table, hero), SpeedOf(table, beast)));
    }

    /// <summary>What it holds for others is no part of the maximum HP that are fixed as somebody comes, as no weather is (GM5-P9).</summary>
    [Fact]
    public void WhatItHoldsIsNotInWhatIsFixed()
    {
        var spells = new Dictionary<string, Spell> { [Id] = Summons(Holds(SpellPart.AllAllies, new StatPercent { Target = "vitality", Amount = 100 })) with { ActionPoints = 1 }, ["other"] = Summons() };
        var table = Begins(spells, null, Hero(), Foe());
        Called(table);
        var later = table.Battle.Find(Casting(table, "other").OfType<Summoned>().Single().Fighter)!;
        Assert.Equal((3518, 100), (later.MaxHp, table.Battle.ValuesOf(later).Attributes.Vitality));
    }

    /// <summary>What a class of its own strikes and heals is larger as well: every hit and every healing (table L7).</summary>
    [Fact]
    public void WhatItsClassDoesIsLargerToo()
    {
        var skill = ClassScenes.Does(ClassScenes.Target(new SkillDamage { Power = new() { Base = 50 } }), ClassScenes.Self(new SkillHeal { Power = new() { Base = 30 } }));
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(RulesWith(new Dictionary<string, Spell> { [Id] = Summons() }, creature: id => Made(id), classes: sheet => sheet.Attributes.Vitality == 50 ? ClassScenes.Skills(skill) : ClassKit.None), hero, foe);
        var beast = Called(table);
        table.UntilNextTurnOf(beast);
        Hurt(beast, 1000);
        var happened = table.Do(battle => battle.UseSkill(skill.Id, foe));
        Assert.Equal((300, 280), (Damage(happened, foe), Healed(happened, beast.Id)));
    }

    // ---------- What the creatures of the other elements do ----------

    // (Their spells come later: these are made here as the drafts say them.)

    /// <summary>The Golden Dragon: its side's healing is 15 % more, whoever gives it; the Black Dragon: what the other side's spells do is a tenth less, and nothing else of it.</summary>
    [Fact]
    public void ItsSideHealsMoreAndTheOthersSpellsDoLess()
    {
        var spells = new Dictionary<string, Spell>
        {
            [Id] = Summons(Holds(SpellPart.AllAllies, new HealingGivenPercent { Amount = 15 }), Holds(SpellPart.AllEnemies, new OutgoingAttackDamagePercent { Amount = -10, AttackKinds = ["spell"] })),
            ["mend"] = Casts(Spell.Ally, Heals(SpellPart.Ally)) with { ActionPoints = 1 }, ["bolt"] = Casts(Spell.Enemy, Strikes(SpellPart.Target)) with { ActionPoints = 1 },
        };
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Begins(spells, null, hero, friend, foe);
        var dragon = Called(table);
        double Mended(Fighter by, Fighter whom)
        {
            table.UntilNextTurnOf(by);
            Hurt(whom, 1000);
            return Healed(Casting(table, "mend", whom), whom.Id);
        }
        double Struck(Fighter by, Fighter whom)
        {
            table.UntilNextTurnOf(by);
            return Damage(Casting(table, "bolt", whom, Hits), whom);
        }
        // (An enemy is healed for a fifth.)
        Assert.Equal((1150, 1150, 200), (Mended(friend, hero), Mended(hero, dragon), Mended(foe, foe)));
        Assert.Equal((900, 1000), (Struck(foe, hero), Struck(hero, foe)));
        table.UntilNextTurnOf(foe);
        var blow = Blow(Swing(table, friend, Lands, Plain), friend);
        Fells(table, hero, dragon);
        Assert.Equal((1000, 1000, blow), (Mended(friend, hero), Struck(foe, hero), Blow(Swing(table, friend, Lands, Plain), friend)));
    }

    /// <summary>The Ice Elemental: Chilled turns to Frozen on the other side at two stacks, on its own as ever.</summary>
    [Fact]
    public void WhoeverItsSideChillsFreezesSooner()
    {
        var spells = new Dictionary<string, Spell> { [Id] = Summons(Holds(SpellPart.AllEnemies, new StatusFullAt { Status = "chilled", Stacks = 2 }), Holds(SpellPart.AllEnemies, new StatusFullAt { Status = "soaked", Stacks = 1 })), ["chill"] = Casts(Spell.Enemy, Puts(SpellPart.Target, "chilled", 9)) with { ActionPoints = 1 } };
        var (hero, foe) = (Hero(), Foe());
        var table = Begins(spells, null, hero, foe);
        Called(table);
        foreach (var (by, whom, freezes) in new[] { (foe, hero, false), (hero, foe, true) })
        {
            table.UntilNextTurnOf(by);
            Casting(table, "chill", whom, Hits, Comes);
            Assert.Equal((1, false), (Status(whom, "chilled").Stacks, On(whom, "frozen") is not null));
            Casting(table, "chill", whom, Hits, Comes);
            Assert.Equal((!freezes, freezes), (On(whom, "chilled") is not null, On(whom, "frozen") is not null));
        }
    }

    /// <summary>
    /// Whoever of the others has two stacks already freezes as it comes, by its caller (GM7-110), and loses their next turn; not with one stack, and not on its own side. Who can't be stunned
    /// keeps the Chill and says so, but one with three has said so before.
    /// </summary>
    [Fact]
    public void WhoeverHasTwoStacksFreezesAsItComes()
    {
        var (hero, friend, foe, other, steady, full, fallen) = (Hero(), Friend(), Foe(), Foe(id: "other"), Foe(id: "steady"), Foe(id: "full"), Foe(id: "fallen"));
        var table = Begins(Summons(Holds(SpellPart.AllEnemies, new StatusFullAt { Status = "chilled", Stacks = 2 })), hero, friend, foe, other, steady, full, fallen);
        Fells(table, hero, fallen, NoArtifact);
        foreach (var (fighter, stacks) in new[] { (friend, 2), (foe, 2), (other, 1), (steady, 2), (full, 3), (fallen, 2) })
            Bear(fighter, Stacked("chilled", stacks));
        foreach (var fighter in new[] { steady, full })
            Bear(fighter, For(99, new BattleEffect.Steadfast()));
        var happened = table.Cast();
        Assert.Equal((null, "hero"), (On(foe, "chilled"), On(foe, "frozen")!.By));
        Assert.Equal("2 1 2 3 2", string.Join(" ", new[] { friend, other, steady, full, fallen }.Select(fighter => Status(fighter, "chilled").Stacks)));
        Assert.Equal(["steady"], happened.OfType<EffectRefused>().Select(refused => refused.Fighter));
        Assert.Contains(new TurnLost("foe"), table.UntilNextTurnOf(hero));
    }

    static TimedEffect Stacked(string status, int stacks) => Bearing(status) with { Effect = new BattleEffect.Status(status, Rules.Elements.Statuses[status], stacks, 1, 0, []) };

    /// <summary>
    /// The Holy ones by their own records. The Radiant Sentinel: "its heals also Bless their target for 2 turns, for 20% of the heal each turn". The Golden Dragon: "while it stands, every heal its side gives is 15% stronger".
    /// </summary>
    [Fact]
    public void TheSentinelsHealsBlessAndTheDragonsSideHealsMore()
    {
        var mend = Casts(Spell.Ally, Heals(SpellPart.Ally)) with { ActionPoints = 1 };
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Begins(new Dictionary<string, Spell> { [Id] = Known("summon-radiant-sentinel-holy-summon"), ["mend"] = mend }, null, hero, friend, foe);
        var sentinel = Called(table);
        Knowing(sentinel, new KnownSpell { Id = "mend" });
        HasMana(sentinel, 10);
        Hurt(friend, 1000);
        Casting(table, "mend", friend);
        Assert.Equal("", Borne(friend));
        table.UntilNextTurnOf(sentinel);
        var healed = Healed(Casting(table, "mend", friend), "friend");
        Assert.Equal((healed * 0.2, 2), (Status(friend, "blessed").Amount, Status(friend, "blessed").Turns));

        (hero, friend, foe) = (Hero(), Friend(), Foe());
        table = Begins(new Dictionary<string, Spell> { [Id] = Known("summon-golden-dragon-holy-summon"), ["mend"] = mend }, null, hero, friend, foe);
        var dragon = Called(table);
        foreach (var (by, amount) in new[] { (friend, 1150), (foe, 200), (hero, 1150) })
        {
            table.UntilNextTurnOf(by);
            Hurt(by, 1000);
            Assert.Equal((by.Id, amount), (by.Id, Healed(Casting(table, "mend", by), by.Id)));
        }
        Fells(table, foe, dragon);
        Assert.Equal(1000, Healed(Casting(table, "mend", hero), "hero"));
    }

    /// <summary>The Undead Hulk takes a fifth less of weapons; the Adult Bear does 30 % more, its growth with it, once it has less than half of its HP.</summary>
    [Fact]
    public void WhatItIsItselfCountsForItAlone()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begins(Summons(Holds(SpellPart.Summoned, new IncomingWeaponDamagePercent { Amount = -20 }), Holds(SpellPart.Summoned, new LowHpFury { Amount = 30, ThresholdPercent = 50 })), hero, foe);
        var beast = Called(table);
        table.UntilNextTurnOf(foe);
        foe.Effects = [For(99, new BattleEffect.EachHitFlat(1000 - OwnBlow))];
        var (beasts, heros) = (Blow(Swing(table, beast, Lands, Plain), beast), Blow(Swing(table, hero, Lands, Plain), hero));
        Assert.Equal(Math.Floor(heros * 0.8), beasts);
        table.UntilNextTurnOf(beast);
        beast.Sheet = beast.Sheet with { Hp = 1759 };
        Assert.Equal(258, Blow(Swing(table, foe, Lands, Plain), foe));
        Hurt(beast, 1758);
        Assert.Equal(335, Blow(Swing(table, foe, Lands, Plain), foe));
    }

    /// <summary>
    /// The Ice Elemental by its own record: "while it stands, enemies freeze at two stacks of Chill instead of three", whoever of its side chills them.
    /// </summary>
    [Fact]
    public void TheIceElementalsEnemiesFreezeAtTwo()
    {
        var spells = new Dictionary<string, Spell> { [Id] = Known("summon-ice-elemental-ice-summon"), ["chill"] = Casts(Spell.Enemy, Puts(SpellPart.Target, "chilled", 9)) with { ActionPoints = 1 } };
        var (hero, friend, foe, other) = (Hero(), Friend(), Foe(), Foe(id: "other"));
        var table = Begins(spells, null, hero, friend, foe, other);
        var elemental = Called(table);
        // Its own hit is the first stack, a friend's spell the second.
        table.UntilNextTurnOf(elemental);
        Swing(table, foe, Lands, Plain, 0.399);
        Assert.Equal("chilled", Borne(foe));
        table.UntilNextTurnOf(friend);
        Assert.Equal(Refusal.TooManySummons, table.Battle.WhyNotCast(Id));
        Casting(table, "chill", foe, Hits, Comes);
        Assert.Equal("frozen", Borne(foe));
        // Once it has fallen it takes three again.
        Fells(table, foe, elemental);
        foreach (var borne in new[] { "chilled", "chilled x2", "frozen" })
        {
            Casting(table, "chill", other, Hits, Comes);
            Assert.Equal(borne, Borne(other));
        }
    }

    /// <summary>The High Griffon: the first attack of each of its turns strikes a second enemy as hard; the Hemoghost: whoever called it heals a quarter of what it strikes.</summary>
    [Fact]
    public void ItsFirstBlowStrikesTwoAndItsCallerHeals()
    {
        var (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        var table = Begins(Summons(Waits(At.Hits, new SpellPart.Damage { To = SpellPart.AnotherEnemy, DamagePercent = 100 }) with { UsesEachTurn = 1 }, Waits(At.Hits, new SpellPart.Heal { To = SpellPart.Self, DamagePercent = 25 })), hero, foe, other);
        var beast = Called(table);
        for (var turn = 0; turn < 2; turn++)
        {
            table.UntilNextTurnOf(beast);
            Hurt(hero, 1000);
            var first = Swing(table, foe, Lands, Plain, Hits);
            Assert.Equal((258, 258, 64), (Damage(first, foe), Damage(first, other), Healed(first, "hero")));
            var second = Swing(table, foe, Lands, Plain);
            Assert.Equal((258, 0, 64, 0), (Damage(second, foe), Damage(second, other), Healed(second, "hero"), Healed(second, beast.Id)));
        }
    }

    /// <summary>The Radiant Sentinel: whoever it heals is Blessed for a fifth of that; the Elder Treant heals whoever of its side is wounded worst for 15 % of the power as each of its turns starts.</summary>
    [Fact]
    public void ItsHealingBlessesAndItsTurnsHeal()
    {
        var spells = new Dictionary<string, Spell>
        {
            [Id] = Summons(Waits(At.Heals, Puts(SpellPart.Other, "blessed", 2) with { SharePercent = 20 })), ["treant"] = Summons(Waits(At.TurnStart, Heals(SpellPart.MostWoundedAlly, 15))), ["mend"] = Casts(Spell.Ally, Heals(SpellPart.Ally, 10)),
        };
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Begins(spells, null, hero, friend, foe);
        var sentinel = Called(table);
        Knowing(sentinel, new KnownSpell { Id = "mend" });
        HasMana(sentinel, 10);
        table.UntilNextTurnOf(sentinel);
        Hurt(friend, 1000);
        Assert.Equal(350, Healed(Casting(table, "mend", friend, Comes), "friend"));
        Assert.Equal((70, sentinel.Id), (Status(friend, "blessed").Amount, On(friend, "blessed")!.By));

        table.UntilNextTurnOf(hero);
        HasMana(hero, 10);
        var treant = table.Battle.Find(Casting(table, "treant").OfType<Summoned>().Single().Fighter)!;
        friend.Effects = [];
        foreach (var (fighter, hp) in new[] { (hero, 2000), (friend, 1000), (foe, 1) })
            Hurt(fighter, hp);
        var happened = table.UntilNextTurnOf(treant);
        Assert.Equal((0, 150, 0), (Healed(happened, "hero"), Healed(happened, "friend"), Healed(happened, "foe")));
    }

    // ---------- What else a creature has ----------

    const string Guild = "weapon-masterwork-staff-of-the-guild-40-imhem3-hfsta-elgry";

    /// <summary>The Staff of the Guild on top: 40 % more HP and Mana and 30 % more damage of all, what the cast gave it too; its price is ten in a hundred less.</summary>
    [Fact]
    public void TheStaffOfTheGuildCountsOnTop()
    {
        var (hero, foe) = (Hero(worn: new() { PrimaryHand = Guild }), Foe());
        var table = Begins(Summons() with { Kind = Spell.Summon, Mana = 100, Power = new() { Base = 1000 } }, hero, foe);
        // (The staff has power of its own.)
        var power = table.Battle.NumbersFor(hero, Id)!.Power;
        var mana = new Battle(Rules, [new("one", "One", BattleSide.Party, Made().Sheet), foe], () => 0) is var alone && alone.Start().Count >= 0 ? alone.Find("one")!.MaxMana!.Value : 0;
        var beast = Called(table);
        Assert.Equal((Math.Floor((OwnHp + 2 * power) * 1.4), Math.Floor(mana * 1.4)), (beast.MaxHp!.Value, beast.MaxMana!.Value));
        table.UntilNextTurnOf(beast);
        Assert.Equal(Math.Floor((OwnBlow + power / 4) * 1.3), Blow(Swing(table, foe, Lands, Plain), foe));
        // It has the staff's gift as long as it stands, whatever its caller holds later.
        hero.Sheet = hero.Sheet with { Gear = hero.Sheet.GearOrEmpty with { Equipment = new() } };
        Assert.Equal(Math.Floor((OwnBlow + power / 4) * 1.3), Blow(Swing(table, foe, Lands, Plain), foe));
    }

    /// <summary>It carries gear of its level, forged as it comes; so does one that something else calls.</summary>
    [Fact]
    public void ItComesArmedWithGearOfItsLevel()
    {
        var armed = Made(also: sheet => sheet with { Level = 50, Gear = new() { Equipment = new() { PrimaryHand = "forge-weapon-1-longsword" }, Items = ["forge-weapon-1-longsword"] } });
        var draws = 0;
        var rules = RulesWith(new Dictionary<string, Spell> { [Id] = Summons() }, creature: _ => armed);
        var (hero, foe) = (Hero(), Foe());
        var battle = new Battle(rules, [Knowing(hero, new KnownSpell { Id = Id }), foe], () => { draws++; return 0.5; });
        battle.Start();
        var came = battle.Cast(Id).OfType<Summoned>().Single().Fighter;
        var held = battle.Find(came)!.Sheet.GearOrEmpty.Equipment.PrimaryHand!;
        Assert.Equal((Rules.Items.Armed(armed.Sheet, () => 0.5).GearOrEmpty.Equipment.PrimaryHand, true, true), (held, draws > 5, held != "forge-weapon-1-longsword"));
        Assert.InRange(ItemRules.ItemLevel(Rules.Items.Get(held)), 49, 53);
    }

    /// <summary>Nothing takes its growth from it: not a dispel, not a cure, and no turn that passes.</summary>
    [Fact]
    public void NothingTakesItsGrowth()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begins(new Dictionary<string, Spell>
        {
            [Id] = Known("summon-stone-giant-earth-summon"), ["dispel"] = Casts(Spell.Enemy, new SpellPart.Dispel { To = SpellPart.Target, Amount = 9 }), ["cure"] = Casts(Spell.Ally, new SpellPart.Cure { To = SpellPart.Ally, Amount = 9 }),
        }, null, hero, foe);
        Knowing(hero, new KnownSpell { Id = Id, Ranks = new Dictionary<string, int> { [Spell.AugmentMight] = 5, [Spell.AugmentSpeed] = 5, [Spell.AugmentVitality] = 5 } }, new KnownSpell { Id = "cure" });
        var beast = Called(table);
        var gifts = beast.Effects.ToList();
        Assert.Equal(4, gifts.Count);
        table.UntilNextTurnOf(foe);
        Assert.Single(Casting(table, "dispel", beast, Hits).OfType<NothingToDispel>());
        table.UntilNextTurnOf(hero);
        Casting(table, "cure", beast);
        for (var turn = 0; turn < 5; turn++)
            table.UntilNextTurnOf(beast);
        Assert.Equal(gifts, beast.Effects);
        Assert.All(gifts, gift => Assert.False(gift.Effect.Harmful));
        Assert.Equal((5277, 387), (beast.MaxHp, Blow(Swing(table, foe, Lands, Plain, Fails), foe)));
    }

    /// <summary>Nor does a dispel take what its spell says of it, or what the staff gives it.</summary>
    [Fact]
    public void NothingTakesWhatItHoldsNorTheStaffsGift()
    {
        var (hero, foe) = (Hero(worn: new() { PrimaryHand = Guild }), Foe());
        var table = Begins(new Dictionary<string, Spell>
        {
            [Id] = Summons(Holds(SpellPart.Summoned, new StatPercent { Target = "speed", Amount = 100 })), ["dispel"] = Casts(Spell.Enemy, new SpellPart.Dispel { To = SpellPart.Target, Amount = 9 }),
        }, null, hero, foe);
        var beast = Called(table);
        var gifts = beast.Effects.ToList();
        Assert.Equal([typeof(BattleEffect.DamagePercent), typeof(BattleEffect.EachHitFlat), typeof(BattleEffect.AttributePercent)], gifts.Select(gift => gift.Effect.GetType()));
        table.UntilNextTurnOf(foe);
        Assert.Single(Casting(table, "dispel", beast, Hits).OfType<NothingToDispel>());
        Assert.Equal(gifts, beast.Effects);
    }

    /// <summary>What an attack of its would do is foretold with its growth, which is part of the blow and so of what a critical one strikes more.</summary>
    [Fact]
    public void WhatItWillDoIsForetold()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begins(Known("summon-lightning-elemental-lightning-summon"), hero, foe);
        var beast = Called(table);
        table.UntilNextTurnOf(beast);
        var outlook = Assert.Single(table.Battle.OutlookOf(beast, foe));
        Assert.Equal((258, Math.Floor(258 * 1.25)), (outlook.Damage, outlook.CriticalDamage));
        Assert.Equal(outlook.CriticalDamage, Blow(Swing(table, foe, Lands, 0, Fails), foe));
    }

    // ---------- Kept ----------

    /// <summary>A battle that is written and opened with those who were called in it goes on alike: their HP, their growth, what they hold and what they do as they fall.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ABattleSavedWithThemGoesOnAlike(bool binary)
    {
        string[] calling = ["summon-earth-elemental-earth-summon", "summon-storm-elemental-lightning-summon", "summon-greater-fire-spirit-fire-summon", "summon-water-elemental-water-summon", "summon-lightning-elemental-lightning-summon"];
        var spells = calling.ToDictionary(id => id, id => Known(id) with { Mana = 1, ActionPoints = 1 });
        spells["storm"] = Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies)) with { Element = "lightning", ActionPoints = 1, Mana = 1 };
        var rules = RulesWith(spells, creature: id => Made(id));
        var (hero, friend, foe, other) = (Hero(), Friend(), Foe(), Foe(id: "other"));
        var (seed, drawn) = (new System.Random(14), new List<double>());
        var battle = new Battle(rules, [.. new[] { hero, friend, foe, other }.Select(fighter => Knowing(fighter, [.. spells.Keys.Select(id => new KnownSpell { Id = id })]))], () =>
        {
            drawn.Add(seed.NextDouble());
            return drawn[^1];
        });
        battle.Start();
        var (fell, came, bolts) = (0, 0, 0);
        for (var step = 0; step < 160 && battle.Outcome is null; step++)
        {
            var state = battle.ToState(["hero"]);
            state = binary ? RecordSerializer.FromBinary<BattleState>(RecordSerializer.ToBinary(state)) : RecordSerializer.FromJson<BattleState>(RecordSerializer.ToJson(state));
            var again = new Queue<double>();
            var opened = Battle.Open(rules, state, new Dictionary<string, ActorSheet> { ["hero"] = battle.Find("hero")!.Sheet }, () => again.Dequeue())!;
            Assert.Null(BattleWhole.Difference(BattleWhole.Of(battle), BattleWhole.Of(opened)));
            var (spell, target) = (spells.Keys.FirstOrDefault(id => battle.WhyNotCast(id) is null), battle.OpponentsOf(battle.Current!).First().Id);
            IReadOnlyList<BattleEvent> Act(Battle on) => spell is not null && step % 3 > 0 ? on.Cast(spell) : on.WhyNotAttack(on.Find(target)!) is null ? on.Attack(on.Find(target)!) : on.EndTurn();
            drawn.Clear();
            var happened = Act(battle);
            foreach (var draw in drawn)
                again.Enqueue(draw);
            Assert.Null(BattleWhole.Difference(happened, Act(opened)));
            Assert.Null(BattleWhole.Difference(BattleWhole.Of(battle), BattleWhole.Of(opened)));
            Assert.Empty(again);
            came += happened.OfType<Summoned>().Count();
            fell += happened.OfType<Fell>().Count(one => one.Fighter.StartsWith("summon-", StringComparison.Ordinal));
            bolts += happened.OfType<HpLost>().Count(lost => lost.Cause.Id == calling[1]);
            foreach (var fighter in battle.Fighters.Where(fighter => fighter.CalledWith is null && fighter.Alive))
                fighter.Sheet = fighter.Sheet with { Hp = (int)fighter.MaxHp!.Value, Mana = (int)fighter.MaxMana!.Value };
        }
        Assert.True((came, fell, bolts) is ( > 10, > 2, > 5), $"{(came, fell, bolts)}");
    }

    // ---------- What only creatures had, on anybody ----------

    /// <summary>What a spell lays on somebody of the four kinds this step brought: more healing given, more damage while wounded, Chilled that freezes sooner, and stepping in.</summary>
    [Fact]
    public void TheFourEffectsLastOnAnybody()
    {
        var spells = new Dictionary<string, Spell>
        {
            ["gives"] = Casts(Spell.Nobody, Lasts(SpellPart.Self, new HealingGivenPercent { Amount = 20 })), ["mend"] = Casts(Spell.Ally, Heals(SpellPart.Ally)) with { ActionPoints = 1 },
            ["fury"] = Casts(Spell.Nobody, Lasts(SpellPart.Self, new LowHpFury { Amount = 30, ThresholdPercent = 50, Evasion = 20 })), ["bolt"] = Casts(Spell.Enemy, Strikes(SpellPart.Target)) with { ActionPoints = 1 },
            ["cold"] = Casts(Spell.Enemy, Lasts(SpellPart.Target, new StatusFullAt { Status = "chilled", Stacks = 2 }, 9), Lasts(SpellPart.Target, new StatusFullAt { Status = "soaked", Stacks = 2 }, 9)), ["chill"] = Casts(Spell.Enemy, Puts(SpellPart.Target, "chilled")) with { ActionPoints = 1 },
            ["guard"] = Casts(Spell.Nobody, Lasts(SpellPart.Self, new InterceptAllyAttackChance { Amount = 40, AttackKinds = ["melee"] }), Lasts(SpellPart.Self, new InterceptAllyAttackChance { Amount = 100, AttackKinds = ["ranged"] })),
        };
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Begins(spells, null, hero, friend, foe);
        void Again()
        {
            table.UntilNextTurnOf(hero);
            hero.Sheet = hero.Sheet with { Mana = (int)hero.MaxMana!.Value };
        }
        Hurt(friend, 1000);
        Casting(table, "gives");
        Assert.Equal(1200, Healed(Casting(table, "mend", friend), "friend"));

        Again();
        Casting(table, "fury");
        var evasion = table.Battle.ValuesOf(hero).Evasion;
        Assert.Equal(1000, Damage(Casting(table, "bolt", foe, Hits), foe));
        Hurt(hero, Math.Floor(hero.MaxHp!.Value / 2) - 1);
        Assert.Equal(evasion + 20, table.Battle.ValuesOf(hero).Evasion);
        Assert.Equal(1300, Damage(Casting(table, "bolt", foe, Hits), foe));

        Again();
        Casting(table, "cold", foe, Hits);
        Assert.Equal(["chilled", "soaked"], foe.Effects.Select(timed => timed.Effect).OfType<BattleEffect.Held>().Select(held => held.Effect).OfType<StatusFullAt>().Select(one => one.Status));
        Casting(table, "chill", foe, Hits, Comes);
        Assert.Equal((1, null), (Status(foe, "chilled").Stacks, On(foe, "frozen")));
        Casting(table, "chill", foe, Hits, Comes);
        Assert.NotNull(On(foe, "frozen"));
        // With two stacks already they freeze at once (GM7-110); what is there of another status, or too little of it, stays.
        Again();
        foe.Effects = [Stacked("chilled", 2), Stacked("soaked", 1)];
        Casting(table, "cold", foe, Hits);
        Assert.Equal((true, null, true), (On(foe, "frozen") is not null, On(foe, "chilled"), On(foe, "soaked") is not null));

        Again();
        Casting(table, "guard");
        table.UntilNextTurnOf(foe);
        Assert.Equal("hero", Swing(table, friend, 0.39, Lands, Plain).OfType<SteppedIn>().Single().Fighter);
        Assert.Empty(Swing(table, friend, 0.41, Lands, Plain).OfType<SteppedIn>());
    }

    /// <summary>What is harmful of the four: less healing given, less fury, stepping in more rarely, and a status that is full sooner.</summary>
    [Fact]
    public void WhatOfTheFourIsHarmful()
    {
        bool Harms(Effect effect) => new BattleEffect.Held(effect).Harmful;
        foreach (var amount in new[] { -10, 10 })
            Assert.Equal([amount < 0, amount < 0, amount < 0, amount < 0], new[] { Harms(new HealingGivenPercent { Amount = amount }), Harms(new InterceptAllyAttackChance { Amount = amount }), Harms(new LowHpFury { Amount = amount }),
                Harms(new LowHpFury { Evasion = amount }) });
        Assert.True(Harms(new StatusFullAt { Status = "chilled", Stacks = 2 }));
    }

    // ---------- What a creature can hold ----------

    /// <summary>What the battle asks for wherever it counts can be held for others; what would have to lie on them waits for the step that has a creature with it (GM9).</summary>
    [Fact]
    public void WhatACreatureCanHoldIsKnown()
    {
        string? Of(SpellPart held) => LaterSteps.Of(Summons(held), [Calls(held)]).FirstOrDefault();
        Assert.Null(Of(Waits(At.Falls, Heals(SpellPart.AllAllies))));
        Assert.Null(Of(Waits(At.Hits, Heals(SpellPart.Self)) with { Uses = 1 }));
        Assert.Null(Of(Waits(At.Casts, Heals(SpellPart.Self)) with { To = SpellPart.AllAllies }));
        Assert.Null(Of(Holds(SpellPart.AllEnemies, new DefensePercent { Target = "armor", Amount = -10 })));
        Assert.Equal("A12", Of(Waits(At.EnemyFalls, Heals(SpellPart.Self))));
        foreach (var no in new SpellPart[]
        {
            Holds(SpellPart.RandomEnemy, new DefensePercent { Target = "armor", Amount = -10 }), Holds(SpellPart.AllAllies, new StunImmunity()), Holds(SpellPart.AllAllies, new MaxHpPercent { Amount = 10 }),
            Waits(At.Casts, Heals(SpellPart.Self)) with { To = SpellPart.AllAllies, UsesEachTurn = 1 }, Waits(At.Ends, Heals(SpellPart.Self)), Heals(SpellPart.AllAllies), Holds(SpellPart.Summoned, new DefensePercent()) with { Chance = 50 }, Holds(SpellPart.Summoned, new DefensePercent()) with { When = new() { HpBelowPercent = 50 } },
            Waits(At.Casts, Heals(SpellPart.Self)) with { To = SpellPart.AllAllies, Uses = 1 }, Waits(At.Casts, Heals(SpellPart.Self)) with { To = SpellPart.RandomEnemy },
        })
            Assert.Equal("GM9", Of(no));
    }

    /// <summary>Each kind of effect that lasts: a creature has it of its spell, or those it is held for have it, or it is refused by the step that brings it. None is passed over without a word.</summary>
    [Fact]
    public void EveryEffectIsHeldOrRefused()
    {
        static Effect Of(Type kind)
        {
            var effect = (Effect)Activator.CreateInstance(kind)!;
            foreach (var field in kind.GetProperties().Where(field => field.SetMethod is not null))
                if (field.PropertyType == typeof(double))
                    field.SetValue(effect, 10.0);
                else if (field.Name == nameof(StatPercent.Target))
                    field.SetValue(effect, effect is DefensePercent or DefensePermanentPercent ? "armor" : "speed");
            return effect;
        }
        var refused = new Dictionary<string, List<string>> { [SpellPart.Summoned] = [], [SpellPart.AllAllies] = [] };
        foreach (var kind in AppliedEffect.Kinds.Where(one => one.Value).Select(one => one.Key).Concat(SpellPart.Lasting.OfSpells))
            foreach (var (to, names) in refused)
            {
                var (held, hero) = (Holds(to, Of(kind)), Hero());
                if (LaterSteps.Of(Summons(held), [Calls(held)]) is { Count: > 0 } steps)
                {
                    Assert.Equal([LaterSteps.Effects.GetValueOrDefault(kind, "GM9")], steps);
                    if (steps is ["GM9"])
                        names.Add(Effect.TypeOf(kind));
                    continue;
                }
                var table = Begins(Casts(Spell.Nobody, new SpellPart.Summon { Creature = Beast, MostActive = 1, While = [held] }), hero, Foe());
                var beast = Called(table);
                Assert.True(to == SpellPart.Summoned ? beast.Effects.Any(timed => timed.Effect is not BattleEffect.Stands) : table.Battle.HeldFor(hero).Any() && table.Battle.HeldFor(beast).Any(), $"{kind.Name} on {to}");
            }
        string[] never = ["all-stats-percent-per-blood-supply", "class-poison", "guard-ally", "start-duel", "stun", "stun-chance"];
        Assert.Equal(never, refused[SpellPart.Summoned].Order(StringComparer.Ordinal));
        // For others neither what would have to lie on them: an immunity, a barrier, a poison, more HP, what their turns or their fall ask for.
        string[] lies = ["barrier-percent", "control-immune", "damage-dealt-percent", "damage-immune", "debuff-immune", "debuffs-wait", "flee-disabled", "max-hp-percent", "poison-dot", "rise-again-percent", "speed-loss-immune", "status-immune", "turn-start-ap",
            "turn-start-max-hp-loss-percent", "turn-start-restore-percent", "undying"];
        Assert.Equal(never.Concat(lies).Order(StringComparer.Ordinal), refused[SpellPart.AllAllies].Order(StringComparer.Ordinal));
    }

    /// <summary>The Pale Monarch's "every chance its side has to defeat an enemy outright is doubled" waits for A12 alone: that step has to let a creature hold it (<see cref="Battle.CanHold"/>) as it takes the effect off.</summary>
    [Fact]
    public void WhatWaitsForItsStepIsNamedByThatAlone()
    {
        var twice = Holds(SpellPart.AllAllies, new DefeatChanceTimes { Times = 2 });
        Assert.Equal(["A12"], LaterSteps.Of(Summons(twice), [Calls(twice)]));
        // What waits beside what nobody can hold is named as well.
        Assert.Equal(["GM9", "A12"], LaterSteps.Of(Summons(), [Calls(twice, Holds(SpellPart.AllAllies, new StunImmunity()))]));
    }

    /// <summary>A barrier of its own is a share of the HP it comes with, all its growth in them, and of what raises them before it; it takes damage as any does.</summary>
    [Fact]
    public void ItsOwnBarrierIsOfItsGrownHp()
    {
        var barrier = Holds(SpellPart.Summoned, new BarrierPercent { Amount = 10 });
        var (hero, foe) = (Hero(), Foe());
        var table = Begins(Summons(barrier), hero, foe);
        Knowing(hero, Ranked((Spell.AugmentVitality, 5)));
        var beast = Called(table);
        Assert.Equal((5277, 5277, 527), (beast.MaxHp, beast.Sheet.Hp, beast.BarrierTotal));
        table.Strike(HitOf(foe, "none", 600), beast);
        Assert.Equal((5204, 0), (beast.Sheet.Hp, beast.BarrierTotal));
        beast = Called(Begins(Summons(Holds(SpellPart.Summoned, new MaxHpPercent { Amount = 10 }), barrier), Hero(), Foe()));
        Assert.Equal((3869, 3869, 386), (beast.MaxHp, beast.Sheet.Hp, beast.BarrierTotal));
    }

    /// <summary>Every spell of the game that calls somebody does so, and nothing of it waits for a step.</summary>
    [Fact]
    public void EverySpellThatCallsSomebodyIsCast()
    {
        var calling = SpellDataTests.Committed().Spells.Where(spell => spell.Value.Parts.Any(part => part is SpellPart.Summon)).ToList();
        Assert.Equal(19, calling.Count);
        foreach (var (id, spell) in calling)
        {
            var (hero, foe, other) = (Minded(Hero()), Foe(), Foe(id: "other"));
            var table = Begins(new Dictionary<string, Spell> { [Id] = Known(id) }, null, hero, foe, other);
            Assert.True(table.Battle.WhyNotCast(Id) is null, $"{id}: {table.Battle.WhyNotCast(Id)}");
            var call = spell.Parts.OfType<SpellPart.Summon>().Single();
            Assert.Equal(call.Count, table.Cast().OfType<Summoned>().Count());
        }
    }
}
