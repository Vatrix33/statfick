using System.Numerics;
using Statventure.Graphics;
using Statventure.Render3D;
using Statventure.Tests.Infrastructure;
using Xunit.Abstractions;

namespace Statventure.Tests.Render3D;

/// <summary>
/// One thing drawn at many places in one call (Docs/Renderer-3D.md, "Instances"; GM4 step B6): the picture is the one that as
/// many separate models of one group make in the same order, pixel for pixel, and so are the ink's records and edges under it; past the 1,022
/// model ids a view has and past ten thousand; thinned, grown, in several tones, whatever the pass.
/// </summary>
[Collection("GPU")]
public class InstanceTests(GpuFixture gpu, ITestOutputHelper output)
{
    static readonly Vector4 Sky = Colors.LinearFromHex("#c9b48f");

    static ModelPrimitive Solid(int material, Vector3[] corners, int[] triangles)
    {
        var at = triangles.Select(i => corners[i]).ToArray();
        return new ModelPrimitive
        {
            Positions = at, Indices = [.. Enumerable.Range(0, at.Length).Select(i => (uint)i)], Material = material,
            Normals = [.. at.Select((_, i) => Vector3.Normalize(Vector3.Cross(at[i / 3 * 3 + 1] - at[i / 3 * 3], at[i / 3 * 3 + 2] - at[i / 3 * 3])))],
        };
    }

    static ModelPrimitive Block(int material, Vector3 centre, Vector3 size) =>
        Solid(material, [.. Shape3D.Cube.Positions.Select(p => p * size + centre)], Shape3D.Cube.Triangles);

    /// <summary>A cone of six sides with normals smoothed round it, so that a band edge runs down it.</summary>
    static ModelPrimitive Cone(int material, float bottom, float top, float radius)
    {
        var rim = Enumerable.Range(0, 6).Select(i => new Vector3(radius * MathF.Cos(i * MathF.PI / 3), bottom, radius * MathF.Sin(i * MathF.PI / 3))).ToArray();
        List<Vector3> at = [], normals = [];
        for (var i = 0; i < 6; i++)
        {
            at.AddRange([new(0, top, 0), rim[(i + 1) % 6], rim[i], new(0, bottom, 0), rim[i], rim[(i + 1) % 6]]);
            normals.AddRange([Vector3.UnitY, Vector3.Normalize(rim[(i + 1) % 6] with { Y = 0.3f }), Vector3.Normalize(rim[i] with { Y = 0.3f }), -Vector3.UnitY, -Vector3.UnitY, -Vector3.UnitY]);
        }
        return new ModelPrimitive { Positions = [.. at], Normals = [.. normals], Indices = [.. Enumerable.Range(0, at.Count).Select(i => (uint)i)], Material = material };
    }

    static ModelNode Node(string name, int mesh, Matrix4x4 at, bool ink = true) => new(name, -1, [], at, Vector3.Zero, Quaternion.Identity, Vector3.One, mesh, -1) { Ink = ink };

    /// <summary>
    /// A tree of 44 triangles: trunk and crown in one mesh, a lamp that glows; a sign with one side only on a node that mirrors
    /// it; and a tuft without ink.
    /// </summary>
    internal static ModelData Tree => new()
    {
        Materials = [new("bark", new(0.3f, 0.2f, 0.1f, 1), false), new("leaf", new(0.2f, 0.5f, 0.15f, 1), false), new("lamp", new(0.9f, 0.6f, 0.2f, 1), false) { Emission = new(1, 0.5f, 0.1f) },
            new("sign", new(0.8f, 0.8f, 0.7f, 1), false), new("tuft", new(0.5f, 0.6f, 0.2f, 1), true) { Hatch = false }],
        Meshes =
        [
            new("tree", [Block(0, new(0, 0.4f, 0), new(0.25f, 0.8f, 0.2f)), Cone(1, 0.7f, 2.4f, 0.8f)]),
            new("lamp", [Block(2, new(0.45f, 0.5f, 0.3f), new(0.2f, 0.25f, 0.2f))]),
            new("sign", [Solid(3, [new(0.3f, 0.2f, 0.1f), new(0.9f, 0.2f, 0.1f), new(0.9f, 0.7f, 0.1f), new(0.3f, 0.7f, 0.1f)], [0, 1, 2, 0, 2, 3])]),
            new("tuft", [Solid(4, [new(-0.7f, 0, 0.3f), new(-0.3f, 0, 0.4f), new(-0.5f, 0.5f, 0.35f)], [0, 1, 2])]),
        ],
        Nodes = [Node("tree", 0, Matrix4x4.Identity), Node("lamp", 1, Matrix4x4.Identity), Node("sign", 2, Matrix4x4.CreateScale(-1, 1, 1)), Node("tuft", 3, Matrix4x4.Identity, ink: false)],
        Skins = [], Roots = [0, 1, 2, 3],
    };

