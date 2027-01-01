using System.Text.Json.Nodes;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;
using Statventure.Records;
using static Statventure.Game.Tests.ClassScenes;

namespace Statventure.Game.Tests;

/// <summary>
/// A saved battle that is broken, or names what is no longer there (GM5 step A11; <see cref="BattleState.Corrected"/>): put right
/// silently, or dropped where the old game's <c>restore</c> dropped it (combat.js 6694–6758).
/// </summary>
public class BattleStateCorrectedTests
{
    /// <summary>A hero, a friend and a foe, the hero's turn.</summary>
    static BattleState Good { get; } = Begun(Hero(), Friend(), Foe()).Battle.ToState();

    static BattleState With(int at, Func<FighterState, FighterState> change) => Good with { Fighters = [.. Good.Fighters.Select((fighter, i) => i == at ? change(fighter) : fighter)] };

    static BattleState Right(BattleState state) => state.Corrected(ElementScenes.Rules) ?? throw new InvalidOperationException("the battle was dropped");

    /// <summary>The fighter with a change, as it is put right.</summary>
    static FighterState Right(int at, Func<FighterState, FighterState> change) => Right(With(at, change)).Fighters[at];

    static TimedEffect Lasting(BattleEffect effect, int? ends = 3) => new("key", "Test", effect) { Ends = ends };

    static Reaction Of(string fighter, string attacker, double mana = 0) => new(fighter, attacker, new(CauseKind.Item, "x", "X"), 5, 10, "fire", mana);

    [Fact]
    public void ASoundStateComesOutAsItWentIn()
    {
        Assert.Equal(["hero", "friend", "foe"], Good.Fighters.Select(fighter => fighter.Id));
        Assert.Equal("hero", Good.Current);
        Assert.Null(BattleWhole.Difference(Good, Right(Good)));
    }

    // ---------- Dropped ----------

    [Fact]
    public void ABattleThatCantGoOnIsDropped()
    {
        var hero = Good.Fighters[0];
        var broken = new Dictionary<string, BattleState>
        {
            ["nobody"] = Good with { Fighters = [] },
            ["no enemy"] = Good with { Fighters = [.. Good.Fighters.Take(2)] },
            ["no hero"] = Good with { Fighters = [Good.Fighters[2]], Current = "foe" },
            ["only a hero's summon"] = With(0, one => one with { SummonedBy = "friend" }) with { Fighters = [hero with { SummonedBy = "foe" }, Good.Fighters[2]] },
            ["too many"] = Good with { Fighters = [.. Good.Fighters, .. Enumerable.Range(0, 98).Select(i => Good.Fighters[2] with { Id = $"enemy-{i}" })] },
            ["an id twice"] = With(1, one => one with { Id = "hero" }),
            ["no id"] = With(1, one => one with { Id = " " }),
            ["no name"] = With(1, one => one with { Name = "" }),
            ["no sheet"] = With(1, one => one with { Sheet = null }),
            ["called by nobody"] = With(1, one => one with { SummonedBy = "gone" }),
            ["called by itself"] = With(1, one => one with { SummonedBy = "friend" }),
            ["nobody's turn"] = Good with { Current = null },
            ["a stranger's turn"] = Good with { Current = "gone" },
            ["the turn of one who hasn't had any"] = With(0, one => one with { Turns = 0 }),
            ["the turn of one who fell"] = With(0, one => one with { Sheet = one.Sheet! with { Hp = 0 } }),
            ["the turn of what never acts"] = With(0, one => one with { Traits = one.Traits with { Inert = true } }),
            ["a meter that is no number"] = With(0, one => one with { Meter = double.NaN }),
            ["Action Points without end"] = Good with { ActionPoints = double.PositiveInfinity },
            ["a poison beyond reason"] = With(2, one => one with { Effects = [Lasting(new BattleEffect.Poison(1e16, 0, true))] }),
            ["one that comes after it"] = With(2, one => one with { Effects = [Lasting(new BattleEffect.Poison(1, 0, true)) with { Aftermath = [new(new BattleEffect.Poison(double.NaN, 0, true), 1)] }] }),
            ["a banner that is no number"] = Good with { Banners = new Dictionary<BattleSide, DefenseBanner> { [BattleSide.Party] = new(double.NaN, 1) } },
            ["a banner far below"] = Good with { Banners = new Dictionary<BattleSide, DefenseBanner> { [BattleSide.Party] = new(1, -1e16) } },
            ["a bounty that is no number"] = With(2, one => one with { Traits = one.Traits with { Bounty = one.Traits.Bounty with { SilverFactor = double.NaN } } }),
        };
        Assert.All(broken, one => Assert.True(one.Value.Corrected(ElementScenes.Rules) is null, $"{one.Key}: it goes on"));
        Assert.All(broken.Values, state => Assert.Null(Battle.Open(ElementScenes.Rules, state)));
    }

