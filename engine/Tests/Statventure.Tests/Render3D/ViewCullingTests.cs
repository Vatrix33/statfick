using System.Numerics;
using Statventure.Graphics;
using Statventure.Render3D;
using Statventure.Tests.Humanoid;
using Statventure.Tests.Infrastructure;
using Statventure.Tools.FigureBenchmark;
using Xunit.Abstractions;

namespace Statventure.Tests.Render3D;

/// <summary>
/// What a view leaves out (Docs/Renderer-3D.md, "What a view leaves out"; GM4 step B6): items and instances the camera can't see
/// are drawn in none of the passes for the picture, and a shadow map takes only what can fall into it, whether or not the
/// camera sees it. No picture tells: each is the one with everything drawn.
/// </summary>
[Collection("GPU")]
public class ViewCullingTests(GpuFixture gpu, ITestOutputHelper output)
{
    static readonly Vector4 Sky = Colors.LinearFromHex("#c9b48f");

    Renderer3D.RenderWork Draw(View3D view, int width = 480, int height = 270)
    {
        view.Invalidate();
        var frame = gpu.Device.BeginFrame();
        view.Update(frame, width, height, 1);
        gpu.Device.EndFrame(frame);
        gpu.Device.WaitIdle();
        return view.Renderer.Work;
    }

    /// <summary>A view drawn as it is, and with nothing left out of the view nor of a shadow map; the pictures and what each took.</summary>
    ((byte[] Pixels, Renderer3D.RenderWork Work) AsDrawn, (byte[] Pixels, Renderer3D.RenderWork Work) Everything) BothWays(View3D view)
    {
        (byte[], Renderer3D.RenderWork) One(bool everything)
        {
            view.Renderer.EverythingInView = view.Renderer.EveryCasterInEveryMap = everything;
            var work = Draw(view);
            return (view.Picture!.ReadPixels(), work);
        }
        var drawn = One(false);
        var whole = One(true);
        view.Renderer.EverythingInView = view.Renderer.EveryCasterInEveryMap = false;
        return (drawn, whole);
    }

    static DrawItem Cuboid(Mesh cube, Vector3 low, Vector3 high, string color, bool ground = false) =>
        new(cube, Matrix4x4.CreateTranslation(0.5f, 0.5f, 0.5f) * Matrix4x4.CreateScale(high - low) * Matrix4x4.CreateTranslation(low), Colors.LinearFromHex(color))
        {
            Shading = Shading.Cel, Shadow = Colors.LinearFromHex("#303040"), CastsShadow = true, ReceivesShadows = ground, Hatch = true, Ink = true,
        };

    static DrawItem[] Ground(Mesh cube) => [.. Enumerable.Range(0, 64).Select(i =>
        Cuboid(cube, new(i % 8 * 16 - 64, -1, i / 8 * 16 - 64), new(i % 8 * 16 - 48, 0, i / 8 * 16 - 48), i % 2 == i / 8 % 2 ? "#8a9a60" : "#7a8a58", ground: true))];

