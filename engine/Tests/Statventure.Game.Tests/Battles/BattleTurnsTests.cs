using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;

namespace Statventure.Game.Tests;

/// <summary>
/// The turns, lasting effects, healing and loss by hand (GM5 step A3): what the port does on purpose unlike the old game
/// (Docs/Game/Combat.md, the faults 3, 4, 5, 8, 9, 10, 12, 19 and 20), and the edges <see cref="OldTurnsTests"/>' battles
/// don't reach.
/// </summary>
public class BattleTurnsTests
{
    const string PeaceAndBalance = "weapon-masterwork-peace-and-balance-40-elmyt-abrei-x-s1";
    static string Artifact(string name) => $"artifact-{name}-artifact";

    static Fighter One(string id, BattleSide side, int speed = 40, string? race = null, FighterTraits? traits = null, params string[] artifacts)
    {
        var equipment = new ActorEquipment { Artifact1 = artifacts.ElementAtOrDefault(0), Artifact2 = artifacts.ElementAtOrDefault(1) };
        var sheet = new ActorSheet
        {
            Race = race, Level = 40, Hp = int.MaxValue, Mana = int.MaxValue,
            Attributes = AttributeSet.From(key => key == AttributeKeys.Speed ? speed : 50),
            Gear = new() { Equipment = equipment, Items = [.. artifacts.Distinct()] },
        };
        // Nobody leaves loot, whose draws are BattleRewardsTests'.
        traits = (traits ?? new()) with { Boss = true, Bounty = new() { Keeps = sheet.Gear.Items } };
        return new(id, id, side, ActorRules.Settle(sheet, OldScenes.Rules.Sheets)) { Traits = traits };
    }

    static Fighter Hero(int speed = 60, string? race = null, params string[] artifacts) => One("hero", BattleSide.Party, speed, race, null, artifacts);
    static Fighter Foe(int speed = 40, string id = "foe", FighterTraits? traits = null, params string[] artifacts) => One(id, BattleSide.Enemies, speed, null, traits, artifacts);

    static Battle New(params Fighter[] fighters) => New(null, fighters);

    static Battle New(Func<double>? random, params Fighter[] fighters)
    {
        var battle = new Battle(OldScenes.Rules, fighters, random);
        battle.Start();
        return battle;
    }

    static TimedEffect For(int ends, BattleEffect effect, string key = "test", string name = "Test") => new(key, name, effect) { Ends = ends };

    static void Hp(Fighter fighter, int hp) => fighter.Sheet = fighter.Sheet with { Hp = hp };

    // Ends turns until it is the fighter's again; gives what happened.
    static List<BattleEvent> UntilTurnOf(Battle battle, Fighter fighter)
    {
        var happened = new List<BattleEvent>();
        for (var turn = 0; turn < 100; turn++)
        {
            happened.AddRange(battle.EndTurn());
            if (battle.Current == fighter)
                return happened;
        }
        throw new InvalidOperationException($"{fighter.Id} never has a turn");
    }

    [Fact]
    public void ABattleStartsOnceAndEndsOnlySomebodysTurn()
    {
        var battle = new Battle(OldScenes.Rules, [Hero(), Foe()]);
        Assert.Null(battle.Current);
        Assert.Throws<InvalidOperationException>(() => battle.EndTurn());
        var began = battle.Start();
        Assert.Equal([new BattleBegan(), new TurnBegan("hero", 5)], began);
        Assert.Equal(("hero", 5.0), (battle.Current?.Id, battle.ActionPoints));
        Assert.Throws<InvalidOperationException>(() => battle.Start());
        Assert.Equal([new TurnEnded("hero"), new TurnBegan("foe", 5)], battle.EndTurn());
    }

    [Fact]
    public void TheMostStunnedBattleGoesOn()
    {
        // The old game gave up after as many lost turns as there are fighters and one more (fault 19).
        var (hero, foe) = (Hero(), Foe());
        var battle = New(hero, foe);
        hero.Effects = [For(20, new BattleEffect.Stun())];
        foe.Effects = [For(9, new BattleEffect.Stun())];
        var happened = battle.EndTurn();
        Assert.Equal((foe, 10, 9), (battle.Current, foe.Turns, foe.LastLostTurn));
        var lost = happened.OfType<TurnLost>().ToLookup(one => one.Fighter);
        Assert.Equal((9, hero.Turns - 1), (lost["foe"].Count(), lost["hero"].Count()));
        Assert.True(hero.Turns > 10);
    }

    [Fact]
    public void WithoutAnySpeedLeftAllAreEquallyQuick()
    {
        var (hero, foe, crystal) = (Hero(), Foe(), Foe(id: "crystal", traits: new() { Inert = true }));
        var battle = New(hero, foe, crystal);
        // The crystal's own Speed, which only passes its turns, doesn't count as anybody's.
        foreach (var fighter in new[] { hero, foe })
        {
            fighter.Effects = [new("test", "Test", new BattleEffect.AttributePercent(AttributeKeys.Speed, -100))];
            fighter.Meter = 0;
        }
        Assert.Equal(0, battle.ValuesOf(hero).Attributes.Speed);
        Assert.Equal(["hero", "foe", "hero", "foe"], battle.Forecast(4));
        battle.EndTurn();
        Assert.Equal(hero, battle.Current);
        battle.EndTurn();
        Assert.Equal(foe, battle.Current);
        Assert.True(crystal.Turns > 20, $"the crystal has passed {crystal.Turns} turns at its own Speed");
        // One with Speed left has all the turns.
        foe.Effects = [];
        Assert.Equal(["foe", "foe"], battle.Forecast(2));
    }

