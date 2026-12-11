using System.Numerics;
using Statventure.Animation;
using Statventure.Render3D;
using Statventure.Scene;
using Statventure.Tests.Canvas;
using Statventure.Tests.Infrastructure;
using Statventure.Tests.Render3D;
using Statventure.UI.Dom;

namespace Statventure.Tests.Animation;

/// <summary>
/// A figure's springs in a scene (Docs/Animation.md, "Spring bones"; GM3-P3, GM3-P5, GM3-P6, GM3-P8): an actor swings its
/// chains and its garments' only with presets, after the clips' pose and before skinning (the draw items' joints); on the
/// document's frames, a held animator's springs still step, a paused clock changes nothing, settled chains give the view
/// no new items; a seek replays the last 1.25 s, whatever came before; a held item's chains hang from it as it is drawn,
/// in its own clips' pose.
/// </summary>
[Collection("GPU")]
public class SpringActorTests(GpuFixture gpu)
{
    static string ModelPath(string file) => Path.Combine(Render3DReferenceTests.ModelDirectory, file);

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

    /// <summary>The joints' matrices of the actor's draw item skinned to <paramref name="model"/>'s first skin (by its joints' count).</summary>
    static Matrix4x4[] Joints(View3D view, Actor actor, ModelData model) =>
        view.Items.First(i => i.Group == (object)actor && i.Skin != null && i.Skin.Joints.Length == model.Skins[0].Joints.Count).Skin!.Joints.ToArray();

    /// <summary>The joint index of a node in a model's first skin.</summary>
    static int JointOf(ModelData model, string name) => model.Skins[0].Joints.ToList().IndexOf(SpringTesting.Find(model, name));

    static bool Near(Matrix4x4 a, Matrix4x4 b, float within = 1e-5f)
    {
        for (var r = 0; r < 4; r++)
            for (var c = 0; c < 4; c++)
                if (MathF.Abs(a[r, c] - b[r, c]) > within)
                    return false;
        return true;
    }

    [Fact]
    public void AFiguresSpringsSwingItsChainsAndItsCapeOnlyWithPresets()
    {
        using var body = Model.Load(gpu.Device, ModelPath("springs.glb"));
        using var cape = Model.Load(gpu.Device, ModelPath("springs-cape.glb"));
        using var view = NewView();
        var skeleton = new Skeleton(body.Data, [cape.Data]);
        var animator = new Animator(new AnimationStack(skeleton));
        var scene = new SceneView(view);
        var mark = scene.Root.Add("mark");
        var actor = mark.Attach(new Actor(body, animator));
        actor.Garments.Add(new ActorGarment(cape, new Garment(cape.Data, skeleton)));
        var document = Document();
        document.AddFrameClient(scene);
        var frame = 0;
        // A frame of the document's (1/60 s on, or none: the clock paused): whether the view was given new items.
        bool Next(bool on = true)
        {
            var before = view.Items;
            frame += on ? 1 : 0;
            document.Update(frame / 60.0);
            return !ReferenceEquals(before, view.Items);
        }
        // Without presets: no springs, the chains at rest, nothing new after the first frame.
        Next();
        Next();
        Assert.Null(actor.Springs);
        Assert.False(Next());
        Matrix4x4[][] All() => [Joints(view, actor, body.Data), Joints(view, actor, cape.Data)];
        var rest = All();
        Assert.NotEqual(rest[0].Length, rest[1].Length);
        var (rope, thigh, strip) = (JointOf(body.Data, "rope.3"), JointOf(body.Data, "thigh.L"), JointOf(cape.Data, "cape.M.3"));
        // With them: the body's thirteen chains and the cape's three, replayed at once (a still second: hanging).
        actor.SpringPresets = SpringTesting.Presets;
        Assert.True(Next());
        Assert.Equal((13, 3), (actor.Springs!.Chains.Count(c => c.Owner == body.Data), actor.Springs.Chains.Count(c => c.Owner == cape.Data)));
        // The figure walked sideways at 9 m/s for a sixth of a second (under the carry's speed): the rope and the cape swing,
        // the clips' bones don't.
        for (var k = 0; k < 10; k++)
        {
            mark.Translation += new Vector3(0.15f, 0, 0);
            Assert.True(Next());
        }
        var swung = All();
        Assert.False(Near(rest[0][rope], swung[0][rope], 0.01f), "the rope didn't swing");
        Assert.False(Near(rest[1][strip], swung[1][strip], 0.01f), "the cape didn't swing");
        Assert.True(Near(rest[0][thigh], swung[0][thigh]), "a bone the clips pose moved");
        // They settle, and then the view gets no new items.
        var (frames, quiet) = (0, 0);
        for (; quiet < 60 && frames < 3000; frames++)
            quiet = Next() ? 0 : quiet + 1;
        Assert.InRange(frames, 61, 2999);
        // A held animator (the battle paused: the scene's rate 0) still steps the springs: a move swings them.
        scene.Rate = 0;
        mark.Translation += new Vector3(0, 0, 0.15f);
        var moving = 0;
        for (var k = 0; k < 20; k++)
            moving += Next() ? 1 : 0;
        Assert.Equal(20, moving);
        // A paused clock (frames of no time) changes nothing.
        var paused = All();
        for (var k = 0; k < 5; k++)
            Assert.False(Next(on: false));
        Assert.Equal(paused, All());
        // The cape taken off: its chains go, the body's stay.
        actor.Garments.Clear();
        Assert.True(Next());
        Assert.Equal(13, actor.Springs!.Chains.Count());
        actor.Garments.Add(new ActorGarment(cape, new Garment(cape.Data, skeleton)));
        Assert.True(Next());
        Assert.Equal(16, actor.Springs.Chains.Count());
        // Presets taken away: no springs, the chains back at rest.
        actor.SpringPresets = null;
        Assert.True(Next());
        Assert.Null(actor.Springs);
        var off = All();
        Assert.True(Near(rest[0][rope], off[0][rope]) && Near(rest[1][strip], off[1][strip]));
    }