    /// <summary>
    /// A wood of 1,900 trees, most of them in a batch and 400 on their own, their lamps glowing, seen from a camera that moves
    /// over it, close and far, turns, goes down among the trees and looks across them: every picture is the one with
    /// everything drawn, the lines and the glow at its rim too. Close by, a small part is drawn; what is drawn changes on the way.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NoPictureTellsWhatItsViewLeftOut(bool newStyle)
    {
        using var cube = Mesh.FromTriangles(gpu.Device, Shape3D.Cube.Positions, Shape3D.Cube.Triangles);
        using var tree = Model.Create(gpu.Device, InstanceTests.Tree);
        var random = new Random(8);
        Placement[] Strewn(int count, float half) => [.. Enumerable.Range(0, count).Select(_ => new Placement(
            new((random.NextSingle() - 0.5f) * 2 * half, random.NextSingle() * 0.3f, (random.NextSingle() - 0.5f) * 2 * half), random.NextSingle() * 6, 0.5f + random.NextSingle()) { Tone = random.Next(3) })];
        using var batch = InstanceBatch.Create(gpu.Device, Strewn(1500, 60), 8);
        var palettes = InstanceTests.Woods(newStyle);
        var items = new List<DrawItem>(Ground(cube));
        tree.Draw(items, batch, palettes);
        foreach (var place in Strewn(400, 60))
            tree.Draw(items, place.Matrix, palettes[place.Tone]);
        using var view = new View3D(gpu.Device) { Background = Sky, Sun = new SunLight(new(-0.6f, 0.9f, 0.35f), 3), Items = items };
        var path = new List<Camera>();
        for (var step = 0; step < 6; step++)
        {
            // The map's: over the wood from its middle past its rim, and closer.
            var at = new Vector3(step * 11.3f, 0, step * 6 - 10);
            path.Add(new() { Projection = Projection.Orthographic, Position = at + new Vector3(0, 40, 33.56f), Target = at, OrthographicHeight = 60 * MathF.Pow(0.55f, step), Near = 0.1f, Far = 200 });
            // Among the trees, turning round, some of them behind the camera and some across its picture's rim.
            var turn = step * 1.1f;
            path.Add(new() { Position = new(step * 9 - 20, 1.2f, 5), Target = new(step * 9 - 20 + MathF.Sin(turn), 1.1f, 5 + MathF.Cos(turn)), VerticalFieldOfView = 0.5f + step * 0.15f, Near = 0.3f, Far = 30 + 20 * step });
        }
        List<(int Draws, int Instances, int Edges)> counts = [];
        foreach (var camera in path)
        {
            view.Camera = camera;
            var (drawn, everything) = BothWays(view);
            Assert.True(drawn.Pixels.AsSpan().SequenceEqual(everything.Pixels), $"camera {counts.Count} shows another picture than with everything drawn");
            // Five primitives a tree, one of them without ink.
            Assert.Equal((64 + 5 + 400 * 5, 1500 * 5, 4 + 400 * 4), (everything.Work.ViewDraws, everything.Work.ViewInstances, everything.Work.FeatureDraws));
            Assert.True(drawn.Work.ViewTriangles < everything.Work.ViewTriangles);
            counts.Add((drawn.Work.ViewDraws, drawn.Work.ViewInstances, drawn.Work.FeatureDraws));
        }
        output.WriteLine($"of 2,069 draws, 7,500 instances and 1,604 draws of edges: {string.Join(", ", counts)}");
        // The closest of the map's cameras, and one of those between.
        Assert.InRange(counts[10].Draws, 1, 60);
        Assert.InRange(counts[6].Instances, 5, 1500);
        Assert.True(counts.Distinct().Count() > 8, "the camera moves, and what is drawn doesn't change");
    }

    /// <summary>Posed figures too: sixteen on a plain ground, a camera close on two of them and one that has only a hand of one at its rim; the pose moves on.</summary>
    [Fact]
    public void AFigureOutOfViewIsLeftOutByItsPose()
    {
        using var crowd = new FigureCrowd(gpu.Device, HumanoidFiles.Engine, 16, FigureCrowd.Ground.Plain);
        var all = crowd.View.Items.Count;
        foreach (var (x, height) in new[] { (-3f, 1.2f), (-2.85f, 0.4f), (0.35f, 0.25f), (3.1f, 0.6f) })
        {
            crowd.Scene.Advance(0.4);
            crowd.View.Camera = new Camera { Projection = Projection.Orthographic, Position = new(x, 1.4f, 5), Target = new(x, 1, 0), OrthographicHeight = height, Near = 0.1f, Far = 50 };
            var (drawn, everything) = BothWays(crowd.View);
            output.WriteLine($"at {x}, {height} m high: {drawn.Work.ViewDraws} draws of {everything.Work.ViewDraws}");
            Assert.True(drawn.Pixels.AsSpan().SequenceEqual(everything.Pixels), $"at {x} the picture isn't the one with everything drawn");
            Assert.Equal(all, everything.Work.ViewDraws);
            Assert.InRange(drawn.Work.ViewDraws, 5, all / 2);
            Assert.Equal(everything.Work.MeshesPosed, drawn.Work.MeshesPosed);
        }
    }