    [Fact]
    public void AsManyAsABattleHoldsGoOn() =>
        Assert.Equal(100, Right(Good with { Fighters = [.. Good.Fighters, .. Enumerable.Range(0, 97).Select(i => Good.Fighters[2] with { Id = $"enemy-{i}" })] }).Fighters.Count);

    /// <summary>One who fell in its own turn while a hero is asked about that very damage still has the turn.</summary>
    [Fact]
    public void WhoFellMayHaveTheTurnWhileAnAnswerIsWaitedFor()
    {
        var fallen = Good with { Current = "foe", Fighters = [Good.Fighters[0], Good.Fighters[1], Good.Fighters[2] with { Turns = 1, Sheet = Good.Fighters[2].Sheet! with { Hp = 0 } }, Good.Fighters[2] with { Id = "other" }] };
        Assert.Null(fallen.Corrected(ElementScenes.Rules));
        Assert.NotNull((fallen with { Answers = [Of("hero", "other")] }).Corrected(ElementScenes.Rules));
    }

    // ---------- Put right ----------

    [Fact]
    public void NumbersComeIntoTheirRange()
    {
        Assert.Equal(100, Right(Good with { ActionPoints = 5000 }).ActionPoints);
        Assert.Equal(0, Right(Good with { ActionPoints = -1 }).ActionPoints);
        // More than a turn starts with stays (fault 17).
        Assert.Equal(17, Right(Good with { ActionPoints = 17 }).ActionPoints);
        // Nobody has any before the battle begins.
        Assert.Equal(0, Right(Good with { Current = null, ActionPoints = 5, Fighters = [.. Good.Fighters.Select(fighter => fighter with { Turns = 0 })] }).ActionPoints);
        Assert.Equal((0, 1001), (Right(0, one => one with { Meter = -5 }).Meter, Right(0, one => one with { Meter = 5000 }).Meter));
        Assert.Equal((0, 1_000_000), (Right(1, one => one with { Turns = -5 }).Turns, Right(1, one => one with { Turns = int.MaxValue }).Turns));
        Assert.Equal((0, 3), (Right(1, one => one with { Turns = 3, LastLostTurn = -1 }).LastLostTurn, Right(1, one => one with { Turns = 3, LastLostTurn = 9 }).LastLostTurn));
        Assert.Equal((null, null), (Right(1, one => one with { Number = 0 }).Number, Right(1, one => one with { Number = -4 }).Number));
        Assert.Equal(4, Right(1, one => one with { Number = 4 }).Number);
        var low = Right(1, one => one with
        {
            NaturalArmor = -1, Barrier = -1, DamageSum = -1, Waiting = new(-1, -2, -3, -4), Classes = one.Classes with { Ki = -1, BloodSupplies = -1, Skills = new Dictionary<string, SkillState> { ["x"] = new(Uses: -1) } },
            Tally = one.Tally with { HitsWithoutCrit = -1, CritsInARow = -1, CountedAttacks = -1, EvadedPercent = -1, Kills = -1, Charges = new Dictionary<string, int> { ["a"] = -1, ["b"] = 2 } },
        });
        Assert.Equal((0, 0, 0, WaitingLosses.None), (low.NaturalArmor, low.Barrier, low.DamageSum, low.Waiting));
        Assert.Equal((0, 0, 0), (low.Classes.Ki, low.Classes.BloodSupplies, low.Classes.Skills["x"].Uses));
        Assert.Equal((0, 0, 0, 0, 0), (low.Tally.HitsWithoutCrit, low.Tally.CritsInARow, low.Tally.CountedAttacks, low.Tally.EvadedPercent, low.Tally.Kills));
        Assert.Equal([KeyValuePair.Create("b", 2)], low.Tally.Charges);
        // Nor so many that one more would turn them round.
        var high = Right(1, one => one with
        {
            Tally = one.Tally with { HitsWithoutCrit = int.MaxValue, CritsInARow = int.MaxValue, CountedAttacks = int.MaxValue, Kills = int.MaxValue, Charges = new Dictionary<string, int> { ["a"] = int.MaxValue } },
        }).Tally;
        Assert.Equal((1_000_000, 1_000_000, 1_000_000, 1_000_000, 1_000_000), (high.HitsWithoutCrit, high.CritsInARow, high.CountedAttacks, high.Kills, high.Charges["a"]));
        Assert.Equal((0, 0), (Right(Good with { ArmorBreaks = -3 }).ArmorBreaks, Right(Good with { Summoned = -3 }).Summoned));
    }

