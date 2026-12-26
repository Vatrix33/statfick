using System.Numerics;
using System.Security.Cryptography;
using System.Text.Json;
using Statventure.Animation;
using Statventure.Render3D;
using Statventure.Scene;
using Statventure.Tests.Canvas;
using Statventure.Tests.Humanoid;
using Statventure.Tests.Infrastructure;
using Statventure.Tests.Render3D;
using Statventure.UI.Dom;

namespace Statventure.Tests.Animation;

/// <summary>
/// Composite items' rules apart from Blender's evaluation (GM3 step 11; Docs/Animation.md, "Composite items"; the places
/// themselves are held to Blender by <see cref="GearReferenceTests"/>): a follow's weight mixed over the stack's layers
/// (Replace mixes it, Combine leaves it, muted layers don't count, fades by their shares), a follow's clips and markers, an
/// assembly's refusals, Blender's Damped Track, an item's size on its socket.
/// </summary>
public class CompositeItemTests
{
    static ModelData Test(string name) => ModelData.Load(Path.Combine(Render3DReferenceTests.ModelDirectory, name + ".glb"));

    static readonly Lazy<(ModelData Figure, Skeleton Skeleton, AnimationClip[] Clips)> Figure = new(() =>
    {
        var figure = Test("figure");
        return (figure, new Skeleton(figure), AnimationClip.AllOf(figure));
    });

    static AnimationStrip Strip(string clip, double start, Action<AnimationStrip>? setup = null)
    {
        var (_, skeleton, clips) = Figure.Value;
        var strip = new AnimationStrip(new ClipBinding(clips.Single(c => c.Name == clip), skeleton)) { Start = start };
        setup?.Invoke(strip);
        return strip;
    }

    static AnimationLayer Layer(params AnimationStrip[] strips)
    {
        var layer = new AnimationLayer();
        layer.Strips.AddRange(strips);
        return layer;
    }

    /// <summary>1 where the acting strip's clip is the idle, 0 for any other.</summary>
    static double Idle(AnimationStrip strip, double clipTime) => strip.Clip.Clip.Name == "idle" ? 1 : 0;

    [Fact]
    public void AWeightMixesOverTheLayersAsReplaceMixesAChannel()
    {
        var stack = new AnimationStack(Figure.Value.Skeleton);
        // Nothing acting: 0.
        Assert.Equal(0, stack.MixAt(0.5, Idle));
        stack.Layers.Add(Layer(Strip("idle", 0, s => s.Extrapolation = Extrapolation.Hold)));
        Assert.Equal(1, stack.MixAt(0.5, Idle));
        // A swing over it at a quarter's influence: three quarters of the idle's 1.
        var swing = Layer(Strip("swing", 0.2, s => { s.Influence = 0.25; s.Extrapolation = Extrapolation.Nothing; }));
        stack.Layers.Add(swing);
        Assert.Equal(0.75, stack.MixAt(0.3, Idle), 12);
        // Before the swing's strip (it extrapolates nothing before its start, as the first of its layer): the idle's.
        Assert.Equal(1, stack.MixAt(0.1, Idle));
        // Muted, it doesn't count.
        swing.Muted = true;
        Assert.Equal(1, stack.MixAt(0.3, Idle));
        swing.Muted = false;
        // A Combine strip adds the state's additions: it leaves the weight as the layers below give it.
        stack.Layers.Add(Layer(Strip("swing", 0, s => { s.Mode = BlendMode.Combine; s.Extrapolation = Extrapolation.Hold; })));
        Assert.Equal(0.75, stack.MixAt(0.3, Idle), 12);
        // A strip blending in: the ramp's influence.
        stack.Layers.Add(Layer(Strip("swing", 0.3, s => { s.BlendIn = 0.2; s.Extrapolation = Extrapolation.Nothing; })));
        Assert.Equal(0.75 * 0.5, stack.MixAt(0.4, Idle), 12);
    }

