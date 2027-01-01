using System.Numerics;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Forge;
using Statventure.Game.Figures;
using Statventure.Game.Screens.Battle;
using Statventure.Game.Sounds;
using Statventure.Render3D;
using Statventure.Scene;
using Statventure.Tests.Infrastructure;
using static Statventure.Game.Tests.BattleScenes;

namespace Statventure.Game.Tests;

// What the looks of step D2 do beside one another, and when what they hang on moves, is gone or was never foreseen.
public partial class StageEffectsTests
{
    [Fact]
    public void GearThatIsNotForgedYetStrikesAsTheKindItIsHeldAs()
    {
        // (The old files' enemies carry such until they come into a battle: "forge-weapon-1-longsword+rapier" may become either.)
        Weapon Unforged(string id)
        {
            var item = ItemRulesTests.Rules.Get(id)!;
            Assert.IsType<ForgePlaceholderItem>(item.Forge);
            return new(item.Name, item.Type, item.Handed ?? 1, item);
        }
        Assert.Equal(["hit-club", "hit-blunt", "hit"], StageEffects.Moments.Blow("hit", Unforged("forge-weapon-1-club")));
        Assert.Equal(["flies-shortbow", "flies-shot", "flies"], StageEffects.Moments.Blow("flies", Unforged("forge-weapon-2-shortbow")));
        Assert.Equal(["flies-crossbow", "flies-shot", "flies"], StageEffects.Moments.Blow("flies", Unforged("forge-weapon-2-crossbow")));
        Assert.Equal(["miss-longsword", "miss-blade", "miss"], StageEffects.Moments.Blow("miss", Unforged("forge-weapon-1-longsword+rapier")));
        Assert.Equal([SoundNames.BluntHits, SoundNames.PointHits, SoundNames.BladeHits], new[] { "forge-weapon-1-club", "forge-weapon-2-shortbow", "forge-weapon-1-longsword+rapier" }.Select(id => BattleSounds.HitOf(Unforged(id))));

        // An archer whose bow isn't forged shoots an arrow.
        using var data = Data(Plain("flies-shot", "hit-shot", "hit"));
        using var b = Fought(data);
        b.S.Session.LeaveBattle();
        b.S.Fight([new Fighter("enemy-1", "Bandit Archer", BattleSide.Enemies, TestEnemies.All.Single(enemy => enemy.Name == "Bandit Archer").Sheet)]);
        Rest(b);
        Assert.Equal(["player: flies-shot", "player: hit-shot"], SeenOf(b, StruckWith(b.S.Battle.LoadoutOf(b.S.Battle.Find("enemy-1")!).Primary, "enemy-1", "player")));
    }

    [Fact]
    public void BareHandsAreSeenAndHeardAsWhatTheirRaceStrikesWith()
    {
        Weapon Hands(string? strikes) => new("Unarmed", "melee", 1, null) { Strikes = strikes };
        foreach (var (strikes, look, sound) in new (string?, string, string)[] { (null, "fist", SoundNames.FistHits), ("claws", "claws", SoundNames.BladeHits), ("blunt", "blunt", SoundNames.BluntHits), ("point", "point", SoundNames.PointHits), ("blade", "blade", SoundNames.BladeHits) })
            Assert.Equal((new[] { $"hit-{look}", "hit" }, sound), (StageEffects.Moments.Blow("hit", Hands(strikes)), BattleSounds.HitOf(Hands(strikes))), (a, b) => a.Item1.SequenceEqual(b.Item1) && a.Item2 == b.Item2);
        // Of the game's races the Half-Beast's and the Lizardman's: as a wolf's claws are, and still bare hands to every rule.
        using var data = new LiveViewData(shipped: true, extra: new Dictionary<string, object>(Plain("hit-claws", "hit-fist", "hit").ToDictionary(effect => $"{StageEffect.Folder}/test/{effect.Item1}", effect => (object)effect.Item2)) { [$"{StageDrawing.Folder}/three"] = Three });
        using var b = Fought(data, companions: 1);
        foreach (var (race, look) in new[] { ("half-beast", "hit-claws"), ("lizardman", "hit-claws"), ("human", "hit-fist") })
        {
            var ally = b.S.Battle.Find("ally-1")!;
            ally.Sheet = ally.Sheet with { Race = race, Gear = new() };
            var loadout = b.S.Battle.LoadoutOf(ally);
            Assert.Equal((true, 1, race == "half-beast" ? "Claws" : "Unarmed"), (loadout.Primary.Unarmed, loadout.Cost, loadout.Primary.Name));
            Assert.Equal([$"enemy-1: {look}"], SeenOf(b, StruckWith(loadout.Primary, "ally-1", "enemy-1")));
            Rest(b);
            b.H.Wait(1);
        }
    }