    [Fact]
    public void OnlyTheLastOfWhatIsRememberedStays()
    {
        var long_ = Right(1, one => one with
        {
            DamageHistory = [.. Enumerable.Range(0, 40).Select(i => new DamageTaken("fire", i))],
            Memory = new() { History = [.. Enumerable.Range(0, 40).Select(i => new Deed($"{i}", ChoiceKind.Attack, i, 0, null, 0))] },
        });
        Assert.Equal(Enumerable.Range(10, 30), long_.DamageHistory.Select(damage => damage.Turn));
        Assert.Equal(Enumerable.Range(40 - MindMemory.Remembered, MindMemory.Remembered), long_.Memory.History.Select(deed => deed.Turn));
    }

    [Fact]
    public void ASheetIsPutRightAndItsRaceMustBeKnown()
    {
        var sheet = Right(2, one => one with { Sheet = one.Sheet! with { Level = 500, Race = "no-such-race", Hp = -4, Mana = -4 } }).Sheet!;
        Assert.Equal((200, null, 0, 0), (sheet.Level, sheet.Race, sheet.Hp, sheet.Mana));
        Assert.Equal("orc", Right(2, one => one with { Sheet = one.Sheet! with { Race = "orc" } }).Sheet!.Race);
        // No more HP and Mana than the battle's maxima.
        var full = Right(2, one => one with { MaxHp = 50.5, MaxMana = 20, Sheet = one.Sheet! with { Hp = 9999, Mana = 9999 } });
        Assert.Equal((50, 20, 50.0, 20.0), (full.Sheet!.Hp, full.Sheet.Mana, full.MaxHp!.Value, full.MaxMana!.Value));
        // The one the save hands in stays as it is there, and is the one that counts.
        var handed = Good.Fighters[0].Sheet! with { Hp = 9999 };
        Assert.All(new[] { null, Good.Fighters[0].Sheet }, own =>
            Assert.Same(handed, With(0, one => one with { Sheet = own }).Corrected(ElementScenes.Rules, new Dictionary<string, ActorSheet> { ["hero"] = handed })!.Fighters[0].Sheet));
    }

    /// <summary>What is worn is carried, or a save's checks would refuse the battle and the program with it.</summary>
    [Fact]
    public void WhatIsWornIsCarried()
    {
        ActorEquipment Worn(ActorEquipment worn, params string[] pack) =>
            Right(2, one => one with { Sheet = one.Sheet! with { Gear = new() { Equipment = worn, Items = pack } } }).Sheet!.Gear!.Equipment;
        Assert.Equal(new(), Worn(new() { PrimaryHand = Sword, Armor = Plate }));
        Assert.Equal(new() { Armor = Plate }, Worn(new() { PrimaryHand = Sword, Armor = Plate }, Plate));
        // One copy for two hands, unless the weapon needs both; of two the first hand's stays.
        Assert.Equal(new() { PrimaryHand = Dagger }, Worn(new() { PrimaryHand = Dagger, OffHand = Dagger }, Dagger));
        Assert.Equal(new() { PrimaryHand = Dagger, OffHand = Dagger }, Worn(new() { PrimaryHand = Dagger, OffHand = Dagger }, Dagger, Dagger));
        Assert.Equal(new() { PrimaryHand = Greatsword, OffHand = Greatsword }, Worn(new() { PrimaryHand = Greatsword, OffHand = Greatsword }, Greatsword));
        Assert.Equal(new() { PrimaryHand = Dagger }, Worn(new() { PrimaryHand = Dagger, OffHand = Greatsword }, Dagger, Greatsword));
    }

    /// <summary>What no mod brings any more is gone from the loot and from whoever has it, its star and its slot too (GM5-150); the hero's sheet, the save's own, keeps it.</summary>
    [Fact]
    public void ItemsThatNoModBringsAnyMoreAreGone()
    {
        var gear = new ActorGear { Items = ["a-mod-armour", Dagger, "a-mod-stone", "a-mod-stone"], Favourites = ["a-mod-stone", Dagger], Equipment = new() { PrimaryHand = Dagger, Armor = "a-mod-armour" } };
        Assert.Equal(new ActorGear { Items = [Dagger], Favourites = [Dagger], Equipment = new() { PrimaryHand = Dagger } }, Right(2, one => one with { Sheet = one.Sheet! with { Gear = gear } }).Sheet!.Gear);
        Assert.Equal([Dagger, Plate], Right(Good with { Spoils = new() { Loot = [new(Dagger, "Foe"), new("a-mod-item", "Foe"), new("", "Foe"), new(Plate, "Foe")] } }).Spoils.Loot.Select(loot => loot.Item));
        var handed = Good.Fighters[0].Sheet! with { Gear = gear };
        Assert.Same(handed, Good.Corrected(ElementScenes.Rules, new Dictionary<string, ActorSheet> { ["hero"] = handed })!.Fighters[0].Sheet);
    }