    /// <summary>
    /// A pole and a tree of a batch that stand outside the view, their shadows inside: the view draws neither, the maps draw
    /// both, and the picture has the shadows (it is another one without either), as it has them with everything drawn.
    /// </summary>
    [Fact]
    public void WhatStandsOutsideTheViewStillThrowsItsShadowIntoIt()
    {
        using var cube = Mesh.FromTriangles(gpu.Device, Shape3D.Cube.Positions, Shape3D.Cube.Triangles);
        using var batch = InstanceBatch.Create(gpu.Device, [new(new(-9, 3, 1)), new(new(300, 3, 1)), new(new(-300, 3, 1))], 10);
        var ground = Ground(cube);
        var pole = Cuboid(cube, new(-9, 0, -2), new(-8.6f, 7, -1.6f), "#707070");
        var trees = Cuboid(cube, new(-0.3f, -3, -0.3f), new(0.3f, 3, 0.3f), "#4c8a3a") with { Instances = batch };
        using var view = new View3D(gpu.Device)
        {
            Background = Sky, Sun = new SunLight(new(-1, 0.8f, 0), 3),
            Camera = new Camera { Projection = Projection.Orthographic, Position = new(0, 20, 0), Target = Vector3.Zero, Up = -Vector3.UnitZ, OrthographicHeight = 8, Near = 0.1f, Far = 60 },
        };
        var pictures = new List<byte[]>();
        foreach (var (items, casts) in new (DrawItem[], int)[] { ([.. ground, pole, trees], 2), ([.. ground, trees], 1), ([.. ground, pole], 1), (ground, 0) })
        {
            view.Items = items;
            var (drawn, everything) = BothWays(view);
            Assert.True(drawn.Pixels.AsSpan().SequenceEqual(everything.Pixels), $"{casts} casters: the picture isn't the one with everything drawn");
            Assert.All(pictures, other => Assert.False(drawn.Pixels.AsSpan().SequenceEqual(other), "a shadow is missing"));
            pictures.Add(drawn.Pixels);
            // The view: two or four of the ground's tiles across its middle, and nothing else.
            Assert.InRange(drawn.Work.ViewDraws, 2, 4);
            Assert.Equal(0, drawn.Work.ViewInstances);
            // One of the three trees, in its own bucket.
            Assert.All(drawn.Work.MapInstances, count => Assert.Equal(items.Contains(trees) ? 1 : 0, count));
            Assert.All(everything.Work.MapInstances, count => Assert.Equal(items.Contains(trees) ? 3 : 0, count));
        }
    }

    /// <summary>
    /// The shadow maps are fitted to instances and to displaced ground as to anything else: a tree sixty metres high at the
    /// view's rim, alone on flat ground, throws the whole of its shadow, which a model of its own there throws, whatever the
    /// batch's other trees are drawn at; and a peak whose bounds are given with the item (a ground whose heights the vertex
    /// shader reads has flat ones of its own) the whole of the peak's. Fitted to less, the shadow's end is missing.
    /// </summary>
    [Fact]
    public void ATallInstanceAndAPeakAtTheRimKeepTheirWholeShadow()
    {
        using var cube = Mesh.FromTriangles(gpu.Device, Shape3D.Cube.Positions, Shape3D.Cube.Triangles);
        using var peak = Mesh.FromTriangles(gpu.Device, Shape3D.Tetrahedron.Positions, Shape3D.Tetrahedron.Triangles);
        using var one = InstanceBatch.Create(gpu.Device, [new(new(-38, 0, 12))]);
        // The other tree and its shadow lie south of the picture.
        using var two = InstanceBatch.Create(gpu.Device, [new(new(-38, 0, 12)) { Rank = 0.1f }, new(new(-20, 0, 30), 0, 0.1f) { Rank = 0.9f }]);
        var ground = Cuboid(cube, new(-50, -1, -50), new(50, 0, 50), "#8a9a60", ground: true);
        var tall = Cuboid(cube, new(-1, 0, -1), new(1, 60, 1), "#4c8a3a");
        using var view = new View3D(gpu.Device)
        {
            Background = Sky, Sun = new SunLight(new(-1, 1, 0.2f), 3),
            Camera = new Camera { Projection = Projection.Orthographic, Position = new(0, 200, 0), Target = Vector3.Zero, Up = -Vector3.UnitZ, OrthographicHeight = 42, Near = 0.1f, Far = 300 },
        };
        byte[] Picture(params DrawItem[] items)
        {
            view.Items = [ground, .. items];
            var (drawn, everything) = BothWays(view);
            Assert.True(drawn.Pixels.AsSpan().SequenceEqual(everything.Pixels), "the picture isn't the one with everything drawn");
            return drawn.Pixels;
        }
        // How far the shadow reaches: the last column along the tree's row where the ground is darker than in the light.
        int End(byte[] pixels, int row) => Enumerable.Range(0, 480).Last(x => pixels[(row * 480 + x) * 4] < 0x60);
        var apart = Picture(tall with { Model = tall.Model * Matrix4x4.CreateTranslation(-38, 0, 12) });
        var together = Picture(tall with { Instances = one });
        Assert.True(together.AsSpan().SequenceEqual(apart), "the instance throws another shadow than the model");
        // Its foot 0.7 m past the picture's left edge (74.7 m wide), its shadow 60 m long and turned a fifth northward: to x 23 m, the last few in half shadow.
        var end = End(together, (int)((21 + 12 - 12) / 42f * 270));
        output.WriteLine($"the shadow ends at column {end}");
        Assert.InRange(end, (int)((37.3f + 19) / 74.7f * 480), (int)((37.3f + 23) / 74.7f * 480));
        // Thinned out, the small tree is no longer drawn, and nothing in the picture changes: the maps are fitted to all of a batch.
        var both = Picture(tall with { Instances = two });
        Assert.InRange(End(both, 135), end - 1, end + 1);
        Assert.True(Picture(tall with { Instances = two, Shown = 0.5f }).AsSpan().SequenceEqual(both), "the maps moved as the batch was thinned");

        var mountain = Cuboid(peak, Vector3.Zero, Vector3.One, "#707070") with { Model = Matrix4x4.CreateTranslation(0, 0.3f, 0) * Matrix4x4.CreateScale(8, 50, 8) * Matrix4x4.CreateTranslation(-34, 0, 5) };
        var whole = Picture(mountain);
        Assert.True(Picture(mountain with { PosedBounds = (peak.BoundsMin, peak.BoundsMax) }).AsSpan().SequenceEqual(whole), "the same bounds fit other maps");
        var cut = Picture(mountain with { PosedBounds = (peak.BoundsMin, peak.BoundsMax with { Y = 0 }) });
        output.WriteLine($"the peak's shadow ends at column {End(whole, 118)}, fitted to flat ground at {End(cut, 118)}");
        Assert.True(End(whole, 118) > End(cut, 118) + 40, "the peak's shadow doesn't go by the bounds it is given");
    }