    /// <summary>However quick what never acts is (a broken save's, a mod's), its turns pass at most a thousand times for each one somebody has: the battle doesn't stand still.</summary>
    [Fact]
    public void AThingsTurnsHoldNobodyUp()
    {
        var (hero, foe, crystal) = (Hero(), Foe(), Foe(400_000, "crystal", new() { Inert = true }));
        var battle = New(hero, foe, crystal);
        for (var turn = 0; turn < 4; turn++)
            battle.EndTurn();
        // Three of the hero's turns have come, two of the foe's.
        Assert.Equal((3, 2), (hero.Turns, foe.Turns));
        Assert.InRange(crystal.Turns, 2500, 3000);
        // One less quick than that has all of its own: a hundred for each of the hero's.
        (hero, crystal) = (Hero(), Foe(6000, "crystal", new() { Inert = true }));
        battle = New(hero, Foe(20), crystal);
        battle.EndTurn();
        Assert.Equal(2, hero.Turns);
        Assert.InRange(crystal.Turns, 190, 210);
    }

    [Fact]
    public void NobodyHasATurnWhenNobodyIsLeftWhoActs()
    {
        var (hero, crystal) = (Hero(), Foe(id: "crystal", traits: new() { Inert = true }));
        var battle = New(hero, crystal);
        Hp(hero, 0);
        Assert.Empty(battle.Forecast());
        Assert.Equal([new TurnEnded("hero"), new BattleEnded(BattleOutcome.Defeat, 0, 0)], battle.EndTurn());
        Assert.Equal((null, 0.0), (battle.Current, battle.ActionPoints));
    }

    [Fact]
    public void TheForecastChangesNothingAndIsWhatComes()
    {
        var (hero, foe, wolf) = (Hero(), Foe(), Foe(55, "wolf", new() { StaysTurns = 2 }));
        var battle = New(hero, foe, wolf);
        foe.Effects = [For(foe.Turns + 2, new BattleEffect.Stun())];
        hero.Effects = [For(hero.Turns + 2, new BattleEffect.AttributePercent(AttributeKeys.Speed, -50))];
        var before = battle.Fighters.Select(fighter => (fighter.Sheet, fighter.Meter, fighter.Turns, fighter.Effects)).ToList();
        var ahead = battle.Forecast(12);
        Assert.Equal(before, battle.Fighters.Select(fighter => (fighter.Sheet, fighter.Meter, fighter.Turns, fighter.Effects)));
        var came = new List<string>();
        for (var turn = 0; turn < 12; turn++)
        {
            battle.EndTurn();
            came.Add(battle.Current!.Id);
        }
        Assert.Equal(came, ahead);
        Assert.Equal(2, came.Count(id => id == "wolf"));
        Assert.Equal(0, wolf.Sheet.Hp);
    }

    [Fact]
    public void TheForecastKnowsWhatIsCertainAndNoChance()
    {
        // GM5-17: a poison that will kill, a potion that defies a stun; a bead that may wash the poison away changes nothing.
        var (hero, foe, wolf) = (Hero(60), Foe(50, artifacts: Artifact("cleansing-bead")), Foe(40, "wolf"));
        var battle = New(hero, foe, wolf);
        foe.Effects = [For(9, new BattleEffect.Poison(foe.Sheet.Hp / 2 + 1))];
        wolf.Effects = [For(3, new BattleEffect.Stun()), For(2, new BattleEffect.Steadfast())];
        var ahead = battle.Forecast(6);
        // It acts poisoned once and falls at its second turn; the wolf acts once by the potion, loses two turns, then acts.
        Assert.Equal(["foe", "wolf", "hero", "hero", "hero", "hero"], ahead);
        Assert.Equal((1, 0, 1), (hero.Turns, foe.Turns, foe.Effects.Count));
    }

