using System.Numerics;
using Statventure.Core;
using Statventure.Game.Data.Battles;
using Statventure.Game.Screens.Battle;
using Statventure.Render3D;
using Statventure.Scene;
using Statventure.Tests.Infrastructure;
using static Statventure.Game.Tests.BattleScenes;

namespace Statventure.Game.Tests;

/// <summary>What is seen of blows, statuses, reactions and falls on the stage (GM5 step D1), with entries of the test's own.</summary>
[Collection("GPU")]
public partial class StageEffectsTests(GpuFixture gpu)
{
    static readonly Cause Something = new(CauseKind.Item, "x", "X");
    static readonly Weapon Blade = new("Sword", "melee", 1, null);
    static readonly Dictionary<string, string> Red = new() { ["paper"] = "#ff0000" }, Blue = new() { ["paper"] = "#0000ff" };
    static readonly Dictionary<string, string> None = [];

    static readonly StageDrawing Three = new()
    {
        Pictures = [.. Enumerable.Range(1, 3).Select(i => new StagePicture([new("paper", $"M0 0 L{i}0 0 L0 {i}0 Z")]))],
    };

    static readonly ParticleEffect Dust = new()
    {
        Shape = new ParticleShape.Disc(), StartColor = "#ff0000", EndColor = "#ff0000", Life = .2f, Size = .5f, Speed = 1, Spawn = new ParticleSpawn.Point(), Gravity = new(0, -2, 0),
    };

    static StagePart.Drawn Seen(double at = 0, double every = .1, int rounds = 1) => new() { Drawing = "three", At = at, Every = every, Rounds = rounds, Colours = Red };

    static StageEffect Once(params StagePart[] parts) => new() { Parts = parts, StillAt = .15, StillFor = .5 };
    static StageEffect Again(double repeats, params StagePart[] parts) => new() { Parts = parts, Repeats = repeats, StillAt = .15 };

    static LiveViewData Data(params (string Name, StageEffect Effect)[] effects)
    {
        var records = effects.ToDictionary(effect => $"{StageEffect.Folder}/test/{effect.Name}", effect => (object)effect.Effect);
        records.Add($"{StageDrawing.Folder}/three", Three);
        return new(shipped: true, extra: records);
    }

    StagedBattle Fought(LiveViewData data, int companions = 0, int enemies = 2, bool own = true)
    {
        var b = new StagedBattle(gpu.Device, data: data);
        if (own)
            b.Figures.Effects.Folder = StageEffect.Folder + "/test";
        b.Fight(companions, enemies);
        b.S.Until("player");
        Rest(b);
        b.H.Wait(.5);
        return b;
    }

    static void Rest(StagedBattle b)
    {
        for (var i = 0; i < 2000 && !b.Stage.Idle; i++)
            b.H.Frame();
        Assert.True(b.Stage.Idle);
    }

    static void Report(StagedBattle b, params BattleEvent[] events)
    {
        b.Stage.Report(b.S.Battle, events);
        b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
    }

    // Frames until something is seen: the blow has landed in this one.
    static int Until(StagedBattle b, Func<bool> so)
    {
        for (var i = 1; i <= 200; i++)
        {
            b.H.Frame();
            if (so())
                return i;
        }
        throw new InvalidOperationException("never");
    }

    static string[] On(StagedBattle b, string id) => [.. b.Figures.Effects.On(id)];

    // Every effect's node: below the scene for one that is seen once, below its figure's place for one that lasts.
    static List<SceneNode> Nodes(StagedBattle b) => [.. b.Figures.Scene!.Root.Descendants().Where(node => node.Name == "effect")];

    // The pictures of an effect's drawings that are to be seen, by their number.
    static int[] Pictures(SceneNode effect) => [.. effect.Children.Where(node => node.Name == "drawn").SelectMany(node => node.Children.Select((picture, i) => (picture, i)).Where(one => !one.picture.Hidden).Select(one => one.i))];

    static BattleEvent[] Struck(string by, string whom, bool critical = false) => [new AttackBegan(by, whom, 3), new StrikeLanded(by, whom, Blade, false, critical), new HpLost(whom, 5, 0, null, Something, by)];

    static TimedEffect Status(string id, int stacks = 1) => new($"status:{id}", id, new BattleEffect.Status(id, BattleElementsRecordTests.Game.Statuses[id], stacks, 1, 0, []));

    static (Vector4 Colour, float Share) TintOf(StagedBattle b, string id) => b.Figures.Of(id)!.Actor.Tint;

    static IReadOnlyList<Statventure.UI.Dom.UiElement> Qa(StagedBattle b, string selector) => [.. b.H.Document.QuerySelectorAll(selector)];

    static void Hp(StagedBattle b, string id, int hp) => b.S.Battle.Find(id)!.Sheet = b.S.Battle.Find(id)!.Sheet with { Hp = hp };

    [Fact]
    public void TheGameShowsItsOwnEntriesAndNothingWhereThereIsNone()
    {
        using var data = new LiveViewData(shipped: true);
        using var b = Fought(data, own: false);
        Assert.Equal(StageEffect.Folder, b.Figures.Effects.Folder);
        b.S.Battle.Find("enemy-1")!.Effects = [Status("burning"), Status("chilled")];
        Report(b, [.. Struck("player", "enemy-1"), new EffectBegan("enemy-1", Status("burning")), new EffectBegan("enemy-1", Status("chilled")),
            new ElementsReacted("player", "enemy-1", new Cause(CauseKind.Effect, "no-such-reaction", "Of a mod's"), ["burning"], 0)]);
        Until(b, () => On(b, "enemy-1").Contains("hit-fist"));
        // (A weapon that is no item is a bare hand; a reaction without an entry is named all the same.)
        Assert.Equal(["hit-fist", "status-burning", "status-chilled"], On(b, "enemy-1").Order());
        Assert.Equal(2, Qa(b, ".battle-status.is-drawn svg").Count);
        Assert.Equal("Of a mod's", Assert.Single(Qa(b, ".float-reaction")).TextContent);
        Rest(b);
    }