    /// <summary>The season an armour brought ends with it (GM5-150): nothing else would end it. Another effect stays.</summary>
    [Fact]
    public void ASeasonGoesWithTheArmourThatBroughtIt()
    {
        TimedEffect[] both = [new("wearer-season:autumn", "Bark: Autumn", new BattleEffect.MeleeRetaliation(10, "nature")) { Unpreventable = true, Incurable = true }, Lasting(new BattleEffect.Undying(5), 99)];
        var state = With(1, one => one with { Effects = both, Tally = one.Tally with { Season = 2 } });
        var battle = Battle.Open(ElementScenes.Rules, state with { Fighters = [state.Fighters[0], state.Fighters[1] with { Meter = 1000 }, state.Fighters[2] with { Meter = 0 }] })!;
        var friend = battle.Fighters[1];
        battle.EndTurn();
        Assert.Equal((friend, null), (battle.Current, friend.Tally.Season));
        Assert.Equal(["key"], friend.Effects.Select(timed => timed.Key));
    }

    [Fact]
    public void AMaximumThatCantBeIsWorkedOutAnew()
    {
        var battle = Battle.Open(ElementScenes.Rules, With(1, one => one with { MaxHp = 0, MaxMana = -1 }))!;
        Assert.Equal((Good.Fighters[1].MaxHp, Good.Fighters[1].MaxMana), (battle.Fighters[1].MaxHp, battle.Fighters[1].MaxMana));
        // And nobody has more than that then, but the sheet that is handed in.
        foreach (var (hp, mana) in new (double?, double?)[] { (0, -1), (null, null) })
        {
            var full = Battle.Open(ElementScenes.Rules, With(1, one => one with { MaxHp = hp, MaxMana = mana, Sheet = one.Sheet! with { Hp = 9999, Mana = 9999 } }))!.Fighters[1];
            Assert.Equal((Good.Fighters[1].MaxHp, Good.Fighters[1].MaxMana), (full.Sheet.Hp, full.Sheet.Mana));
        }
        var handed = Good.Fighters[0].Sheet! with { Hp = 9999, Mana = 9999 };
        Assert.Same(handed, Battle.Open(ElementScenes.Rules, With(0, one => one with { MaxHp = null, MaxMana = null }), new Dictionary<string, ActorSheet> { ["hero"] = handed })!.Fighters[0].Sheet);
        // One without attributes has a maximum of 0, and stands all the same.
        var weak = Battle.Open(ElementScenes.Rules, With(1, one => one with { MaxHp = null, Sheet = new ActorSheet { Hp = 9, Attributes = AttributeSet.All(0) } }))!.Fighters[1];
        Assert.Equal((0, 1, true), (weak.MaxHp, weak.Sheet.Hp, weak.Alive));
        Assert.Equal((777, 0), (Battle.Open(ElementScenes.Rules, With(1, one => one with { MaxHp = 777, MaxMana = 0 }))!.Fighters[1] is var other ? (other.MaxHp, other.MaxMana) : default));
    }

