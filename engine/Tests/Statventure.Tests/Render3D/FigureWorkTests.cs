using System.Numerics;
using Statventure.Graphics;
using Statventure.Render3D;
using Statventure.Tests.Humanoid;
using Statventure.Tests.Infrastructure;
using Statventure.Tools.FigureBenchmark;
using Xunit.Abstractions;

namespace Statventure.Tests.Render3D;

/// <summary>
/// What drawing a battle's figures takes (GM5 step B2; Docs/Renderer-3D.md, "Skinned meshes and shadow maps, what they cost"),
/// counted, as no GPU's time can be held by a test: a mesh in a pose is skinned once a frame, whatever draws it in that
/// frame; a shadow map draws each mesh once, whatever its materials, and only if it can fall into the map. And that no
/// picture tells: the same pixels with every caster drawn into every map. The scene is the benchmark's
/// (Tools/Scripts/figure-benchmark.sh, which times it).
/// </summary>
[Collection("GPU")]
public class FigureWorkTests(GpuFixture gpu, ITestOutputHelper output)
{
    static readonly Vector4 Sky = Colors.LinearFromHex("#c9b48f");

    FigureCrowd Crowd(int figures, FigureCrowd.Ground ground, bool battleLevel = false) => new(gpu.Device, HumanoidFiles.Engine, figures, ground, battleLevel);

    Renderer3D.RenderWork Draw(View3D view, int width = 320, int height = 180)
    {
        var frame = gpu.Device.BeginFrame();
        view.Update(frame, width, height, 1);
        gpu.Device.EndFrame(frame);
        gpu.Device.WaitIdle();
        return view.Renderer.Work;
    }

    /// <summary>
    /// A geared figure is five skinned meshes (its body, face, hair, and the chain shirt's two) in 16 primitives (the woman 17),
    /// each mesh moved by one pair of dispatches, the four models' 30 joint matrices uploaded once each. Before step B2 each
    /// primitive was a pair of its own with its own copy of the matrices.
    /// </summary>
    [Theory]
    [InlineData(1, false, 5, 16)]
    [InlineData(4, false, 20, 66)]
    [InlineData(16, false, 80, 264)]
    [InlineData(16, true, 80, 256)]
    public void AFiguresMeshesAreSkinnedOnceEach(int figures, bool battleLevel, int meshes, int primitives)
    {
        using var crowd = Crowd(figures, FigureCrowd.Ground.None, battleLevel);
        var work = Draw(crowd.View);
        var skinned = crowd.View.Items.Where(i => i.Skin != null).ToList();
        output.WriteLine($"{figures} figures: {work.MeshesPosed * 2} dispatches ({skinned.Count * 2} by primitive), {work.VerticesPosed} vertices, " +
            $"{work.JointMatrices * 64 / 1024.0:F1} KiB of joint matrices ({skinned.Count * 30 * 64 / 1024.0:F1}), arenas {crowd.View.Renderer.ArenaBytes / 1024} KiB");
        Assert.Equal(primitives, skinned.Count);
        Assert.Equal(meshes, work.MeshesPosed);
        Assert.Equal(skinned.Sum(i => i.Mesh.VertexCount), work.VerticesPosed);
        Assert.Equal(figures * 4 * 30, work.JointMatrices);
    }