    [Fact]
    public void ABlowsPicturesAreSeenOneAfterAnotherWhereItLandsAndAreGone()
    {
        using var data = Data(("hit", Once(Seen() with { Place = new(.5f, 1, .25f), Moves = new(1, 0, 0), Size = 2, Grows = 3, Angle = 90 }, Seen(at: .2, rounds: 2))));
        using var b = Fought(data);
        var held = b.Figures.Scene!.Root.Descendants().Count();
        var place = b.Figures.Of("enemy-1")!.Ground.World;
        Report(b, Struck("player", "enemy-1"));
        // Nothing before the blow lands, with its number.
        Until(b, () => b.Figures.Effects.Count > 0);
        Assert.Single(Qa(b, ".float-damage"));
        Assert.Equal(["hit"], On(b, "enemy-1"));
        Assert.Empty(On(b, "player"));
        var effect = Assert.Single(Nodes(b));
        Assert.Equal((b.Figures.Scene.Root, place.Translation), (effect.Parent, effect.World.Translation));
        // A drawing in the air throws no shadow.
        Assert.All(effect.Descendants().SelectMany(node => node.Attachments).OfType<ModelInstance>().ToList(), model => Assert.False(model.CastsShadows));
        Assert.Equal(6, effect.Descendants().SelectMany(node => node.Attachments).OfType<ModelInstance>().Count());
        // Each picture its tenth of a second, the second drawing's twice around from its own time on.
        List<int[]> seen = [];
        for (var frame = 0; frame < 49; frame++, b.H.Frame())
            seen.Add(Pictures(effect));
        int[][] expected = [[0], [1], [2, 0], [1], [2], [0], [1], [2]];
        for (var i = 0; i < expected.Length; i++)
            Assert.Equal(expected[i], seen[i * 6 + 2]);
        // Then nothing is left.
        Until(b, () => b.Figures.Effects.Count == 0);
        b.H.Frame();
        Assert.Equal(held, b.Figures.Scene.Root.Descendants().Count());
    }