    /// <summary>The tree's trunk and crown alone.</summary>
    static ModelData Sapling
    {
        get
        {
            var tree = Tree;
            return new() { Materials = tree.Materials, Meshes = tree.Meshes, Nodes = [tree.Nodes[0]], Skins = [], Roots = [0] };
        }
    }

    static Palette Colours(string leaf, string bark, bool newStyle = false)
    {
        var palette = new Palette { NewStyle = newStyle };
        palette.Set("leaf", new PaletteTone(Colors.LinearFromHex(leaf)) { Band = newStyle ? 0.45f : null });
        palette.Set("bark", new PaletteTone(Colors.LinearFromHex(bark), Colors.LinearFromHex("#201030")));
        if (newStyle)
        {
            palette.Set("lamp", new PaletteTone(Colors.LinearFromHex("#e0a040")) { Glow = new(1, 0.5f, 0.1f) });
            palette.Set("sign", new PaletteTone(Colors.LinearFromHex("#d0d0c0")) { Shine = new Shine(Vector4.One, 0.5f, 0.2f) });
        }
        return palette;
    }

    internal static Palette[] Woods(bool newStyle = false) => [Colours("#4c8a3a", "#5a4028", newStyle), Colours("#b8582a", "#6a5038", newStyle), Colours("#d8b040", "#403020", newStyle)];

    /// <summary>
    /// Ground under everything, and round it posts higher than any tree: the shadow maps are fitted to them, whatever stands
    /// between (separate models have a box each, instances one round them all).
    /// </summary>
    static IEnumerable<DrawItem> Clearing(Mesh cube, float half)
    {
        DrawItem Box(Vector3 low, Vector3 high, string color) => new(cube, Matrix4x4.CreateTranslation(0.5f, 0.5f, 0.5f) * Matrix4x4.CreateScale(high - low) * Matrix4x4.CreateTranslation(low), Colors.LinearFromHex(color))
        {
            Shading = Shading.Cel, Shadow = Colors.LinearFromHex("#404030"), CastsShadow = true, ReceivesShadows = true, Hatch = true, Ink = true,
        };
        yield return Box(new(-half, -0.5f, -half), new(half, 0, half), "#8a9a60");
        foreach (var x in new[] { -1, 1 })
            foreach (var z in new[] { -1, 1 })
                yield return Box(new(x * half - 0.2f, 0, z * half - 0.2f), new(x * half + 0.2f, 6, z * half + 0.2f), "#707070");
    }

    /// <summary>Places strewn over a square, no two nearer than a step apart on one line, so that no two surfaces lie in one plane.</summary>
    static Placement[] Strewn(int count, float half, int seed = 3)
    {
        var random = new Random(seed);
        var side = (int)MathF.Ceiling(MathF.Sqrt(count));
        return [.. Enumerable.Range(0, count).Select(i => new Placement(
            new((i % side + 0.1f + random.NextSingle() * 0.8f) / side * 2 * half - half, 0.01f + random.NextSingle() * 0.4f, (i / side + 0.1f + random.NextSingle() * 0.8f) / side * 2 * half - half),
            random.NextSingle() * 6.3f, 0.6f + random.NextSingle() * 0.9f) { Tone = random.Next(3), Rank = random.NextSingle() })];
    }

    /// <summary>The places in the buckets a batch parts them into, bucket by bucket and by rank in each: as it draws them.</summary>
    static List<Placement[]> ByBucket(InstanceBatch batch, IReadOnlyList<Placement> places)
    {
        var low = new Vector2(places.Min(p => p.Place.X), places.Min(p => p.Place.Z));
        return [.. places.GroupBy(p => (Z: (int)MathF.Floor((p.Place.Z - low.Y) / batch.BucketSize), X: (int)MathF.Floor((p.Place.X - low.X) / batch.BucketSize)))
            .OrderBy(g => g.Key).Select(g => g.OrderBy(p => p.Rank).ToArray())];
    }