    [Fact]
    public void EffectsThatAreBrokenOrUnknownAreGone()
    {
        BattleEffect status = new BattleEffect.SavedStatus("burning", 1, 1, 5);
        var kept = Right(2, one => one with
        {
            Turns = 2, Effects = [Lasting(new BattleEffect.Stun(), null), Lasting(new BattleEffect.Stun()), Lasting(new BattleEffect.SavedStatus("no-such-status", 1, 1, 1)), Lasting(status),
                Lasting(new BattleEffect.SavedStatus("frozen", 1, 1, 1), null), Lasting(new BattleEffect.TimedBarrier(0)), Lasting(new BattleEffect.TimedBarrier(4)),
                Lasting(new BattleEffect.Trap(TrapKind.Spring, 5) { Left = 0 }), Lasting(new BattleEffect.Undying(5), 99999)],
        }).Effects;
        Assert.Equal([new BattleEffect.Stun(), status, new BattleEffect.TimedBarrier(4), new BattleEffect.Undying(5)], kept.Select(timed => timed.Effect));
        Assert.Equal([3, 3, 3, 1002], kept.Select(timed => timed.Ends));
        BattleEffect Hits(int? left) => new BattleEffect.Held(new IncomingWeaponHitAlways(), left);
        Assert.Equal([Hits(2), Hits(null)], Right(2, one => one with { Effects = [Lasting(Hits(0)), Lasting(Hits(2)), Lasting(Hits(null))] }).Effects.Select(timed => timed.Effect));
        // What a spell left waiting, likewise.
        SpellPart.Damage strikes = new() { To = SpellPart.Other, Percent = 100 };
        BattleEffect Waits(int? left) => new BattleEffect.Trigger(new() { To = SpellPart.Self, At = SpellPart.Trigger.Struck, Turns = 2, Then = [strikes] }, new("fire", 10, 5, 0)) { Left = left };
        BattleEffect Charges(int? left) => new BattleEffect.Charge(new() { To = SpellPart.Self, Attacks = 3 }, new("fire", 10, 5, 0)) { Left = left };
        Assert.Equal([(2, null), (null, null), (null, 1), (null, null)], Right(2, one => one with
        {
            Effects = [Lasting(Waits(0)), Lasting(Waits(2)), Lasting(Waits(null)), Lasting(Charges(0)), Lasting(Charges(1)), Lasting(Charges(null))],
        }).Effects.Select(timed => ((timed.Effect as BattleEffect.Trigger)?.Left, (timed.Effect as BattleEffect.Charge)?.Left)));
        // Images stand for one attack at least.
        Assert.Equal([new BattleEffect.Images(50, 1)], Right(2, one => one with { Effects = [Lasting(new BattleEffect.Images(50, 0)), Lasting(new BattleEffect.Images(50, 1))] }).Effects.Select(timed => timed.Effect));
        // Stacks no more than its kind can have, and its numbers no less than none.
        var odd = (BattleEffect.SavedStatus)Right(2, one => one with { Effects = [Lasting(new BattleEffect.SavedStatus("chilled", 99, -1, -1))] }).Effects[0].Effect;
        Assert.Equal(new BattleEffect.SavedStatus("chilled", ElementScenes.Rules.Elements.Statuses["chilled"].MostStacks, 0, 0), odd);
        // How long it was put on for is none if nobody knows it, and no more than anything lasts.
        Assert.Equal([0, 3, 1000], new[] { -1, 3, 5000 }.Select(turns => ((BattleEffect.SavedStatus)Right(2, one => one with { Effects = [Lasting(new BattleEffect.SavedStatus("chilled", 1, 1, 1) { Turns = turns })] }).Effects[0].Effect).Turns));
        Assert.Equal(1, ((BattleEffect.SavedStatus)Right(2, one => one with { Effects = [Lasting(new BattleEffect.SavedStatus("burning", -1, 1, 1))] }).Effects[0].Effect).Stacks);
        // Without an end only what waits for the turn that pays for it (Shocked); a kind that did once and doesn't now has none (GM5-146).
        Assert.Equal(["shocked"], Right(2, one => one with { Effects = [Lasting(new BattleEffect.SavedStatus("shocked", 1, 1, 0), null), Lasting(status, null)] }).Effects.Select(timed => ((BattleEffect.SavedStatus)timed.Effect).Id));
        // What comes after one: not a status (none has any), and not for longer than anything lasts.
        var after = Right(2, one => one with { Effects = [Lasting(new BattleEffect.Undying(5)) with { Aftermath = [new(status, 1), new(new BattleEffect.Poison(1, 0, true), 5000)] }] }).Effects[0].Aftermath;
        Assert.Equal([1000], after.Select(one => one.Turns));
    }

    /// <summary>What goes with a barrier is gone with it, whoever bears it; what stands by itself stays (GM7 step A11).</summary>
    [Fact]
    public void WhatWentWithABarrierThatIsGoneIsOver()
    {
        int[] Left(double barrier)
        {
            TimedEffect It(string? with) => Lasting(new BattleEffect.Steadfast()) with { With = with };
            var standing = Lasting(new BattleEffect.TimedBarrier(barrier));
            var tie = Battle.TieOf("hero", standing.Key);
            var state = Right(Good with { Fighters = [.. Good.Fighters.Select((one, at) => one with { Effects = at == 0 ? [standing, It(tie), It(null)] : [It(tie), It($"foe {standing.Key}")] })] });
            return [.. state.Fighters.Select(one => one.Effects.Count)];
        }
        Assert.Equal([3, 1, 1], Left(5));
        Assert.Equal([1, 0, 0], Left(0));
    }