    [Fact]
    public void ADrawingFacesTheViewerTowardWhoeverStruckAndGrowsAsItGoes()
    {
        using var data = Data(("hit", Once(Seen(every: .2) with { Place = new(.5f, 1, .25f), Moves = new(1, 0, 0), Size = 2, Grows = 4 }, Seen(every: .2) with { Lies = true, Angle = 90 })));
        using var b = Fought(data, companions: 2);
        foreach (var (by, whom, toward) in new[] { ("player", "enemy-1", -1), ("enemy-1", "ally-2", 1) })
        {
            Report(b, Struck(by, whom));
            Until(b, () => b.Figures.Effects.Count > 0);
            var figure = b.Figures.Of(whom)!;
            // As large as the body and its place on the stage.
            var size = figure.Size * MathF.Cbrt(MathF.Abs(figure.Ground.World.GetDeterminant()));
            var (drawn, lying) = (Nodes(b)[0].Children[0], Nodes(b)[0].Children[1]);
            var from = drawn.World;
            var up = Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitY, from));
            var side = Vector3.TransformNormal(Vector3.UnitX, from);
            var facing = Vector3.Normalize(new Vector3(0, MathF.Sin(16 * MathF.PI / 180), MathF.Cos(16 * MathF.PI / 180)));
            Assert.Equal(0, Vector3.Dot(up, facing), 4);
            // (A frame or two on: it has begun to grow.)
            Assert.InRange(side.X * toward / size, 2, 2.35f);
            Assert.Equal(0, side.Y, 4);
            // Half a man's metre toward the striker and one up; what is nearer to the viewer isn't seen elsewhere for it.
            var at = BattleView.SeenAt(from.Translation, 1000, 285) - BattleView.SeenAt(figure.Ground.World.Translation + new Vector3(toward * .5f * size, size, 0), 1000, 285);
            Assert.True(at.Length() < 1.5f, $"{at}");
            Assert.True(from.Translation.Z > figure.Ground.World.Translation.Z);
            // The one that lies looks up, turned a quarter.
            Assert.Equal(1, Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitZ, lying.World)).Y, 4);
            Assert.Equal(1, MathF.Abs(Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitX, lying.World)).Z), 4);
            // Half its time on, it is half of the way to its size at the end, and three tenths of a metre further.
            b.H.Wait(.28);
            var later = drawn.World;
            Assert.InRange(Vector3.TransformNormal(Vector3.UnitX, later).Length() / size, 2 * 2.4f, 2 * 2.61f);
            Assert.InRange((later.Translation.X - from.Translation.X) * toward / size, .27f, .31f);
            Until(b, () => b.Figures.Effects.Count == 0);
            Rest(b);
        }
    }

    [Fact]
    public void EachKindOfBlowHasItsOwnAndOneForItsWeaponGoesBefore()
    {
        using var data = Data(("hit", Once(Seen())), ("critical", Once(Seen())), ("miss", Once(Seen())), ("hit-fist", Once(Seen())));
        using var b = Fought(data);
        string[] After(params BattleEvent[] events)
        {
            Report(b, events);
            Until(b, () => b.Figures.Effects.Count > 0);
            var seen = On(b, "enemy-1");
            Rest(b);
            Until(b, () => b.Figures.Effects.Count == 0);
            return seen;
        }
        // (A weapon that is no item is a bare hand.) The critical blow has no entry for that, so it is the plain one.
        Assert.Equal(["hit-fist"], After(Struck("player", "enemy-1")));
        Assert.Equal(["critical"], After(Struck("player", "enemy-1", critical: true)));
        Assert.Equal(["miss"], After(new AttackBegan("player", "enemy-1", 3), new StrikeMissed("player", "enemy-1", Blade, false)));
        // A fall has no entry here: nothing is seen, nothing fails.
        Report(b, new Fell("enemy-2", "player"));
        Rest(b);
        Assert.Equal(0, b.Figures.Effects.Count);
    }

    [Fact]
    public void AStatusIsSeenOnItsFigureUntilItEndsAndComesAgainAndAgain()
    {
        using var data = Data(("status-burning", Again(.5, Seen(), new StagePart.Sparks { Effect = Dust, Burst = 1, Place = new(0, 1, 0) }) with { Icon = new("three", Blue) }), ("status-burning-acts", Once(Seen())), ("status-soaked", Again(.5, Seen())), ("lies", Again(1, Seen())));
        using var b = Fought(data);
        var burning = Status("burning");
        void Bears(string id, params TimedEffect[] effects) => b.S.Battle.Find(id)!.Effects = effects;
        Bears("enemy-1", burning);
        // (A blow at somebody else goes on after it.)
        Report(b, [new EffectBegan("enemy-1", burning), .. Struck("player", "enemy-2")]);
        Until(b, () => b.Figures.Effects.Count > 0);
        // With its event, not only when the stage has come to rest. It hangs on the figure's own place and goes where that goes.
        Assert.False(b.Stage.Idle);
        var figure = b.Figures.Of("enemy-1")!;
        Assert.Equal(figure.Ground, Assert.Single(Nodes(b)).Parent);
        // Its own icon stands where the plain one was, in its own colours, with the same words.
        var icon = Assert.Single(Qa(b, ".battle-status"));
        Assert.True(icon.HasClass("is-drawn") && icon.HasClass("kind-debuff"));
        Assert.Equal("#0000ff", Assert.Single(Qa(b, ".battle-status svg path")).GetAttribute("fill"));
        // From one end to the next: seen again each half second, with new particles, and never two of it.
        List<bool> seen = [];
        var bursts = 0;
        var before = 0;
        for (var frame = 0; frame < 120; frame++, b.H.Frame())
        {
            seen.Add(Pictures(Nodes(b)[0]).Length > 0);
            var now = b.Figures.Scene!.Root.Descendants().Count(node => node.Name == "sparks");
            bursts += now > before ? 1 : 0;
            before = now;
            Assert.Equal(["status-burning"], On(b, "enemy-1"));
        }
        Assert.InRange(seen.Zip(seen.Skip(1)).Count(pair => !pair.First && pair.Second), 3, 4);
        Assert.InRange(bursts, 4, 5);
        // It hurts: that is seen besides, once.
        Report(b, new HpLost("enemy-1", 3, 0, "fire", new Cause(CauseKind.Effect, burning.Key, "Burning"), null));
        Until(b, () => b.Figures.Effects.Count == 2);
        Assert.Equal(["status-burning", "status-burning-acts"], On(b, "enemy-1"));
        Until(b, () => b.Figures.Effects.Count == 1);
        // Another cause's harm isn't the status's: an item's, an effect's that is no status.
        foreach (var cause in new[] { Something, new Cause(CauseKind.Effect, "thorns", "Thorns") })
        {
            Report(b, new HpLost("enemy-1", 3, 0, "fire", cause, null));
            for (var i = 0; i < 30; i++, b.H.Frame())
                Assert.Equal(["status-burning"], On(b, "enemy-1"));
            Rest(b);
        }
        // It ends with its event, however that comes.
        foreach (var end in new BattleEvent[] { new EffectEnded("enemy-1", burning), new EffectCured("enemy-1", burning, Something) })
        {
            Bears("enemy-1");
            Report(b, [end, .. Struck("player", "enemy-2")]);
            Until(b, () => b.Figures.Effects.Count == 0);
            Assert.False(b.Stage.Idle);
            Bears("enemy-1", burning);
            Report(b, new EffectBegan("enemy-1", burning));
            Rest(b);
            Assert.Equal(["status-burning"], On(b, "enemy-1"));
        }
        // Another one stays.
        Bears("enemy-1", burning, Status("soaked"));
        Report(b, new EffectBegan("enemy-1", Status("soaked")));
        Rest(b);
        Assert.Equal(["status-burning", "status-soaked"], On(b, "enemy-1"));
        Bears("enemy-1", Status("soaked"));
        Report(b, [new EffectEnded("enemy-1", burning), .. Struck("player", "enemy-2")]);
        Until(b, () => !On(b, "enemy-1").Contains("status-burning"));
        Assert.Equal(["status-soaked"], On(b, "enemy-1"));
        Assert.False(b.Stage.Idle);
        Rest(b);
        Assert.Equal(["status-soaked"], On(b, "enemy-1"));
        // What the battle knows counts at rest, whatever was reported.
        Bears("enemy-1");
        Bears("enemy-2", burning);
        b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
        Assert.Empty(On(b, "enemy-1"));
        Assert.Equal(["status-burning"], On(b, "enemy-2"));
        // Whoever falls has none any more; the hero who lies there has that instead, until they rise.
        Bears("player", burning);
        b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
        Hp(b, "player", 0);
        Report(b, new Fell("player", "enemy-1"));
        // (With the fall itself: before the stage rests.)
        Until(b, () => On(b, "player").Contains("lies"));
        Assert.Equal(["lies"], On(b, "player"));
        Assert.False(b.Stage.Idle);
        Rest(b);
        Assert.Equal(["lies"], On(b, "player"));
        Hp(b, "player", 10);
        Bears("player");
        Report(b, new RoseAgain("player", 10, Something));
        Until(b, () => On(b, "player").Length == 0);
        Assert.False(b.Stage.Idle);
        Hp(b, "enemy-2", 0);
        Report(b, new Fell("enemy-2", "player"));
        Rest(b);
        Assert.Empty(On(b, "enemy-2"));
        // Whoever goes home takes along what hung on them.
        Bears("player", burning);
        b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
        Assert.Equal(["status-burning"], On(b, "player"));
        b.Figures.Remove("player");
        Assert.Empty(On(b, "player"));
        // The battle left, nothing is held, nor what was seen just then.
        Report(b, new HpLost("enemy-1", 3, 0, "fire", new Cause(CauseKind.Effect, burning.Key, "Burning"), null));
        Until(b, () => b.Figures.Effects.Count > 0);
        b.Figures.Clear();
        Assert.Equal(0, b.Figures.Effects.Count);
    }

    [Fact]
    public void EachFurtherStackOfAStatusIsSeenBesideTheFirst()
    {
        using var data = Data(("status-exposed", Again(.5, Seen())), ("status-exposed-2", Again(.5, Seen())), ("status-exposed-3", Again(.5, Seen())), ("status-cracked", Again(.5, Seen())), ("status-cracked-3", Again(.5, Seen())));
        using var b = Fought(data);
        string[] Bearing(params TimedEffect[] effects)
        {
            b.S.Battle.Find("enemy-1")!.Effects = effects;
            b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
            return On(b, "enemy-1");
        }
        Assert.Equal(["status-exposed"], Bearing(Status("exposed")));
        // With its event; what was seen already goes on as it was.
        var first = Assert.Single(Nodes(b));
        b.S.Battle.Find("enemy-1")!.Effects = [Status("exposed", 3)];
        Report(b, [new EffectBegan("enemy-1", Status("exposed", 3)), .. Struck("player", "enemy-2")]);
        Until(b, () => On(b, "enemy-1").Length > 1);
        Assert.False(b.Stage.Idle);
        Assert.Equal(["status-exposed", "status-exposed-2", "status-exposed-3"], On(b, "enemy-1"));
        Assert.Contains(first, Nodes(b));
        // All of it goes with its event.
        b.S.Battle.Find("enemy-1")!.Effects = [];
        Report(b, [new EffectCured("enemy-1", Status("exposed", 3), Something), .. Struck("player", "enemy-2")]);
        Until(b, () => On(b, "enemy-1").Length == 0);
        Assert.False(b.Stage.Idle);
        Rest(b);
        // At rest what the battle knows counts, fewer stacks too; a stack without an entry adds nothing.
        Assert.Equal(["status-exposed", "status-exposed-2"], Bearing(Status("exposed", 2)));
        Assert.Equal(["status-exposed"], Bearing(Status("exposed")));
        Assert.Equal(["status-cracked"], Bearing(Status("cracked", 2)));
        Assert.Equal(["status-cracked", "status-cracked-3"], Bearing(Status("cracked", 3)));
    }

    [Fact]
    public void AStatusActsWhereItHurtsHealsOrCostsSomething()
    {
        using var data = Data([.. new[] { "bleeding", "blessed", "shocked", "frozen", "chilled" }.Select(id => ($"status-{id}-acts", Once(Seen())))]);
        using var b = Fought(data, companions: 1);
        // What is seen of these events, whoever it is seen on.
        string[] Of(params BattleEvent[] events)
        {
            Report(b, events);
            List<string> seen = [];
            for (var i = 0; i < 40; i++, b.H.Frame())
                seen.AddRange(new[] { "player", "ally-1", "enemy-1" }.SelectMany(id => On(b, id).Select(name => $"{id}: {name}")));
            Rest(b);
            Until(b, () => b.Figures.Effects.Count == 0);
            return [.. seen.Distinct().Order()];
        }
        Cause From(string id) => new(CauseKind.Effect, $"status:{id}", id);
        // Healed by a status.
        Assert.Equal(["ally-1: status-blessed-acts"], Of(new HpRestored("ally-1", 4, From("blessed"), null)));
        // Whoever drinks of what a status took from another isn't hurt by it; one who is healed of another cause besides is.
        Assert.Equal(["enemy-1: status-bleeding-acts"], Of(new HpLost("enemy-1", 4, 0, "blood", From("bleeding"), "player"), new HpRestored("player", 2, From("bleeding"), "player")));
        Assert.Equal(["ally-1: status-blessed-acts", "enemy-1: status-bleeding-acts"], Of(new HpLost("enemy-1", 4, 0, "blood", From("bleeding"), "player"), new HpRestored("ally-1", 2, From("blessed"), null)));
        // A shock that goes with an Action Point, a stun that goes with the turn: from the one who pays.
        Assert.Equal(["enemy-1: status-shocked-acts"], Of(new EffectEnded("enemy-1", Status("shocked")), new ActionPointsLost("enemy-1", 1, ActionPointLoss.Shock)));
        Assert.Equal(["enemy-1: status-frozen-acts"], Of(new EffectEnded("enemy-1", Status("frozen")), new TurnLost("enemy-1")));
        // Without that nothing is seen: it cost nothing, something else did, somebody else paid, or it has no cost. (A lost turn ends its beat: it comes last.)
        Assert.Empty(Of(new EffectEnded("enemy-1", Status("shocked"))));
        Assert.Empty(Of(new EffectEnded("enemy-1", Status("shocked")), new ActionPointsLost("enemy-1", 1, ActionPointLoss.Roots)));
        Assert.Empty(Of(new EffectEnded("enemy-1", Status("shocked")), new ActionPointsLost("player", 1, ActionPointLoss.Shock), new TurnLost("enemy-1")));
        Assert.Empty(Of(new EffectEnded("enemy-1", Status("frozen")), new ActionPointsLost("enemy-1", 1, ActionPointLoss.Shock), new TurnLost("player")));
        Assert.Empty(Of(new EffectEnded("enemy-1", Status("chilled")), new ActionPointsLost("enemy-1", 1, ActionPointLoss.Shock), new TurnLost("enemy-1")));
    }

    [Fact]
    public void WhatLastsIsSeenInEveryFrameFromOneEndToTheNext()
    {
        using var data = Data(("status-burning", Again(.3, Seen())), ("status-soaked", Again(.6, Seen(every: .2))), ("status-chilled", Again(1.44, Seen(every: .08), Seen(at: .24, every: .4)) with { RepeatsFrom = .24 }));
        using var b = Fought(data);
        b.S.Battle.Find("enemy-1")!.Effects = [Status("burning"), Status("soaked"), Status("chilled")];
        b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
        b.H.Frame();
        for (var i = 0; i < 400; i++, b.H.Frame())
            Assert.All(Nodes(b), effect => Assert.Single(Pictures(effect)));
    }

    [Fact]
    public void WhatLastsHasABeginningThatIsSeenOnce()
    {
        using var data = Data(("lies", Again(.6, new StagePart.Tint { Lasts = .3, Colour = "#ffffff", Share = .5f }, new StagePart.Tint { At = .3, Lasts = .3, Colour = "#ff0000", Share = .25f },
            new StagePart.Sparks { Effect = Dust, Burst = 1 }, new StagePart.Sparks { At = .4, Effect = Dust, Burst = 1 }) with { RepeatsFrom = .3 }));
        using var b = Fought(data);
        Hp(b, "player", 0);
        Report(b, new Fell("player", "enemy-1"));
        Until(b, () => b.Figures.Effects.Count > 0);
        // White for three tenths of a second and never again; its particles too.
        List<float> shares = [];
        var (bursts, before) = (0, 0);
        void Go(int frames)
        {
            (shares, bursts, before) = ([], 0, 0);
            for (var i = 0; i < frames; i++, b.H.Frame())
            {
                shares.Add(TintOf(b, "player").Share);
                var now = Nodes(b).Sum(node => node.Children.Count(child => child.Name == "sparks"));
                bursts += Math.Max(0, now - before);
                before = now;
            }
        }
        Go(82);
        Assert.InRange(shares.Count(share => share == .5f), 16, 19);
        Assert.All(shares.Skip(20), share => Assert.Equal(.25f, share));
        // One at the beginning, then one at .4 s, .7 s, 1 s and 1.3 s.
        Assert.Equal(5, bursts);
        // Whoever lies there already has no beginning.
        b.Figures.Effects.Clear();
        b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
        b.H.Frame();
        Go(16);
        Assert.All(shares, share => Assert.Equal(.25f, share));
        Assert.Equal(1, bursts);
    }

    [Fact]
    public void AReactionIsSeenWithItsNameOverWhoeverItStrikes()
    {
        using var data = Data(("reaction-steam", Once(Seen())));
        using var b = Fought(data);
        Report(b, new ElementsReacted("player", "enemy-2", new Cause(CauseKind.Effect, "steam", "Steam"), ["burning"], 0));
        Until(b, () => b.Figures.Effects.Count > 0);
        Assert.Equal(["reaction-steam"], On(b, "enemy-2"));
        var name = Assert.Single(Qa(b, ".float-reaction"));
        Assert.Equal("Steam", name.TextContent);
        // Toward whoever did it, also from behind; without anybody else, the way the figure looks.
        float At(string id) => b.Figures.Of(id)!.Place.At.X;
        foreach (var (by, whom, toward) in new[] { ("enemy-1", "enemy-2", MathF.Sign(At("enemy-1") - At("enemy-2"))), ("enemy-2", "enemy-1", MathF.Sign(At("enemy-2") - At("enemy-1"))), ("enemy-1", "enemy-1", -1), ("player", "player", 1) })
        {
            Rest(b);
            Until(b, () => b.Figures.Effects.Count == 0);
            Report(b, new ElementsReacted(by, whom, new Cause(CauseKind.Effect, "steam", "Steam"), ["burning"], 0));
            Until(b, () => b.Figures.Effects.Count > 0);
            Assert.Equal(toward, MathF.Sign(Nodes(b)[0].Scale.X));
        }
    }

    [Fact]
    public void WhoeverFallsAndFadesIsSeenToOnce()
    {
        using var data = Data(("fall", Once(Seen())), ("fades", Once(Seen(every: .05), new StagePart.Sparks { Effect = Dust with { Life = 3 }, Burst = 3 })), ("lies", Again(1, Seen())));
        using var b = Fought(data);
        Hp(b, "enemy-1", 0);
        Report(b, new Fell("enemy-1", "player"));
        List<string> seen = [];
        for (var i = 0; i < 400; i++)
        {
            b.H.Frame();
            var now = string.Join(' ', On(b, "enemy-1"));
            if (seen.Count == 0 || seen[^1] != now)
                seen.Add(now);
        }
        // (An enemy doesn't lie as a hero does.)
        Assert.Equal(["fall", "", "fades", ""], seen);
        Assert.Null(b.Figures.Of("enemy-1"));
        // What was seen of the one who is gone is seen of the next one again.
        Hp(b, "enemy-2", 0);
        Report(b, new Fell("enemy-2", "player"));
        Until(b, () => On(b, "enemy-2") is ["fades"]);
        // Its particles don't fade with the figure: they are in the picture under it too, and gone from there with it.
        b.H.Frame();
        Assert.NotEmpty(b.Figures.Rest!.Particles);
        Assert.Equal(b.Figures.Scene!.View.Particles, b.Figures.Rest!.Particles);
        Until(b, () => b.Figures.Of("enemy-2") is null);
        b.H.Frame();
        Assert.NotEmpty(b.Figures.Scene.View.Particles);
        Assert.Empty(b.Figures.Rest!.Particles);
    }

    [Fact]
    public void WhoeverIsRaisedIsSeenToOnce()
    {
        using var data = Data(("lies", Again(1, Seen())), ("rises", Once(Seen())));
        using var b = Fought(data, companions: 1);
        foreach (var id in new[] { "player", "ally-1" })
        {
            Hp(b, id, 0);
            Report(b, new Fell(id, "enemy-1"));
        }
        Rest(b);
        Hp(b, "player", 10);
        Report(b, new RoseAgain("player", 10, Something));
        List<string> seen = [];
        for (var i = 0; i < 90; i++)
        {
            b.H.Frame();
            Assert.Equal(["lies"], On(b, "ally-1"));
            var now = string.Join(' ', On(b, "player"));
            if (seen.Count == 0 || seen[^1] != now)
                seen.Add(now);
        }
        Assert.Equal(["lies", "rises", ""], seen.SkipWhile(one => one == "lies").Prepend("lies"));
    }

    [Fact]
    public void TheFiguresColoursLeanTowardTheStrongestAndComeBack()
    {
        using var data = Data(
            ("hit", Once(new StagePart.Tint { At = .1, Lasts = .4, Colour = "#ffffff", Share = .8f, Eases = .25f })),
            ("status-burning", Again(1, new StagePart.Tint { Lasts = 1, Colour = "#ff0000", Share = .3f })));
        using var b = Fought(data);
        Report(b, Struck("player", "enemy-1"));
        Until(b, () => b.Figures.Effects.Count > 0);
        List<float> shares = [];
        for (var i = 0; i < 40; i++, b.H.Frame())
        {
            shares.Add(TintOf(b, "enemy-1").Share);
            Assert.Equal(0, TintOf(b, "enemy-2").Share);
        }
        // It comes in a quarter of its time, stays, and goes in the last quarter.
        Assert.Equal(0, shares[4]);
        Assert.InRange(shares[9], .3f, .55f);
        Assert.Equal(.8f, shares[18], 3);
        Assert.InRange(shares[27], .2f, .5f);
        Assert.Equal(0, shares[32]);
        Rest(b);
        // Over a weaker one the stronger is seen, and then the weaker again.
        b.S.Battle.Find("enemy-1")!.Effects = [Status("burning")];
        b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
        b.H.Frame();
        Assert.Equal((new Vector4(1, 0, 0, 1), .3f), TintOf(b, "enemy-1"));
        Report(b, Struck("player", "enemy-1"));
        Until(b, () => TintOf(b, "enemy-1") is { Share: > .7f, Colour: { X: 1, Y: 1, Z: 1 } });
        Until(b, () => TintOf(b, "enemy-1") == (new Vector4(1, 0, 0, 1), .3f));
        Rest(b);
        Until(b, () => b.Figures.Effects.Count == 1);
        b.S.Battle.Find("enemy-1")!.Effects = [];
        b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
        b.H.Frame();
        Assert.Equal(0, TintOf(b, "enemy-1").Share);
        // Also when the weaker one comes after it.
        b.S.Battle.Find("enemy-1")!.Effects = [Status("burning")];
        Report(b, [.. Struck("player", "enemy-1"), new EffectBegan("enemy-1", Status("burning"))]);
        Until(b, () => b.Figures.Effects.Count == 2);
        Assert.Equal(["hit", "status-burning"], On(b, "enemy-1"));
        Until(b, () => TintOf(b, "enemy-1") is { Share: > .7f, Colour: { X: 1, Y: 1, Z: 1 } });
    }

    [Fact]
    public void AHeavyBlowHoldsTheStageAndShakesIt()
    {
        using var data = Data(("hit", Once(new StagePart.Hold { At = .1, Lasts = .5 }, new StagePart.Shake { At = .2, Lasts = .3, Far = 10 })));
        using var b = Fought(data);
        var camera = b.Figures.Scene!.View.Camera;
        var (position, target) = (camera.Position, camera.Target);
        Report(b, Struck("player", "enemy-1"));
        Until(b, () => b.Figures.Effects.Count > 0);
        b.H.Wait(.12);
        // Held: the figure that swings stands still for half a second, and nothing shakes yet.
        double Clock() => b.Figures.Of("player")!.Moves.Animator.Time;
        var held = Clock();
        b.H.Wait(.4);
        Assert.Equal((held, position), (Clock(), camera.Position));
        b.H.Wait(.12);
        Assert.True(Clock() > held);
        // Then the stage shakes to both sides, less and less, and stands where it stood.
        List<float> aside = [];
        for (var i = 0; i < 40; i++, b.H.Frame())
        {
            // The stage's px: the view looks past what it looked at before.
            aside.Add((BattleView.SeenAt(-camera.Target, 1000, b.S.Q("#battle-stage").ClientHeight) - new Vector2(500, b.S.Q("#battle-stage").ClientHeight / 2f)).X);
            Assert.Equal(position - target, camera.Position - camera.Target, (a, c) => Vector3.Distance(a, c) < 1e-3f);
        }
        Assert.InRange(aside.Max(), 5, 10.01f);
        Assert.InRange(aside.Min(), -10.01f, -5);
        Assert.InRange(MathF.Abs(aside.Last(px => MathF.Abs(px) > .01f)), 0, 2);
        Assert.Equal((position, target), (camera.Position, camera.Target));
    }

    [Fact]
    public void WithoutMovementOneMomentIsShownAndNothingMoves()
    {
        using var data = Data(
            ("hit", Once(Seen() with { Moves = new(1, 0, 0) }, new StagePart.Sparks { Effect = Dust, Burst = 3 }, new StagePart.Shake { Lasts = 5, Far = 10 }, new StagePart.Hold { Lasts = 1 }, new StagePart.Tint { Lasts = 1 })),
            ("status-burning", Again(.4, Seen())));
        using var b = Fought(data);
        b.H.Document.Styles.SetEnvironment(b.H.Document.Styles.Environment with { ReducedMotion = true });
        b.H.Frame();
        Assert.True(b.Stage.Unmoved);
        var camera = b.Figures.Scene!.View.Camera.Position;
        var burning = Status("burning");
        b.S.Battle.Find("enemy-1")!.Effects = [burning];
        Report(b, [.. Struck("player", "enemy-1"), new EffectBegan("enemy-1", burning)]);
        Until(b, () => b.Figures.Effects.Count == 2);
        // The moment at .15 s: the second picture, on its way that far, the particles that old.
        var effect = Nodes(b).Single(node => node.Parent == b.Figures.Scene.Root);
        var emitter = effect.Children.SelectMany(node => node.Attachments).OfType<SceneEmitter>().Single();
        for (var i = 0; i < 25; i++, b.H.Frame())
        {
            Assert.Equal([1], Pictures(effect));
            Assert.Equal((.15, .15f), (Math.Round(emitter.Time, 4), MathF.Round(effect.Children[0].Translation.X, 4)));
            Assert.Equal((camera, 1f), (b.Figures.Scene.View.Camera.Position, TintOf(b, "enemy-1").Share));
        }
        // For half a second, whatever would have held the stage; the status's stays as long as the status does.
        b.H.Wait(.15);
        Assert.Equal(1, b.Figures.Effects.Count);
        b.H.Wait(1);
        Assert.Equal(["status-burning"], On(b, "enemy-1"));
        Assert.Equal([1], Pictures(Assert.Single(Nodes(b))));
    }

    [Fact]
    public void AnEntryThatShowsNothingIsOverAtOnceAndAStatusThatIsSeenOnceIsSeenOnce()
    {
        // (A mod's: a miss silenced, a status with an icon alone, one with a splash and nothing after it.)
        using var data = Data(("miss", new StageEffect()), ("status-burning", new StageEffect { Icon = new("three", Blue) }), ("status-soaked", Once(Seen())), ("lies", Once(Seen())));
        using var b = Fought(data);
        Report(b, new AttackBegan("player", "enemy-1", 3), new StrikeMissed("player", "enemy-1", Blade, false));
        Rest(b);
        Assert.Equal(0, b.Figures.Effects.Count);
        var (burning, soaked) = (Status("burning"), Status("soaked"));
        b.S.Battle.Find("enemy-1")!.Effects = [burning, soaked];
        Report(b, new EffectBegan("enemy-1", burning), new EffectBegan("enemy-1", soaked));
        Until(b, () => b.Figures.Effects.Count > 0);
        Assert.Equal(["status-soaked"], On(b, "enemy-1"));
        Assert.Single(Qa(b, ".battle-status.is-drawn"));
        Until(b, () => b.Figures.Effects.Count == 0);
        // The page is written again while the statuses last, and the hero lies there: nothing is seen anew.
        Hp(b, "player", 0);
        for (var i = 0; i < 3; i++)
        {
            Assert.True(b.Stage.Idle);
            b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
            b.H.Frame();
            Assert.Equal(0, b.Figures.Effects.Count);
        }
    }

    [Fact]
    public void WhatWasSeenWhenThePageWasLeftIsOverWhenItOpensAgain()
    {
        using var data = Data(
            ("hit", Once(Seen(every: 1), new StagePart.Tint { Lasts = 3 }, new StagePart.Shake { Lasts = 3, Far = 10 }, new StagePart.Hold { Lasts = 1 }, new StagePart.Sparks { Effect = Dust with { Life = 3 }, Burst = 3 })),
            ("status-burning", Again(1, Seen())));
        using var b = Fought(data);
        var camera = b.Figures.Scene!.View.Camera;
        var (position, held) = (camera.Position, b.Figures.Scene.Root.Descendants().Count());
        Report(b, Struck("player", "enemy-1"));
        Until(b, () => b.Figures.Effects.Count > 0);
        b.S.Battle.Find("enemy-1")!.Effects = [Status("burning")];
        b.Figures.Effects.Settle(false);
        b.H.Frame();
        Assert.Equal(["hit", "status-burning"], On(b, "enemy-1"));
        Assert.NotEqual((position, 0), (camera.Position, TintOf(b, "enemy-1").Share));
        b.Stage.Close();
        Assert.Equal(["status-burning"], On(b, "enemy-1"));
        b.Stage.Open();
        // (Also with nothing left that lasts.)
        b.S.Battle.Find("enemy-1")!.Effects = [];
        b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
        Assert.Equal(0, b.Figures.Effects.Count);
        b.H.Frame();
        // The stage stands where it stood, nobody is white, and the clock goes on.
        Assert.Equal((position, 0f), (camera.Position, TintOf(b, "enemy-1").Share));
        var clock = b.Figures.Of("player")!.Moves.Animator.Time;
        b.H.Wait(.2);
        Assert.NotEqual(clock, b.Figures.Of("player")!.Moves.Animator.Time);
        Assert.Equal(held, b.Figures.Scene.Root.Descendants().Count());
    }

    [Fact]
    public void WithoutMovementAReactionsNameStandsOverItsNumber()
    {
        using var data = Data(("reaction-steam", Once(Seen())));
        using var b = Fought(data);
        b.H.Document.Body.AddClass("combat-animations-off");
        b.Stage.Pace.Still = true;
        Report(b, [.. Struck("player", "enemy-1"), new ElementsReacted("player", "enemy-1", new Cause(CauseKind.Effect, "steam", "Steam"), ["burning"], 0)]);
        Until(b, () => Qa(b, ".float-reaction").Count > 0);
        var (name, number) = (Assert.Single(Qa(b, ".float-reaction")).GetBoundingClientRect(), Assert.Single(Qa(b, ".float-damage")).GetBoundingClientRect());
        Assert.True(name.Bottom < number.Top && number.Top - name.Bottom < 60, $"{name} {number}");
    }

    [Fact]
    public void SkippedOnlyWhatLastsIsTakenOver()
    {
        using var data = Data(("hit", Once(Seen())), ("status-burning", Again(.4, Seen())), ("fall", Once(Seen())), ("lies", Again(1, Seen())));
        using var b = Fought(data);
        b.Stage.Pace.Fast = true;
        var burning = Status("burning");
        b.S.Battle.Find("enemy-1")!.Effects = [burning];
        Report(b, [.. Struck("player", "enemy-1"), new EffectBegan("enemy-1", burning)]);
        b.H.Frame();
        Assert.Equal(["status-burning"], On(b, "enemy-1"));
        // Sped up and without movement besides: the still moments would lie over one another.
        b.Stage.Pace.Still = true;
        Report(b, Struck("player", "enemy-1"));
        b.H.Frame();
        Assert.Equal(["status-burning"], On(b, "enemy-1"));
        b.Stage.Pace.Still = false;
        Hp(b, "player", 0);
        Report(b, new Fell("player", "enemy-1"));
        b.H.Frame();
        Assert.Equal(["lies"], On(b, "player"));
        // The numbers still float then, and so does a reaction's name.
        Report(b, new ElementsReacted("player", "enemy-2", new Cause(CauseKind.Effect, "steam", "Steam"), ["burning"], 0));
        b.H.Frame();
        Assert.Single(Qa(b, ".float-reaction"));
    }

    [Fact]
    public void ParticlesFlyOnInTheStagesOwnMeasureWhenWhatSentThemIsOver()
    {
        var sparks = new StagePart.Sparks { Effect = Dust with { Life = 1 }, Burst = 2, Rate = 10, Lasts = .5f, Place = new(0, 1, 0) };
        using var data = Data(("status-burning", Again(5, sparks, sparks with { })));
        using var b = Fought(data);
        var held = b.Figures.Scene!.Root.Descendants().Count();
        b.S.Battle.Find("enemy-1")!.Effects = [Status("burning")];
        b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
        b.H.Wait(.1);
        var figure = b.Figures.Of("enemy-1")!;
        var size = figure.Size * MathF.Cbrt(figure.Ground.World.GetDeterminant());
        // (Two parts that are alike are two.)
        var emitters = b.Figures.Scene.Root.Descendants().SelectMany(node => node.Attachments).OfType<SceneEmitter>().ToList();
        var emitter = emitters[0];
        Assert.Equal((2, 2), (emitters.Count, emitters.Select(one => one.Seed).Distinct().Count()));
        Assert.Equal((2, 10f, .5f), (emitter.Burst, emitter.Rate, emitter.Duration));
        Assert.Equal((.5f * size, size, -2 * size), (emitter.Effect.Size.Min, emitter.Effect.Speed.Max, emitter.Effect.Gravity.Y), (a, c) => MathF.Abs(a.Item1 - c.Item1) + MathF.Abs(a.Item2 - c.Item2) + MathF.Abs(a.Item3 - c.Item3) < .01f);
        Assert.Equal(new Vector4(1, 0, 0, 1), emitter.Palette!.Resolve(new ModelMaterial("#ff0000", Vector4.One, false)));
        // The status is over at once, its particles when their time is.
        b.S.Battle.Find("enemy-1")!.Effects = [];
        b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
        b.H.Frame();
        Assert.Equal(0, b.Figures.Effects.Count);
        Assert.NotNull(emitter.Node);
        // Nothing more comes of its stream: what flies was there, and grows no more.
        var flying = b.Figures.Scene.View.Particles.Count;
        Assert.InRange(flying, 1, 8);
        b.H.Wait(.4);
        Assert.Equal(flying, b.Figures.Scene.View.Particles.Count);
        b.H.Wait(1.7);
        Assert.Null(emitter.Node);
        Assert.Equal(held, b.Figures.Scene.Root.Descendants().Count());
    }

    [Fact]
    public void AnEntryThatCantBeReadIsSaidOnceAndNothingIsSeen()
    {
        // A drawing that isn't there, a colour that isn't one (a mod's), a record of another kind.
        using var data = new LiveViewData(shipped: true, extra: new Dictionary<string, object>
        {
            [$"{StageEffect.Folder}/test/hit"] = new StageEffect { Parts = [new StagePart.Drawn { Drawing = "nowhere" }] },
            [$"{StageEffect.Folder}/test/miss"] = new StageEffect { Parts = [new StagePart.Tint { Colour = "red" }] },
            [$"{StageEffect.Folder}/test/critical"] = Three,
        });
        using var b = Fought(data);
        var lines = GameTesting.CaptureLog(() =>
        {
            for (var i = 0; i < 2; i++)
            {
                Report(b, new AttackBegan("player", "enemy-1", 3), new StrikeMissed("player", "enemy-1", Blade, false));
                Rest(b);
                Report(b, Struck("player", "enemy-1"));
                Rest(b);
                Report(b, Struck("player", "enemy-1", critical: true));
                Rest(b);
            }
        });
        Assert.Single(lines, line => line.Contains("an effect isn't shown") && line.Contains("test/miss"));
        Assert.Single(lines, line => line.Contains("an effect isn't shown") && line.Contains("test/critical"));
        Assert.Equal(0, b.Figures.Effects.Count);
    }
}