    [Fact]
    public void AnEffectLastsAsManyWholeTurnsAsItSays()
    {
        // GM5-16. In how many of its own turns each kind works, put on in another's turn, in the bearer's own and as it starts.
        int Works(BattleEffect effect, string when)
        {
            var (hero, foe) = (Hero(), Foe());
            var battle = New(hero, foe);
            var (bearer, other) = when == "in another's" ? (foe, hero) : (hero, foe);
            var usual = battle.ActionPointsOf(bearer);
            if (when == "as it starts")
                bearer.Effects = [For(bearer.Turns + 1, new BattleEffect.AccuracyFlat(1), "elixir") with { Aftermath = [new(effect, 3)] }];
            else
                Assert.True(battle.Put(bearer, battle.Lasting(bearer, "test", "Test", effect, 3, other)));
            Hp(bearer, effect is BattleEffect.Regeneration ? 1 : 50);
            var worked = when == "in the bearer's own" && effect is BattleEffect.DefenseFlat ? 1 : 0;
            for (var turn = 0; turn < 12; turn++)
            {
                var happened = battle.EndTurn();
                worked += happened.Count(one => one is TurnLost(var lost) && lost == bearer.Id || one is HpLost(var hurt, _, _, _, _, _) && hurt == bearer.Id
                    || one is HpRestored(var healed, _, _, _) && healed == bearer.Id || one is TurnBegan(var began, var points) && began == bearer.Id
                        && (points > usual || battle.ValuesOf(bearer).Armor > 500));
            }
            return worked;
        }
        BattleEffect[] effects = [new BattleEffect.Stun(), new BattleEffect.Poison(1), new BattleEffect.Burn(1), new BattleEffect.Regeneration(20, 0), new BattleEffect.TurnActionPoints(1), new BattleEffect.DefenseFlat(DefenseKeys.Armor, 1000)];
        foreach (var when in new[] { "in another's", "in the bearer's own", "as it starts" })
            foreach (var effect in effects)
                Assert.Equal((effect, when, 3), (effect, when, Works(effect, when)));
        // At least one turn; and what comes only as the effect ends comes after so many turns.
        var (one, two) = (Hero(), Foe());
        var short_ = New(one, two);
        Assert.Equal(1, short_.EndsAfter(two, new BattleEffect.Stun(), 0));
        Assert.Equal(2, short_.EndsAfter(two, new BattleEffect.AccuracyFlat(-1), 0));
        Assert.Equal(3, short_.EndsAfter(two, new BattleEffect.DelayedLoss(5), 3));
    }

    /// <summary>
    /// The largest number a mod may write doesn't turn round, so that what was to last longest would be over at once: it lasts as long as anything does in
    /// a saved battle (<see cref="BattleState.Corrected"/>), up to the bearer's thousandth turn from now, and comes out of one as it went in.
    /// </summary>
    [Fact]
    public void TheLongestThatCanBeWrittenLasts()
    {
        BattleEffect[] effects = [new BattleEffect.Stun(), new BattleEffect.Poison(1), new BattleEffect.TurnActionPoints(1), new BattleEffect.AccuracyFlat(1)];
        foreach (var turns in new[] { 1001, 1e6, int.MaxValue - 1.0, int.MaxValue, 1e300 })
            foreach (var effect in effects)
                foreach (var own in new[] { false, true })
                {
                    var (hero, foe) = (Hero(), Foe());
                    var battle = New(hero, foe);
                    var bearer = own ? hero : foe;
                    var began = Assert.IsType<EffectBegan>(Assert.Single(battle.Happened(() => battle.Put(bearer, battle.Lasting(bearer, "test", "Test", effect, turns, null)))));
                    Assert.Equal((effect, own, bearer.Turns + 1000), (effect, own, began.Effect.Ends));
                    Assert.InRange(began.Turns!.Value, 999, 1000);
                    Assert.Equal(began.Effect.Ends, Assert.Single(battle.ToState().Corrected(OldScenes.Rules)!.Fighters[own ? 0 : 1].Effects).Ends);
                    while (bearer.Turns < 3)
                        battle.EndTurn();
                    Assert.Equal(began.Effect.Ends, Assert.Single(bearer.Effects).Ends);
                }
        // Shorter ones are as long as they say.
        var (one, two) = (Hero(), Foe());
        var usual = New(one, two);
        Assert.Equal((1000, 1000, 1000), (usual.EndsAfter(two, new BattleEffect.AccuracyFlat(1), 999), usual.EndsAfter(two, new BattleEffect.Poison(1), 1000), usual.EndsAfter(one, new BattleEffect.AccuracyFlat(1), 999)));
        // What it leaves too: here one of the most turns after one of a single turn.
        two.Effects = [For(two.Turns + 1, new BattleEffect.AccuracyFlat(1), "elixir") with { Aftermath = [new(new BattleEffect.AccuracyFlat(-1), int.MaxValue)] }];
        while (two.Turns < 3)
            usual.EndTurn();
        Assert.Equal(new BattleEffect.AccuracyFlat(-1), Assert.Single(two.Effects).Effect);
        // Nor does a battle in which everybody is stunned for that long run on for hours.
        var (first, second) = (Hero(), Foe());
        var still = New(first, second);
        foreach (var fighter in new[] { first, second })
            still.Put(fighter, still.Lasting(fighter, "test", "Test", new BattleEffect.Stun(), int.MaxValue, null));
        still.EndTurn();
        Assert.NotNull(still.Current);
        Assert.InRange(still.Current.Turns, 1000, 1002);
    }