    /// <summary>What holds a word no check of the data's own kinds takes: it would be the whole character a save refuses.</summary>
    [Fact]
    public void WhatASavesChecksRefuseIsGone()
    {
        static BattleEffect Less(string kind) => new BattleEffect.Held(new IncomingAttackDamagePercent { Amount = -5, AttackKinds = [kind] });
        var broken = With(2, one => one with
        {
            CalledAs = Battle.StandardId, Passives = [Gives("nobody-at-all"), Gives(StandingEffect.AllAllies)],
            Effects = [Lasting(Less("shouted")), Lasting(Less("melee")), Lasting(new BattleEffect.Undying(5)) with { Aftermath = [new(Less("shouted"), 1)] }],
        });
        Assert.Equal(3, RecordChecks.Check(broken).Count);
        var good = Right(broken);
        Assert.Empty(RecordChecks.Check(good));
        Assert.Equal([StandingEffect.AllAllies], good.Fighters[2].Passives.Select(passive => passive.Effects[0].Recipient));
        Assert.Equal(["melee"], good.Fighters[2].Effects.Select(timed => ((IncomingAttackDamagePercent)((BattleEffect.Held)timed.Effect).Effect).AttackKinds[0]));

        static ClassPassive Gives(string whom) => new() { Id = "a", Name = "A", Effects = [new() { Recipient = whom, Effect = new OutgoingAttackDamagePercent { Amount = 5 } }] };
    }

    /// <summary>The weather goes by its kind's id: one the data hasn't is none, and one somebody set is over when nobody counts its turns.</summary>
    [Fact]
    public void AWeatherIsOneTheDataHasAndSomebodyCountsItsTurns()
    {
        static WeatherState Is(string? place, SetWeather? set) => new() { Place = place, Set = set };
        static WeatherState? Of(string? place, SetWeather? set, Func<FighterState, FighterState>? friend = null) => Right(With(1, friend ?? (one => one)) with { Weather = Is(place, set) }).Weather;
        var gale = new SetWeather("gale", "friend", 3);
        Assert.Equal(Is("fog", gale), Of("fog", gale));
        Assert.Equal(Is(null, gale), Of(null, gale));
        Assert.Equal(Is(null, gale), Of("no-such-weather", gale));
        Assert.Equal(Is("fog", null), Of("fog", gale with { Kind = "no-such-weather" }));
        Assert.Equal(Is("fog", null), Of("fog", gale with { By = "gone" }));
        Assert.Equal(Is("fog", null), Of("fog", gale, one => one with { Sheet = one.Sheet! with { Hp = 0 } }));
        // (As the last of its side it is the battle that is over, or as good as that: then it stays what it was.)
        var last = new SetWeather("gale", Good.Fighters.Single(one => one.Side == BattleSide.Enemies).Id, 3);
        Assert.Equal(Is("fog", last), Right(Good with
        {
            Outcome = BattleOutcome.Victory, Weather = Is("fog", last), Fighters = [.. Good.Fighters.Select(one => one.Side == BattleSide.Party ? one : one with { Sheet = one.Sheet! with { Hp = 0 } })],
        }).Weather);
        Assert.Null(Of("no-such-weather", null));
        Assert.Null(Of(null, gale with { By = "" }));
        Assert.Null(Of(null, null));
        // At most a thousand turns more, as whatever lasts.
        Assert.Equal(1004, Of(null, gale with { Ends = int.MaxValue }, one => one with { Turns = 4 })!.Set!.Ends);
        // Without any kinds, as the data has none yet, a battle has no weather.
        Assert.Null((Good with { Weather = Is("fog", gale) }).Corrected(OldScenes.Rules)!.Weather);
    }

    [Fact]
    public void ASkillsEndIsHeldAsAnEffects() =>
        Assert.Equal(1003, Right(1, one => one with { Turns = 3, Classes = one.Classes with { Skills = new Dictionary<string, SkillState> { ["x"] = new(true, int.MaxValue) } } }).Classes.Skills["x"].Ends);

    [Fact]
    public void OnlyAStandardGivesSomethingByItself()
    {
        IReadOnlyList<ClassPassive> own = [new() { Id = "a", Name = "A" }];
        Assert.Empty(Right(1, one => one with { Passives = own }).Passives);
        Assert.Equal(own, Right(1, one => one with { Passives = own, CalledAs = Battle.StandardId }).Passives);
    }

