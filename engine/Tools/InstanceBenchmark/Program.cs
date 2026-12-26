using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using Brutal;
using Brutal.VulkanApi;
using Statventure.Core;
using Statventure.Graphics;
using Statventure.Imaging;
using Statventure.Render3D;

// Times instances (Docs/Renderer-3D.md, "Instances, what they cost"): a wood of trees strewn over a region's opening view as
// the map sees it, of 60 and of 150 triangles, drawn as one batch, with and without shadows, at 1400 × 800 and at a display
// scale of 1.65; then a closer view of a part of it with buckets of several sizes. Every frame is recorded, submitted and
// waited for: the CPU's recording by the clock, the GPU's work by its own timestamps. All the scenes take turns, several
// rounds of them, as the GPU's clock and whatever else runs change while they do.
// Usage: InstanceBenchmark [--rounds N] [--frames N] [--trees N] [--picture <folder>]
const int WarmUp = 10;
const float Wide = 1000, Deep = 571;
string? Value(string name) => Array.IndexOf(args, name) is >= 0 and var at && at + 1 < args.Length ? args[at + 1] : null;
var rounds = int.Parse(Value("--rounds") ?? "7");
var frames = int.Parse(Value("--frames") ?? "40");
var trees = int.Parse(Value("--trees") ?? "16000");
Log.Level = LogLevel.Warning;
using var device = GpuDevice.Create(new GpuDeviceOptions { Headless = true, ApplicationName = "Statventure instance benchmark" });
var period = device.Device.PhysicalDevice.GetProperties().Limits.TimestampPeriod;
var queries = device.Device.CreateQueryPool(new VkQueryPoolCreateInfo { QueryType = VkQueryType.Timestamp, QueryCount = 2 }, null);

var random = new Random(1);
Placement[] places = [.. Enumerable.Range(0, trees).Select(_ => new Placement(new((random.NextSingle() - 0.5f) * Wide * 0.98f, 0, (random.NextSingle() - 0.5f) * Deep * 1.2f),
    random.NextSingle() * 6.28f, 1.2f + random.NextSingle() * 0.6f) { Tone = random.Next(3), Rank = random.NextSingle() })];
using var plane = Mesh.Create(device,
    [new Vertex3D(new(-1, 0, -1), Vector3.UnitY, default), new Vertex3D(new(-1, 0, 1), Vector3.UnitY, default), new Vertex3D(new(1, 0, 1), Vector3.UnitY, default), new Vertex3D(new(1, 0, -1), Vector3.UnitY, default)],
    [0u, 1, 2, 0, 2, 3]);
using var small = Model.Create(device, Tree(8));
using var large = Model.Create(device, Tree(23));
using var batch = InstanceBatch.Create(device, places);
(int Each, InstanceBatch Batch)[] buckets = [.. new[] { 1, 4, 16, 32, 64, 256, trees }.Select(each =>
    (each, InstanceBatch.Create(device, places, each == trees ? 10000 : MathF.Sqrt(Wide * Deep * 1.2f * each / trees))))];

var scenes = new List<Scene>();
var sizes = new[] { (Width: 1400, Height: 800, Scale: 1f), (2310, 1320, 1.65f) };
foreach (var size in sizes)
{
    scenes.Add(new("ground", ItemsOf(null, null, true), size, 1));
    foreach (var tree in new[] { small, large })
    {
        scenes.Add(new(tree == small ? "60" : "150", ItemsOf(tree, batch, false), size, 1));
        scenes.Add(new(tree == small ? "60 shadows" : "150 shadows", ItemsOf(tree, batch, true), size, 1));
    }
}
foreach (var (each, held) in buckets)
    scenes.Add(new($"buckets of {each}", ItemsOf(small, held, true), sizes[1], 0.25f));

using (var view = new View3D(device) { Background = Vector4.One, Sun = new SunLight(new(-0.5f, 0.7f, 0.5f), 3) })
    for (var round = 0; round < rounds; round++)
        foreach (var scene in scenes)
            Measure(view, scene, round);

Console.WriteLine($"{trees} trees; ms of the GPU, then of the CPU's recording: the median of {rounds} rounds of {frames} frames each (the least and the most of the rounds' own medians)");
Console.WriteLine($"{"scene",-20}{"size",-14}{"GPU",-24}{"CPU",-24}{"draws",7}{"maps' draws",13}{"maps' M tri.",14}{"trees drawn",13}{"in a map",10}");
foreach (var scene in scenes)
    Console.WriteLine($"{scene.Name,-20}{$"{scene.Size.Width} × {scene.Size.Height}",-14}{Of(scene.Gpu),-24}{Of(scene.Cpu),-24}{scene.Work.ViewDraws,7}{scene.Work.MapDraws?.Sum(),13}{scene.Work.MapTriangles?.Sum() / 1e6,14:F1}{scene.Work.ViewInstances / 2,13}{scene.Work.MapInstances?[0],10}");
device.WaitIdle();
device.Device.DestroyQueryPool(queries, null);
foreach (var (_, held) in buckets)
    held.Dispose();

string Of(List<double> rounds) => $"{Median(rounds):F2} ({rounds.Min():F2}–{rounds.Max():F2})";

List<DrawItem> ItemsOf(Model? tree, InstanceBatch? held, bool shadows)
{
    var items = new List<DrawItem>
    {
        new(plane, Matrix4x4.CreateScale(Wide * 0.6f, 1, Deep), Colors.LinearFromHex("#8fa860")) { Shading = Shading.Cel, Shadow = Colors.LinearFromHex("#5a6c40"), ReceivesShadows = shadows, Ink = true },
    };
    if (tree is null)
        return items;
    static Palette Colours(string leaf) => new([new("leaf", leaf), new("bark", "#5a4028")]);
    tree.Draw(items, held!, [Colours("#4c8a3a"), Colours("#5a9a40"), Colours("#40783a")]);
    return shadows ? items : [.. items.Select(item => item with { CastsShadow = false })];
}