    /// <summary>
    /// What a battle shows and sounds is in the log, each thing once, and whoever falls or rises again, each time: what the end-to-end
    /// run knows a battle in the real program by.
    /// </summary>
    [Fact]
    public void WhatIsSeenAndHeardIsInTheLogTheFirstTime()
    {
        using var data = Data(("hit", Once(Seen())), ("miss", Once(Seen())));
        using var b = Fought(data);
        var lines = GameTesting.CaptureLog(() =>
        {
            for (var i = 0; i < 2; i++)
            {
                Report(b, Struck("player", "enemy-1"));
                Rest(b);
                b.H.Wait(1);
            }
            // Skipped, nothing is seen; the sound of what came of it is there.
            Report(b, new AttackBegan("player", "enemy-1", 3), new StrikeMissed("player", "enemy-1", Blade, false));
            b.Stage.Show.Skip();
            b.H.Wait(1);
        });
        Assert.Equal(["heard: hit-fist", "heard: miss", "heard: step", "seen: hit"], Told(lines).Order(StringComparer.Ordinal));

        lines = GameTesting.CaptureLog(() =>
        {
            for (var i = 0; i < 2; i++)
                Report(b, new RoseAgain("player", 3, new(CauseKind.Item, "consumable-phoenix-tonic", "Phoenix Tonic")), new Fell("player", "enemy-1"));
            b.Stage.Show.Skip();
        });
        Assert.Equal(["rises again: You", "falls: You", "rises again: You", "falls: You"], Told(lines).Where(line => !line.StartsWith("heard: ", StringComparison.Ordinal)));

        static IEnumerable<string> Told(IEnumerable<string> lines) => lines.Where(line => line.Contains("[Stage]")).Select(line => line[(line.IndexOf(']') + 2)..]);
    }

    [Fact]
    public void ATrapWaitsWhereItWasLaidWhileItsBearerIsAway()
    {
        using var data = Data([("trap-spring", Again(.4, Seen())), ("status-burning", Again(.4, Seen())), .. Plain("trap-spring-springs")]);
        using var b = Fought(data, companions: 1);
        b.S.Battle.Find("player")!.Effects = [Laid(TrapKind.Spring)];
        Report(b);
        b.H.Wait(.5);
        var (home, trap) = (PlaceOf(b, "player"), Nodes(b).Single());
        b.S.Battle.Find("player")!.Effects = [Laid(TrapKind.Spring), Status("burning")];
        Report(b);
        var fire = Nodes(b).Single(node => node != trap);
        Assert.Equal((home, SizeOf(b, "player")), (trap.World.Translation, trap.World.M22));
        // Along the stage to a foe and back, a step aside from a blow, a flight: what burns goes with them, the trap doesn't.
        float Farthest(params BattleEvent[] events)
        {
            var far = 0f;
            Report(b, events);
            for (var i = 0; i < 400 && (!b.Stage.Idle || i < 200); i++, b.H.Frame())
            {
                far = Math.Max(far, Vector3.Distance(PlaceOf(b, "player"), home));
                Assert.Equal(home, trap.World.Translation);
                Assert.Equal(PlaceOf(b, "player"), fire.World.Translation);
            }
            return far;
        }
        Assert.InRange(Farthest(Struck("player", "enemy-1")), 1, 20);
        Assert.InRange(Farthest(new AttackBegan("enemy-1", "player", 3), new StrikeMissed("enemy-1", "player", Blade, false)), .05f, 1);
        Assert.InRange(Farthest(new EscapeTried("player", 40, true, 4)), 1, 20);
        Assert.Equal(["status-burning", "trap-spring"], On(b, "player").Order());
        // It is gone with its bearer.
        b.Figures.Remove("player");
        Assert.Empty(Nodes(b));
    }