    [Fact]
    public void AnswersNobodyCanGiveAreGone()
    {
        IReadOnlyList<Reaction> Kept(params Reaction[] answers) => Right(Good with { Answers = answers }).Answers;
        Assert.Equal([Of("hero", "foe")], Kept(Of("hero", "gone"), Of("gone", "foe"), Of("hero", "foe", -1), Of("hero", "foe")));
        // The first is asked about: a hero's who can pay for it. Those after it decide themselves as their turn comes.
        Assert.Equal([Of("friend", "foe"), Of("foe", "hero")], Kept(Of("foe", "hero"), Of("hero", "foe", 9999), Of("friend", "foe"), Of("foe", "hero")));
        Assert.Equal(32, Kept([.. Enumerable.Repeat(Of("hero", "foe"), 40)]).Count);
        Assert.Equal([Of("hero", "foe")], Kept(Of("hero", "foe"), Of("hero", "gone")));
        // Not of or about one who fell.
        BattleState Fallen(int at) => With(at, one => one with { Sheet = one.Sheet! with { Hp = 0 } });
        Assert.Empty(Right(Fallen(2) with { Answers = [Of("hero", "foe")] }).Answers);
        Assert.Empty(Right(Fallen(1) with { Answers = [Of("friend", "foe")] }).Answers);
    }

    [Fact]
    public void WhatNamesNobodyIsGone()
    {
        Cause cause = new(CauseKind.Item, "x", "X");
        var state = Right(Good with
        {
            Plumes = new Dictionary<string, Plume> { ["friend"] = new("hero", 50, cause, true), ["gone"] = new("hero", 50, cause, true), ["hero"] = new("gone", 50, cause, true) },
            Page = new() { Target = "gone", EscapeChance = 400, EndedIn = "foe", Log = [.. Enumerable.Range(0, 250).Select(i => new LogLine(LineKind.Hit, $"{i}")), new(LineKind.Hit, "")] },
            Spoils = new() { Experience = -1, Silver = -1, Learned = new Dictionary<string, double> { ["hero"] = 5, ["gone"] = 5, ["friend"] = -5 } },
        });
        Assert.Equal(["friend"], state.Plumes.Keys);
        Assert.Equal((null, 100.0, null), (state.Page.Target, state.Page.EscapeChance, state.Page.EndedIn));
        Assert.Equal(Enumerable.Range(230, 20).Select(i => $"{i}"), state.Page.Log.Select(line => line.Text));
        Assert.Equal((0, 0), (state.Spoils.Experience, state.Spoils.Silver));
        Assert.Equal(["hero"], state.Spoils.Learned.Keys);
        Assert.Equal((-0.0, "foe"), (Right(Good with { Page = new() { EscapeChance = -4 } }).Page.EscapeChance, Right(Good with { Page = new() { Target = "foe" } }).Page.Target));
    }

    [Fact]
    public void TheNextOneCalledInGetsAnIdOfItsOwn()
    {
        var called = Good with { Fighters = [.. Good.Fighters, Good.Fighters[2] with { Id = "summon-7", SummonedBy = "foe" }, Good.Fighters[2] with { Id = "summon-x" }, Good.Fighters[2] with { Id = "enemy-12" }] };
        Assert.Equal((7, 9), (Right(called).Summoned, Right(called with { Summoned = 9 }).Summoned));
    }

    [Fact]
    public void ADropIsHeldToWhatCanBeCarried()
    {
        var drops = Right(2, one => one with { Traits = one.Traits with { Bounty = one.Traits.Bounty with { Drops = [new("x", 100, 5, int.MaxValue), new("y", 100, 5000, 6000)] } } }).Traits.Bounty.Drops;
        Assert.Equal([(5, 1000), (1000, 1000)], drops.Select(drop => (drop.Minimum, drop.Maximum)));
    }

    [Fact]
    public void ABattleThatIsOverHasNobodysTurnAndLootOnlyIfItWasWon()
    {
        var spoils = new BattleSpoils { Loot = [new(Dagger, "Foe")] };
        foreach (var outcome in Enum.GetValues<BattleOutcome>())
        {
            var over = Right(Good with { Outcome = outcome, Spoils = spoils, Answers = [Of("hero", "foe")], Page = new() { EndedIn = "foe" } });
            Assert.Equal("foe", over.Page.EndedIn);
            Assert.Null(Right(over with { Page = new() { EndedIn = "gone" } }).Page.EndedIn);
            Assert.Equal((null, 0.0, 0, outcome == BattleOutcome.Victory ? 1 : 0), (over.Current, over.ActionPoints, over.Answers.Count, over.Spoils.Loot.Count));
        }
    }

    // ---------- Broken at random ----------