    /// <summary>
    /// The places as a batch draws them, one of each bucket in turn, for the separate models beside it: where two lines or
    /// surfaces lie at the very same depth, the one drawn first is kept (two lines of 1,500 trees did, in one pixel, on lavapipe).
    /// </summary>
    static Placement[] InOrder(InstanceBatch batch, IReadOnlyList<Placement> places) =>
        [.. ByBucket(batch, places).SelectMany((bucket, b) => bucket.Select((place, k) => (place, k, b))).OrderBy(p => (p.k, p.b)).Select(p => p.place)];

    /// <summary>The order of a list: a bucket's first, the next one's, then the seconds; two buckets' instances come in the same order whichever others are there.</summary>
    [Fact]
    public void BucketsAreDrawnInTurn()
    {
        uint[] Order(params (int, int)[] runs)
        {
            var into = new uint[runs.Sum(r => r.Item2)];
            InstancedItems.InTurn([.. runs], into);
            return into;
        }
        Assert.Equal([10u, 20, 30, 11, 31, 12], Order((10, 3), (20, 1), (30, 2)));
        Assert.Equal([10u, 30, 11, 31, 12], Order((10, 3), (30, 2)));
        Assert.Empty(Order());
    }

    static Camera Slanted(float height, float half) => new()
    {
        // The map's: from the south, 50° down.
        Projection = Projection.Orthographic, Position = new(0, 40, 33.56f), Target = Vector3.Zero, OrthographicHeight = height, Near = 0.1f, Far = 120 + half,
    };

    View3D View(IReadOnlyList<DrawItem> items, Camera camera, CelStyle? style = null) => new(gpu.Device)
    {
        Items = items, Camera = camera, Background = Sky, Sun = new SunLight(new(-0.6f, 0.9f, 0.35f), 3), Style = style ?? CelStyle.Default,
    };

    /// <summary>A view's picture and what the ink made it from: each pixel's record, and the lines between the pixels.</summary>
    (byte[] Picture, byte[] Records, byte[] Edges, Renderer3D.RenderWork Work) Draw(View3D view, int width = 480, int height = 270)
    {
        view.Invalidate();
        var frame = gpu.Device.BeginFrame();
        view.Update(frame, width, height, 1);
        gpu.Device.EndFrame(frame);
        gpu.Device.WaitIdle();
        return (view.Picture!.ReadPixels(), view.Target!.Records.ReadPixels(), view.Target.Edges.ReadPixels(), view.Renderer.Work);
    }

    static int Differing(byte[] a, byte[] b, int size) => Enumerable.Range(0, a.Length / size).Count(i => !a.AsSpan(i * size, size).SequenceEqual(b.AsSpan(i * size, size)));

    static void Same((byte[] Picture, byte[] Records, byte[] Edges, Renderer3D.RenderWork) one, (byte[] Picture, byte[] Records, byte[] Edges, Renderer3D.RenderWork) other, string what)
    {
        Assert.True(one.Records.AsSpan().SequenceEqual(other.Records), $"{what}: {Differing(one.Records, other.Records, 8)} surface records differ");
        Assert.True(one.Edges.AsSpan().SequenceEqual(other.Edges), $"{what}: {Differing(one.Edges, other.Edges, 4)} ink edges differ");
        Assert.True(one.Picture.AsSpan().SequenceEqual(other.Picture), $"{what}: {Differing(one.Picture, other.Picture, 4)} pixels differ");
    }

    /// <summary>
    /// The model at every place as a model of its own, all of one group: loaded once for each place, so far as the ink can
    /// tell (it numbers a mesh by its islands, and one model drawn twice in a group is one mesh to it).
    /// </summary>
    static List<DrawItem> Apart(Model model, IEnumerable<Placement> places, Palette[] palettes, bool scenery, CelStyle? style = null, object? owner = null)
    {
        var items = new List<DrawItem>();
        owner ??= new object();
        foreach (var place in places)
        {
            var first = items.Count;
            model.Draw(items, place.Matrix, palettes[place.Tone % palettes.Length], style, scenery, owner: owner);
            var islands = new Dictionary<SurfaceIslands, SurfaceIslands>();
            for (var i = first; i < items.Count; i++)
                if (items[i].Islands is { } shared)
                    items[i] = items[i] with { Islands = islands.TryGetValue(shared, out var own) ? own : islands[shared] = new SurfaceIslands(shared.Buffer) };
        }
        return items;
    }