    /// <summary>Whoever falls beside its foe, by what answered its blow, comes to lie a little aside: the dust rises there.</summary>
    [Fact]
    public void TheDustOfAFallIsWhereTheBodyComesToLie()
    {
        using var data = Data(Plain("fall"));
        using var b = Fought(data);
        var home = PlaceOf(b, "enemy-1");
        Hp(b, "enemy-1", 0);
        Report(b, [.. Struck("enemy-1", "player"), new Fell("enemy-1", "player")]);
        Until(b, () => On(b, "enemy-1") is ["fall"]);
        var struck = PlaceOf(b, "enemy-1");
        Assert.True(Vector3.Distance(struck, home) > 1);
        var frames = 0;
        for (; On(b, "enemy-1") is ["fall"]; b.H.Frame(), frames++)
            Assert.Equal(PlaceOf(b, "enemy-1"), Nodes(b).Single().World.Translation);
        Assert.True(frames > 3 && Vector3.Distance(struck, PlaceOf(b, "enemy-1")) > .1f);
    }

    [Fact]
    public void AFlaskThatDoesNothingBreaksAllTheSame()
    {
        // (Of a mod's poison every chance may fail; it was thrown nevertheless.)
        using var data = Data(Plain("flies-flask", "breaks"));
        using var b = Fought(data);
        Assert.Equal(["enemy-1: breaks", "enemy-1: flies-flask"], SeenOf(b, new ItemUsed("player", "enemy-1", new(CauseKind.Item, Viper, Viper), 4)));
        // One for all of them that finds nobody flies nowhere.
        Assert.Empty(SeenOf(b, new ItemUsed("player", null, new(CauseKind.Item, "consumable-plague-bomb", "Bomb"), 4)));
    }

    [Fact]
    public void EverythingOfOneMomentIsSeenAndNothingOfItStays()
    {
        string[] once = ["critical", "guarded", "masterwork-hellish-rebuke", "masterwork-hellish-rebuke-acts", "masterwork-godforged-plate-struck", "trap-spring-springs", "trap-spring-catches", "fall", "status-burning-acts", "reaction-steam"];
        using var data = Data([.. Plain(once), .. new[] { "trap-spring", "status-burning", "lies" }.Select(name => (name, Again(.4, Seen())))]);
        using var b = Fought(data);
        var (hero, foe) = (b.S.Battle.Find("player")!, b.S.Battle.Find("enemy-1")!);
        string Key(string key) => ItemRulesTests.Rules.Forge.Encode(ItemRulesTests.Rules.Forge.GenerateMasterwork(key, 30, () => .5)!);
        hero.Sheet = hero.Sheet with { Gear = new() { Items = [Key("godforged-plate")], Equipment = new() { Armor = Key("godforged-plate") } } };
        (hero.Effects, foe.Effects) = ([Laid(TrapKind.Spring), Status("burning")], [Status("burning")]);
        Report(b);
        b.H.Wait(.2);
        Assert.Equal((2, 1), (On(b, "player").Length, On(b, "enemy-1").Length));
        // A critical blow with a masterwork on a hero on guard, whose trap bites and whose armor answers; both fall of it.
        var trap = new Cause(CauseKind.Effect, "trap:Spring", "Trap");
        (hero.Effects, foe.Effects) = ([], []);
        Hp(b, "player", 0);
        Hp(b, "enemy-1", 0);
        Report(b, new AttackBegan("enemy-1", "player", 3), new StrikeLanded("enemy-1", "player", Master("hellish-rebuke"), false, true) { Guarded = true }, new HpLost("player", 5, 0, null, Something, "enemy-1"),
            new ElementsReacted("enemy-1", "player", new Cause(CauseKind.Effect, "steam", "Steam"), ["burning"], 0), new HpLost("player", 2, 0, null, new(CauseKind.Effect, "status:burning", "Burning"), "enemy-1"),
            new Reacted(new("player", "enemy-1", new(CauseKind.Item, Key("hellish-rebuke"), "Rebuke"), 24, 5, "fire", 50)), new TrapSprung("player", "enemy-1", TrapKind.Spring, trap), new HpLost("enemy-1", 9, 0, null, trap, "player"),
            new Fell("enemy-1", "player"), new Fell("player", "enemy-1"));
        Until(b, () => On(b, "player").Contains("critical"));
        Assert.Equal(["critical", "fall", "guarded", "lies", "masterwork-godforged-plate-struck", "masterwork-hellish-rebuke", "reaction-steam", "status-burning-acts", "trap-spring-springs"], On(b, "player").Order(StringComparer.Ordinal));
        Assert.Equal(["fall", "masterwork-hellish-rebuke-acts", "trap-spring-catches"], On(b, "enemy-1").Order(StringComparer.Ordinal));
        Assert.Equal(12, Nodes(b).Count);
        // The one who fell for good is gone in the end; of all of it only the hero lying there is left.
        Rest(b);
        b.H.Wait(5);
        Assert.Null(b.Figures.Of("enemy-1"));
        Assert.Equal((["lies"], 1, 1), (On(b, "player"), Nodes(b).Count, b.Figures.Effects.Count), (a, c) => a.Item1.SequenceEqual(c.Item1) && (a.Item2, a.Item3) == (c.Item2, c.Item3));
    }