    [Fact]
    public void AFadeLayerMixesTheWeightByItsEntriesFades()
    {
        var stack = new AnimationStack(Figure.Value.Skeleton);
        var fades = new FadeLayer();
        // The idle, then a swing fading in over it from 1 s over 0.5 s, then the idle again fading in over both from 1.25 s
        // over 0.5 s: each fade mixes toward its side as a channel's does.
        fades.Entries.Add(new FadeEntry(Strip("idle", 0), double.NegativeInfinity, 0));
        fades.Entries.Add(new FadeEntry(Strip("swing", 1), 1, 0.5));
        fades.Entries.Add(new FadeEntry(Strip("idle", 1.25), 1.25, 0.5));
        stack.Layers.Add(fades);
        Assert.Equal(1, stack.MixAt(0.5, Idle));
        Assert.Equal(0.6, stack.MixAt(1.2, Idle), 12);
        // At 1.4 s: 1 − 0.8 = 0.2 after the swing's fade, then three tenths of the way to the idle's 1: 0.44.
        Assert.Equal(0.44, stack.MixAt(1.4, Idle), 12);
        // At 1.5 s the swing is all in (0), the idle half: 0.5.
        Assert.Equal(0.5, stack.MixAt(1.5, Idle), 12);
        // A Combine entry leaves what the layers below give (here nothing: 0) as its side.
        var over = new FadeLayer();
        over.Entries.Add(new FadeEntry(Strip("swing", 0, s => s.Mode = BlendMode.Combine), 0.5, 1));
        stack.Layers.Add(over);
        Assert.Equal(1, stack.MixAt(0.4, Idle));
        Assert.Equal(1, stack.MixAt(1, Idle));
        // An entry at an influence below 1 mixes its value in by it, over the layers below.
        var half = new FadeLayer();
        half.Entries.Add(new FadeEntry(Strip("swing", 0, s => s.Influence = 0.5), 0, 0));
        stack.Layers.Add(half);
        Assert.Equal(0.5, stack.MixAt(0.4, Idle), 12);
    }

    [Fact]
    public void AFollowFollowsItsClipsUntilTheirMarkers()
    {
        var clips = AnimationClip.AllOf(HumanoidFiles.Glb("clips"));
        var bow = clips.Single(c => c.Name == "bow");
        var hold = clips.Single(c => c.Name == "hold-bow");
        var idle = clips.Single(c => c.Name == "idle");
        var shoot = bow.Events.Single(e => e.Name == "shoot").Time;
        var skeleton = new Skeleton(ModelData.Load(HumanoidFiles.Body("male")));
        var follow = new ItemFollow(0, "nock", new Socket(skeleton, "socket.hand.R"), new Dictionary<string, string?> { ["hold-bow"] = null, ["bow"] = "shoot" });
        // A clip it lists without a marker: throughout; one with a marker: before it, not at it or after; one it doesn't list: never.
        Assert.True(follow.Follows(hold, 0) && follow.Follows(hold, hold.Duration));
        Assert.True(follow.Follows(bow, 0) && follow.Follows(bow, shoot - 1.0 / 60));
        Assert.False(follow.Follows(bow, shoot));
        Assert.False(follow.Follows(bow, shoot + 1.0 / 120));
        Assert.False(follow.Follows(idle, 0));
        // A marker the clip hasn't: the whole clip.
        var other = follow with { Clips = new Dictionary<string, string?> { ["bow"] = "loose" } };
        Assert.True(other.Follows(bow, bow.Duration));
        // Its weight from the wearer's stack: the bow until the shot, then nothing.
        var stack = new AnimationStack(skeleton);
        stack.Add(new ClipBinding(bow, skeleton), 0, s => s.Extrapolation = Extrapolation.Hold);
        Assert.Equal(1, follow.WeightAt(stack, shoot - 1.0 / 60));
        Assert.Equal(0, follow.WeightAt(stack, shoot));
    }