    static List<DrawItem> Together(Model model, InstanceBatch batch, Palette[] palettes, bool scenery, CelStyle? style = null, float shown = 1, float fade = 0, object? owner = null)
    {
        var items = new List<DrawItem>();
        model.Draw(items, batch, palettes, style, scenery, shown, fade, owner: owner);
        return items;
    }

    /// <summary>
    /// Sixty trees on a ground, from the map's camera, from close by among them and from above: as instances they make the
    /// picture they make as models of one group. In either style, so with every pass there is: the sun's maps, a new-style
    /// model's own shadows, the shading in three tones with hatching, either glow, and the ink.
    /// </summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void InstancesDrawThePictureOfSeparateModels(bool newStyle, bool scenery)
    {
        using var cube = Mesh.FromTriangles(gpu.Device, Shape3D.Cube.Positions, Shape3D.Cube.Triangles);
        using var tree = Model.Create(gpu.Device, Tree);
        var places = Strewn(60, 9);
        using var batch = InstanceBatch.Create(gpu.Device, places, 4);
        places = InOrder(batch, places);
        Assert.InRange(batch.Buckets.Length, 10, 25);
        var palettes = Woods(newStyle);
        DrawItem[] ground = [.. Clearing(cube, 10)];
        // A new-style model's own map is fitted to the models themselves: eight of them round the rest hold it still.
        List<DrawItem> around = newStyle ? Apart(tree, Enumerable.Range(0, 8).Select(c => new Placement(new((c & 1) * 24 - 12, (c & 2) * 3.5f - 1, (c & 4) * 6 - 12))), palettes, scenery) : [];
        var separate = View([.. ground, .. around, .. Apart(tree, places, palettes, scenery)], Slanted(14, 10));
        var instanced = View([.. ground, .. around, .. Together(tree, batch, palettes, scenery)], Slanted(14, 10));
        Assert.Equal(ground.Length + around.Count + 5, instanced.Items.Count);
        Camera[] cameras =
        [
            Slanted(14, 10),
            new() { Position = new(-1, 1.7f, 9.5f), Target = new(1, 1.2f, 0), VerticalFieldOfView = 0.9f, Near = 0.1f, Far = 60 },
            new() { Projection = Projection.Orthographic, Position = new(0, 20, 0), Target = Vector3.Zero, Up = -Vector3.UnitZ, OrthographicHeight = 6, Near = 0.1f, Far = 50 },
        ];
        foreach (var (camera, c) in cameras.Select((camera, c) => (camera, c)))
        {
            (separate.Camera, instanced.Camera) = (camera, camera);
            var expected = Draw(separate);
            var drawn = Draw(instanced);
            Same(expected, drawn, $"camera {c}");
            Assert.InRange(drawn.Work.ViewDraws, 6, ground.Length + around.Count + 5);
            Assert.Equal(newStyle, drawn.Work.OwnMapInstances > 0);
            Assert.All(drawn.Work.MapInstances, count => Assert.True(count > 0));
            if (c == 0)
                Assert.True(expected.Picture.Chunk(4).Select(p => (p[0], p[1], p[2])).Distinct().Count() > 200, "there is little in the picture");
        }
        separate.Dispose();
        instanced.Dispose();
    }