    /// <summary>
    /// GM3 step 5, an item's own chains (Docs/Animation.md, "Spring bones", "An item's own chains"): a flail held on the
    /// hand's socket brings its chain, hung from its haft as the actor draws the flail; only with presets. Still, its chain
    /// hangs from the haft's end under gravity and its links are drawn where the springs put them; moved, it swings; the
    /// sword in the other hand has no chain and is drawn at rest; taken out of the hand, its chain goes. An item with a chain
    /// on a bone the body's springs move is refused.
    /// </summary>
    [Fact]
    public void AHeldItemsChainHangsFromItAsItIsDrawnAndSwings()
    {
        using var body = Model.Load(gpu.Device, ModelPath("springs.glb"));
        using var flail = Model.Load(gpu.Device, ModelPath("springs-flail.glb"));
        using var sword = Model.Load(gpu.Device, ModelPath("sword.glb"));
        using var view = NewView();
        var skeleton = new Skeleton(body.Data);
        var scene = new SceneView(view);
        var mark = scene.Root.Add("mark");
        var actor = mark.Attach(new Actor(body, new Animator(new AnimationStack(skeleton))));
        var socket = new Socket(skeleton, "socket.hand.R");
        actor.Items.Add(new ActorItem(flail, socket));
        actor.Items.Add(new ActorItem(sword, new Socket(skeleton, "socket.back")));
        var document = Document();
        document.AddFrameClient(scene);
        var frame = 0;
        void Next()
        {
            frame++;
            document.Update(frame / 60.0);
        }
        // The flail's joints as drawn, in the world: each joint's place (its rest world in the item times its drawn matrix,
        // which is in the item's model space, then the draw item's transform).
        var rest = flail.Data.WorldMatrices();
        Vector3[] Drawn()
        {
            var item = view.Items.First(i => i.Group == (object)actor && i.Skin != null && i.Skin.Joints.Length == flail.Data.Skins[0].Joints.Count);
            var joints = item.Skin!.Joints.ToArray();
            return [.. flail.Data.Skins[0].Joints.Select((node, j) => (rest[node] * joints[j] * item.Model).Translation)];
        }
        int Joint(string name) => JointOf(flail.Data, name);
        Next();
        Next();
        Assert.Null(actor.Springs);
        var still = Drawn();
        var haftEnd = still[Joint("flail.0")];
        Assert.True(Vector3.Distance(still[Joint("flail.end")], haftEnd) > 0.3f, "the chain at rest isn't held straight out");
        // With presets: the flail's chain (and the body's thirteen), the sword none.
        actor.SpringPresets = SpringTesting.Presets;
        Next();
        var chain = Assert.Single(actor.Springs!.Chains, c => c.Owner == flail.Data);
        Assert.Equal(14, actor.Springs.Chains.Count());
        Assert.Equal(0, actor.Springs.SlotItems[chain.Solver.Joints[0].Slot]);
        Assert.Null(actor.Springs.ApplyItem(1, null));
        for (var k = 0; k < 120; k++)
            Next();
        var hanging = Drawn();
        // The haft stays where the hand holds it; the chain hangs from its end, its last tail (the ball) below it, nearly
        // its whole length down; each link drawn where the springs put its joint, the ball at the chain's last tail.
        Assert.True(Vector3.Distance(hanging[Joint("flail.0")], haftEnd) < 1e-5f, "the haft moved");
        var ball = hanging[Joint("flail.end")];
        Assert.True(haftEnd.Y - ball.Y > 0.29f, $"the ball hangs only {haftEnd.Y - ball.Y:F3} m below the haft's end");
        for (var j = 0; j < chain.Solver.Count; j++)
        {
            Assert.True(Vector3.Distance(hanging[Joint($"flail.{j}")], chain.Solver.Position(j).ToSingle()) < 1e-4f, $"flail.{j} isn't drawn where the springs put it");
            var next = j + 1 < chain.Solver.Count ? $"flail.{j + 1}" : "flail.end";
            Assert.True(Vector3.Distance(hanging[Joint(next)], chain.Solver.Tail(j).ToSingle()) < 1e-4f, $"{next} isn't drawn at flail.{j}'s tail");
        }
        // The figure moved sideways: the chain swings behind the haft.
        for (var k = 0; k < 10; k++)
        {
            mark.Translation += new Vector3(0.15f, 0, 0);
            Next();
        }
        var swung = Drawn();
        var haft = swung[Joint("flail.0")];
        Assert.True(MathF.Abs(swung[Joint("flail.end")].X - haft.X) > 0.05f, "the chain didn't swing");
        // Taken out of the hand: its chain goes.
        actor.Items.RemoveAt(0);
        Next();
        Assert.Equal(13, actor.Springs!.Chains.Count());
        // On a bone the body's springs move, an item with a chain is refused.
        var onTheRope = new HeldItem(flail.Data, new Socket(skeleton, "rope.2"));
        var problem = Assert.Throws<ArgumentException>(() => new FigureSprings(body.Data, [], SpringTesting.Presets, null, [onTheRope])).Message;
        Assert.Contains("rope.2", problem);
    }

