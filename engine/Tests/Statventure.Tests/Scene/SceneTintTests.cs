using System.Numerics;
using Statventure.Animation;
using Statventure.Render3D;
using Statventure.Scene;
using Statventure.Tests.Infrastructure;
using Statventure.Tests.Render3D;

namespace Statventure.Tests.Scene;

/// <summary>What a game shows on a figure for a moment (GM5 step D1): its colours leaning toward one, and models beside it without shadows.</summary>
[Collection("GPU")]
public class SceneTintTests(GpuFixture gpu)
{
    static string ModelPath(string file) => Path.Combine(Render3DReferenceTests.ModelDirectory, file);

    static Vector4 Half(Vector4 colour, Vector4 toward) => Colors.ToLinear((Colors.ToSrgb(colour) + Colors.ToSrgb(toward)) / 2) with { W = colour.W };

    [Fact]
    public void AFiguresColoursAndItsGearsLeanTowardOneAndComeBack()
    {
        using var model = Model.Load(gpu.Device, ModelPath("figure.glb"));
        using var sword = Model.Load(gpu.Device, ModelPath("sword.glb"));
        using var view = new View3D(gpu.Device);
        var scene = new SceneView(view);
        var skeleton = new Skeleton(model.Data);
        var actor = new Actor(model, new Animator(new AnimationStack(skeleton)));
        // (Its sword's metal has a hard highlight, the figure none.)
        var metal = new Palette();
        foreach (var material in sword.Data.Materials)
            metal.Set(material.Name, new PaletteTone(new(.2f, .3f, .4f, 1)) { Shine = new(new(.1f, .5f, .9f, 1), .3f, .6f) });
        actor.Items.Add(new ActorItem(sword, new Socket(skeleton, "socket.hand.R")) { Palette = metal });
        scene.Root.Add("before").Instance(sword);
        scene.Root.Add("figure").Attach(actor);
        var beside = scene.Root.Add("beside").Instance(sword);
        scene.Refresh();
        var plain = view.Items.ToList();
        Assert.NotSame(actor, plain[0].Group);
        Assert.NotSame(actor, plain[^1].Group);
        Assert.True(plain.Where(item => item.Group == (object)actor).Select(item => item.Mesh).Distinct().Count() > 1);
        Assert.Equal((true, true), (plain.Any(item => item.Shine is null), plain.Any(item => item.Shine is not null)));
        // (Its own opacity doesn't count.)
        var red = new Vector4(1, 0, 0, .5f);

        actor.Tint = (red, .5f);
        Assert.True(scene.Refresh());
        Assert.False(scene.Refresh());
        for (var i = 0; i < plain.Count; i++)
        {
            var (before, now) = (plain[i], view.Items[i]);
            var own = before.Group == (object)actor;
            Assert.True(Vector4.Distance(own ? Half(before.Color, red) : before.Color, now.Color) < 1e-4f);
            Assert.True(Vector4.Distance(own ? Half(before.Shadow, red) : before.Shadow, now.Shadow) < 1e-4f);
            Assert.Equal((before.Glow, before.Ink), (now.Glow, now.Ink));
            Assert.Equal((before.Shine?.Roughness, before.Shine?.Threshold), (now.Shine?.Roughness, now.Shine?.Threshold));
            if (before.Shine is { } shine)
                Assert.True(Vector4.Distance(own ? Half(shine.Color, red) : shine.Color, now.Shine!.Value.Color) < 1e-4f);
        }
        actor.Tint = (red, 1);
        scene.Refresh();
        Assert.All(view.Items.Where(item => item.Group == (object)actor), item => Assert.True(Vector4.Distance(new(1, 0, 0, 1), item.Color) < 1e-4f));
        actor.Tint = default;
        Assert.True(scene.Refresh());
        Assert.Equal(plain.Select(item => (item.Color, item.Shadow)), view.Items.Select(item => (item.Color, item.Shadow)));

        // A model placed by itself leans too (the ground under a spell's light), the figure doesn't with it.
        beside.Tint = (red, .5f);
        Assert.True(scene.Refresh());
        for (var i = 0; i < plain.Count; i++)
        {
            var (before, now) = (plain[i], view.Items[i]);
            var own = beside.Roots.Any(root => root == (object?)before.Group);
            Assert.True(Vector4.Distance(own ? Half(before.Color, red) : before.Color, now.Color) < 1e-4f);
            Assert.True(Vector4.Distance(own ? Half(before.Shadow, red) : before.Shadow, now.Shadow) < 1e-4f);
        }
        beside.Tint = default;
        Assert.True(scene.Refresh());
        Assert.Equal(plain.Select(item => (item.Color, item.Shadow)), view.Items.Select(item => (item.Color, item.Shadow)));

        // A model that casts no shadow, beside a figure that does.
        Assert.All(view.Items, item => Assert.True(item.CastsShadow));
        beside.CastsShadows = false;
        Assert.True(scene.Refresh());
        Assert.False(view.Items[^1].CastsShadow);
        Assert.All(view.Items.Where(item => item.Group == plain[0].Group || item.Group == (object)actor), item => Assert.True(item.CastsShadow));
    }
}