    /// <summary>
    /// One instance, unturned, far from the world's middle and alone in the view, is the model itself: the sun's maps and a
    /// new-style model's own are fitted to it as to the model, with nothing round it to hold them. From above, and from eye
    /// level on the sun's side, where the crown's shadow on the trunk shows.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnInstanceAloneIsTheModelItself(bool newStyle)
    {
        using var tree = Model.Create(gpu.Device, Tree);
        var place = new Placement(new(30, 2, -20));
        using var batch = InstanceBatch.Create(gpu.Device, [place]);
        var together = Together(tree, batch, Woods(newStyle), !newStyle);
        // By the same boxes: the trunk and the crown of a batch have one, as they are one mesh.
        DrawItem[] apart = [.. Apart(tree, [place], Woods(newStyle), !newStyle).Select((item, i) => item with { PosedBounds = together[i].PosedBounds })];
        using var view = View([], Slanted(4, 40));
        foreach (var from in new Vector3[] { new(0, 40, 33.56f), new(-12, 0.5f, 3) })
        {
            view.Camera = new Camera { Projection = Projection.Orthographic, Position = place.Place + Vector3.UnitY + from, Target = place.Place + Vector3.UnitY, OrthographicHeight = 4, Near = 0.1f, Far = 160 };
            view.Items = apart;
            var expected = Draw(view);
            view.Items = together;
            var drawn = Draw(view);
            Same(expected, drawn, $"one tree from {from}");
            Assert.Equal(newStyle ? 1 : 0, Math.Min(drawn.Work.OwnMapInstances, 1));
        }
        // What the maps give the last picture: without them it is another one.
        view.Items = [.. together.Select(item => item with { OwnShadows = false, ReceivesShadows = false })];
        var bare = Draw(view);
        view.Items = together;
        Assert.True(Differing(bare.Picture, Draw(view).Picture, 4) > 100, "no shadow shows on the tree");
    }

    /// <summary>
    /// One batch drawn twice in one view, each time thinned to a share of its own: neither takes the other's list, in the
    /// picture or in the maps. The few come first and in blue, so they are what is seen where both stand.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TwoDrawsOfOneBatchAreThinnedApart(bool newStyle)
    {
        using var cube = Mesh.FromTriangles(gpu.Device, Shape3D.Cube.Positions, Shape3D.Cube.Triangles);
        using var tree = Model.Create(gpu.Device, Tree);
        Placement[] places = [.. Strewn(60, 9).Select((p, i) => p with { Rank = i % 16 / 16f })];
        using var batch = InstanceBatch.Create(gpu.Device, places, 4);
        places = InOrder(batch, places);
        DrawItem[] ground = [.. Clearing(cube, 10)];
        List<DrawItem> around = newStyle ? Apart(tree, Enumerable.Range(0, 8).Select(c => new Placement(new((c & 1) * 24 - 12, (c & 2) * 3.5f - 1, (c & 4) * 6 - 12))), Woods(true), false) : [];
        using var view = View([], Slanted(14, 10));
        static IEnumerable<DrawItem> Blue(IEnumerable<DrawItem> items) => items.Select(i => i with { Color = new(0.1f, 0.1f, 0.8f, 1), Shadow = new(0, 0, 0.3f, 1), Tones = null });
        List<DrawItem> Rest(float share) => Apart(tree, places.Where(p => p.Rank < share), Woods(newStyle), false);
        view.Items = [.. ground, .. around, .. Blue(Rest(0.25f)), .. Rest(0.75f)];
        var expected = Draw(view);
        view.Items = [.. ground, .. around, .. Blue(Together(tree, batch, Woods(newStyle), false, shown: 0.25f)), .. Together(tree, batch, Woods(newStyle), false, shown: 0.75f)];
        var drawn = Draw(view);
        Same(expected, drawn, "two shares of one batch");
        int most = places.Count(p => p.Rank < 0.75f), least = places.Count(p => p.Rank < 0.25f);
        view.Renderer.EverythingInView = view.Renderer.EveryCasterInEveryMap = true;
        var all = Draw(view).Work;
        Assert.Equal((most + least) * 5, all.ViewInstances);
        // Four meshes a tree.
        Assert.All(all.MapInstances, count => Assert.Equal((most + least) * 4, count));
        Assert.Equal(newStyle ? (most + least) * 4 : 0, all.OwnMapInstances);
        // Two primitives of one mesh thinned apart are two casts, though their triangles follow one another.
        var parts = Together(tree, batch, Woods(newStyle), true, shown: 0.75f);
        view.Items = [parts[0], parts[1] with { Shown = 0.25f }];
        all = Draw(view).Work;
        Assert.All(all.MapInstances, count => Assert.Equal(most + least, count));
        Assert.All(all.MapDraws, draws => Assert.Equal(2, draws));
        view.Renderer.EverythingInView = view.Renderer.EveryCasterInEveryMap = false;
    }