    [Theory, InlineData("shooter"), InlineData("target"), InlineData("closed"), InlineData("left"), InlineData("fast"), InlineData("still"), InlineData("skipped")]
    public void WhateverHappensWhileAnArrowFliesNothingOfItStays(string what)
    {
        using var data = Data(("flies-shot", Once(Seen(rounds: 9), new StagePart.Sparks { Effect = Dust, Rate = 60, Lasts = 5 })), ("hit-shot", Once(Seen())));
        using var b = Fought(data);
        b.S.Session.LeaveBattle();
        b.S.Fight([b.S.Companion("ally-1", "Mira", "elf", Forged("longbow").Item!.Id), Enemy(1, "Bandit"), Enemy(2, "Thief")]);
        Rest(b);
        b.H.Wait(.5);
        Report(b, StruckWith(Forged("longbow"), "ally-1", "enemy-1"));
        Until(b, () => On(b, "enemy-1") is ["flies-shot"]);
        b.H.Wait(.05);
        Assert.Equal(["flies-shot"], On(b, "enemy-1"));
        // Whether it has struck is seen where somebody is left to see it on.
        var lands = what is "shooter" or "still";
        switch (what)
        {
            case "shooter" or "target":
                b.Figures.Remove(what == "shooter" ? "ally-1" : "enemy-1");
                break;
            case "closed":
                b.Stage.Close();
                break;
            case "left":
                b.S.Session.LeaveBattle();
                b.Stage.Clear();
                break;
            case "fast":
                b.Stage.Pace.Fast = true;
                break;
            case "still":
                b.Stage.Pace.Still = true;
                break;
            case "skipped":
                b.Stage.Show.Skip();
                break;
        }
        var landed = false;
        for (var i = 0; i < 90; i++)
        {
            b.H.Frame();
            landed |= On(b, "enemy-1").Contains("hit-shot");
            Assert.True(!On(b, "enemy-1").Contains("flies-shot") || what is "shooter" or "target" && i < 30, $"{what}: still flying after {i}");
        }
        Assert.Equal(lands, landed);
        Assert.Equal(0, b.Figures.Effects.Count);
        if (b.Figures.Scene is { } scene)
            Assert.DoesNotContain(scene.Root.Descendants(), node => node.Name is "effect" or "sparks");
        // Another one flies as if nothing had been.
        if (what is not ("closed" or "fast" or "still" or "target" or "shooter" or "left"))
            Assert.Equal(["enemy-2: flies-shot", "enemy-2: hit-shot"], SeenOf(b, StruckWith(Forged("longbow"), "ally-1", "enemy-2")));
    }