    /// <summary>
    /// Under a sun 40° wide the 16 maps see different trees at their rims: each map draws those of the buckets that reach it
    /// and no other, the sum of the buckets a caster of its own bounds would be, and the picture is the one with all of them
    /// in every map.
    /// </summary>
    [Fact]
    public void EachMapDrawsTheBucketsThatFallIntoIt()
    {
        using var cube = Mesh.FromTriangles(gpu.Device, Shape3D.Cube.Positions, Shape3D.Cube.Triangles);
        var random = new Random(5);
        // From straight above, where the boxes over the view would hide it: only those outside it are there.
        Placement[] places = [.. Enumerable.Range(0, 900).Select(i => new Placement(
            new((random.NextSingle() - 0.5f) * 24, i % 2 == 0 ? 5.7f : 0.5f + random.NextSingle() * 5, (random.NextSingle() - 0.5f) * 24), i, 0.3f)).Where(p => MathF.Abs(p.Place.X) > 2.4f || MathF.Abs(p.Place.Z) > 1.6f)];
        using var batch = InstanceBatch.Create(gpu.Device, places, 1);
        var item = Cuboid(cube, new(-0.5f), new(0.5f), "#ffffff") with { Ink = false };
        using var view = new View3D(gpu.Device)
        {
            Items = [Cuboid(cube, new(-20, -0.1f, -20), new(20, 0, 20), "#ffffff", ground: true), item with { Instances = batch }],
            Background = Sky, Sun = new SunLight(new(0.3f, 1, 0.2f), 3) { Angle = 40 },
            Camera = new Camera { Projection = Projection.Orthographic, Position = new(0, 20, 0), Target = Vector3.Zero, Up = -Vector3.UnitZ, OrthographicHeight = 2, Near = 0.1f, Far = 50 },
        };
        var (drawn, everything) = BothWays(view);
        output.WriteLine($"instances: {string.Join(" ", drawn.Work.MapInstances)} of {places.Length}; draws {string.Join(" ", drawn.Work.MapDraws)}");
        Assert.True(drawn.Pixels.AsSpan().SequenceEqual(everything.Pixels), "the picture changed with what the maps leave out");
        Assert.All(everything.Work.MapInstances, count => Assert.Equal(places.Length, count));
        Assert.All(drawn.Work.MapInstances, count => Assert.InRange(count, 1, places.Length * 3 / 4));
        Assert.True(drawn.Work.MapInstances.Distinct().Count() >= 8, "the maps leave out the same trees");
        // What falls there all the same, and then the map's own rim.
        Assert.All(drawn.Work.MapDraws, draws => Assert.InRange(draws, 2, 3));
        // The sun moves on, and other trees fall there.
        var noon = view.Sun;
        view.Sun = noon with { Direction = new(-0.7f, 1, 0.4f) };
        var (later, all) = BothWays(view);
        Assert.True(later.Pixels.AsSpan().SequenceEqual(all.Pixels), "the picture changed with what the maps leave out once the sun has moved");
        Assert.False(later.Pixels.AsSpan().SequenceEqual(drawn.Pixels), "the shadows don't move with the sun");
        view.Sun = noon;
        // Each bucket as a caster by itself: a plain item of its box, one for each.
        view.Items = [view.Items[0], .. batch.BoxesOf(cube.BoundsMin, cube.BoundsMax, item.Model, false).Buckets.Select(box => Cuboid(cube, box.Min, box.Max, "#ffffff") with { Ink = false })];
        view.Renderer.EverythingInView = false;
        var alone = Draw(view);
        var each = batch.Buckets.Length;
        Assert.All(alone.MapDraws, draws => Assert.InRange(draws, 2, each));
        view.Items = [view.Items[0]];
        Assert.False(BothWays(view).AsDrawn.Pixels.AsSpan().SequenceEqual(drawn.Pixels), "no box throws a shadow into the view");
    }