    /// <summary>
    /// Past the 1,022 model ids of a view, and past ten thousand (of the trunk and crown alone): the same picture still, in a
    /// draw a primitive where the separate models take thousands, one id for all of them; what comes after them in the view
    /// keeps an id of its own.
    /// (Two things could tell in a pixel of many: a separate model's normals go through its matrix's inverse, which rounds
    /// otherwise than an instance's own turn, so a texel of a shadow can fall the other way: ten thousand of the whole tree
    /// had one pixel one level off on lavapipe; and a sheet's number is hashed to 16 bits, so two neighbours can share one.)
    /// </summary>
    [Theory]
    [InlineData(1500, 5)]
    [InlineData(10500, 2)]
    public void MoreInstancesThanAViewHasModelIds(int count, int primitives)
    {
        using var cube = Mesh.FromTriangles(gpu.Device, Shape3D.Cube.Positions, Shape3D.Cube.Triangles);
        using var tree = Model.Create(gpu.Device, primitives == 5 ? Tree : Sapling);
        var half = MathF.Sqrt(count) * 0.8f;
        var places = Strewn(count, half - 1);
        using var batch = InstanceBatch.Create(gpu.Device, places);
        places = InOrder(batch, places);
        object wood = new(), last = new();
        DrawItem[] ground = [.. Clearing(cube, half)];
        // In front of the wood's southern rim.
        var post = ground[0] with { Model = Matrix4x4.CreateScale(3, 8, 0.5f) * Matrix4x4.CreateTranslation(0, 4, 2), Group = last, Ink = true };
        using var separate = View([.. ground, .. Apart(tree, places, Woods(), true, owner: wood), post], Slanted(half, half));
        using var instanced = View([.. ground, .. Together(tree, batch, Woods(), true, owner: wood), post], Slanted(half, half));
        var expected = Draw(separate);
        var drawn = Draw(instanced);
        Same(expected, drawn, $"{count} trees");
        output.WriteLine($"{count} trees in {batch.Buckets.Length} buckets: {drawn.Work.ViewDraws} draws for {expected.Work.ViewDraws}, {drawn.Work.ViewInstances} instances; a map's {drawn.Work.MapDraws[0]} for {expected.Work.MapDraws[0]}");
        Assert.True(drawn.Work.ViewTriangles >= expected.Work.ViewTriangles, "fewer triangles than what the camera sees");
        Assert.InRange(drawn.Work.ViewDraws, primitives + 1, ground.Length + primitives + 1);
        Assert.True(expected.Work.ViewDraws > 1022);
        // The trunk and the crown are one mesh and fall together; a map's rim takes a second draw of each mesh.
        var meshes = primitives - 1;
        Assert.All(drawn.Work.MapDraws, draws => Assert.InRange(draws, meshes, ground.Length + 1 + meshes * 2));
        instanced.Renderer.EveryCasterInEveryMap = true;
        Assert.All(Draw(instanced).Work.MapDraws, draws => Assert.Equal(ground.Length + 1 + meshes, draws));
        instanced.Renderer.EveryCasterInEveryMap = false;
        var owners = Enumerable.Range(0, 480 * 270).Where(i => i % 7 == 0).Select(i => instanced.Pick(new(i % 480 + 0.5f, i / 480 + 0.5f))?.Owner).OfType<object>().Distinct(ReferenceEqualityComparer.Instance).ToList();
        Assert.Contains(wood, owners);
        Assert.Contains(last, owners);
    }

    /// <summary>
    /// A thinned draw takes the instances whose rank lies under the share shown, the lowest first in every bucket, and none
    /// other: the picture of those as separate models. With a fade the ones the share is just passing over are grown by how far
    /// it is past them, a share of the ranks wide; everything shown is everything at its full size.
    /// </summary>
    [Fact]
    public void AThinnedDrawTakesTheLowestRanksAndGrowsTheNext()
    {
        using var cube = Mesh.FromTriangles(gpu.Device, Shape3D.Cube.Positions, Shape3D.Cube.Triangles);
        using var tree = Model.Create(gpu.Device, Tree);
        // Ranks in quarters of a quarter, sizes of 1, so that a tree grown by an instance's share has the very size it is given apart.
        var places = Strewn(80, 9).Select((p, i) => p with { Size = 1, Rank = i % 17 / 16f }).ToArray();
        using var batch = InstanceBatch.Create(gpu.Device, places, 5);
        places = InOrder(batch, places);
        DrawItem[] ground = [.. Clearing(cube, 10)];
        using var view = View([], Slanted(14, 10));
        foreach (var (shown, fade) in new[] { (1f, 0f), (1, 0.5f), (0.5f, 0), (0.25f, 0), (0.5f, 0.5f), (0.75f, 0.5f), (0.03125f, 0), (0, 0), (0, 0.5f), (2, 0.25f) })
        {
            float Grown(Placement p) => shown >= 1 ? 1 : fade == 0 ? p.Rank < shown ? 1 : 0 : Math.Clamp((shown * (1 + fade) - p.Rank) / fade, 0, 1);
            var left = places.Where(p => Grown(p) > 0).Select(p => p with { Size = Grown(p) }).ToList();
            if (fade > 0 && shown is > 0 and < 1)
                Assert.True(left.Count(p => p.Size < 1) > 5, "no tree is growing");
            view.Items = [.. ground, .. Apart(tree, left, Woods(), true)];
            var expected = Draw(view);
            view.Items = [.. ground, .. Together(tree, batch, Woods(), true, shown: shown, fade: fade)];
            var drawn = Draw(view);
            Same(expected, drawn, $"{shown} shown, a fade of {fade}: {left.Count} trees");
            view.Renderer.EverythingInView = true;
            Assert.Equal(left.Count * 5, Draw(view).Work.ViewInstances);
            view.Renderer.EverythingInView = false;
        }
    }