    [Fact]
    public void AFallAtATurnsStartIsTheEndOfIt()
    {
        // Poison, then what would heal: the old game had the dead stand up (fault 3), and a burn's kill went untold (fault 5).
        foreach (var deadly in new BattleEffect[] { new BattleEffect.Poison(9999), new BattleEffect.Burn(100, "fire") })
        {
            // Another foe stands, or the battle would be won.
            var (hero, foe) = (Hero(), Foe(artifacts: Artifact("morning-dew-vial")));
            var battle = New(hero, foe, Foe(5, "slow"));
            foe.Effects =
            [
                For(9, deadly) with { By = "hero" }, For(9, new BattleEffect.Regeneration(50, 50), "heal"), For(9, new BattleEffect.Poison(5), "second"),
                For(1, new BattleEffect.WeaponDamagePercent(5), "elixir") with { Aftermath = [new(new BattleEffect.Stun(), 2)] },
            ];
            foe.Sheet = foe.Sheet with { Mana = 0 };
            var hp = foe.Sheet.Hp;
            var happened = battle.EndTurn();
            var cause = new Cause(CauseKind.Effect, "test", "Test");
            Assert.Equal([new TurnEnded("hero"), new HpLost("foe", hp, 0, deadly is BattleEffect.Burn ? "fire" : "nature", cause, "hero"), new Fell("foe", "hero"),
                new KillCredited("hero", "foe", 1), new TurnBegan("hero", 5), new Paid("foe", 373, 120)], happened);
            Assert.Equal((0, 0, false), (foe.Sheet.Hp, foe.Sheet.Mana, foe.Alive));
            // It has no more turns.
            Assert.DoesNotContain("foe", battle.Forecast());
            Assert.Equal(["hero"], UntilTurnOf(battle, hero).OfType<TurnBegan>().Select(began => began.Fighter));
        }
    }

    [Fact]
    public void WhatTheFallenWearDoesNothing()
    {
        // Neither a cure nor a star, nor a draw for them.
        var hero = Hero(artifacts: [Artifact("cleansing-bead"), Artifact("starfall-orb")]);
        var foe = Foe();
        var battle = new Battle(OldScenes.Rules, [foe, hero, Foe(id: "other"), One("friend", BattleSide.Party)], () => 0);
        battle.Start();
        while (battle.Current == hero)
            battle.EndTurn();
        hero.Effects = [For(9, new BattleEffect.Poison(1e6))];
        var hp = foe.Sheet.Hp;
        var happened = new List<BattleEvent>();
        while (hero.Alive)
            happened.AddRange(battle.EndTurn());
        Assert.Empty(happened.OfType<EffectCured>());
        Assert.Equal((hp, 1), (foe.Sheet.Hp, hero.Effects.Count));
    }

    [Fact]
    public void TwoOfAnArtifactAddUp()
    {
        var hero = Hero(artifacts: [Artifact("mana-drip-stone"), Artifact("mana-drip-stone")]);
        var battle = New(hero, Foe());
        hero.Sheet = hero.Sheet with { Mana = 0 };
        Assert.Equal(Math.Floor(hero.MaxMana!.Value * 0.04), UntilTurnOf(battle, hero).OfType<ManaRestored>().Single().Amount);
        hero = Hero(artifacts: [Artifact("morning-dew-vial"), Artifact("morning-dew-vial")]);
        battle = New(hero, Foe());
        Hp(hero, 1);
        var vial = OldScenes.Rules.Items.Get(Artifact("morning-dew-vial"))!.Effects.OfType<TurnStartHealPercent>().Single().Amount;
        Assert.Equal(Math.Floor(hero.MaxHp!.Value * 2 * vial / 100), UntilTurnOf(battle, hero).OfType<HpRestored>().Single().Amount);
        // A phial's barrier doesn't replace a bigger one.
        hero = Hero(artifacts: [Artifact("ironskin-phial"), Artifact("ironskin-phial")]);
        hero.Barrier = 1e6;
        New(hero, Foe());
        Assert.Equal(1e6, hero.Barrier);
        New(hero = Hero(artifacts: [Artifact("ironskin-phial"), Artifact("ironskin-phial")]), Foe());
        Assert.Equal(Math.Floor(hero.MaxHp!.Value * 0.16), hero.Barrier);
    }

    [Fact]
    public void ArtifactsOfDamageAskHowTheirPreyStands()
    {
        var (hero, foe) = (Hero(artifacts: [Artifact("executioners-mark"), Artifact("giantslayer-torc")]), Foe());
        var battle = New(hero, foe);
        // As large as the wearer is not larger.
        (hero.MaxHp, foe.MaxHp) = (1000, 1000);
        Hp(foe, 300);
        Assert.Equal(0, battle.ArtifactDamagePercent(hero, foe));
        Hp(foe, 299);
        Assert.Equal(20, battle.ArtifactDamagePercent(hero, foe));
        foe.MaxHp = 1001;
        Hp(foe, 301);
        Assert.Equal(15, battle.ArtifactDamagePercent(hero, foe));
        // A Tide-Turner Compass asks how its wearer stands: below half its HP.
        battle = New(hero = Hero(artifacts: Artifact("tide-turner-compass")), foe = Foe());
        hero.MaxHp = 1000;
        Hp(hero, 500);
        Assert.Equal(0, battle.ArtifactDamagePercent(hero, foe));
        Hp(hero, 499);
        Assert.Equal(20, battle.ArtifactDamagePercent(hero, foe));
    }