    /// <summary>
    /// The area the sun's maps cover, by itself: a box in the light's view against what each of the maps makes of it, whose
    /// sheared view moves a point by its distance from the light's plane. Held whole: whatever map it is, all of it lies
    /// inside; reached by all, by none, or by some of them.
    /// </summary>
    [Fact]
    public void AShadowAreaTellsWhichMapsABoxFallsInto()
    {
        var area = new ShadowArea(new(-10, -5), new(10, 5), 0.1f);
        static Box At(float x, float y, float z, float half) => new(new Vector3(x, y, z) - new Vector3(half), new Vector3(x, y, z) + new Vector3(half));
        // On the light's plane but for its half size, nothing moves it far; 50 away, up to 5.1 units.
        Assert.True(area.Holds(At(8, 0, 0, 1)));
        Assert.False(area.Holds(At(8, 0, 50, 1)));
        Assert.False(area.Holds(At(0, 3, -50, 1)));
        Assert.True(area.Holds(new Box(new(2, 0, -1), new(4, 0, 49))));
        Assert.Equal(Within.All, area.Reached(At(10.5f, 0, 0, 1)));
        Assert.Equal(Within.None, area.Reached(At(12, 0, 0, 1)));
        Assert.Equal(Within.Part, area.Reached(At(12, 0, 50, 1)));
        Assert.Equal(Within.Part, area.Reached(At(8, 0, -50, 1)));
        Assert.Equal(Within.None, area.Reached(At(0, 12, 50, 1)));
        // Boxes strewn round it, each against the maps' own directions, one at a time.
        var random = new Random(4);
        var seen = new int[3];
        for (var i = 0; i < 2000; i++)
        {
            var box = At((random.NextSingle() - 0.5f) * 40, (random.NextSingle() - 0.5f) * 30, (random.NextSingle() - 0.5f) * 100, 0.2f + random.NextSingle() * 3);
            bool wholly = true, always = true, ever = false;
            for (var turn = 0; turn < 32; turn++)
            {
                var u = 0.1f * new Vector2(MathF.Cos(turn * MathF.Tau / 32), MathF.Sin(turn * MathF.Tau / 32));
                var moved = Enumerable.Range(0, 8).Select(box.Corner).Select(c => new Vector2(c.X, c.Y) - u * c.Z).ToList();
                Vector2 low = moved.Aggregate(Vector2.Min), high = moved.Aggregate(Vector2.Max);
                var reached = low.X <= 10 && high.X >= -10 && low.Y <= 5 && high.Y >= -5;
                wholly &= low.X >= -10 && high.X <= 10 && low.Y >= -5 && high.Y <= 5;
                always &= reached;
                ever |= reached;
            }
            var within = area.Reached(box);
            seen[(int)within]++;
            Assert.True(wholly || !area.Holds(box), $"{box} isn't held in every map");
            Assert.True(always || within != Within.All, $"{box} doesn't reach every map");
            Assert.True(!ever || within != Within.None, $"{box} reaches one of the maps");
        }
        Assert.All(seen, count => Assert.True(count > 50, string.Join(", ", seen)));
    }