    [Fact]
    public void TwoTrapsOfOneBlowEachCatchWhomTheyCatch()
    {
        // (A Spring Trap goes off, then the Sentry Trap of whoever was struck: Battle.Traps.cs. The first may be a companion's.)
        using var data = Data(Plain("trap-spring-springs", "trap-spring-catches", "trap-sentry-springs", "trap-sentry-catches", "trap-smoke-springs", "trap-smoke-catches"));
        using var b = Fought(data, companions: 1);
        Cause By(TrapKind kind) => new(CauseKind.Effect, $"trap:{kind}", "Trap");
        HpLost Bites(TrapKind kind, string bearer) => new("enemy-1", 9, 0, null, By(kind), bearer);
        Assert.Equal(["ally-1: trap-spring-springs", "enemy-1: trap-sentry-catches", "enemy-1: trap-spring-catches", "player: trap-sentry-springs", "player: trap-smoke-catches", "player: trap-smoke-springs"],
            SeenOf(b, [.. Struck("enemy-1", "player"), new TrapSprung("ally-1", "enemy-1", TrapKind.Spring, By(TrapKind.Spring)), Bites(TrapKind.Spring, "ally-1"), new TrapSprung("player", "enemy-1", TrapKind.Sentry, By(TrapKind.Sentry)), Bites(TrapKind.Sentry, "player"),
                new TrapSprung("player", "enemy-1", TrapKind.Smoke, By(TrapKind.Smoke)), new EffectBegan("player", new("trap:player:smoke", "Smoke", new BattleEffect.DefensePercent("evasion", 20)))]));
    }

    [Fact]
    public void AMissWasEvadedByWhoeverStoodSoThoughTheBattleHasGoneOn()
    {
        using var data = Data(Plain("miss", "evaded"));
        using var b = Fought(data);
        Takes(b, "enemy-1", Stance.Evade);
        BattleEvent[] miss = [new AttackBegan("player", "enemy-1", 3), new StrikeMissed("player", "enemy-1", Blade, false)];
        // Its next turn has begun meanwhile, as is seen after this.
        b.S.Battle.Find("enemy-1")!.Effects = [];
        Assert.Equal(["enemy-1: evaded", "enemy-1: miss"], SeenOf(b, [.. miss, new TurnBegan("enemy-1", 4)]));
        b.S.Battle.Find("enemy-1")!.Effects = [new("stance", "Evade", new BattleEffect.Stanced(Stance.Evade)) { Ends = 99 }];
        Assert.Equal(["enemy-1: miss"], SeenOf(b, miss));
    }

    [Fact]
    public void WhoeverHasNotComeYetShowsNoTrapEither()
    {
        using var data = Data(("trap-spring", Again(.4, Seen())));
        using var b = Fought(data);
        b.S.Session.LeaveBattle();
        b.S.Fight([new Fighter("pet", "Grey Wolf", BattleSide.Party, Enemy(9, "").Sheet) { SummonedBy = "player" }, Enemy(1, "Bandit")]);
        b.S.Until("player");
        Rest(b);
        b.S.Battle.Find("pet")!.Effects = [Laid(TrapKind.Spring)];
        b.Stage.Clear();
        Report(b, [.. Struck("player", "enemy-1"), new Summoned("pet", "player", Something), new EffectBegan("pet", Laid(TrapKind.Spring))]);
        Assert.True(b.Figures.Of("pet")!.Hidden && b.Figures.Of("pet")!.Home.Hidden);
        Until(b, () => On(b, "pet") is ["trap-spring"]);
        Assert.False(b.Figures.Of("pet")!.Hidden || b.Figures.Of("pet")!.Home.Hidden);
        // It grows as its bearer does.
        Assert.Equal(b.Figures.Of("pet")!.Ground.World.M22, b.Figures.Of("pet")!.Home.World.M22);
        Rest(b);
    }