    [Fact]
    public void TheLongerStunStays()
    {
        var (hero, foe) = (Hero(), Foe());
        var battle = New(hero, foe);
        Assert.True(battle.Put(foe, For(3, new BattleEffect.Stun(), "long")));
        // Neither a shorter one nor one as long takes its place (fault 4), whatever it comes from.
        Assert.False(battle.Put(foe, For(1, new BattleEffect.Stun(), "short")));
        Assert.False(battle.Put(foe, For(3, new BattleEffect.Stun(), "same")));
        Assert.Equal("long", Assert.Single(foe.Effects).Key);
        Assert.True(battle.Put(foe, For(4, new BattleEffect.Stun(), "longer")));
        Assert.Equal("longer", Assert.Single(foe.Effects).Key);
        Assert.Throws<ArgumentException>(() => battle.Put(foe, new("forever", "Forever", new BattleEffect.Stun())));
        // Four turns, and the fifth is its own.
        var happened = UntilTurnOf(battle, foe);
        Assert.Equal(4, happened.OfType<TurnLost>().Count());
        Assert.Equal((5, 4), (foe.Turns, foe.LastLostTurn));
    }

    [Fact]
    public void ImmunityRefusesWhatHarmsAndNothingElse()
    {
        BattleEffect[] harmful =
        [
            new BattleEffect.Stun(), new BattleEffect.Burn(5), new BattleEffect.Poison(5), new BattleEffect.DelayedLoss(5), new BattleEffect.HealingPercent(-50),
            new BattleEffect.AttributePercent(null, -5), new BattleEffect.PermanentAttributePercent(AttributeKeys.Luck, -5), new BattleEffect.DefensePercent(DefenseKeys.Armor, -5),
            new BattleEffect.PermanentDefensePercent(DefenseKeys.Armor, -5), new BattleEffect.DefenseFlat(DefenseKeys.Armor, -5), new BattleEffect.AccuracyFlat(-5),
            new BattleEffect.TurnActionPoints(-1), new BattleEffect.WeaponDamagePercent(-5),
        ];
        // Better healing among them: the old game drank a Bloodroot Tonic for nothing (fault 8).
        BattleEffect[] kind =
        [
            new BattleEffect.HealingPercent(50), new BattleEffect.AttributePercent(null, 5), new BattleEffect.PermanentAttributePercent(AttributeKeys.Luck, 5),
            new BattleEffect.DefensePercent(DefenseKeys.Armor, 5), new BattleEffect.PermanentDefensePercent(DefenseKeys.Armor, 5), new BattleEffect.DefenseFlat(DefenseKeys.Armor, 5),
            new BattleEffect.AccuracyFlat(5), new BattleEffect.TurnActionPoints(1), new BattleEffect.WeaponDamagePercent(5), new BattleEffect.Stanced(Stance.Guard),
            new BattleEffect.Steadfast(), new BattleEffect.DebuffImmune(), new BattleEffect.Regeneration(5, 5), new BattleEffect.Undying(5), new BattleEffect.TimedBarrier(5),
        ];
        // The satyr's gift, and an elixir's.
        var (satyr, drinker) = (Hero(race: "satyr"), One("drinker", BattleSide.Party));
        var battle = New(satyr, drinker, Foe());
        Assert.True(battle.Put(drinker, For(9, new BattleEffect.DebuffImmune(), "elixir")));
        foreach (var fighter in new[] { satyr, drinker })
        {
            Assert.All(harmful, effect => Assert.False(battle.Put(fighter, For(9, effect, effect.ToString()))));
            Assert.All(harmful, effect => Assert.False(For(9, effect) is { Curable: false }));
            Assert.All(kind, effect => Assert.True(battle.Put(fighter, For(9, effect, effect.ToString()))));
            Assert.All(kind, effect => Assert.False(For(9, effect).Curable));
            Assert.True(battle.Put(fighter, For(9, new BattleEffect.AttributePercent(null, -15), "toll") with { Unpreventable = true }));
        }
        Assert.False((For(9, new BattleEffect.Burn(5)) with { Incurable = true }).Curable);
    }

    [Fact]
    public void TheSteadfastAreNotStunned()
    {
        var (hero, foe) = (Hero(), Foe());
        var battle = New(hero, foe);
        battle.Put(foe, For(3, new BattleEffect.Steadfast(), "potion"));
        Assert.False(battle.Put(foe, For(3, new BattleEffect.Stun())));
        Assert.True(battle.Put(foe, For(3, new BattleEffect.Poison(1))));
        // A stun that was there before the potion takes no turn while it works, and does after.
        foe.Effects = [For(6, new BattleEffect.Stun(), "before"), For(2, new BattleEffect.Steadfast(), "potion")];
        foe.Waiting = new(1, 1, 1);
        battle.EndTurn();
        Assert.Equal((foe, 5.0, 1), (battle.Current, battle.ActionPoints, foe.Turns));
        Assert.Equal(WaitingLosses.None, foe.Waiting);
        Assert.Contains(new TurnLost("foe"), UntilTurnOf(battle, foe));
    }