    /// <summary>
    /// The volume a camera sees, by itself: a box inside, one across a side, one beyond each of the six, one that holds all of
    /// it; beside the picture's edge by two pixels still seen, by six no longer; the same through a model's matrix; and a box
    /// that is no number counts as seen.
    /// </summary>
    [Theory]
    [InlineData(Projection.Orthographic)]
    [InlineData(Projection.Perspective)]
    public void AViewHoldsWhatItSees(Projection projection)
    {
        var camera = new Camera { Projection = projection, Position = new(0, 0, 10), OrthographicHeight = 10, VerticalFieldOfView = 2 * MathF.Atan(0.5f), Near = 2, Far = 30 };
        var volume = ViewVolume.Of(camera.ViewProjection(2), 800, 400);
        static Box At(float x, float y, float z, float half = 0.1f) => new(new Vector3(x, y, z) - new Vector3(half), new Vector3(x, y, z) + new Vector3(half));
        // At z 0, ten in front of the camera, the picture is 20 by 10 in either projection: 40 pixels a unit.
        Assert.Equal(Within.All, volume.Holds(At(0, 0, 0)));
        Assert.Equal(Within.All, volume.Holds(At(9.8f, -4.8f, 0)));
        Assert.Equal(Within.Part, volume.Holds(At(0, 0, 0, 100)));
        foreach (var (x, y) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
        {
            var rim = new Vector3(x * 10, y * 5, 0);
            Box Past(float pixels)
            {
                // A plate facing the camera, its near side so many pixels past the picture's edge.
                var near = rim + new Vector3(x, y, 0) * (pixels / 40);
                return Box.Empty.With(near - new Vector3(MathF.Abs(y), MathF.Abs(x), 0)).With(near + new Vector3(x + MathF.Abs(y), y + MathF.Abs(x), 0));
            }
            Assert.Equal(Within.Part, volume.Holds(Past(-1)));
            Assert.Equal(Within.Part, volume.Holds(Past(2)));
            Assert.Equal(Within.None, volume.Holds(Past(6)));
        }
        // Nearer than the near plane, behind the camera, beyond the far plane.
        Assert.Equal(Within.None, volume.Holds(At(0, 0, 9)));
        Assert.Equal(Within.None, volume.Holds(At(0, 0, 15)));
        Assert.Equal(Within.None, volume.Holds(At(0, 0, -21)));
        Assert.Equal(Within.Part, volume.Holds(At(0, 0, 8)));
        Assert.Equal(Within.Part, volume.Holds(At(0, 0, -20, 1)));
        Assert.NotEqual(Within.None, volume.Holds(new Box(new(float.NaN), new(float.NaN))));
        // Turned, stretched and moved, a box is held as the box it becomes.
        var random = new Random(2);
        var seen = new int[3];
        for (var i = 0; i < 400; i++)
        {
            var model = Matrix4x4.CreateScale(0.5f + random.NextSingle(), 1, 2) * Matrix4x4.CreateFromYawPitchRoll(i, i * 0.7f, 0)
                * Matrix4x4.CreateTranslation((random.NextSingle() - 0.5f) * 40, (random.NextSingle() - 0.5f) * 20, (random.NextSingle() - 0.5f) * 50);
            var box = At(0.3f, 0, 0, 1);
            var within = volume.Through(model).Holds(box);
            seen[(int)within]++;
            var corners = Enumerable.Range(0, 8).Select(c => Vector4.Transform(new Vector4(Vector3.Transform(box.Corner(c), model), 1), camera.ViewProjection(2))).ToList();
            bool In(Vector4 p) => MathF.Abs(p.X) <= p.W && MathF.Abs(p.Y) <= p.W && p.Z >= 0 && p.Z <= p.W;
            if (within == Within.None)
                Assert.DoesNotContain(corners, In);
            if (corners.All(In))
                Assert.Equal(Within.All, within);
        }
        Assert.All(seen, count => Assert.True(count > 10, string.Join(", ", seen)));
    }
}