    [Fact]
    public void AModsEntryOfAnotherKindOrNoneTakesNothingElseAway()
    {
        var nothing = new StageEffect { Parts = [new StagePart.Drawn { Drawing = "gone", Every = .1 }], StillAt = .1, StillFor = .5 };
        using var data = Data(("hit", Once(Seen())), ("hit-blunt", Once(new StagePart.Tint { Colour = "blunt", Lasts = .1, Share = .5f })), ("hit-point", Again(.2, Seen())), ("hit-claws", nothing), ("trap-spring", Once(Seen())), ("flies-shot", Again(.4)), ("hit-shot", nothing));
        using var b = Fought(data);
        // One that can't be shown is as if it weren't there: the plainer one is seen.
        Assert.Equal(["enemy-1: hit"], SeenOf(b, StruckWith(Forged("mace"), "player", "enemy-1")));
        // One without its drawing is over at once.
        Assert.Empty(SeenOf(b, StruckWith(new("Claws", "melee", 2, ItemRulesTests.Rules.NaturalWeapon("beast-claws", 30)), "player", "enemy-1")));
        // A blow that repeats is seen until all is shown, not for ever.
        Assert.Equal(["enemy-1: hit-point"], SeenOf(b, StruckWith(Forged("spear"), "player", "enemy-1")));
        // A trap that doesn't repeat is seen as it is laid, and then no more though it waits on.
        b.S.Battle.Find("player")!.Effects = [Laid(TrapKind.Spring)];
        Assert.Equal(["player: trap-spring"], SeenOf(b, new ItemUsed("player", null, new(CauseKind.Item, Trap, "Trap"), 3), new EffectBegan("player", Laid(TrapKind.Spring))));
        b.H.Wait(1);
        Assert.Empty(Nodes(b));
        Assert.Equal(0, b.Figures.Effects.Count);
    }

    [Fact]
    public void WithoutMovementWhoeverEvadedIsSeenToHaveAndAShotOnlyLands()
    {
        using var data = Data(Plain("miss", "evaded", "flies-flask", "breaks", "guarded", "critical", "masterwork"));
        using var b = Fought(data);
        b.Stage.Pace.Still = true;
        Takes(b, "enemy-1", Stance.Evade);
        Assert.Equal(["enemy-1: evaded", "enemy-1: miss"], SeenOf(b, new AttackBegan("player", "enemy-1", 3), new StrikeMissed("player", "enemy-1", Blade, false)));
        Assert.Equal(["enemy-1: breaks"], SeenOf(b, new ItemUsed("player", "enemy-1", new(CauseKind.Item, Viper, Viper), 4)));
        Assert.Equal(["enemy-2: critical", "enemy-2: guarded", "enemy-2: masterwork"], SeenOf(b, new AttackBegan("player", "enemy-2", 3), new StrikeLanded("player", "enemy-2", Master("winged-hussar"), false, true) { Guarded = true }));
    }

    [Fact]
    public void ASparklingEnemyThatRisesAgainSparklesAgain()
    {
        using var data = Data(("sparkling", Again(.4, Seen())));
        using var b = Fought(data);
        b.S.Session.LeaveBattle();
        b.S.Fight([Enemy(1, "Bandit", traits: new() { Sparkling = true }), Enemy(2, "Thief")]);
        Rest(b);
        Report(b, new Fell("enemy-1", "player"), new RoseAgain("enemy-1", 20, Something));
        Until(b, () => On(b, "enemy-1").Length == 0);
        Rest(b);
        Assert.Equal(["sparkling"], On(b, "enemy-1"));
        // Whoever joins them later sparkles from the moment it comes.
        b.H.Wait(1);
        Assert.Single(Nodes(b));
    }