    [Fact]
    public void TheSameAgainReplacesAndNothingTakesHoldOnTheFallen()
    {
        var (hero, foe) = (Hero(), Foe());
        var battle = New(hero, foe);
        TimedEffect Slow(double percent, string attribute = AttributeKeys.Speed, string key = "test") => For(9, new BattleEffect.AttributePercent(attribute, percent), key);
        battle.Put(foe, Slow(-10));
        battle.Put(foe, Slow(-5, AttributeKeys.Luck));
        battle.Put(foe, Slow(-7, key: "another"));
        battle.Put(foe, For(9, new BattleEffect.DefensePercent(DefenseKeys.Armor, -10)));
        battle.Put(foe, For(9, new BattleEffect.DefensePercent(DefenseKeys.Evasion, -10)));
        battle.Put(foe, For(9, new BattleEffect.Poison(3)));
        battle.Put(foe, For(9, new BattleEffect.Poison(4)));
        battle.Put(foe, Slow(-20));
        Assert.Equal(6, foe.Effects.Count);
        Assert.Equal((-27, -5, -10, -10), (foe.Timed.StatPercent.Speed, foe.Timed.StatPercent.Luck, foe.Timed.DefensePercent.Armor, foe.Timed.DefensePercent.Evasion));
        // The newest is last.
        Assert.Equal(new BattleEffect.AttributePercent(AttributeKeys.Speed, -20), foe.Effects[^1].Effect);
        Hp(foe, 0);
        Assert.False(battle.Put(foe, For(9, new BattleEffect.DebuffImmune())));
        Assert.Equal(6, foe.Effects.Count);
    }

    [Fact]
    public void HealingBonusesAndPenaltiesTouchEveryHealing()
    {
        // The old game's only touched a potion's and a spell's (fault 10).
        double Restored(string? race, BattleEffect? bonus, string artifact, params BattleEffect[] effects)
        {
            var hero = Hero(race: race, artifacts: artifact);
            var battle = New(hero, Foe());
            Hp(hero, 1);
            hero.Effects = [.. effects.Concat(bonus is null ? [] : [bonus]).Select((effect, i) => For(9, effect, $"{i}"))];
            UntilTurnOf(battle, hero);
            return hero.Sheet.Hp - 1;
        }
        const string plain = "sages-loop";
        foreach (var (race, artifact, effects) in new (string?, string, BattleEffect[])[]
            { (null, Artifact(plain), [new BattleEffect.Regeneration(20, 0)]), ("troll", Artifact(plain), []), (null, Artifact("worldtree-acorn"), []), (null, Artifact("second-wind"), []) })
        {
            var usual = Restored(race, null, artifact, effects);
            Assert.True(usual > 0);
            Assert.Equal(Math.Floor(usual * 1.5), Restored(race, new BattleEffect.HealingPercent(50), artifact, effects));
            Assert.Equal(Math.Floor(usual * 0.5), Restored(race, new BattleEffect.HealingPercent(-50), artifact, effects));
            Assert.Equal(0, Restored(race, new BattleEffect.HealingPercent(-150), artifact, effects));
        }
        // And nothing heals an Undead; its Mana comes back.
        Assert.Equal(0, Restored("undead", null, Artifact("worldtree-acorn"), new BattleEffect.Regeneration(20, 0)));
        var undead = Hero(race: "undead");
        var other = New(undead, Foe());
        undead.Sheet = undead.Sheet with { Mana = 0 };
        undead.Effects = [For(9, new BattleEffect.Regeneration(10, 10))];
        UntilTurnOf(other, undead);
        Assert.Equal(Math.Floor(undead.MaxMana!.Value / 10), undead.Sheet.Mana);
    }

    [Fact]
    public void WhatTheHealedAndTheHealerWearCountsForHealing()
    {
        const string DoctorsOrders = "armor-masterwork-doctors-orders-50-immyt-immyt-elsth-s1";
        Fighter Ally(string id, string? robe, string? artifact, bool inert = false)
        {
            var ally = One(id, BattleSide.Party, traits: new() { Inert = inert }, artifacts: artifact is null ? [] : [Artifact(artifact)]);
            var gear = ally.Sheet.GearOrEmpty;
            return new(id, id, BattleSide.Party, ActorRules.Settle(ally.Sheet with { Gear = gear with { Equipment = gear.Equipment with { Armor = robe } } }, OldScenes.Rules.Sheets)) { Traits = ally.Traits };
        }

        // The healed regenerates a fifth; the factor it came back with.
        void Heals(double factor, Fighter healed, Fighter? by = null)
        {
            var battle = New(by is null ? [healed, Foe()] : [healed, by, Foe()]);
            Hp(healed, 1);
            healed.Effects = [For(9, new BattleEffect.Regeneration(20, 0)) with { By = (by ?? healed).Id }];
            UntilTurnOf(battle, healed);
            Assert.Equal(Math.Floor(Math.Floor(healed.MaxHp!.Value / 5) * factor), healed.Sheet.Hp - 1);
        }

        Heals(1, Ally("mira", null, null));
        // One's own healing: the larger half of the robe alone, times the artifact's.
        Heals(1.5 * 1.1, Ally("mira", DoctorsOrders, "triage-pouch"));
        Heals(1.08, Ally("mira", null, "menders-thimble"));
        // Another's: what the healer gives, times what the healed receives.
        Heals(1.5 * 1.08, Ally("mira", null, "menders-thimble"), Ally("bo", DoctorsOrders, "menders-thimble"));
        Heals(1.25 * 1.1, Ally("mira", DoctorsOrders, "triage-pouch"), Ally("bo", null, "triage-pouch"));
        Heals(1.25 * 1.5, Ally("mira", DoctorsOrders, null), Ally("bo", DoctorsOrders, null));
        // What an inert one wears does nothing.
        Heals(1, Ally("mira", null, null), Ally("bo", DoctorsOrders, "menders-thimble", inert: true));
    }