    /// <summary>
    /// GM3 step 5, an item's own chains in its own clips' pose: the flail held in the hand, its haft turned upright by its
    /// own clip of the wearer's state (<see cref="ItemAnimation"/>), hangs its chain from the haft as the clip turns it; every
    /// chain's joints, the flail's and the body's (its rope's have the flail's links' numbers in their own model), are drawn
    /// where the springs put them: an item's chain turns only the item.
    /// </summary>
    [Fact]
    public void AHeldItemsChainHangsFromItInItsOwnClipsPose()
    {
        using var body = Model.Load(gpu.Device, ModelPath("springs.glb"));
        using var flail = Model.Load(gpu.Device, ModelPath("springs-flail.glb"));
        using var view = NewView();
        var skeleton = new Skeleton(body.Data);
        var stack = new AnimationStack(skeleton);
        // The wearer's one state, "hold", its own clip empty; the flail's "hold" turns its haft from lying along the figure's
        // front to upright in the item.
        var hold = AnimationClip.From(body.Data, new ModelAnimation("hold", []));
        var machine = new StateMachine(new StateMachineBuilder("hold").Layer("base", BlendMode.Replace, "hold", l => l.State("hold", "hold")).Build(),
            stack, _ => new ClipBinding(hold, skeleton));
        var haft = SpringTesting.Find(flail.Data, "haft");
        var upright = new ModelAnimationChannel(haft, AnimationPath.Rotation, AnimationInterpolation.Linear, [0, 1], [0, 0, 0, 1, 0, 0, 0, 1]);
        var data = flail.Data;
        var clipped = new ModelData
        {
            Nodes = data.Nodes, Meshes = data.Meshes, Materials = data.Materials, Skins = data.Skins, Roots = data.Roots,
            Cameras = data.Cameras, Lights = data.Lights, Animations = [new ModelAnimation("hold", [upright])],
        };
        var scene = new SceneView(view);
        var mark = scene.Root.Add("mark");
        var actor = mark.Attach(new Actor(body, new Animator(stack, machine)) { SpringPresets = SpringTesting.Presets });
        actor.Items.Add(new ActorItem(flail, new Socket(skeleton, "socket.hand.R"), new ItemAnimation(clipped, machine)));
        var document = Document();
        document.AddFrameClient(scene);
        for (var frame = 1; frame <= 60; frame++)
            document.Update(frame / 60.0);
        // A model's joints as drawn, in the world, by node (each joint's rest world in its model times its drawn matrix,
        // then the draw item's transform), and the draw item's transform.
        (Dictionary<int, Vector3> Joints, Matrix4x4 Model) Drawn(ModelData model)
        {
            var item = view.Items.First(i => i.Group == (object)actor && i.Skin != null && i.Skin.Joints.Length == model.Skins[0].Joints.Count);
            var rest = model.WorldMatrices();
            var joints = item.Skin!.Joints.ToArray();
            return (model.Skins[0].Joints.Select((node, j) => (node, (rest[node] * joints[j] * item.Model).Translation)).ToDictionary(), item.Model);
        }
        // The haft is drawn upright: turned a quarter turn from where it lies at rest.
        var (links, transform) = Drawn(data);
        var restWorld = data.WorldMatrices();
        var link = SpringTesting.Find(data, "flail.0");
        var atRest = Vector3.Normalize(Vector3.TransformNormal(restWorld[link].Translation - restWorld[haft].Translation, transform));
        var turned = Vector3.Normalize(links[link] - links[haft]);
        Assert.InRange(MathF.Acos(Vector3.Dot(atRest, turned)) * 180 / MathF.PI, 89, 91);
        var chains = actor.Springs!.Chains.ToList();
        Assert.Equal(14, chains.Count);
        foreach (var (owner, _, joints, solver) in chains)
        {
            var drawn = owner == data ? links : Drawn(owner).Joints;
            for (var j = 0; j < joints.Count; j++)
                Assert.True(Vector3.Distance(drawn[joints[j]], solver.Position(j).ToSingle()) < 1e-4f, $"{owner.Nodes[joints[j]].Name} isn't drawn where the springs put it");
        }
    }