    [Fact]
    public void OfAWholeBattleOnlyWhatTheBattleHasIsLeftAfterEachAction()
    {
        using var data = new LiveViewData(shipped: true);
        using var b = new StagedBattle(gpu.Device, data: data);
        b.Fight(0, 1);
        Rest(b);
        HashSet<string> seen = [];
        foreach (var (name, scene) in SeededPlay.Scenes(1).Where(one => one.Name is "battle-items both-sentry-trap-spell-rune-trap" or "battle-turns mixed-19"))
        {
            var seed = SeededPlay.SeedOf(name);
            var (random, draws) = (new System.Random(seed), new System.Random(seed + 1));
            var battle = SeededPlay.Start(scene, SeededPlay.RulesOf(scene), random, draws.NextDouble);
            // (Whoever is on the hero's side has laid every trap.)
            foreach (var fighter in battle.Fighters.Where(fighter => fighter.Side == BattleSide.Party))
                fighter.Effects = [.. fighter.Effects, .. Enum.GetValues<TrapKind>().Select(kind => Laid(kind) with { Effect = new BattleEffect.Trap(kind, 10, 500) })];
            b.Stage.Clear();
            b.Stage.Render(battle, null, battle.Current);
            for (var action = 0; action < 30 && battle.Outcome is null; action++)
            {
                var (what, act) = SeededPlay.Choose(battle, random);
                b.Stage.Report(battle, act(battle));
                b.Stage.Render(battle, null, battle.Current);
                for (var i = 0; i < 4000 && !b.Stage.Idle; i++)
                {
                    b.H.Frame();
                    seen.UnionWith(battle.Fighters.SelectMany(fighter => On(b, fighter.Id)));
                }
                b.H.Wait(1.5);
                // (Whoever fell lies there a while and fades.)
                for (var i = 0; i < 600 && battle.Fighters.Any(fighter => fighter is { Alive: false, IsHero: false } && b.Figures.Of(fighter.Id) is not null); i++)
                    b.H.Frame();
                foreach (var fighter in battle.Fighters.Where(fighter => b.Figures.Of(fighter.Id) is not null))
                {
                    // (What stuns whoever has the turn is seen once it is over: GM5-200.)
                    var acts = fighter == battle.Current;
                    Assert.Equal((fighter.Id, fighter.Stunned && !acts), (fighter.Id, b.Figures.Of(fighter.Id)!.Moves.Stunned));
                    var lasts = !fighter.Alive ? fighter.IsHero ? ["lies"] : [] : fighter.Effects.Where(timed => !acts || !timed.Effect.Of<BattleEffect.Stun>().Any()).SelectMany(timed => timed.Effect switch
                    {
                        BattleEffect.Status status => Enumerable.Range(1, status.Stacks).Select(stack => StageEffects.Moments.Status(status.Id, stack)),
                        BattleEffect.Trap trap => [StageEffects.Moments.Trap(trap.Kind)],
                        BattleEffect.Stun when timed.Key.StartsWith("trap:", StringComparison.Ordinal) => ["trap-weighted-net-holds"],
                        _ => Enumerable.Empty<string>(),
                    }).Distinct().Where(one => data.Data.Exists($"{StageEffect.Folder}/{one}")).Concat(fighter.Traits.Sparkling ? ["sparkling"] : []);
                    Assert.True(lasts.Order(StringComparer.Ordinal).SequenceEqual(On(b, fighter.Id).Order(StringComparer.Ordinal)), $"{name}, action {action} ({what}): {fighter.Id} shows {string.Join(", ", On(b, fighter.Id))}");
                }
                Assert.Equal(b.Figures.Effects.Count, Nodes(b).Count);
            }
        }
        // (It was more than blows.)
        string[] among = ["breaks", "trap-spring", "trap-spring-springs", "trap-sentry-catches", "trap-weighted-net-holds"];
        Assert.True(seen.IsSupersetOf(among), string.Join(", ", seen));
        b.Stage.Clear();
        Assert.Equal((0, 0), (b.Figures.Effects.Count, b.Figures.Scene is { } left ? left.Root.Descendants().Count(node => node.Name == "effect") : 0));
    }