    [Fact]
    public void AnAssemblyRefusesWhatItCantPlace()
    {
        var (blade, guard, glyph) = (Test("composite-blade"), Test("composite-guard"), Test("composite-glyph"));
        var skeleton = new Skeleton(Test("figure"));
        var hand = new Socket(skeleton, "socket.hand.R");
        // A part joins the root or an earlier part, at a node it has.
        Assert.Throws<ArgumentException>(() => new ItemAssembly(blade, [new ItemJoin(guard, "join.guard", 1)]));
        Assert.Throws<ArgumentException>(() => new ItemAssembly(blade, [new ItemJoin(guard, "Guard", 1)]));
        Assert.Throws<ArgumentException>(() => new ItemAssembly(blade, [new ItemJoin(guard, "join.pommel")]));
        // It aims at an earlier part's node.
        Assert.Throws<ArgumentException>(() => new ItemAssembly(blade, [new ItemJoin(guard, "join.guard") { Aim = new ItemAim(1, "Guard", ItemAim.Along) }]));
        Assert.Throws<ArgumentException>(() => new ItemAssembly(blade, [new ItemJoin(guard, "join.guard") { Aim = new ItemAim(0, "Blade", Vector3.Zero) }]));
        // Drawn while followed, but no follow moves its join.
        Assert.Throws<ArgumentException>(() => new ItemAssembly(blade, [new ItemJoin(glyph, "rune.1") { WhileFollowed = true }]));
        // A follow on a part the item hasn't, or a node its part hasn't.
        Assert.Throws<ArgumentException>(() => new ItemAssembly(blade, [], [new ItemFollow(1, "nock", hand, new Dictionary<string, string?>())]));
        Assert.Throws<ArgumentException>(() => new ItemAssembly(blade, [], [new ItemFollow(0, "nock", hand, new Dictionary<string, string?>())]));
        // A weight for each follow; no root's node worlds given with a follow on the root.
        var followed = new ItemAssembly(blade, [new ItemJoin(glyph, "rune.1") { WhileFollowed = true }], [new ItemFollow(0, "rune.1", hand, new Dictionary<string, string?>())]);
        var world = skeleton.Model.WorldMatrices();
        Assert.Throws<ArgumentException>(() => followed.Place(Matrix4x4.Identity, null, world, Matrix4x4.Identity));
        Assert.Throws<InvalidOperationException>(() => followed.Place(Matrix4x4.Identity, null, world, Matrix4x4.Identity, [0.0], blade.WorldMatrices()));
        // Followed (an empty followed as a bone would be): the glyph drawn while the weight is above 0, and its place moved.
        Assert.False(followed.Place(Matrix4x4.Identity, null, world, Matrix4x4.Identity, [0.0]).Shown[1]);
        var placed = followed.Place(Matrix4x4.Identity, null, world, Matrix4x4.Identity, [0.25]);
        Assert.True(placed.Shown[1]);
        var slot = blade.Nodes.Select((n, i) => (n, i)).Single(x => x.n.Name == "rune.1").i;
        var expected = Vector3.Lerp(blade.WorldMatrices()[slot].Translation, world[hand.Node].Translation, 0.25f);
        Assert.True(Vector3.Distance(expected, placed.Worlds[0][slot].Translation) < 1e-6f);
        Assert.True(Vector3.Distance(expected, placed.Transforms[1].Translation) < 1e-6f);
        // The node's turn and size are its pose's (only its place moves), and the socket is where the wearer is placed.
        var pose = new ModelPose();
        var node = blade.Nodes[slot];
        var turn = Quaternion.CreateFromYawPitchRoll(0.4f, -0.3f, 0.2f);
        pose.Set(slot, node.Translation, turn, node.Scale);
        var wearer = Matrix4x4.CreateRotationY(0.7f) * Matrix4x4.CreateTranslation(0.5f, 0.1f, -0.8f);
        // (Before the placing: a follow on the root is set into the root's pose.)
        var posed = blade.WorldMatrices(pose)[slot];
        placed = followed.Place(Matrix4x4.Identity, pose, world, wearer, [0.25]);
        expected = Vector3.Lerp(posed.Translation, Vector3.Transform(world[hand.Node].Translation, wearer), 0.25f);
        Assert.True(Vector3.Distance(expected, placed.Worlds[0][slot].Translation) < 1e-5f, "the follow's target isn't the socket where the wearer is placed");
        var moved = posed with { M41 = expected.X, M42 = expected.Y, M43 = expected.Z };
        for (var r = 0; r < 4; r++)
            for (var c = 0; c < 4; c++)
                Assert.True(MathF.Abs(moved[r, c] - placed.Worlds[0][slot][r, c]) < 1e-5f, "the followed node lost its posed turn");
    }