    /// <summary>
    /// GM3-P5: a seek replays the last 1.25 s of the clips: a figure walking that seeks to a time has the springs of one
    /// that only seeks there, to the byte, whatever it played before.
    /// </summary>
    [Fact]
    public void ASeekGivesTheSpringsOfWhatItReplaysWhateverCameBefore()
    {
        using var body = Model.Load(gpu.Device, ModelPath("springs.glb"));
        using var view = NewView();
        var scene = new SceneView(view);
        Actor Walker(string name)
        {
            var skeleton = new Skeleton(body.Data);
            var stack = new AnimationStack(skeleton);
            stack.Add(new ClipBinding(AnimationClip.AllOf(body.Data).Single(c => c.Name == "walk"), skeleton), 0, strip => strip.Repeat = 100);
            var actor = scene.Root.Add(name).Attach(new Actor(body, new Animator(stack)));
            actor.SpringPresets = SpringTesting.Presets;
            return actor;
        }
        var (played, sought) = (Walker("played"), Walker("sought"));
        scene.Refresh();
        for (var k = 0; k < 100; k++)
            scene.Advance(1.0 / 60);
        var tails = played.Springs!.Chains.SelectMany(c => Enumerable.Range(0, c.Solver.Count).Select(c.Solver.Tail)).ToArray();
        played.Animator.Seek(3.25);
        sought.Animator.Seek(3.25);
        scene.Refresh();
        DVector3[] Tails(Actor actor) => [.. actor.Springs!.Chains.SelectMany(c => Enumerable.Range(0, c.Solver.Count).Select(c.Solver.Tail))];
        Assert.Equal(Tails(sought), Tails(played));
        Assert.True(SpringRig.Apart(tails, Tails(played)) > 1e-3, "the seek didn't change the springs");
    }
}