    /// <summary>With their newer clips on (GM5-92, GM5-144): what is seen of whoever gets up, and of a thrust with both hands.</summary>
    [Fact]
    public void WhatWaitsAtTheirPlaceIsThereAgainOnceWhoeverIsRaisedStands()
    {
        using var data = new LiveViewData(shipped: true, extra: new Dictionary<string, object>(Plain("rises", "trap-spring-springs", "hit").Append(("trap-spring", Again(.4, Seen()))).Append(("status-burning", Again(.4, Seen()))).Append(("lies", Again(.4, Seen())))
            .ToDictionary(effect => $"{StageEffect.Folder}/test/{effect.Item1}", effect => (object)effect.Item2)) { [$"{StageDrawing.Folder}/three"] = Three, [LiveHeroViews.ClipsPath] = NewerClips.Library });
        using var b = Fought(data, companions: 1);
        b.Figures.Newer.Add(BattleFigure.GetsUp);
        var ally = b.S.Battle.Find("ally-1")!;
        ally.Effects = [Laid(TrapKind.Spring), Status("burning")];
        Report(b);
        Assert.Equal(["status-burning", "trap-spring"], On(b, "ally-1").Order());
        var home = PlaceOf(b, "ally-1");
        // They fall beside a foe; the trap goes with its bearer's life, the rules may keep it for whoever rises.
        Hp(b, "ally-1", 0);
        Report(b, [.. Struck("ally-1", "enemy-1"), new Fell("ally-1", "enemy-1")]);
        Rest(b);
        b.H.Wait(1.5);
        Assert.Equal(["lies"], On(b, "ally-1"));
        // (Whoever falls beside its foe lies there: GM5-176.)
        var there = PlaceOf(b, "ally-1");
        Assert.True(Vector3.Distance(home, there) > 1);
        Assert.Equal(there, Nodes(b).Single().World.Translation);
        Hp(b, "ally-1", 100);
        // Whoever strikes them waits until they stand, and sets it off then.
        Report(b, [new RoseAgain("ally-1", 100, Something), .. Struck("enemy-1", "ally-1"), new TrapSprung("ally-1", "enemy-1", TrapKind.Spring, new(CauseKind.Effect, "trap:Spring", "Trap"))]);
        Until(b, () => On(b, "ally-1") is ["rises"]);
        Assert.Equal(there, Nodes(b).Single().World.Translation);
        for (var i = 0; i < 60; i++, b.H.Frame())
            Assert.DoesNotContain(On(b, "ally-1"), name => name is "hit" or "trap-spring-springs");
        Assert.False(b.Figures.Of("ally-1")!.Moves.Fallen);
        Until(b, () => On(b, "ally-1").Contains("trap-spring-springs"));
        Assert.Equal(home, Nodes(b)[On(b, "ally-1").ToList().IndexOf("trap-spring-springs")].World.Translation);
        // At rest they have what the battle says, at their place and once.
        Rest(b);
        b.H.Wait(1.5);
        Assert.Equal(["status-burning", "trap-spring"], On(b, "ally-1").Order());
        Assert.Equal(2, Nodes(b).Count);
        Assert.All(Nodes(b), node => Assert.Equal(home.X, node.World.Translation.X, 3));
    }

    [Fact]
    public void AThrustWithBothHandsReachesItsFoeAndIsSeenAsOneAlsoWithGearThatIsNotForged()
    {
        using var data = new LiveViewData(shipped: true, extra: new Dictionary<string, object>(Plain("hit-point", "hit").ToDictionary(effect => $"{StageEffect.Folder}/test/{effect.Item1}", effect => (object)effect.Item2)) { [$"{StageDrawing.Folder}/three"] = Three, [LiveHeroViews.ClipsPath] = NewerClips.Library });
        using var b = Fought(data, companions: 1);
        b.Figures.Newer.Add(WeaponMoves.BothHandsThrust);
        var ally = b.S.Battle.Find("ally-1")!;
        foreach (var (weapon, clip) in new[] { (Forged("lance").Item!.Id, WeaponMoves.BothHandsThrust), ("forge-weapon-2-lance", WeaponMoves.BothHandsThrust), (Forged("spear").Item!.Id, WeaponMoves.BothHandsThrust), ("forge-weapon-1-longsword+rapier", "swing"), ("forge-weapon-2-greatsword", "swing-two-handed") })
        {
            ally.Sheet = ally.Sheet with { Gear = new() { Items = [weapon], Equipment = new() { PrimaryHand = weapon } } };
            var held = b.S.Battle.LoadoutOf(ally).Primary;
            Assert.Equal(clip, BattleBeat.MovesOf(b.S.Battle, ally, thrusts: true).Attack);
            Report(b, StruckWith(held, "ally-1", "enemy-1"));
            var looks = clip == WeaponMoves.BothHandsThrust ? "hit-point" : "hit";
            Until(b, () => On(b, "enemy-1") is [var name] && name == looks);
            // As the blow lands, its point is at the foe: whoever strikes stands as far off as that reaches.
            var (from, to) = (b.Figures.Of("ally-1")!, b.Figures.Of("enemy-1")!);
            var apart = SeenAt(b, PlaceOf(b, "enemy-1")).X - SeenAt(b, PlaceOf(b, "ally-1")).X;
            Assert.InRange(apart / (BattleView.Metre * from.Place.Scale) - BattleStage.ReachOf(clip), -.05f, .05f);
            Assert.True(to.Place.At.X > from.Place.At.X);
            Rest(b);
            b.H.Wait(1);
        }
        Assert.True(BattleStage.ReachOf(WeaponMoves.BothHandsThrust) > BattleStage.ReachOf("swing-two-handed"));
    }
}
