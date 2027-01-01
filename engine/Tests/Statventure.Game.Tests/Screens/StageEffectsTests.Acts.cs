using System.Numerics;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Forge;
using Statventure.Game.Screens.Battle;
using Statventure.Render3D;
using Statventure.Scene;
using Statventure.UI.Dom;
using static Statventure.Game.Tests.BattleScenes;

namespace Statventure.Game.Tests;

// What else is seen on the stage (GM5 step D2): blows by weapon, shots and flasks, stances, a flight, traps, masterworks, a Sparkling enemy.
public partial class StageEffectsTests
{
    static Weapon Forged(string type) => BattleSoundsTests.Forged(type);
    static Weapon Master(string key) => BattleSoundsTests.Forged(ItemRulesTests.Rules.Forge.GenerateMasterwork(key, 30, () => .5)!);
    static Cause Of(Weapon weapon) => new(CauseKind.Item, weapon.Item!.Id, weapon.Name);

    static BattleEvent[] StruckWith(Weapon weapon, string by, string whom, params BattleEvent[] then) => [new AttackBegan(by, whom, 3), new StrikeLanded(by, whom, weapon, false, false), .. then];

    static (string, StageEffect)[] Plain(params string[] names) => [.. names.Select(name => (name, Once(Seen())))];

    // What is seen of these events, whoever it is seen on, until all of it is over; what lasts is left out unless it began with them.
    static string[] SeenOf(StagedBattle b, params BattleEvent[] events)
    {
        var before = b.S.Battle.Fighters.ToDictionary(fighter => fighter.Id, fighter => On(b, fighter.Id));
        Report(b, events);
        List<string> seen = [];
        for (var i = 0; i < 400 && (!b.Stage.Idle || i < 40); i++, b.H.Frame())
            foreach (var fighter in b.S.Battle.Fighters)
                seen.AddRange(On(b, fighter.Id).Except(before[fighter.Id]).Select(name => $"{fighter.Id}: {name}"));
        Rest(b);
        b.H.Wait(1);
        return [.. seen.Distinct().Order(StringComparer.Ordinal)];
    }

    // Where a point of the stage is seen, px of the stage.
    static Vector2 SeenAt(StagedBattle b, Vector3 at) => BattleView.SeenAt(at, 1000, b.S.Q("#battle-stage").ClientHeight);

    static Vector3 PlaceOf(StagedBattle b, string id) => b.Figures.Of(id)!.Ground.World.Translation;

    static float SizeOf(StagedBattle b, string id) => b.Figures.Of(id)!.Size * b.Figures.Of(id)!.Ground.World.M11;

    static void Takes(StagedBattle b, string id, Stance stance)
    {
        b.S.Battle.Find(id)!.Effects = [new("stance", stance.ToString(), new BattleEffect.Stanced(stance)) { Ends = 99 }];
        Report(b, new StanceTaken(id, stance, 1));
        Rest(b);
        b.H.Wait(1);
        Assert.Equal(stance, b.Figures.Of(id)!.Moves.Stance);
    }

    [Fact]
    public void ABlowIsNamedAfterItsWeaponThenWhatThatStrikesLike()
    {
        var like = new Dictionary<string, string[]>
        {
            ["blade"] = ["axe", "dagger", "greataxe", "greatsword", "longsword", "zweihander"],
            ["blunt"] = ["club", "flail", "greatclub", "greathammer", "mace", "quarterstaff", "staff", "wand"],
            ["point"] = ["lance", "rapier", "spear"],
            ["shot"] = ["ballistabow", "compoundbow", "crossbow", "longbow", "shortbow", "warbow"],
        };
        Assert.Equal(ItemRulesTests.Rules.Forge.Tables.Weapons.Keys.Order(StringComparer.Ordinal), like.Values.SelectMany(types => types).Order(StringComparer.Ordinal));
        foreach (var (kind, types) in like)
            foreach (var type in types)
                Assert.Equal([$"hit-{type}", $"hit-{kind}", "hit"], StageEffects.Moments.Blow("hit", Forged(type)));
        foreach (var (natural, kind) in new[] { ("beast-claws", "claws"), ("stardragon-claws", "claws"), ("sunhorn-antlers", "point"), ("vulcanic-ram-horns", "blunt") })
            Assert.Equal([$"miss-{natural}", $"miss-{kind}", "miss"], StageEffects.Moments.Blow("miss", new(natural, "melee", 2, ItemRulesTests.Rules.NaturalWeapon(natural, 30))));
        Assert.Equal(["critical-fist", "critical"], StageEffects.Moments.Blow("critical", Blade));
        // A wand in its making, a sword in the hand.
        Assert.Equal("hit-blade", StageEffects.Moments.Blow("hit", Master("plasma-blade"))[1]);
        Assert.Equal((["flies-x", "flies-flask"], ["breaks-x", "breaks"]), (StageEffects.Moments.Flask("flies", "x"), StageEffects.Moments.Flask("breaks", "x")), (a, c) => a.Item1.SequenceEqual(c.Item1) && a.Item2.SequenceEqual(c.Item2));
        Assert.Equal(["trap-spring", "trap-spell-rune-springs", "trap-frost-glyph-catches", "trap-weighted-net-holds"], [StageEffects.Moments.Trap(TrapKind.Spring), StageEffects.Moments.Springs(TrapKind.SpellRune),
            StageEffects.Moments.Catches(TrapKind.FrostGlyph), StageEffects.Moments.Holds(TrapKind.WeightedNet)]);
    }