    [Fact]
    public void DampedTrackTurnsTheLeastWayToPointItsAxisAtTheTarget()
    {
        var transform = Matrix4x4.CreateScale(0.8f) * Matrix4x4.CreateFromYawPitchRoll(0.4f, -0.7f, 1.1f) * Matrix4x4.CreateTranslation(0.3f, 1.2f, -0.5f);
        var axis = Vector3.Normalize(new Vector3(0.2f, -0.3f, 1));
        var target = new Vector3(1.5f, 0.2f, 0.4f);
        var tracked = ItemAssembly.DampedTrack(transform, axis, target);
        // The origin and the size kept; the axis toward the target.
        Assert.True(Vector3.Distance(transform.Translation, tracked.Translation) < 1e-6f);
        var now = Vector3.TransformNormal(axis, tracked);
        Assert.Equal(0.8f * axis.Length(), now.Length(), 4);
        Assert.True(Vector3.Dot(Vector3.Normalize(now), Vector3.Normalize(target - tracked.Translation)) > 1 - 1e-6f);
        // The least turn: about the axis across both ways, so a direction along it doesn't move.
        var before = Vector3.Normalize(Vector3.TransformNormal(axis, transform));
        var across = Vector3.Normalize(Vector3.Cross(before, Vector3.Normalize(target - transform.Translation)));
        Matrix4x4.Invert(transform, out var back);
        var fixedDirection = Vector3.TransformNormal(across, back);
        Assert.True(Vector3.Distance(Vector3.Normalize(Vector3.TransformNormal(fixedDirection, tracked)), across) < 1e-5f);
        // Pointing straight away: half a turn (the axis now at the target), the origin kept.
        var away = transform.Translation - Vector3.TransformNormal(axis, transform);
        var turned = ItemAssembly.DampedTrack(transform, axis, away);
        Assert.True(Vector3.Dot(Vector3.Normalize(Vector3.TransformNormal(axis, turned)), Vector3.Normalize(away - transform.Translation)) > 1 - 1e-5f);
        // Already pointing at it: unchanged.
        var ahead = transform.Translation + 2 * Vector3.TransformNormal(axis, transform);
        Assert.Equal(transform, ItemAssembly.DampedTrack(transform, axis, ahead));
    }

    [Fact]
    public void AnItemsSizeScalesItAboutItsGrip()
    {
        var (figure, skeleton, clips) = Figure.Value;
        var world = figure.WorldMatrices(new ClipBinding(clips.Single(c => c.Name == "swing"), skeleton).Pose(0.2));
        var socket = new Socket(skeleton, "socket.hand.R");
        var place = Matrix4x4.CreateRotationY(0.5f) * Matrix4x4.CreateTranslation(1, 0, 2);
        var whole = socket.ItemTransform(world, place);
        Assert.Equal(whole, socket.ItemTransform(world, place, 1));
        var small = socket.ItemTransform(world, place, 0.773f);
        // The grip where it was, every point of the item 0.773 times as far from it, turned alike.
        Assert.True(Vector3.Distance(whole.Translation, small.Translation) < 1e-6f);
        var point = new Vector3(0.1f, -0.2f, -0.9f);
        var expected = whole.Translation + 0.773f * (Vector3.Transform(point, whole) - whole.Translation);
        Assert.True(Vector3.Distance(expected, Vector3.Transform(point, small)) < 1e-6f);
    }
}

/// <summary>
/// Composite items on an actor (GM3 step 11; GM3-P11, GM3-P13, Q2): each part drawn where it joins, in its own palette
/// (its own, else its item's, else the actor's), at the item's size; a garment in its own palette with a part on its
/// slot; the bow's arrow drawn while the nock follows the drawing hand, the string's nock at rest when it doesn't; a held
/// item's chains hang from it at its size.
/// </summary>
[Collection("GPU")]
public class CompositeActorTests(GpuFixture gpu)
{
    static string TestModel(string name) => Path.Combine(Render3DReferenceTests.ModelDirectory, name + ".glb");