    /// <summary>
    /// States of battles that were played, a few of their values replaced by odd ones: each is dropped or goes on, without an error and
    /// without standing still, and putting right what was put right changes nothing more.
    /// </summary>
    [Fact]
    public void WhateverIsBrokenTheBattleIsDroppedOrGoesOn()
    {
        var (opened, dropped, refused, wrong) = (0, 0, 0, new List<string>());
        foreach (var ((name, scene), number) in SeededPlay.Scenes(70).Select((one, i) => (one, i)))
        {
            var (rules, seed) = (SeededPlay.RulesOf(scene), new System.Random(number));
            var battle = SeededPlay.Start(scene, rules, seed, seed.NextDouble, TestWeatherInBattle.Of(TestWeatherInBattle.Kinds.Keys.ElementAt(number % TestWeatherInBattle.Kinds.Count)));
            for (var step = 0; step < 25 && battle.Outcome is null; step++)
            {
                SeededPlay.Choose(battle, seed, weathers: true).Do(battle);
                if (step % 4 > 0)
                    continue;
                var json = RecordSerializer.ToJson(battle.ToState());
                for (var time = 0; time < 6; time++)
                {
                    var (broken, what) = Broken(json, seed);
                    BattleState state;
                    try
                    {
                        state = RecordSerializer.FromJson<BattleState>(broken);
                    }
                    catch (RecordFormatException)
                    {
                        refused++;
                        continue;
                    }
                    try
                    {
                        if (Battle.Open(rules, state, random: seed.NextDouble) is not { } on)
                        {
                            dropped++;
                            continue;
                        }
                        opened++;
                        var good = state.Corrected(rules)!;
                        if (BattleWhole.Difference(good, good.Corrected(rules)) is { } again)
                            wrong.Add($"{name}, step {step}, {what}: put right a second time, {again}");
                        if (RecordChecks.Check(good) is [var problem, ..])
                            wrong.Add($"{name}, step {step}, {what}: refused, {problem}");
                        if (on.Waiting is null && on.Current is null && on.Outcome is null)
                            on.Start();
                        for (var more = 0; more < 10 && on.Outcome is null; more++)
                            SeededPlay.Choose(on, seed).Do(on);
                    }
                    catch (Exception error)
                    {
                        wrong.Add($"{name}, step {step}, {what}: {error.GetType().Name} {error.Message} {error.StackTrace?.Split('\n').FirstOrDefault()}");
                    }
                }
            }
        }
        Assert.True(wrong.Count == 0, $"{wrong.Count} wrong of {opened} opened, {dropped} dropped, {refused} refused\n{string.Join("\n", wrong.Take(20))}");
        Assert.InRange(opened, 300, 10_000);
        Assert.InRange(dropped, 10, 10_000);
    }

    static readonly double[] OddNumbers = [-1, 0, 1, 2, 7, 99, 1000, 123456, int.MaxValue, int.MinValue, 0.5, -0.5, 1e14, -1e14, 1e300];
    static readonly string[] OddTexts = ["", " ", "player", "enemy-1", "nobody", "summon-1", "gale"];

    // One to three values of the state, wherever they are, replaced or taken out.
    static (string Json, string What) Broken(string json, System.Random seed)
    {
        var root = JsonNode.Parse(json)!;
        var what = new List<string>();
        for (var i = 1 + seed.Next(3); i > 0; i--)
        {
            var places = new List<JsonNode>();
            Gather(root, places);
            var place = places[seed.Next(places.Count)];
            what.Add(place.GetPath());
            switch (seed.Next(5), place)
            {
                case (0, _) when place.Parent is JsonArray list:
                    list.Remove(place);
                    break;
                case (0, _) when place.Parent is JsonObject parent:
                    parent.Remove(place.GetPropertyName());
                    break;
                case (1, _) when place.Parent is JsonArray list:
                    list.Add(place.DeepClone());
                    break;
                case (_, JsonValue value) when value.GetValueKind() == System.Text.Json.JsonValueKind.Number:
                    value.ReplaceWith(OddNumbers[seed.Next(OddNumbers.Length)] is var odd && odd == Math.Floor(odd) && Math.Abs(odd) < 1e15 ? JsonValue.Create((long)odd) : JsonValue.Create(odd));
                    break;
                case (_, JsonValue value) when value.GetValueKind() == System.Text.Json.JsonValueKind.String:
                    value.ReplaceWith(OddTexts[seed.Next(OddTexts.Length)]);
                    break;
            }
            what[^1] += $" now {(place.Parent is null ? "other" : "as it was")}";
        }
        return (root.ToJsonString(), string.Join(", ", what));

        static void Gather(JsonNode node, List<JsonNode> places)
        {
            foreach (var child in node is JsonObject map ? map.Where(one => !one.Key.StartsWith('$')).Select(one => one.Value) : node is JsonArray list ? list : [])
                if (child is not null)
                {
                    places.Add(child);
                    Gather(child, places);
                }
        }
    }
}