    /// <summary>
    /// An instance's tones are its own whatever else is drawn: a number past the last palette counts round, one palette is every
    /// instance's, none leaves the model its own colours. And a batch drawn by two items at once, each in tones of its own, is
    /// two sets.
    /// </summary>
    [Fact]
    public void AnInstanceWearsTheTonesItsNumberCountsTo()
    {
        using var tree = Model.Create(gpu.Device, Tree);
        Placement[] places = [.. Strewn(24, 6).Select((p, i) => p with { Tone = i })];
        using var batch = InstanceBatch.Create(gpu.Device, places);
        places = InOrder(batch, places);
        using var view = View([], Slanted(12, 8));
        foreach (var palettes in new[] { Woods(), Woods()[..2], Woods()[..1], [new Palette()] })
        {
            view.Items = Apart(tree, places, palettes, false);
            var expected = Draw(view);
            view.Items = Together(tree, batch, palettes, false);
            Same(expected, Draw(view), $"{palettes.Length} palettes");
            Assert.All(view.Items, item => Assert.Equal(palettes.Length > 1 ? palettes.Length : 0, item.Tones?.Count ?? 0));
        }
        var none = new List<DrawItem>();
        tree.Draw(none, batch);
        view.Items = none;
        var own = Draw(view);
        view.Items = Together(tree, batch, [new Palette()], false);
        Same(own, Draw(view), "no palette");
        // The second set lean and tall through the first, by powers of two, which leave a place as exact as it was.
        var lean = Matrix4x4.CreateScale(0.5f, 2, 0.5f);
        view.Items = [.. Apart(tree, places, Woods(), false), .. Apart(tree, places, Woods()[1..], false).Select(i => i with { Model = lean * i.Model })];
        var both = Draw(view);
        view.Items = [.. Together(tree, batch, Woods(), false), .. Together(tree, batch, Woods()[1..], false).Select(i => i with { Model = lean * i.Model })];
        Same(both, Draw(view), "two sets of one batch");
    }

    /// <summary>A mesh in one flat colour, one that shines in the old style's glow alone, and one drawn mirrored, all from one batch.</summary>
    [Fact]
    public void AFlatMeshHasInstancesToo()
    {
        using var cube = Mesh.FromTriangles(gpu.Device, Shape3D.Prism.Positions, Shape3D.Prism.Triangles);
        var places = Strewn(30, 5);
        using var batch = InstanceBatch.Create(gpu.Device, places, 2);
        places = InOrder(batch, places);
        using var view = View([], Slanted(10, 5));
        foreach (var turned in new[] { Matrix4x4.Identity, Matrix4x4.CreateScale(1, 1, -1) })
            foreach (var glow in new[] { Vector3.Zero, new(0.2f, 0.7f, 1) })
            {
                var item = new DrawItem(cube, turned, new(0.2f, 0.7f, 1, 1)) { Glow = glow, Ink = true, Group = view, Tones = [(new(0.2f, 0.7f, 1, 1), default), (new(0.9f, 0.1f, 0.3f, 1), default), (new(1, 1, 1, 1), default)] };
                view.Items = [.. places.Select(p => item with { Model = turned * p.Matrix, Color = item.Tones[p.Tone].Lit, Tones = null })];
                var expected = Draw(view);
                view.Items = [item with { Instances = batch }];
                var drawn = Draw(view);
                Same(expected, drawn, $"glowing {glow}");
                Assert.Equal(1, drawn.Work.ViewDraws);
            }
        foreach (var shading in new[] { Shading.Terrain, Shading.Water })
        {
            view.Items = [new DrawItem(cube, Matrix4x4.Identity, Vector4.One) { Shading = shading, Instances = batch }];
            var frame = gpu.Device.BeginFrame();
            Assert.Throws<NotSupportedException>(() => view.Update(frame, 64, 64, 1));
            gpu.Device.EndFrame(frame);
        }
    }