    /// <summary>
    /// On a plain ground, all of it in view, each of the sun's 16 maps draws a figure as its eight meshes (the skinned five, the
    /// sword's two, the shield), not its 23 primitives (the woman 24), and the ground as its four; every triangle once, as
    /// before. In the wood each map leaves out the little that can't fall into it: 2 of the stage's 85 meshes, 1,984 of its
    /// 56,444 triangles (the maps cover all the ground the view sees, which is most of the wood).
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(16)]
    public void AShadowMapDrawsEachMeshOnceAndOnlyWhatFallsThere(int figures)
    {
        using var plain = Crowd(figures, FigureCrowd.Ground.Plain);
        var work = Draw(plain.View);
        var casters = plain.View.Items.Where(i => i.CastsShadow).ToList();
        output.WriteLine($"{figures} on the plain ground: {work.MapDraws.Sum()} draws ({casters.Count * 16} by primitive), {work.MapTriangles.Sum()} triangles in 16 maps");
        Assert.All(work.MapDraws, draws => Assert.Equal(figures * 8 + 4, draws));
        Assert.All(work.MapTriangles, triangles => Assert.Equal(casters.Sum(i => i.Mesh.IndexCount / 3), triangles));

        using var wood = Crowd(figures, FigureCrowd.Ground.Wood);
        work = Draw(wood.View);
        casters = wood.View.Items.Where(i => i.CastsShadow).ToList();
        var worn = wood.View.Items.Where(i => !i.ReceivesShadows).Sum(i => i.Mesh.IndexCount / 3);
        output.WriteLine($"{figures} in the wood: {work.MapDraws.Sum()} draws ({casters.Count * 16} by primitive), {work.MapTriangles.Sum()} triangles in 16 maps ({casters.Sum(i => i.Mesh.IndexCount / 3) * 16L} before)");
        Assert.Equal(56444, casters.Sum(i => i.Mesh.IndexCount / 3) - worn);
        Assert.All(work.MapDraws, draws => Assert.Equal(figures * 8 + 83, draws));
        Assert.All(work.MapTriangles, triangles => Assert.Equal(worn + 54460, triangles));
    }

    /// <summary>
    /// The same items in two views in one frame are posed by the first alone, and the second's picture is the one it draws by
    /// itself; the next frame poses them again (its vertices lie in another frame's memory).
    /// </summary>
    [Fact]
    public void TwoViewsOfTheSameFigurePoseItOnceAFrame()
    {
        using var crowd = Crowd(1, FigureCrowd.Ground.Plain);
        var first = crowd.View;
        using var second = new View3D(gpu.Device)
        {
            Items = first.Items, Sun = first.Sun, Background = first.Background,
            Camera = new Camera { Projection = Projection.Orthographic, Position = new(-2, 1.4f, 5), Target = new(-3.5f, 1.1f, 0), OrthographicHeight = 1.4f, Near = 0.1f, Far = 50 },
        };
        Assert.Equal(5, Draw(second).MeshesPosed);
        var alone = second.Picture!.ReadPixels();
        for (var round = 0; round < 2; round++)
        {
            first.Invalidate();
            second.Invalidate();
            var frame = gpu.Device.BeginFrame();
            first.Update(frame, 320, 180, 1);
            second.Update(frame, 320, 180, 1);
            gpu.Device.EndFrame(frame);
            gpu.Device.WaitIdle();
            Assert.Equal(5, first.Renderer.Work.MeshesPosed);
            Assert.Equal(0, second.Renderer.Work.MeshesPosed);
            Assert.True(second.Picture.ReadPixels().AsSpan().SequenceEqual(alone), $"round {round}: the second view's picture isn't the one it draws alone");
        }
    }

    static ModelData Rigged => ModelData.Load(Path.Combine(Render3DReferenceTests.ModelDirectory, "rigged.glb"));

    static ModelData With(ModelData data, IReadOnlyList<ModelNode> nodes, IReadOnlyList<ModelMesh> meshes, IReadOnlyList<ModelSkin>? skins = null,
        IReadOnlyList<ModelMaterial>? materials = null) => new()
    {
        Nodes = nodes, Meshes = meshes, Materials = materials ?? data.Materials, Skins = skins ?? data.Skins, Roots = [.. data.Roots, .. Enumerable.Range(data.Nodes.Count, nodes.Count - data.Nodes.Count)],
    };

    /// <summary>A ground that receives shadows and casts none.</summary>
    static DrawItem Floor(Mesh cube) => new(cube, Matrix4x4.CreateScale(80, 0.1f, 80), Vector4.One) { Shading = Shading.Cel, Shadow = new Vector4(0, 0, 0, 1), ReceivesShadows = true };

    /// <summary>One mesh that several nodes of a model draw is posed once for each skin that moves it, and drawn for each node in a shadow map.</summary>
    [Fact]
    public void AMeshOnSeveralNodesIsSkinnedOnceForEachSkin()
    {
        var data = Rigged;
        var tube = data.Nodes.Single(n => n.Name == "Tube");
        var skin = data.Skins[tube.Skin];
        var other = skin with { InverseBindMatrices = [.. skin.InverseBindMatrices.Select(m => Matrix4x4.CreateTranslation(0.5f, 0, 0) * m)] };
        ModelNode Again(int of) => tube with { Name = "Again", Parent = -1, Children = [], Skin = of };
        using var twice = Model.Create(gpu.Device, With(data, [.. data.Nodes, Again(tube.Skin), Again(1), Again(1)], data.Meshes, [skin, other]));
        using var ground = Mesh.FromTriangles(gpu.Device, Shape3D.Cube.Positions, Shape3D.Cube.Triangles);
        using var view = View(twice, new());
        view.Items = [.. view.Items, Floor(ground)];
        var work = Draw(view);
        Assert.Equal(5, view.Items.Count(i => i.Skin != null));
        // The fin and the tube by the first skin, the tube again by the second.
        Assert.Equal(3, work.MeshesPosed);
        Assert.Equal(2 * skin.Joints.Count, work.JointMatrices);
        Assert.All(work.MapDraws, draws => Assert.Equal(5, draws));
        Assert.All(work.MapTriangles, triangles => Assert.Equal(view.Items.Where(i => i.CastsShadow).Sum(i => i.Mesh.IndexCount / 3), triangles));
    }

    View3D View(Model model, ModelPose pose, Palette? palette = null)
    {
        var items = new List<DrawItem>();
        model.Draw(items, Matrix4x4.CreateRotationY(0.4f), palette, pose: pose);
        return new View3D(gpu.Device)
        {
            Items = items, Sun = new SunLight(new(-0.5f, 0.8f, 0.6f), 3), Background = Sky,
            Camera = new Camera { Projection = Projection.Orthographic, Position = new(0, 1, 6), Target = new(0, 0.8f, 0), OrthographicHeight = 3, Near = 0.1f, Far = 50 },
            Style = CelStyle.Default with { OutlineWidth = 0, InnerWidth = 0 },
        };
    }

    /// <summary>A box as a primitive without joints.</summary>
    static ModelPrimitive BoxAt(Vector3 centre, float size)
    {
        var solid = Shape3D.Cube;
        var at = solid.Triangles.Select(i => solid.Positions[i] * size + centre).ToArray();
        return new ModelPrimitive
        {
            Positions = at, Indices = [.. Enumerable.Range(0, at.Length).Select(i => (uint)i)],
            Normals = [.. at.Select((_, i) => Vector3.Normalize(Vector3.Cross(at[i / 3 * 3 + 1] - at[i / 3 * 3], at[i / 3 * 3 + 2] - at[i / 3 * 3])))],
        };
    }

    /// <summary>
    /// The primitives of one mesh are drawn as if each were a mesh of its own, posed as before: the rigged model's tube and fin
    /// and a rigid box (a primitive without joints, drawn at its node) as three primitives of one mesh, in every order, make
    /// the picture they make as three meshes, pixel for pixel; the fin glowing too, in either style's glow (a new-style model
    /// with its own shadows). The lines are left out: they take one mesh as one piece.
    /// </summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void ThePrimitivesOfOneMeshDrawAsMeshesOfTheirOwn(bool glows, bool newStyle)
    {
        var data = Rigged;
        var tube = data.Nodes.Single(n => n.Name == "Tube");
        var fin = data.Nodes.Single(n => n.Name == "Fin");
        var box = BoxAt(new(0.7f, 0.5f, 0), 0.4f);
        var finOf = data.Meshes[fin.Mesh].Primitives.Single();
        var tubeOf = data.Meshes[tube.Mesh].Primitives.Single();
        ModelPrimitive[] parts =
        [
            new()
            {
                // Normals of its own, bent off its faces': what the pose turns them by lies at each vertex's place in the mesh too.
                Positions = tubeOf.Positions, Normals = [.. tubeOf.Normals.Select((n, i) => Vector3.Normalize(n + 0.7f * new Vector3(MathF.Sin(9 * tubeOf.Positions[i].Y), 0.5f, 0)))],
                TexCoords = tubeOf.TexCoords, Joints = tubeOf.Joints, Weights = tubeOf.Weights, Indices = tubeOf.Indices, Material = tubeOf.Material,
            },
            box,
            new() { Positions = finOf.Positions, Normals = finOf.Normals, TexCoords = finOf.TexCoords, Joints = finOf.Joints, Weights = finOf.Weights, Indices = finOf.Indices, Material = data.Materials.Count },
        ];
        ModelMaterial[] materials = [.. data.Materials, new("Fin", new(0.8f, 0.3f, 0.1f, 1), true) { Emission = glows ? new(1, 0.4f, 0.1f) : default }];
        var bones = data.Nodes.Select(n => n.Mesh < 0 ? n : n with { Mesh = -1, Skin = -1 }).ToArray();
        ModelNode Node(int mesh) => tube with { Name = $"Part{mesh}", Parent = -1, Children = [], Mesh = mesh };
        var pose = new ModelPose();
        foreach (var name in new[] { "Lower", "Upper" })
        {
            var bone = data.Nodes.Select((n, i) => (n, i)).Single(x => x.n.Name == name);
            pose.Set(bone.i, bone.n.Translation, bone.n.Rotation * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 0.5f), bone.n.Scale);
        }
        byte[] Picture(ModelData made, int posed)
        {
            using var model = Model.Create(gpu.Device, made);
            using var view = View(model, pose, new Palette { NewStyle = newStyle });
            Assert.Equal(posed, Draw(view, 300, 300).MeshesPosed);
            return view.Picture!.ReadPixels();
        }
        var apart = Picture(With(data, [.. bones, Node(0), Node(1), Node(2)], [.. parts.Select((p, i) => new ModelMesh($"part{i}", [p]))], materials: materials), 2);
        Assert.True(apart.Chunk(4).Select(p => (p[0], p[1], p[2])).Distinct().Count() > 6, "the parts aren't in the picture");
        foreach (var order in new[] { new[] { 0, 1, 2 }, [1, 0, 2], [2, 0, 1] })
            Assert.True(Picture(With(data, [.. bones, Node(0)], [new ModelMesh("all", [.. order.Select(i => parts[i])])], materials: materials), 1).AsSpan().SequenceEqual(apart),
                $"the parts in one mesh in the order {string.Join(", ", order)} draw another picture");
    }

    /// <summary>A view's picture as it is drawn, and with every caster drawn into every shadow map; with what each took.</summary>
    ((byte[] Pixels, Renderer3D.RenderWork Work) AsDrawn, (byte[] Pixels, Renderer3D.RenderWork Work) Everything) BothWays(View3D view)
    {
        (byte[], Renderer3D.RenderWork) One(bool everything)
        {
            view.Renderer.EveryCasterInEveryMap = everything;
            view.Invalidate();
            var work = Draw(view, 480, 270);
            return (view.Picture!.ReadPixels(), work);
        }
        return (One(false), One(true));
    }

    /// <summary>
    /// What a shadow map leaves out shows in no picture: a view close on two of the sixteen on the plain ground, whose maps leave
    /// out about a third of the draws.
    /// </summary>
    [Fact]
    public void ACloseViewLeavesOutTheFiguresFarFromItAndLooksTheSame()
    {
        using var crowd = Crowd(16, FigureCrowd.Ground.Plain);
        crowd.View.Camera = new Camera { Projection = Projection.Perspective, Position = new(-2, 1.6f, 3), Target = new(-3, 0.6f, 0), VerticalFieldOfView = 0.6f, Near = 0.1f, Far = 50 };
        var (drawn, everything) = BothWays(crowd.View);
        output.WriteLine($"close: {string.Join(" ", drawn.Work.MapDraws)} draws of {everything.Work.MapDraws[0]}, {drawn.Work.MapTriangles.Sum()} triangles of {everything.Work.MapTriangles.Sum()}");
        Assert.All(everything.Work.MapDraws, draws => Assert.Equal(132, draws));
        Assert.All(drawn.Work.MapDraws, draws => Assert.InRange(draws, 60, 100));
        Assert.True(drawn.Pixels.AsSpan().SequenceEqual(everything.Pixels), "the picture changed with what the maps leave out");
    }

    /// <summary>
    /// Boxes strewn over and round a small view of a ground, up to 6 m above it, under a sun 40° wide, so its 16 maps see
    /// different ones: each map leaves out many, few maps alike, boxes outside the view still throw their shadows into it, and
    /// the picture is the one with every box in every map.
    /// </summary>
    [Fact]
    public void EachMapDrawsWhatFallsIntoItFromItsOwnPointOfTheSun()
    {
        using var box = Mesh.FromTriangles(gpu.Device, Shape3D.Cube.Positions, Shape3D.Cube.Triangles);
        var white = new Vector4(1, 1, 1, 1);
        var random = new Random(5);
        DrawItem Box(Matrix4x4 model, bool ground) => new(box, model, white)
        {
            Shading = Shading.Cel, Shadow = new Vector4(0.1f, 0.1f, 0.3f, 1), CastsShadow = !ground, ReceivesShadows = ground,
        };
        var items = new List<DrawItem> { Box(Matrix4x4.CreateScale(40, 0.1f, 40) * Matrix4x4.CreateTranslation(0, -0.05f, 0), true) };
        for (var i = 0; i < 400; i++)
        {
            // Every other one high up and near the view: what the sun's rim throws furthest into it, each map from its own side.
            var (across, height) = i % 2 == 0 ? (10, 5.7f) : (24, 0.5f + random.NextSingle() * 5);
            items.Add(Box(Matrix4x4.CreateScale(0.3f) * Matrix4x4.CreateRotationY(i) * Matrix4x4.CreateTranslation(
                (random.NextSingle() - 0.5f) * across, height, (random.NextSingle() - 0.5f) * across), false));
        }
        // From straight above, where the boxes over the view would hide it: only those outside it are drawn.
        items.RemoveAll(i => i.CastsShadow && MathF.Abs(i.Model.M41) < 2.2f && MathF.Abs(i.Model.M43) < 1.4f);
        using var view = new View3D(gpu.Device)
        {
            Items = items, Background = Sky, Style = CelStyle.Default with { OutlineWidth = 0, InnerWidth = 0 },
            Sun = new SunLight(new(0.3f, 1, 0.2f), 3) { Angle = 40 },
            Camera = new Camera { Projection = Projection.Orthographic, Position = new(0, 20, 0), Target = Vector3.Zero, Up = -Vector3.UnitZ, OrthographicHeight = 2, Near = 0.1f, Far = 50 },
        };
        var (drawn, everything) = BothWays(view);
        output.WriteLine($"boxes: {string.Join(" ", drawn.Work.MapDraws)} of {everything.Work.MapDraws[0]}");
        Assert.True(drawn.Pixels.AsSpan().SequenceEqual(everything.Pixels), "the picture changed with what the maps leave out");
        Assert.All(everything.Work.MapDraws, draws => Assert.Equal(items.Count - 1, draws));
        Assert.All(drawn.Work.MapDraws, draws => Assert.InRange(draws, 1, (items.Count - 1) * 3 / 4));
        Assert.True(drawn.Work.MapDraws.Distinct().Count() >= 8, "the maps leave out the same boxes");
        view.Items = [items[0]];
        Assert.False(BothWays(view).AsDrawn.Pixels.AsSpan().SequenceEqual(drawn.Pixels), "no box throws a shadow into the view");
    }

    /// <summary>A small view from above of the ground 6 m below the origin, under a sun 40° wide straight overhead, and boxes that only cast shadows.</summary>
    View3D UnderAWideSun(Mesh box, params (Vector3 Min, Vector3 Max)[] casters)
    {
        DrawItem Item((Vector3 Min, Vector3 Max) at, bool ground) => new(box,
            Matrix4x4.CreateTranslation(-box.BoundsMin) * Matrix4x4.CreateScale((at.Max - at.Min) / (box.BoundsMax - box.BoundsMin)) * Matrix4x4.CreateTranslation(at.Min), Vector4.One)
        {
            Shading = Shading.Cel, Shadow = new Vector4(0.1f, 0.1f, 0.3f, 1), CastsShadow = !ground, ReceivesShadows = ground,
        };
        return new View3D(gpu.Device)
        {
            Items = [Item((new(-20, -6.1f, -20), new(20, -6, 20)), true), .. casters.Select(caster => Item(caster, false))],
            Background = Sky, Style = CelStyle.Default with { OutlineWidth = 0, InnerWidth = 0 }, Sun = new SunLight(Vector3.UnitY, 3) { Angle = 40 },
            Camera = new Camera { Projection = Projection.Orthographic, Position = new(0, 20, 0), Target = Vector3.Zero, Up = -Vector3.UnitZ, OrthographicHeight = 2, Near = 0.1f, Far = 50 },
        };
    }

    /// <summary>
    /// Under a sun straight overhead the light's view is the plan of the scene and its depth the height, so what a map must draw is
    /// known: a caster at p and height h falls into the map of the sun's point u at p − u·h, the map covers what the camera sees and
    /// on each side the scene's greatest height × the sun's half angle, and a texel round that. Poles from the ground, 6 m below the
    /// origin, up to 6 m above it, whose ends fall metres apart, and boxes high up: each map draws exactly those that fall there, and
    /// the picture is the one with all of them in every map.
    /// </summary>
    [Fact]
    public void AMapDrawsExactlyWhatFallsThere()
    {
        using var box = Mesh.FromTriangles(gpu.Device, Shape3D.Cube.Positions, Shape3D.Cube.Triangles);
        var random = new Random(11);
        const float Top = 6;
        var casters = new List<(Vector3 Min, Vector3 Max)>();
        // Beside the view (3.6 × 2 m), so that none hides it from the camera above.
        for (var i = 0; i < 240; i++)
        {
            var at = new Vector2((random.NextSingle() - 0.5f) * 18, (random.NextSingle() - 0.5f) * 16);
            if (MathF.Abs(at.X) < 2 && MathF.Abs(at.Y) < 1.2f)
                continue;
            var bottom = i % 3 == 0 ? 5 : i % 3 == 1 ? -5.9f : -5.9f + random.NextSingle() * 8;
            casters.Add((new(at.X - 0.1f, bottom, at.Y - 0.1f), new(at.X + 0.1f, i % 3 == 2 ? bottom + 2 : Top, at.Y + 0.1f)));
        }
        using var view = UnderAWideSun(box, [.. casters]);
        var tan = MathF.Tan(20 * MathF.PI / 180);
        var covered = new Vector2(16f / 9, 1) + new Vector2((Top + 0.1f) * tan);
        covered += covered * 2 / RenderTarget3D.ShadowSize;
        // The light's view has the world's X and Z turned some way; the sun's points are given in it.
        var toLight = Matrix4x4.CreateLookAt(Vector3.Zero, -Vector3.UnitY, Vector3.UnitZ);
        var across = Vector3.TransformNormal(Vector3.UnitX, toLight);
        var along = Vector3.TransformNormal(Vector3.UnitZ, toLight);
        bool Falls((Vector3 Min, Vector3 Max) c, Vector2 u)
        {
            // Where its top and its bottom fall, and everything between.
            var ends = new[] { c.Min.Y, c.Max.Y }.SelectMany(h => new[] { c.Min.X, c.Max.X }.SelectMany(x => new[] { c.Min.Z, c.Max.Z }.Select(z =>
                new Vector2(across.X * x + along.X * z, across.Y * x + along.Y * z) - u * h))).ToList();
            return ends.Min(p => p.X) <= covered.X && ends.Max(p => p.X) >= -covered.X && ends.Min(p => p.Y) <= covered.Y && ends.Max(p => p.Y) >= -covered.Y;
        }
        var (drawn, everything) = BothWays(view);
        output.WriteLine($"poles: {string.Join(" ", drawn.Work.MapDraws)} of {everything.Work.MapDraws[0]}");
        Assert.All(everything.Work.MapDraws, draws => Assert.Equal(casters.Count, draws));
        Assert.Equal(Renderer3D.SunDisc.Select(point => casters.Count(c => Falls(c, point * tan))), drawn.Work.MapDraws);
        Assert.True(drawn.Pixels.AsSpan().SequenceEqual(everything.Pixels), "the picture changed with what the maps leave out");
        view.Items = [view.Items[0]];
        Assert.False(BothWays(view).AsDrawn.Pixels.AsSpan().SequenceEqual(drawn.Pixels), "no pole throws a shadow into the view");
    }

    /// <summary>
    /// The texel round what a map covers: a plate at the origin's height, whose place no point of the sun moves, is drawn half a
    /// texel past the map's side and left out three texels past it, on each of the four sides.
    /// </summary>
    [Theory]
    [InlineData(1, 0)]
    [InlineData(-1, 0)]
    [InlineData(0, 1)]
    [InlineData(0, -1)]
    public void AMapDrawsWhatIsWithinATexelOfIt(int x, int z)
    {
        using var box = Mesh.FromTriangles(gpu.Device, Shape3D.Cube.Positions, Shape3D.Cube.Triangles);
        var covered = new Vector2(16f / 9, 1) + new Vector2(6.1f * MathF.Tan(20 * MathF.PI / 180));
        int[] Drawn(float texels)
        {
            // A plate a metre wide whose near side lies so far past the map's side; as wide as the map the other way.
            var near = covered + covered * 2 / RenderTarget3D.ShadowSize * texels;
            var min = new Vector3(x > 0 ? near.X : x < 0 ? -near.X - 1 : -1, -0.0005f, z > 0 ? near.Y : z < 0 ? -near.Y - 1 : -1);
            var max = new Vector3(x > 0 ? near.X + 1 : x < 0 ? -near.X : 1, 0.0005f, z > 0 ? near.Y + 1 : z < 0 ? -near.Y : 1);
            using var view = UnderAWideSun(box, (min, max));
            return Draw(view, 480, 270).MapDraws;
        }
        Assert.All(Drawn(0.5f), draws => Assert.Equal(1, draws));
        Assert.All(Drawn(3), draws => Assert.Equal(0, draws));
    }

    /// <summary>
    /// Primitives drawn at once are left out of a map only when none of them reaches into it: a mesh of two boxes, one over the
    /// view and one 30 m off, in either order. And one placed apart from the rest of its mesh is a draw of its own.
    /// </summary>
    [Fact]
    public void AMeshIsLeftOutOnlyWhenAllOfItIs()
    {
        using var ground = Mesh.FromTriangles(gpu.Device, Shape3D.Cube.Positions, Shape3D.Cube.Triangles);
        using var view = new View3D(gpu.Device)
        {
            Background = Sky, Sun = new SunLight(new(0.3f, 1, 0.2f), 3), Style = CelStyle.Default with { OutlineWidth = 0, InnerWidth = 0 },
            Camera = new Camera { Projection = Projection.Orthographic, Position = new(0, 20, 0), Target = Vector3.Zero, Up = -Vector3.UnitZ, OrthographicHeight = 4, Near = 0.1f, Far = 50 },
        };
        ModelPrimitive near = BoxAt(new(0, 1, 0), 0.5f);
        foreach (var off in new Vector3[] { new(30, 1, 0), new(-30, 1, 0), new(0, 1, 30), new(0, 1, -30) })
            foreach (var parts in new[] { new[] { near, BoxAt(off, 0.5f) }, [BoxAt(off, 0.5f), near], [BoxAt(off, 0.5f), BoxAt(off, 0.3f)] })
            {
                using var model = Model.Create(gpu.Device, new ModelData { Nodes = [Plain], Meshes = [new ModelMesh("boxes", parts)], Materials = [], Skins = [], Roots = [0] });
                var items = new List<DrawItem> { Floor(ground) };
                model.Draw(items, Matrix4x4.Identity);
                view.Items = items;
                var (drawn, everything) = BothWays(view);
                Assert.All(drawn.Work.MapDraws, draws => Assert.Equal(parts.Contains(near) ? 1 : 0, draws));
                Assert.True(drawn.Pixels.AsSpan().SequenceEqual(everything.Pixels), $"the boxes at {off} draw another picture");
                if (!parts.Contains(near))
                    continue;
                items[2] = items[2] with { Model = Matrix4x4.CreateTranslation(0, 0.5f, 0) };
                view.Items = [.. items];
                Assert.All(BothWays(view).Everything.Work.MapDraws, draws => Assert.Equal(2, draws));
            }
    }

    static ModelNode Plain => new("Boxes", -1, [], Matrix4x4.Identity, Vector3.Zero, Quaternion.Identity, Vector3.One, 0, -1);

    /// <summary>The own shadow map (a new-style model's) draws each mesh once too: the item's sceptre is four primitives of one mesh.</summary>
    [Fact]
    public void TheOwnShadowMapDrawsEachMeshOnce()
    {
        var scene = Scenes3D.All.Single(s => s.Name == "new-style-item");
        using var model = Model.Load(gpu.Device, Path.Combine(Render3DReferenceTests.ModelDirectory, scene.Models[0].File));
        var items = new List<DrawItem>();
        model.Draw(items, scene.Models[0].Model, scene.Models[0].PaletteIn(scene), scene.Style);
        using var view = new View3D(gpu.Device) { Items = items, Camera = scene.Camera.ToCamera(), Sun = scene.Sun ?? default, Style = scene.Style, Background = Sky };
        var work = Draw(view);
        Assert.Equal(9, items.Count);
        Assert.Equal(6, work.OwnMapDraws);
        Assert.Equal(items.Sum(i => i.Mesh.IndexCount / 3), work.OwnMapTriangles);
    }
}