    [Fact]
    public void AShotFliesFromTheWeaponToItsFoeAndHasLandedWhenItIsOver()
    {
        // (It repeats and would be seen for longer: it is gone when it lands.)
        using var data = Data(("flies-shot", Again(.4, Seen(every: .1) with { Place = new(0, 1.2f, .5f), Colours = Red })), ("hit-shot", Once(Seen() with { Place = new(0, 1.2f, .5f) })), ("miss-shot", Once(Seen() with { Place = new(0, 1.2f, .5f) })));
        using var b = Fought(data);
        b.S.Session.LeaveBattle();
        b.S.Fight([b.S.Companion("ally-1", "Mira", "elf", Forged("longbow").Item!.Id), b.S.Companion("ally-2", "Osha", "goliath", Forged("longbow").Item!.Id), Enemy(1, "Bandit"), Enemy(2, "Thief"), Enemy(3, "Cutpurse")]);
        Rest(b);
        b.H.Wait(.5);
        var bow = Forged("longbow");
        float Near(string id) => b.Figures.Of(id)!.Ground.World.M11;
        Assert.InRange(MathF.Abs(Near("enemy-3") / Near("ally-1") - 1), .02f, 1);
        foreach (var (whom, lands) in new[] { ("enemy-1", true), ("enemy-3", true), ("enemy-2", false) })
        {
            Report(b, new AttackBegan("ally-1", whom, 3), lands ? new StrikeLanded("ally-1", whom, bow, false, false) : new StrikeMissed("ally-1", whom, bow, false));
            Until(b, () => b.Figures.Effects.Count > 0);
            Assert.Equal(["flies-shot"], On(b, whom));
            Assert.Empty(Qa(b, ".float-damage, .float-miss"));
            var flies = Assert.Single(Nodes(b));
            List<Vector3> way = [];
            List<Matrix4x4> drawn = [];
            for (; On(b, whom) is ["flies-shot"]; b.H.Frame())
            {
                way.Add(flies.World.Translation);
                drawn.Add(flies.Children[0].World);
            }
            // As far away as it is, it is as large.
            Assert.InRange(drawn[^1].M22 / drawn[0].M22, 1 + Math.Min(0, Near(whom) / Near("ally-1") - 1) - .005f, 1 + Math.Max(0, Near(whom) / Near("ally-1") - 1) + .005f);
            if (whom == "enemy-3")
                Assert.InRange((drawn[^1].M22 / drawn[0].M22 - 1) / (Near(whom) / Near("ally-1") - 1), (way.Count - 1f) / (way.Count + 1f) - .1f, 1.05f);
            // As it is gone the blow is there, in the same frame.
            Assert.Equal([lands ? "hit-shot" : "miss-shot"], On(b, whom));
            var (from, to, small, large) = (PlaceOf(b, "ally-1"), PlaceOf(b, whom), SizeOf(b, "ally-1"), SizeOf(b, whom));
            // From a hand before whoever shoots to right before whoever is struck, always on, and in its shooter's measure.
            Assert.InRange(way[0].X - from.X, .6f * small, 1.4f * small);
            Assert.InRange(to.X - way[^1].X, .1f, 1.2f);
            Assert.InRange(way.Count, 12, 24);
            Assert.All(way.Zip(way.Skip(1)), step => Assert.True(step.Second.X > step.First.X));
            Assert.InRange(way[^1].Z, Math.Min(from.Z, to.Z) - .01f, Math.Max(from.Z, to.Z) + .01f);
            // It points where it goes, as it is seen, the whole way; and the one that has landed as it flew.
            var goes = SeenAt(b, drawn[^1].Translation) - SeenAt(b, drawn[0].Translation);
            foreach (var one in new[] { drawn[0], drawn[^1], Nodes(b).Single().Children[0].World })
            {
                var points = SeenAt(b, one.Translation - Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitX, one))) - SeenAt(b, one.Translation);
                Assert.InRange(MathF.Abs(MathF.Atan2(points.Y, points.X) - MathF.Atan2(goes.Y, goes.X)) * 180 / MathF.PI, 0, 1.5f);
            }
            Rest(b);
            Until(b, () => b.Figures.Effects.Count == 0);
        }
        // A large one aims at the chest of a smaller one.
        Report(b, StruckWith(bow, "ally-2", "enemy-1"));
        Until(b, () => On(b, "enemy-1") is ["flies-shot"]);
        var arrow = Assert.Single(Nodes(b));
        float Chest(string id) => PlaceOf(b, id).Y + 1.2f * SizeOf(b, id);
        Assert.InRange(SizeOf(b, "ally-2") / SizeOf(b, "enemy-1"), 1.1f, 2);
        List<float> high = [];
        for (; On(b, "enemy-1") is ["flies-shot"]; b.H.Frame())
            high.Add(arrow.World.Translation.Y + 1.2f * arrow.World.M22);
        Assert.InRange(high[0] - Chest("ally-2"), -.05f, .05f);
        Assert.InRange(high[^1] - Chest("enemy-1"), -.05f, .05f);
        Rest(b);
        Until(b, () => b.Figures.Effects.Count == 0);
        // Skipped, or without movement: only that it has landed.
        b.Stage.Pace.Still = true;
        Assert.Equal(["enemy-1: hit-shot"], SeenOf(b, StruckWith(bow, "ally-1", "enemy-1")));
    }

    [Fact]
    public void AShotStopsAtItsFoeHoweverLongAFrameTakesAndSkippedItNeverLeaves()
    {
        using var data = Data(("flies-shot", Once(Seen(), new StagePart.Sparks { Effect = Dust, Burst = 1 })), ("hit-shot", Once(Seen())));
        using var b = Fought(data);
        b.S.Session.LeaveBattle();
        b.S.Fight([b.S.Companion("ally-1", "Mira", "elf", Forged("longbow").Item!.Id), Enemy(1, "Bandit")]);
        Rest(b);
        b.H.Wait(.5);
        var there = PlaceOf(b, "enemy-1").X - .3f * SizeOf(b, "enemy-1");
        foreach (var seconds in new[] { .03, .05, .07, .09, .11 })
        {
            Report(b, StruckWith(Forged("longbow"), "ally-1", "enemy-1"));
            List<float> way = [];
            for (var i = 0; i < 200 && !b.Stage.Idle; i++)
            {
                ((IUiFrameClient)b.Stage).AdvanceFrame(seconds);
                if (On(b, "enemy-1") is ["flies-shot"])
                    way.Add(Assert.Single(Nodes(b)).World.Translation.X);
            }
            Assert.NotEmpty(way);
            Assert.All(way, x => Assert.InRange(x, there - 20, there + .001f));
            b.H.Wait(1);
        }
        // Sped up nothing leaves the bow, not even what would fly on by itself.
        b.Stage.Pace.Fast = true;
        Report(b, StruckWith(Forged("longbow"), "ally-1", "enemy-1"));
        b.H.Frame();
        Assert.True(b.Stage.Idle);
        Assert.Empty(On(b, "enemy-1"));
        Assert.DoesNotContain(b.Figures.Scene!.Root.Descendants(), node => node.Name == "sparks");
    }

    [Fact]
    public void AThrownFlaskFliesInAnArcAndBreaksOnEveryoneItStrikes()
    {
        using var data = Data([("flies-flask", Once(Seen(rounds: 9) with { Place = new(0, 1.2f, .5f) })), .. Plain("breaks", "breaks-consumable-plague-bomb")]);
        using var b = Fought(data, companions: 1, enemies: 3);
        var poison = new TimedEffect("item:x", "Poison", new BattleEffect.Poison(0, 4)) { By = "player" };
        BattleEvent Threw(string item, string? at) => new ItemUsed("player", at, new(CauseKind.Item, item, item), 4);
        Report(b, Threw(Viper, "enemy-1"), new EffectBegan("enemy-1", poison), new HpLost("player", 1, 0, null, Something, null));
        Until(b, () => b.Figures.Effects.Count > 0);
        Assert.Equal(["flies-flask"], On(b, "enemy-1"));
        var flask = Assert.Single(Nodes(b));
        List<Vector3> way = [];
        for (; On(b, "enemy-1") is ["flies-flask"]; b.H.Frame())
        {
            way.Add(flask.World.Translation);
            // It isn't turned as an arrow is.
            Assert.Equal(0, Vector3.TransformNormal(Vector3.UnitX, flask.Children[0].World).Y, 4);
        }
        Assert.Equal(["breaks"], On(b, "enemy-1"));
        // (Whoever threw it is no one it strikes.)
        Assert.Empty(On(b, "player"));
        var middle = way.MaxBy(at => at.Y);
        Assert.InRange(way.IndexOf(middle), way.Count / 3, way.Count * 2 / 3);
        Assert.True(middle.Y > Math.Max(way[0].Y, way[^1].Y) + .3f, $"{way[0]} {middle} {way[^1]}");
        Rest(b);
        Until(b, () => b.Figures.Effects.Count == 0);
        // One for all of them flies to the middle one and breaks on each, also on whoever it can't harm; it has a look of its own.
        Assert.Equal(["enemy-1: breaks-consumable-plague-bomb", "enemy-2: breaks-consumable-plague-bomb", "enemy-2: flies-flask", "enemy-3: breaks-consumable-plague-bomb"],
            SeenOf(b, Threw("consumable-plague-bomb", null), new EffectBegan("enemy-1", poison), new EffectRefused("enemy-2", poison, Something), new EffectBegan("enemy-3", poison), new EffectBegan("enemy-3", poison)));
        // It takes as long as one thrown at that one alone.
        int Flies(string item, string? at, params string[] struck)
        {
            Report(b, [Threw(item, at), .. struck.Select(id => new EffectBegan(id, poison))]);
            Until(b, () => On(b, "enemy-2") is ["flies-flask"]);
            var frames = Until(b, () => On(b, "enemy-2") is not ["flies-flask"]);
            Rest(b);
            Until(b, () => b.Figures.Effects.Count == 0);
            return frames;
        }
        var far = Flies(Viper, "enemy-2", "enemy-2");
        Assert.InRange(far, 12, 24);
        Assert.Equal(far, Flies("consumable-plague-bomb", null, "enemy-1", "enemy-2", "enemy-3"));
        // A potion for somebody else isn't thrown.
        Assert.Empty(SeenOf(b, Threw(Health, "ally-1"), new HpRestored("ally-1", 5, Something, null), new EffectBegan("ally-1", poison)));
    }

    [Fact]
    public void AStanceIsSeenAsItIsTakenAndWhatItDidOfABlow()
    {
        using var data = Data(Plain("guard", "guarded", "evade", "evaded", "hit", "miss"));
        using var b = Fought(data);
        Assert.Equal(["player: guard"], SeenOf(b, new StanceTaken("player", Stance.Guard, 1)));
        // Nobody is seen to take what they have already (GM5-201).
        foreach (var stance in new[] { Stance.Guard, Stance.Evade })
            Assert.Equal((stance, ""), (stance, string.Join(" ", SeenOf(b, new StanceTaken("player", stance, 1) { Again = true }))));
        BattleEvent[] Blow(bool guarded) => [new AttackBegan("player", "enemy-1", 3), new StrikeLanded("player", "enemy-1", Blade, false, false) { Guarded = guarded }];
        BattleEvent[] miss = [new AttackBegan("player", "enemy-1", 3), new StrikeMissed("player", "enemy-1", Blade, false)];
        Assert.Equal(["enemy-1: guarded", "enemy-1: hit"], SeenOf(b, Blow(true)));
        Assert.Equal(["enemy-1: hit"], SeenOf(b, Blow(false)));
        // A miss is nobody's doing unless somebody evades.
        Assert.Equal(["enemy-1: miss"], SeenOf(b, miss));
        Takes(b, "enemy-1", Stance.Evade);
        Assert.Equal(["enemy-1: evaded", "enemy-1: miss"], SeenOf(b, miss));
        // It is seen as the leap begins, not once it is over.
        Report(b, new StanceTaken("player", Stance.Evade, 1));
        Assert.InRange(Until(b, () => On(b, "player") is ["evade"]), 1, 3);
    }

    [Fact]
    public void WhatHappensToABodyThatLeaptBackIsSeenWhereTheBodyIs()
    {
        using var data = Data([.. Plain("hit", "miss", "evaded", "trap-spring-catches"), .. new[] { "status-burning", "trap-spring", "trap-weighted-net-holds" }.Select(name => (name, Again(.4, Seen())))]);
        using var b = Fought(data);
        Takes(b, "enemy-1", Stance.Evade);
        var figure = b.Figures.Of("enemy-1")!;
        Assert.InRange(figure.Moves.Back, .5, 3);
        // (An enemy leaps to the right.)
        var place = PlaceOf(b, "enemy-1");
        var back = figure.Actor.Node!.World.Translation.X - place.X;
        Assert.InRange(back, .5f, 3);
        Vector3 Where(string name, params BattleEvent[] events)
        {
            Report(b, events);
            Until(b, () => On(b, "enemy-1").Contains(name));
            var at = Nodes(b)[On(b, "enemy-1").ToList().IndexOf(name)].World.Translation;
            Rest(b);
            b.H.Wait(1);
            return at;
        }
        var burning = Status("burning");
        Assert.Equal(place.X + back, Where("hit", Struck("player", "enemy-1")).X, 3);
        foreach (var name in new[] { "miss", "evaded" })
            Assert.Equal(place.X, Where(name, new AttackBegan("player", "enemy-1", 3), new StrikeMissed("player", "enemy-1", Blade, false)).X, 3);
        var cause = new Cause(CauseKind.Effect, "trap:Spring", "Trap");
        Assert.Equal(place.X + back, Where("trap-spring-catches", new TrapSprung("player", "enemy-1", TrapKind.Spring, cause), new HpLost("enemy-1", 9, 0, null, cause, "player")).X, 3);
        b.S.Battle.Find("enemy-1")!.Effects = [.. b.S.Battle.Find("enemy-1")!.Effects, burning, new("trap:Spring", "Spring", new BattleEffect.Trap(TrapKind.Spring, 1)), new("trap:player:net-stun", "Net", new BattleEffect.Stun())];
        b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
        b.H.Frame();
        // What lasts goes with the body, a trap waits where it was laid.
        // (The nodes of the figure come before its place's.)
        var lasting = On(b, "enemy-1").OrderBy(name => name == "trap-spring").Zip(Nodes(b)).ToDictionary(one => one.First, one => one.Second);
        Assert.Equal(["status-burning", "trap-spring", "trap-weighted-net-holds"], lasting.Keys.Order());
        Assert.All(lasting, one => Assert.Equal(one.Key == "trap-spring" ? place.X : place.X + back, one.Value.World.Translation.X, 3));
        // And back with it.
        b.S.Battle.Find("enemy-1")!.Effects = [burning];
        b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
        Rest(b);
        b.H.Wait(1.5);
        Assert.Equal((0, place.X), (figure.Moves.Back, Nodes(b).Single().World.Translation.X), (a, c) => Math.Abs(a.Item1 - c.Item1) + Math.Abs(a.Item2 - c.Item2) < 1e-3);
    }

    [Fact]
    public void WhoeverMeditatesFleesOrFailsToIsSeen()
    {
        using var data = Data(Plain("meditates", "flees", "stumbles", "fall"));
        using var b = Fought(data, companions: 2);
        Assert.Equal(["player: meditates"], SeenOf(b, new Meditated("player", 1), new ManaRestored("player", 5, Something)));
        Assert.Equal(["player: stumbles"], SeenOf(b, new EscapeTried("player", 40, false, 4)));
        // All of them run, but whoever has fallen.
        Hp(b, "ally-1", 0);
        Assert.Equal(["ally-1: fall"], SeenOf(b, new Fell("ally-1", "enemy-1")));
        Assert.Equal(["ally-2: flees", "player: flees"], SeenOf(b, new EscapeTried("player", 40, true, 4)));
    }

    /// <summary>What dazes somebody goes as they run (GM5-196), a mod's further stacks too, skipped as well; what else they bear stays with them until all of it was seen, and what dazes others with those.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhatDazesSomebodyIsntSeenAsTheyRun(bool skipped)
    {
        using var data = Data([.. new[] { "status-frozen", "status-frozen-2", "status-frozen-3", "status-burning", "trap-weighted-net-holds" }.Select(name => (name, Again(.4, Seen())))]);
        using var b = Fought(data, companions: 1);
        var elements = b.S.Rules.Elements;
        b.S.Session.LeaveBattle();
        b.S.Fight([b.S.Companion("ally-1", "Mira", "elf", null), Enemy(1, "Bandit")], rules: new(b.S.Rules.Items, b.S.Rules.Sheets)
        {
            Elements = new(elements.Statuses.ToDictionary(one => one.Key, one => one.Key == "frozen" ? one.Value with { MostStacks = 3 } : one.Value), elements.Reactions),
        });
        Rest(b);
        b.H.Wait(.5);
        TimedEffect[] all = [Status("frozen", 3), Status("burning"), new("trap:enemy-1:net-stun", "Net", new BattleEffect.Stun())];
        foreach (var id in new[] { "ally-1", "enemy-1" })
        {
            b.S.Battle.Find(id)!.Effects = all;
            Report(b, [.. all.Select(effect => new EffectBegan(id, effect))]);
        }
        Rest(b);
        string[] borne = ["status-burning", "status-frozen", "status-frozen-2", "status-frozen-3", "trap-weighted-net-holds"];
        Assert.Equal((string.Join(' ', borne), string.Join(' ', borne)), (string.Join(' ', On(b, "ally-1").Order()), string.Join(' ', On(b, "enemy-1").Order())));
        // (Somebody comes after it, so that not all of it was seen.)
        Report(b, new EscapeTried("player", 40, true, 0), new TurnBegan("player", 5));
        string[]? then = null;
        b.Stage.Show.Cued += (beat, cue, _) => then ??= beat.Kind == BeatKind.Turn ? [.. On(b, "ally-1"), "|", .. On(b, "enemy-1").Order()] : null;
        b.Stage.Pace.Fast = skipped;
        Rest(b);
        Assert.Equal(["status-burning", "|", .. borne], then);
    }

    static TimedEffect Laid(TrapKind kind) => new($"trap:{kind}", kind.ToString(), new BattleEffect.Trap(kind, 1));

    [Fact]
    public void ATrapIsSeenAsItWaitsAsItGoesOffAndWhomItCatches()
    {
        using var data = Data([("trap-spring", Again(.4, Seen())), ("trap-smoke", Again(.4, Seen())), ("trap-gravity-well", Again(.4, Seen())), ("trap-weighted-net", Again(.4, Seen())), ("trap-weighted-net-holds", Again(.4, Seen())),
            .. Plain(new[] { "spring", "smoke", "gravity-well", "weighted-net" }.SelectMany(kind => new[] { $"trap-{kind}-springs", $"trap-{kind}-catches" }).ToArray())]);
        using var b = Fought(data, companions: 1);
        var hero = b.S.Battle.Find("player")!;
        string[] SprungBy(TrapKind kind, params BattleEvent[] then)
        {
            hero.Effects = [Laid(kind)];
            Report(b, [new ItemUsed("player", null, new(CauseKind.Item, Trap, "Trap"), 3), new EffectBegan("player", Laid(kind)), .. Struck("ally-1", "enemy-2")]);
            Until(b, () => On(b, "player").Length > 0);
            Assert.False(b.Stage.Idle);
            Rest(b);
            // It waits for as long as it takes.
            b.H.Wait(1);
            Assert.Equal([StageEffects.Moments.Trap(kind)], On(b, "player"));
            hero.Effects = [];
            var cause = new Cause(CauseKind.Effect, $"trap:{kind}", "Trap");
            Report(b, [.. Struck("enemy-1", "player"), new TrapSprung("player", "enemy-1", kind, cause), .. then]);
            // It goes off where it lay: the one that waited is gone in the same moment.
            Until(b, () => On(b, "player").Contains(StageEffects.Moments.Springs(kind)));
            Assert.DoesNotContain(StageEffects.Moments.Trap(kind), On(b, "player"));
            Assert.False(b.Stage.Idle);
            List<string> seen = [];
            for (var i = 0; i < 400 && (!b.Stage.Idle || i < 40); i++, b.H.Frame())
                seen.AddRange(b.S.Battle.Fighters.SelectMany(fighter => On(b, fighter.Id).Select(name => $"{fighter.Id}: {name}")));
            b.H.Wait(1);
            return [.. seen.Distinct().Where(name => !name.EndsWith("-springs", StringComparison.Ordinal)).Order(StringComparer.Ordinal)];
        }
        Cause By(TrapKind kind) => new(CauseKind.Effect, $"trap:{kind}", "Trap");
        TimedEffect Does(string bearer, string what, BattleEffect effect) => new($"trap:{bearer}:{what}", "Trap", effect) { By = bearer };
        var hides = new BattleEffect.DefensePercent("evasion", 20);
        // It harms whoever set it off; what comes of something else besides, or of another's trap, isn't its doing.
        Assert.Equal(["enemy-1: trap-spring-catches"], SprungBy(TrapKind.Spring, new HpLost("enemy-1", 9, 0, null, By(TrapKind.Spring), "player"), new HpLost("enemy-2", 9, 0, null, Something, "player"), new EffectBegan("enemy-2", Does("ally-1", "smoke", hides))));
        Assert.Equal(["ally-1: trap-smoke-catches", "player: trap-smoke-catches"], SprungBy(TrapKind.Smoke, new EffectBegan("player", Does("player", "smoke", hides)), new EffectBegan("ally-1", Does("player", "smoke", hides))));
        Assert.Equal(["enemy-1: trap-gravity-well-catches", "enemy-2: trap-gravity-well-catches"],
            SprungBy(TrapKind.GravityWell, new LossAwaits("enemy-1", 1, ActionPointLoss.Traps, By(TrapKind.GravityWell)), new LossAwaits("enemy-2", 1, ActionPointLoss.Traps, By(TrapKind.GravityWell)), new LossAwaits("ally-1", 1, ActionPointLoss.Traps, Something)));
        // The net lies over them until they are free, however that comes.
        var net = Does("player", "net-stun", new BattleEffect.Stun());
        var foe = b.S.Battle.Find("enemy-1")!;
        foreach (var end in new BattleEvent[] { new EffectEnded("enemy-1", net), new EffectCured("enemy-1", net, Something) })
        {
            foe.Effects = [net];
            Assert.Equal(["enemy-1: trap-weighted-net-catches", "enemy-1: trap-weighted-net-holds"], SprungBy(TrapKind.WeightedNet, new EffectBegan("enemy-1", net)));
            Assert.Equal(["trap-weighted-net-holds"], On(b, "enemy-1"));
            foe.Effects = [];
            Report(b, [end, .. Struck("player", "enemy-2")]);
            Until(b, () => On(b, "enemy-1").Length == 0);
            Assert.False(b.Stage.Idle);
            Rest(b);
        }
        // Somebody stunned by anything else isn't in a net; a trap that lay there before anybody looked is there.
        foe.Effects = [new("item:x", "Stunned", new BattleEffect.Stun()), Laid(TrapKind.Spring)];
        b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
        Assert.Equal(["trap-spring"], On(b, "enemy-1"));
        // Its effect over without its going off.
        foe.Effects = [];
        Report(b, [new EffectEnded("enemy-1", Laid(TrapKind.Spring)), .. Struck("player", "enemy-2")]);
        Until(b, () => On(b, "enemy-1").Length == 0);
        Assert.False(b.Stage.Idle);
    }

    [Fact]
    public void WhatIsDoneToWhoeverStruckGoesHomeWithThem()
    {
        using var data = Data(("masterwork-keening", Once(Seen(rounds: 40))), ("trap-spring-catches", Once(Seen(rounds: 40))), ("masterwork-hellish-rebuke-acts", Once(Seen(rounds: 40))));
        using var b = Fought(data);
        var cause = new Cause(CauseKind.Effect, "trap:Spring", "Trap");
        var rebuke = ItemRulesTests.Rules.Forge.Encode(ItemRulesTests.Rules.Forge.GenerateMasterwork("hellish-rebuke", 30, () => .5)!);
        Report(b, [.. StruckWith(Master("keening"), "enemy-1", "player"), new TrapSprung("player", "enemy-1", TrapKind.Spring, cause), new HpLost("enemy-1", 9, 0, null, cause, "player"), new Reacted(new("player", "enemy-1", new(CauseKind.Item, rebuke, "Rebuke"), 24, 5, "fire", 50))]);
        Until(b, () => b.Figures.Effects.Count == 3);
        // (The figure's own two, the blow's own on the stage.)
        var place = b.Figures.Of("enemy-1")!.Ground;
        var (goes, stays) = (Nodes(b).Where(node => node.Parent == place).ToList(), Nodes(b).Single(node => node.Parent == b.Figures.Scene!.Root));
        var (begun, struck) = (place.World.Translation.X, stays.World.Translation.X);
        Assert.Equal(2, goes.Count);
        Rest(b);
        b.H.Wait(1);
        Assert.Equal(3, b.Figures.Effects.Count);
        Assert.InRange(place.World.Translation.X - begun, 1, 9);
        Assert.All(goes, node => Assert.Equal(place.World.Translation.X, node.World.Translation.X, 3));
        Assert.Equal(struck, stays.World.Translation.X, 3);
        // And is gone with them.
        b.Figures.Remove("enemy-1");
        Assert.Equal(["masterwork-keening"], On(b, "player"));
        Assert.Equal(1, b.Figures.Effects.Count);
    }

    [Fact]
    public void AMasterworkIsSeenBesideItsBlowAndInWhatItDoes()
    {
        using var data = Data(Plain("hit", "miss", "cleaved", "masterwork", "masterwork-keening", "masterwork-godforged-plate-struck", "masterwork-claw-of-beowulf-acts", "masterwork-hellish-rebuke-acts", "masterwork-seventh-cycle-gathers", "masterwork-seventh-cycle-lets-go"));
        using var b = Fought(data, companions: 1);
        var (keening, hussar, sword) = (Master("keening"), Master("winged-hussar"), Forged("longsword"));
        Assert.Equal(["enemy-1: hit", "enemy-1: masterwork-keening"], SeenOf(b, StruckWith(keening, "player", "enemy-1")));
        // One without a look of its own has the common one, a common weapon none; a miss is a miss.
        Assert.Equal(["enemy-1: hit", "enemy-1: masterwork"], SeenOf(b, StruckWith(hussar, "player", "enemy-1")));
        Assert.Equal(["enemy-1: hit"], SeenOf(b, StruckWith(sword, "player", "enemy-1")));
        Assert.Equal(["enemy-1: miss"], SeenOf(b, new AttackBegan("player", "enemy-1", 3), new StrikeMissed("player", "enemy-1", keening, false)));
        // What the same weapon does to another beside its foe; not what something else does, nor what it does to nobody.
        HpLost Loses(string whom, double amount, Cause cause) => new(whom, amount, 0, null, cause, "player");
        Assert.Equal(["enemy-1: hit", "enemy-2: cleaved"], SeenOf(b, StruckWith(sword, "player", "enemy-1", Loses("enemy-1", 5, Of(sword)), Loses("enemy-2", 5, Of(sword)))));
        Assert.Equal(["enemy-1: hit"], SeenOf(b, StruckWith(sword, "player", "enemy-1", Loses("enemy-2", 5, Of(keening)), Loses("enemy-2", 0, Of(sword)))));
        // What it lays on somebody, how it answers, what it gathers and lets go: seen on whom that concerns.
        Cause Item(string key) => new(CauseKind.Item, Key(key), key);
        string Key(string key) => ItemRulesTests.Rules.Forge.Encode(ItemRulesTests.Rules.Forge.GenerateMasterwork(key, 30, () => .5)!);
        TimedEffect Laid(string item) => new($"equipment:{item}:mark", "Mark", new BattleEffect.WeaponDamageTakenPercent(20)) { By = "player" };
        Assert.Equal(["enemy-2: masterwork-claw-of-beowulf-acts"], SeenOf(b, new EffectBegan("enemy-2", Laid(Key("claw-of-beowulf")))));
        Assert.Empty(SeenOf(b, new EffectBegan("enemy-2", Laid(sword.Item!.Id)), new EffectBegan("enemy-2", Laid(Key("keening")))));
        Assert.Equal(["enemy-2: masterwork-hellish-rebuke-acts"], SeenOf(b, new Reacted(new("player", "enemy-2", Item("hellish-rebuke"), 24, 5, "fire", 50))));
        Assert.Equal(["ally-1: masterwork-seventh-cycle-gathers"], SeenOf(b, new Charged("ally-1", 3, 7, Item("seventh-cycle"))));
        Assert.Equal(["ally-1: masterwork-seventh-cycle-lets-go"], SeenOf(b, new PowerReleased("ally-1", 200, Item("seventh-cycle"))));
        // What its wearer wears answers each blow.
        var plate = Key("godforged-plate");
        b.S.Battle.Find("enemy-1")!.Sheet = b.S.Battle.Find("enemy-1")!.Sheet with { Gear = new() { Items = [plate], Equipment = new() { Armor = plate } } };
        Assert.Equal(["enemy-1: hit", "enemy-1: masterwork-godforged-plate-struck"], SeenOf(b, StruckWith(sword, "player", "enemy-1")));
        Assert.Equal(["enemy-2: hit"], SeenOf(b, StruckWith(sword, "player", "enemy-2")));
    }

    [Fact]
    public void ASparklingEnemyIsSeenToSparkleForAsLongAsItStands()
    {
        using var data = Data(("sparkling", Again(.4, Seen())));
        using var b = Fought(data);
        var (golden, plain) = (Enemy(1, "Bandit", traits: new() { Sparkling = true }), Enemy(2, "Thief"));
        b.S.Session.LeaveBattle();
        b.S.Fight([golden, plain]);
        // From the first frame on, while the others still come.
        Assert.False(b.Stage.Idle);
        Assert.Equal((["sparkling"], []), (On(b, "enemy-1"), On(b, "enemy-2")), (a, c) => a.Item1.SequenceEqual(c.Item1) && a.Item2.SequenceEqual(c.Item2));
        Rest(b);
        b.H.Wait(1);
        Assert.Equal(["sparkling"], On(b, "enemy-1"));
        // The page is left and opens again.
        b.Stage.Close();
        b.Stage.Open();
        b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
        Assert.Equal(["sparkling"], On(b, "enemy-1"));
        // It comes while something else is to be seen yet.
        b.Stage.Clear();
        Report(b, new Meditated("player", 1));
        Assert.False(b.Stage.Idle);
        Assert.Equal(["sparkling"], On(b, "enemy-1"));
        Assert.Empty(On(b, "enemy-2"));
        Hp(b, "enemy-1", 0);
        Report(b, new Fell("enemy-1", "player"));
        Until(b, () => On(b, "enemy-1").Length == 0);
        Assert.False(b.Stage.Idle);
        // Nor does it as it lies there.
        Rest(b);
        b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
        Assert.NotNull(b.Figures.Of("enemy-1"));
        Assert.Empty(On(b, "enemy-1"));
    }
}