    /// <summary>What a batch refuses, and how it parts its places: each in the bucket its place lies in, by rank, inside the bucket's box.</summary>
    [Fact]
    public void ABatchKeepsItsPlacesByBucketAndRank()
    {
        foreach (var wrong in new Placement[] { new(default, 0, 0), new(default, 0, -1), new(default, 0, float.NaN), new(default) { Tone = -1 }, new(default) { Rank = 1.5f }, new(default) { Rank = -0.1f }, new(default) { Rank = float.NaN } })
            Assert.Throws<ArgumentException>(() => InstanceBatch.Create(gpu.Device, [new(default), wrong]));
        Assert.Throws<ArgumentException>(() => InstanceBatch.Create(gpu.Device, []));
        Assert.Throws<ArgumentOutOfRangeException>(() => InstanceBatch.Create(gpu.Device, [new(default)], 0));
        using (var one = InstanceBatch.Create(gpu.Device, [new(new(3, 4, 5))]))
            Assert.Equal(new InstanceBatch.Bucket(0, 1), Assert.Single(one.Buckets));

        var places = Strewn(4000, 100);
        using var batch = InstanceBatch.Create(gpu.Device, places);
        Assert.InRange(batch.Buckets.Length, 4000 / 40, 4000 / 24);
        Assert.Equal(4000, batch.Count);
        var (min, max) = (new Vector3(-0.8f, 0, -0.5f), new Vector3(0.7f, 2, 0.9f));
        foreach (var growing in new[] { false, true })
        {
            var model = Matrix4x4.CreateRotationX(0.3f) * Matrix4x4.CreateTranslation(0.4f, 1, 0);
            var boxes = batch.BoxesOf(min, max, model, growing);
            Assert.Same(boxes, batch.BoxesOf(min, max, model, growing));
            Assert.Equal(batch.Buckets.Length, boxes.Buckets.Length);
            var loose = 0;
            // Each place's own box, its corners as a model apart has them, against the bucket's it lies in.
            var kept = ByBucket(batch, places);
            Assert.Equal(kept.Select(g => g.Length), batch.Buckets.Select(b => b.Count));
            Assert.Equal(kept.Count, batch.Buckets.Length);
            for (var b = 0; b < kept.Count; b++)
            {
                var round = Box.Empty;
                foreach (var place in kept[b])
                {
                    round = round.With(new Box(min, max).Through(model * place.Matrix));
                    if (growing)
                        round = round.With(place.Place);
                }
                Assert.True((Vector3.Abs(round.Min - boxes.Buckets[b].Min) + Vector3.Abs(round.Max - boxes.Buckets[b].Max)).Length() < 1e-3f, $"bucket {b}: {boxes.Buckets[b]}, not {round}");
                loose += boxes.Buckets[b] == boxes.Whole ? 1 : 0;
                foreach (var limit in new[] { 0, 0.2f, 0.5f, 0.999f, 1, 1.2f, float.PositiveInfinity })
                    Assert.Equal(kept[b].Count(p => p.Rank < limit), batch.Below(batch.Buckets[b], limit));
            }
            Assert.Equal(0, loose);
            Assert.Equal(boxes.Buckets.Aggregate(Box.Empty, (all, box) => all.With(box)), boxes.Whole);
        }
        // Sails that turn have other boxes each frame; those a batch keeps don't grow with the frames.
        for (var turn = 0; turn < 200; turn++)
            batch.BoxesOf(min, max, Matrix4x4.CreateRotationZ(turn * 0.01f), false);
        Assert.InRange(batch.BoxesKnown, 1, InstanceBatch.BoxesKept);
    }
}