void Measure(View3D view, Scene scene, int round)
{
    // The map's camera: 50° down.
    var at = scene.Zoom < 1 ? new Vector3(-Wide / 4, 0, 0) : Vector3.Zero;
    view.Items = scene.Items;
    view.Camera = new Camera
    {
        Projection = Projection.Orthographic, Position = at + new Vector3(0, MathF.Sin(50 * MathF.PI / 180), MathF.Cos(50 * MathF.PI / 180)) * 600, Target = at,
        OrthographicHeight = Deep * scene.Zoom, Near = 1, Far = 1500,
    };
    List<double> cpu = [], gpu = [];
    var watch = new Stopwatch();
    for (var i = -WarmUp; i < frames; i++)
    {
        view.Invalidate();
        watch.Restart();
        var frame = device.BeginFrame();
        frame.Commands.Buffer.ResetQueryPool(queries, 0, 2);
        frame.Commands.Buffer.WriteTimestamp2(VkPipelineStageFlags2.AllCommandsBit, queries, 0);
        view.Update(frame, scene.Size.Width, scene.Size.Height, scene.Size.Scale);
        frame.Commands.Buffer.WriteTimestamp2(VkPipelineStageFlags2.AllCommandsBit, queries, 1);
        var recorded = watch.Elapsed.TotalMilliseconds;
        device.EndFrame(frame);
        device.WaitIdle();
        if (i < 0)
            continue;
        cpu.Add(recorded);
        gpu.Add(Spent() * period / 1e6);
    }
    scene.Cpu.Add(Median(cpu));
    scene.Gpu.Add(Median(gpu));
    scene.Work = view.Renderer.Work;
    if (round == 0 && Value("--picture") is { } folder)
        ImageFile.SavePng(Path.Combine(folder, $"{scene.Name.Replace(' ', '-')}-{scene.Size.Width}.png"), new RgbaImage(scene.Size.Width, scene.Size.Height, view.Picture!.ReadPixels()));
}

ulong Spent()
{
    // The binding takes what Vulkan writes to as read-only.
    Span<ulong> stamps = stackalloc ulong[2];
    device.Device.GetQueryPoolResults(queries, 0, 2, MemoryMarshal.AsBytes(stamps), new ByteSize64(8), VkQueryResultFlags._64Bit | VkQueryResultFlags.WaitBit);
    return stamps[1] - stamps[0];
}

static double Median(List<double> values) => values.Order().ElementAt(values.Count / 2);

/// A tree of a trunk (a box, 12 triangles) and three cones of so many sides, one over the other, 6 units high.
static ModelData Tree(int sides)
{
    List<Vector3> at = [], normals = [];
    for (var cone = 0; cone < 3; cone++)
        for (var i = 0; i < sides; i++)
        {
            Vector3 Rim(int k) => new((2 - cone * 0.45f) * MathF.Cos(k * MathF.Tau / sides), 1.4f + cone * 1.2f, (2 - cone * 0.45f) * MathF.Sin(k * MathF.Tau / sides));
            var top = new Vector3(0, 3.4f + cone * 1.3f, 0);
            Vector3 a = Rim(i), b = Rim(i + 1);
            at.AddRange([top, b, a, new(0, 1.4f + cone * 1.2f, 0), a, b]);
            normals.AddRange([Vector3.Normalize((a + b) with { Y = 2 }), Vector3.Normalize(b with { Y = 1 }), Vector3.Normalize(a with { Y = 1 }), -Vector3.UnitY, -Vector3.UnitY, -Vector3.UnitY]);
        }
    Vector3[] corners = [.. Enumerable.Range(0, 8).Select(c => new Vector3((c & 1) == 0 ? -0.3f : 0.3f, (c & 2) == 0 ? 0 : 1.5f, (c & 4) == 0 ? -0.3f : 0.3f))];
    int[] sidesOf = [0, 2, 3, 0, 3, 1, 4, 5, 7, 4, 7, 6, 0, 1, 5, 0, 5, 4, 2, 6, 7, 2, 7, 3, 0, 4, 6, 0, 6, 2, 1, 3, 7, 1, 7, 5];
    Vector3[] trunk = [.. sidesOf.Select(c => corners[c])];
    ModelPrimitive Of(Vector3[] points, Vector3[] directions, int material) => new() { Positions = points, Normals = directions, Indices = [.. Enumerable.Range(0, points.Length).Select(i => (uint)i)], Material = material };
    return new ModelData
    {
        Materials = [new("bark", Vector4.One, false), new("leaf", Vector4.One, false)], Skins = [], Roots = [0],
        Meshes = [new("tree", [Of(trunk, [.. trunk.Select((_, i) => Vector3.Normalize(Vector3.Cross(trunk[i / 3 * 3 + 1] - trunk[i / 3 * 3], trunk[i / 3 * 3 + 2] - trunk[i / 3 * 3])))], 0), Of([.. at], [.. normals], 1)])],
        Nodes = [new("tree", -1, [], Matrix4x4.Identity, Vector3.Zero, Quaternion.Identity, Vector3.One, 0, -1)],
    };
}

/// One scene that is timed, and what each round of it took.
sealed record Scene(string Name, IReadOnlyList<DrawItem> Items, (int Width, int Height, float Scale) Size, float Zoom)
{
    public List<double> Cpu { get; } = [];
    public List<double> Gpu { get; } = [];
    public Renderer3D.RenderWork Work { get; set; }
}