    static UiDocument Document()
    {
        var document = new UiDocument(TestFonts.Library);
        document.SetViewport(300, 200);
        document.Update(0);
        return document;
    }

    View3D NewView() => new(gpu.Device)
    {
        Camera = new Camera3D(Projection.Orthographic, new(2.4f, 1.6f, 3.2f), new(0, 1.05f, 0), OrthographicHeight: 2.5f).ToCamera(),
        Sun = new SunLight(new(1, 1.1f, 0.7f), 3),
    };

    /// <summary>A new-style palette giving every slot named this one colour (lit and shadow alike), glowing if asked.</summary>
    static Palette Plain(string hex, Vector3? glow = null, params string[] slots)
    {
        var palette = new Palette { NewStyle = true };
        var colour = Colors.LinearFromHex(hex);
        foreach (var slot in slots)
            palette.Set(slot, new PaletteTone(colour, colour) { Glow = glow });
        return palette;
    }

    static readonly string[] Roles = ["body", "edge", "deep", "trim", "hold", "rune", "wrap", "metal", "feather"];

    /// <summary>The draw items of a model's meshes among the view's (each mesh is its model's own).</summary>
    static List<DrawItem> ItemsOf(View3D view, Model model)
    {
        var own = new List<DrawItem>();
        model.Draw(own, Matrix4x4.Identity);
        var meshes = own.Select(i => i.Mesh).ToHashSet();
        return [.. view.Items.Where(i => meshes.Contains(i.Mesh))];
    }

    [Fact]
    public void EachPartIsDrawnWhereItJoinsInItsOwnPaletteAtTheItemsSize()
    {
        using var body = Model.Load(gpu.Device, TestModel("figure"));
        using var blade = Model.Load(gpu.Device, TestModel("composite-blade"));
        using var guard = Model.Load(gpu.Device, TestModel("composite-guard"));
        using var handle = Model.Load(gpu.Device, TestModel("composite-handle"));
        using var glyph = Model.Load(gpu.Device, TestModel("composite-glyph"));
        using var view = NewView();
        var skeleton = new Skeleton(body.Data);
        var scene = new SceneView(view);
        var mark = scene.Root.Add("mark");
        mark.Translation = new Vector3(0.3f, 0, -0.2f);
        var actor = mark.Attach(new Actor(body, new Animator(new AnimationStack(skeleton))) { Palette = Plain("#ff0000", null, Roles) });
        var socket = new Socket(skeleton, "socket.hand.R");
        var glow = new Vector3(0.6f, 0.3f, 0.1f);
        actor.Items.Add(new ActorItem(blade, socket)
        {
            Palette = Plain("#00ff00", null, Roles), Scale = 0.5f,
            Parts =
            [
                new(guard, "join.guard") { Palette = Plain("#0000ff", null, Roles) },
                new(handle, "join.handle"),
                new(glyph, "rune.2") { Palette = Plain("#ffffff", glow, "rune") },
            ],
        });
        var document = Document();
        document.AddFrameClient(scene);
        document.Update(1.0 / 60);
        Vector4 Lit(string hex) => Colors.LinearFromHex(hex) is var c ? new Vector4(c.X, c.Y, c.Z, 1) : default;
        // The blade and the handle in the item's palette, the guard in its own, the glyph glowing in its own.
        Assert.All(ItemsOf(view, blade), i => Assert.Equal(Lit("#00ff00"), i.Color));
        Assert.All(ItemsOf(view, handle), i => Assert.Equal(Lit("#00ff00"), i.Color));
        Assert.All(ItemsOf(view, guard), i => Assert.Equal(Lit("#0000ff"), i.Color));
        Assert.All(ItemsOf(view, glyph), i => Assert.Equal(glow, i.Glow));
        Assert.NotEmpty(ItemsOf(view, glyph));
        // Each where it joins: the root on its socket at half its size, each part at its join's place through it.
        var placement = actor.Placement;
        var world = body.Data.WorldMatrices(actor.Animator.Pose());
        var placed = actor.PlaceItem(0);
        Assert.Equal(socket.ItemTransform(world, placement, 0.5f), placed.Transforms[0]);
        var parts = new[] { blade, guard, handle, glyph };
        for (var k = 0; k < parts.Length; k++)
        {
            var model = parts[k];
            var drawn = ItemsOf(view, model);
            var rest = model.Data.WorldMatrices();
            var node = model.Data.Nodes.Select((n, i) => (n, i)).First(x => x.n.Mesh >= 0).i;
            Assert.Contains(drawn, i => Near(i.Model, rest[node] * placed.Transforms[k]));
        }
        var join = blade.Data.Nodes.Select((n, i) => (n, i)).Single(x => x.n.Name == "join.guard").i;
        Assert.True(Vector3.Distance((blade.Data.WorldMatrices()[join] * placed.Transforms[0]).Translation, placed.Transforms[1].Translation) < 1e-6f);
        // Half its size: the guard's join 0.105 m up the blade from the grip, here 52.5 mm.
        Assert.Equal(0.0525, Vector3.Distance(placed.Transforms[0].Translation, placed.Transforms[1].Translation), 4);
        // With no palette of its own, the item draws in the actor's.
        actor.Items[0] = actor.Items[0] with { Palette = null };
        document.Update(2.0 / 60);
        Assert.All(ItemsOf(view, blade), i => Assert.Equal(Lit("#ff0000"), i.Color));
        Assert.All(ItemsOf(view, guard), i => Assert.Equal(Lit("#0000ff"), i.Color));
    }