    [Fact]
    public void ABarrierThatEndsTakesNoOtherAlong()
    {
        var (hero, foe) = (Hero(), Foe());
        var battle = New(hero, foe);
        hero.Barrier = 40;
        battle.Put(hero, For(9, new BattleEffect.TimedBarrier(30), "long"));
        battle.Put(hero, For(3, new BattleEffect.TimedBarrier(20), "short"));
        Assert.Equal(90, hero.BarrierTotal);
        // The one that ends soonest soaks first; what is left of the others stays (fault 12).
        hero.Effects = [.. hero.Effects, For(2, new BattleEffect.Poison(25), "poison")];
        var hp = hero.Sheet.Hp;
        var happened = UntilTurnOf(battle, hero);
        Assert.Contains(new HpLost("hero", 0, 25, "nature", new(CauseKind.Effect, "poison", "Test"), null), happened);
        Assert.Equal((hp, 65.0, 40.0), (hero.Sheet.Hp, hero.BarrierTotal, hero.Barrier));
        Assert.Equal("long", Assert.Single(hero.Effects).Key);
        battle.Put(hero, For(3, new BattleEffect.TimedBarrier(20), "short"));
        UntilTurnOf(battle, hero);
        Assert.Equal((65.0, 40.0), (hero.BarrierTotal, hero.Barrier));
        // More than all of them together: the rest is HP, and it counts as damage taken once.
        hero.Effects = [.. hero.Effects, For(4, new BattleEffect.Poison(70), "poison")];
        happened = UntilTurnOf(battle, hero);
        Assert.Contains(new HpLost("hero", 5, 65, "nature", new(CauseKind.Effect, "poison", "Test"), null), happened);
        Assert.Equal((hp - 5, 0.0, 5.0), (hero.Sheet.Hp, hero.BarrierTotal, hero.DamageSum));
        Assert.Equal([new DamageTaken("nature", 4)], hero.DamageHistory);
    }

    [Fact]
    public void ACureTakesAnythingHarmful()
    {
        // A poison and lost Action Points too: the old game's second list left them out (fault 9).
        var draws = new Queue<double>();
        var hero = Hero(artifacts: [Artifact("cleansing-bead"), Artifact("cleansing-bead")]);
        var battle = New(draws.Dequeue, hero, Foe());
        TimedEffect[] harmful = [For(9, new BattleEffect.TurnActionPoints(-1), "ap"), For(9, new BattleEffect.Poison(1), "poison")];
        hero.Effects = [For(9, new BattleEffect.HealingPercent(20), "good"), .. harmful, For(9, new BattleEffect.Burn(1), "curse") with { Incurable = true }];
        // The first bead fails, the second washes the second of the two; then neither draws for what can't be cured.
        draws.Enqueue(0.99);
        draws.Enqueue(0);
        draws.Enqueue(0.5);
        Assert.Contains(new EffectCured("hero", harmful[1], new(CauseKind.Item, Artifact("cleansing-bead"), "Cleansing Bead")), UntilTurnOf(battle, hero));
        Assert.Equal(["good", "ap", "curse"], hero.Effects.Select(effect => effect.Key));
        // One wash a turn.
        draws.Enqueue(0);
        draws.Enqueue(0.999);
        UntilTurnOf(battle, hero);
        Assert.Equal(["good", "curse"], hero.Effects.Select(effect => effect.Key));
        UntilTurnOf(battle, hero);
        Assert.Empty(draws);
    }

    [Fact]
    public void ACoverLiftsWithItsOwnersTurnOrItsBearersOwn()
    {
        var (hero, ally, foe) = (Hero(60), One("ally", BattleSide.Party, 50), Foe(40));
        var battle = New(hero, ally, foe);
        TimedEffect Cover(string key) => new(key, "Smoke", new BattleEffect.DefenseFlat(DefenseKeys.Evasion, 20)) { UntilTurnOf = "hero" };
        hero.Effects = [Cover("cover")];
        ally.Effects = [Cover("cover")];
        // It stays through the ally's own turn and the foe's.
        battle.EndTurn();
        Assert.Equal((ally, 1), (battle.Current, ally.Effects.Count));
        battle.EndTurn();
        Assert.Equal((foe, 1), (battle.Current, ally.Effects.Count));
        var happened = battle.EndTurn();
        Assert.Equal(hero, battle.Current);
        Assert.Equal(["hero", "ally"], happened.OfType<EffectEnded>().Select(ended => ended.Fighter));
        Assert.Empty(ally.Effects);
        // The owner fallen: with the bearer's next turn, not with another's.
        ally.Effects = [Cover("again")];
        foe.Effects = [Cover("of the foe")];
        Hp(hero, 0);
        battle.EndTurn();
        Assert.Equal((ally, 0, 1), (battle.Current, ally.Effects.Count, foe.Effects.Count));
    }