    /// <summary>
    /// The stand-in breastplate was fitted on the fit woman as she is committed: make_models.py writes the sha256 of the
    /// mannequin it read (Assets/Models/anime/mannequins/human-female-average.glb) into the plate's mesh's extras
    /// (<c>fittedOn</c>), and a changed woman fails here until make-blender-references.sh makes the plate again (and renders
    /// what draws it: new-style-two-metals, item-breastplate-still and -details; the manager's choice of 2026-12-19).
    /// </summary>
    [Fact]
    public void TheBreastplateIsFittedOnTheCommittedFitWoman()
    {
        var woman = Path.Combine(HumanoidFiles.Engine, "Assets", "Models", "anime", "mannequins", "human-female-average.glb");
        var glb = File.ReadAllBytes(TestModel("composite-breastplate"));
        using var gltf = JsonDocument.Parse(glb.AsMemory(20, BitConverter.ToInt32(glb, 12)));
        var fitted = gltf.RootElement.GetProperty("nodes").EnumerateArray()
            .Where(n => n.TryGetProperty("extras", out var extras) && extras.TryGetProperty("fittedOn", out _))
            .Select(n => n.GetProperty("extras").GetProperty("fittedOn").GetString()).ToList();
        Assert.Equal([Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(woman)))], fitted);
    }

    [Fact]
    public void AGarmentIsDrawnInItsOwnPaletteWithAPartOnItsSlot()
    {
        using var body = Model.Load(gpu.Device, Path.Combine(HumanoidFiles.Engine, "Assets", "Models", "anime", "mannequins", "human-female-average.glb"));
        using var plate = Model.Load(gpu.Device, TestModel("composite-breastplate"));
        using var glyph = Model.Load(gpu.Device, TestModel("composite-glyph"));
        using var view = NewView();
        var skeleton = new Skeleton(body.Data);
        var scene = new SceneView(view);
        // In a strike, so the chest the plate is skinned to is turned from its rest.
        var stack = new AnimationStack(skeleton);
        stack.Add(new ClipBinding(AnimationClip.AllOf(HumanoidFiles.Glb("clips")).Single(c => c.Name == "strike"), skeleton), 0, s => s.Extrapolation = Extrapolation.Hold);
        var actor = scene.Root.Add("mark").Attach(new Actor(body, new Animator(stack)) { Palette = Plain("#ff0000", null, Roles) });
        var glow = new Vector3(0.2f, 0.5f, 0.9f);
        var garment = new Garment(plate.Data, skeleton);
        actor.Garments.Add(new ActorGarment(plate, garment)
        {
            Palette = Plain("#00ffff", null, Roles),
            Parts = [new(glyph, "rune.1") { Palette = Plain("#ffffff", glow, "rune") }],
        });
        var document = Document();
        document.AddFrameClient(scene);
        document.Update(0.3);
        Vector4 Lit(string hex) => Colors.LinearFromHex(hex) is var c ? new Vector4(c.X, c.Y, c.Z, 1) : default;
        Assert.NotEmpty(ItemsOf(view, plate));
        Assert.All(ItemsOf(view, plate), i => Assert.Equal(Lit("#00ffff"), i.Color));
        var drawn = Assert.Single(ItemsOf(view, glyph));
        Assert.Equal(glow, drawn.Glow);
        // On its slot as the garment's bones place it on the posed body (the slot's world in the garment, moved with the chest).
        var rest = body.Data.WorldMatrices();
        var posed = body.Data.WorldMatrices(actor.Animator.Pose());
        var slot = plate.Data.Nodes.Select((n, i) => (n, i)).Single(x => x.n.Name == "rune.1").i;
        var expected = garment.WorldMatrices(rest, posed)[slot] * actor.Placement;
        Assert.True(Vector3.Distance(expected.Translation, (garment.WorldMatrices(rest, rest)[slot] * actor.Placement).Translation) > 0.01f, "the strike doesn't move the chest");
        var glyphNode = glyph.Data.Roots[0];
        Assert.True(Near(drawn.Model, glyph.Data.WorldMatrices()[glyphNode] * expected));
        // Its palette taken away: the actor's.
        actor.Garments[0] = actor.Garments[0] with { Palette = null };
        document.Update(2.0 / 60);
        Assert.All(ItemsOf(view, plate), i => Assert.Equal(Lit("#ff0000"), i.Color));
    }

    [Fact]
    public void TheArrowIsDrawnWhileTheNockFollowsTheDrawingHand()
    {
        using var body = Model.Load(gpu.Device, HumanoidFiles.Body("male"));
        using var limbs = Model.Load(gpu.Device, TestModel("composite-limbs"));
        using var grip = Model.Load(gpu.Device, TestModel("composite-grip"));
        using var bowstring = Model.Load(gpu.Device, TestModel("composite-string"));
        using var arrow = Model.Load(gpu.Device, TestModel("composite-arrow"));
        using var view = NewView();
        var skeleton = new Skeleton(body.Data);
        var clips = AnimationClip.AllOf(HumanoidFiles.Glb("clips"));
        var stack = new AnimationStack(skeleton);
        // hold-bow for half a second, then nothing (the rest pose): the nock follows the right hand, then lets go.
        stack.Add(new ClipBinding(clips.Single(c => c.Name == "hold-bow"), skeleton), 0, s => { s.ClipEnd = 0.5; s.Extrapolation = Extrapolation.Nothing; });
        var scene = new SceneView(view);
        var mark = scene.Root.Add("mark");
        mark.Translation = new Vector3(0.4f, 0, -0.3f);
        mark.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, 0.6f);
        var actor = mark.Attach(new Actor(body, new Animator(stack)));
        var hand = new Socket(skeleton, "socket.hand.R");
        actor.Items.Add(new ActorItem(limbs, new Socket(skeleton, "socket.hand.L"))
        {
            Parts =
            [
                new(grip, "join.guard"), new(bowstring, "join.string"),
                new(arrow, "nock", 2) { Aim = new ItemAim(1, "rest", ItemAim.Along), WhileFollowed = true },
            ],
            Follows = [new ItemFollow(2, "nock", hand, new Dictionary<string, string?> { ["hold-bow"] = null })],
        });
        var document = Document();
        document.AddFrameClient(scene);
        document.Update(0.2);
        var nock = bowstring.Data.Nodes.Select((n, i) => (n, i)).Single(x => x.n.Name == "nock").i;
        var placed = actor.PlaceItem(0);
        var handWorld = (body.Data.WorldMatrices(actor.Animator.Pose())[hand.Node] * actor.Placement).Translation;
        Assert.True(Vector3.Distance(handWorld, (placed.Worlds[2][nock] * placed.Transforms[2]).Translation) < 1e-5f, "the nock isn't on the hand");
        Assert.NotEmpty(ItemsOf(view, arrow));
        // The string drawn skinned to the moved nock.
        var stringItem = Assert.Single(ItemsOf(view, bowstring));
        Assert.NotNull(stringItem.Skin);
        document.Update(1.0);
        placed = actor.PlaceItem(0);
        Assert.Empty(ItemsOf(view, arrow));
        Assert.False(placed.Shown[3]);
        var atRest = bowstring.Data.WorldMatrices()[nock] * placed.Transforms[2];
        Assert.True(Near(atRest, placed.Worlds[2][nock] * placed.Transforms[2]), "the nock didn't go back to rest");
    }

    /// <summary>
    /// A held item's chains hang from it at its size (GM3 step 11, Q2): the flail at half its size in the hand, its chain
    /// (with presets) hangs from its haft's end where the actor draws it, each link drawn where the springs put it, the chain
    /// half as long as at its full size.
    /// </summary>
    [Fact]
    public void AHeldItemsChainHangsFromItAtItsSize()
    {
        using var body = Model.Load(gpu.Device, TestModel("springs"));
        using var flail = Model.Load(gpu.Device, TestModel("springs-flail"));
        using var view = NewView();
        var skeleton = new Skeleton(body.Data);
        var scene = new SceneView(view);
        var actor = scene.Root.Add("mark").Attach(new Actor(body, new Animator(new AnimationStack(skeleton))));
        var socket = new Socket(skeleton, "socket.hand.R");
        actor.Items.Add(new ActorItem(flail, socket) { Scale = 0.5f });
        actor.SpringPresets = SpringTesting.Presets;
        var document = Document();
        document.AddFrameClient(scene);
        for (var k = 1; k <= 120; k++)
            document.Update(k / 60.0);
        var rest = flail.Data.WorldMatrices();
        var item = view.Items.First(i => i.Group == (object)actor && i.Skin != null && i.Skin.Joints.Length == flail.Data.Skins[0].Joints.Count);
        var joints = item.Skin!.Joints.ToArray();
        var drawn = flail.Data.Skins[0].Joints.Select((node, j) => (rest[node] * joints[j] * item.Model).Translation).ToArray();
        int Joint(string name) => flail.Data.Skins[0].Joints.ToList().IndexOf(SpringTesting.Find(flail.Data, name));
        var chain = Assert.Single(actor.Springs!.Chains, c => c.Owner == flail.Data);
        // The haft's end where the item is drawn: 0.4 m up the haft at full size, 0.2 m here.
        var world = body.Data.WorldMatrices(actor.Animator.Pose());
        var haftEnd = Vector3.Transform(new Vector3(0, 0, -0.4f), socket.ItemTransform(world, actor.Placement, 0.5f));
        Assert.True(Vector3.Distance(drawn[Joint("flail.0")], haftEnd) < 1e-4f, "the chain doesn't hang from the haft's end as drawn");
        for (var j = 0; j < chain.Solver.Count; j++)
        {
            Assert.True(Vector3.Distance(drawn[Joint($"flail.{j}")], chain.Solver.Position(j).ToSingle()) < 1e-4f, $"flail.{j} isn't drawn where the springs put it");
            // Each link half its 0.08 m.
            Assert.Equal(0.04, Vector3.Distance(chain.Solver.Position(j).ToSingle(), chain.Solver.Tail(j).ToSingle()), 3);
        }
    }

    static bool Near(Matrix4x4 a, Matrix4x4 b, float within = 1e-5f)
    {
        for (var r = 0; r < 4; r++)
            for (var c = 0; c < 4; c++)
                if (MathF.Abs(a[r, c] - b[r, c]) > within)
                    return false;
        return true;
    }
}