    [Fact]
    public void PushesOfTheMeterStopBeforeATurnAndAtNothing()
    {
        var hero = Hero();
        var balanced = One("balanced", BattleSide.Party);
        balanced.Sheet = balanced.Sheet with { Gear = new() { Equipment = new() { PrimaryHand = PeaceAndBalance, OffHand = PeaceAndBalance }, Items = [PeaceAndBalance] } };
        var battle = New(hero, balanced, Foe());
        foreach (var fighter in new[] { hero, balanced })
        {
            fighter.Meter = 500;
            battle.PushMeter(fighter, 200);
            Assert.Equal(700, fighter.Meter);
            battle.PushMeter(fighter, 5000);
            Assert.Equal(TurnMeter.Pushed, fighter.Meter);
        }
        battle.PushMeter(hero, -400);
        battle.PushMeter(balanced, -400);
        Assert.Equal((599, 999), (hero.Meter, balanced.Meter));
        battle.PushMeter(hero, -5000);
        Assert.Equal(0, hero.Meter);
    }

    [Fact]
    public void ABattlesStartHelpsTheLivingAndLastsWholeTurns()
    {
        var pin = Artifact("rallying-banner-pin");
        var banner = Artifact("banner-of-kings");
        var hero = Hero(artifacts: [pin, banner]);
        var (down, ally, foe) = (One("down", BattleSide.Party, 40, null, null, pin, banner), One("ally", BattleSide.Party, 40, null, null, banner), Foe());
        Hp(down, 0);
        var battle = new Battle(OldScenes.Rules, [hero, down, ally, foe]);
        var armor = battle.ValuesOf(ally).Armor;
        var began = battle.Start();
        // A fallen companion wears them for nothing, and gets nothing.
        Assert.Equal(["hero", "ally"], began.OfType<EffectBegan>().Select(one => one.Fighter));
        Assert.Equal(["hero", "ally"], began.OfType<BannerRaised>().Select(one => one.Fighter));
        Assert.Empty(down.Effects);
        // Two banners add up; the other side has none.
        var raised = began.OfType<BannerRaised>().First();
        Assert.True(raised.ArmorPercent > 0 && raised.DamagePercent > 0);
        Assert.Equal(Math.Ceiling(armor * (1 + 2 * raised.ArmorPercent / 100)), battle.ValuesOf(ally).Armor);
        Assert.Equal(2 * raised.DamagePercent, battle.ArtifactDamagePercent(ally, foe));
        Assert.Equal((0, 0, 0), (battle.ArtifactDamagePercent(foe, ally), battle.ArtifactDamagePercent(ally, hero), battle.ArtifactDamagePercent(null, foe)));
        Assert.Equal(2 * raised.DamagePercent, battle.Copy() is var copy ? copy.ArtifactDamagePercent(copy.Find("ally"), copy.Find("foe")!) : 0);
        // The Pin's turns are its bearer's first ones, all of them whole.
        var turns = began.OfType<EffectBegan>().First().Effect.Ends!.Value - 1;
        Assert.True(turns >= 1);
        for (var turn = 1; turn < turns; turn++)
            UntilTurnOf(battle, hero);
        Assert.Single(hero.Effects);
        UntilTurnOf(battle, hero);
        Assert.Empty(hero.Effects);
    }

    [Fact]
    public void ACreatureOfGluttonyStarvesWhileItBurns()
    {
        var troll = Hero(race: "troll");
        var battle = New(troll, Foe());
        Hp(troll, 50);
        troll.Effects = [For(3, new BattleEffect.Burn(1, "fire"))];
        // The burn comes after the race's gift, so it stops the next ones.
        double Fed() => UntilTurnOf(battle, troll).OfType<HpRestored>().Sum(restored => restored.Amount);
        Assert.True(Fed() > 0);
        Assert.Equal("fire", Assert.Single(troll.DamageHistory).Element);
        // It burnt last at its third turn, and starves as many turns after it as its race says.
        var lookback = (int)OldScenes.Rules.Sheets.Races["troll"].Passive.Effects.OfType<TurnStartRestorePercent>().Single().LookbackTurns;
        while (Fed() == 0)
            Assert.True(troll.Turns < 20);
        Assert.Equal(3 + lookback + 1, troll.Turns);
        // Only the last thirty wounds are remembered.
        troll.Effects = [For(99, new BattleEffect.Poison(1))];
        for (var turn = 0; turn < 35; turn++)
            UntilTurnOf(battle, troll);
        Assert.Equal(30, troll.DamageHistory.Count);
        Assert.Equal(troll.Turns, troll.DamageHistory[^1].Turn);
    }

    [Fact]
    public void ACopyHasNoDrawsAndChangesApart()
    {
        var hero = Hero(artifacts: Artifact("cleansing-bead"));
        var battle = New(() => 0, hero, Foe());
        hero.Effects = [For(9, new BattleEffect.Poison(1))];
        hero.Waiting = new(1);
        hero.Barrier = 7;
        var copy = battle.Copy();
        Assert.Equal((battle.Current!.Id, battle.ActionPoints), (copy.Current!.Id, copy.ActionPoints));
        var error = Assert.Throws<InvalidOperationException>(() => UntilTurnOf(copy, copy.Find("hero")!));
        Assert.Contains("random", error.Message);
        Assert.Equal((1, 7.0, 1.0, 0), (hero.Turns, hero.Barrier, hero.Waiting.Roots, hero.DamageHistory.Count));
        Assert.Contains(UntilTurnOf(battle, hero), one => one is EffectCured);
    }
}
