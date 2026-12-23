using System.Numerics;
using System.Text.Json;
using Statventure.Graphics;
using Statventure.Render3D;
using Statventure.Tests.Infrastructure;

namespace Statventure.Tests.Render3D;

/// <summary>
/// A skinned mesh's normals as Blender's posed mesh has them (Docs/Renderer-3D.md, "GPU skinning, how it's done"; the GM2
/// normals task, GM2-P24 and GM2-P35): Blender's glTF importer keeps the file's normals as custom normals in each smooth
/// fan's space, and a pose turns them with that space (Model's CornerFans at load, normals.comp each frame). Held to
/// Blender on the test model normals.glb (Tools/BlenderReference/make_models.py): a twisted tube of quads in two
/// materials meeting at the ring where it bends (two primitives sharing a border), two twisted tubes crossing in one
/// material (two pieces of one primitive, as a hair's locks) with a bow of two bands meeting at one vertex and a gently
/// curved patch, a patch of hand-set normals turned 120° from its faces', a dome with a flat quad, a strip with a quad
/// wound the other way, a fan with a face of no area, and a flat-shaded box, at rest and bent; Blender's evaluated
/// corner normals in Golden/normals-*.json (evaluate_normals.py, from Reference/normal-scenes.json, which these tests
/// write). And the band's ramp on a triangle lit at its three corners (mesh_lighting.glsl, litThroughout).
/// </summary>
[Collection("GPU")]
public class CornerNormalsTests(GpuFixture gpu)
{
    /// <summary>The scenes: the test model at rest, and bent at the border (the lower bone leaning, the upper bent and turned).</summary>
    public static IReadOnlyList<(string Name, ModelObject3D Model)> Scenes { get; } =
    [
        ("normals-rest", new ModelObject3D("normals.glb", Vector3.Zero, Vector3.Zero)),
        ("normals-leaning", new ModelObject3D("normals.glb", Vector3.Zero, Vector3.Zero) { Pose = new() { ["Base"] = new(0, 0, 8), ["Bend"] = new(25, 0, 10) } }),
        ("normals-bent", new ModelObject3D("normals.glb", Vector3.Zero, Vector3.Zero) { Pose = new() { ["Base"] = new(0, 0, 15), ["Bend"] = new(55, 0, 30) } }),
    ];

    public static TheoryData<string> SceneNames => new(Scenes.Select(s => s.Name));

    /// <summary>
    /// How far a corner's normal may lie from Blender's: what single precision leaves of the same rule, chiefly the GPU's
    /// sines and cosines, which Vulkan lets err by 2^-11 (0.028°); measured at most 0.0002° at rest, 0.0091° bent on
    /// lavapipe and 0.0243° on the GPU (the patch of normals turned past its fan's edges, read by the larger angle). The rule
    /// it replaced was off by degrees on the same model.
    /// </summary>
    const double ToleranceDegrees = 0.05;

    static string ReferenceDirectory => Path.Combine(Path.GetDirectoryName(Golden.GoldenPath("x"))!, "..", "Reference");

    /// <summary>The scene file evaluate_normals.py reads: the model, its matrix (columns) and its pose as each joint's deformation (render_scenes.py's form).</summary>
    static string SceneFile()
    {
        static float[][] Columns(Matrix4x4 m) => [[m.M11, m.M12, m.M13, m.M14], [m.M21, m.M22, m.M23, m.M24], [m.M31, m.M32, m.M33, m.M34], [m.M41, m.M42, m.M43, m.M44]];
        var scenes = Scenes.Select(s => new
        {
            name = s.Name,
            models = new[] { new { file = s.Model.File, matrix = Columns(s.Model.Model), pose = Render3DReferenceTests.Deformations(s.Model) } },
        });
        return JsonSerializer.Serialize(new { modelFolder = "../Data/Models", scenes }, new JsonSerializerOptions { WriteIndented = true }) + "\n";
    }

    [Fact]
    public void TheSceneFileIsUpToDate()
    {
        var path = Path.Combine(ReferenceDirectory, "normal-scenes.json");
        var text = SceneFile();
        if (!File.Exists(path) || File.ReadAllText(path) != text)
            File.WriteAllText(path, text);
        Assert.Equal(text, File.ReadAllText(path));
    }

    /// <summary>
    /// Each corner's normal as the engine poses the model (read back from the GPU: skin.comp, then normals.comp) against
    /// Blender's evaluated mesh: every primitive of every mesh, the two sides of the border, the crossing tubes, the flat
    /// quad in the dome, the quad wound the other way, the face of no area and the flat box.
    /// </summary>
    [Theory]
    [MemberData(nameof(SceneNames))]
    public void ThePosedNormalsAreBlenders(string name)
    {
        var worst = Compare(name);
        Assert.True(worst.Degrees <= ToleranceDegrees, $"{name}: {worst.Where} is {worst.Degrees:F4}° from Blender's normal (at most {ToleranceDegrees}°)");
    }

    /// <summary>The engine's posed normals against the scene's golden: the largest angle and where.</summary>
    (double Degrees, string Where) Compare(string name)
    {
        var device = gpu.Device;
        var scene = Scenes.Single(s => s.Name == name);
        var reference = Path.Combine(Path.GetDirectoryName(Golden.GoldenPath("x"))!, $"{name}.json");
        Assert.True(File.Exists(reference), $"no Blender normals for {name}: run the tests, then Tools/Scripts/make-blender-references.sh {name}");
        using var golden = JsonDocument.Parse(File.ReadAllText(reference));
        var blender = golden.RootElement.GetProperty("models")[0].GetProperty("meshes").EnumerateArray().ToDictionary(
            m => m.GetProperty("mesh").GetInt32(),
            m => m.GetProperty("primitives").EnumerateArray().Select(p => p.EnumerateArray().Select(v => (float)v.GetDouble()).ToArray()).ToArray());
        using var model = Model.Load(device, Path.Combine(Render3DReferenceTests.ModelDirectory, scene.Model.File));
        var items = new List<DrawItem>();
        model.Draw(items, scene.Model.Model, pose: scene.Model.PoseOf(model.Data));
        var renderer = new Renderer3D(device);
        (double Degrees, string Where) worst = (0, "nothing");
        var compared = 0;
        foreach (var ((mesh, primitive), item) in Drawn(model.Data).Zip(items))
        {
            Assert.NotNull(item.Skin);
            var expected = blender[mesh][primitive];
            var posed = renderer.Posed(item.Skin!);
            var indices = Indices(device, item.Mesh);
            Assert.Equal(expected.Length, indices.Length * 3);
            Matrix4x4.Invert(item.Model, out var inverse);
            var turn = Matrix4x4.Transpose(inverse);
            for (var c = 0; c < indices.Length; c++)
            {
                var mine = Vector3.TransformNormal(posed[indices[c]].Normal, turn);
                var blenders = new Vector3(expected[c * 3], expected[c * 3 + 1], expected[c * 3 + 2]);
                // Where Blender's fan space is invalid its normal is zero (the needle's tip): the engine's must be too.
                var degrees = blenders == Vector3.Zero || mine.Length() < 1e-6f ? (blenders == Vector3.Zero && mine.Length() < 1e-6f ? 0 : 180) : Degrees(mine, blenders);
                if (degrees > worst.Degrees)
                    worst = (degrees, $"mesh {model.Data.Meshes[mesh].Name}, primitive {primitive}, triangle {c / 3}, corner {c % 3}");
                compared++;
            }
        }
        Assert.Equal(blender.Values.Sum(p => p.Sum(c => c.Length / 3)), compared);
        return worst;
    }

    /// <summary>The (mesh, primitive) of each item Model.Draw adds, in its order: every node with a mesh, its primitives.</summary>
    static IEnumerable<(int Mesh, int Primitive)> Drawn(ModelData data) =>
        data.Nodes.Where(n => n.Mesh >= 0).SelectMany(n => Enumerable.Range(0, data.Meshes[n.Mesh].Primitives.Count).Select(p => (n.Mesh, p)));

    /// <summary>An item's indices, which count the vertices of its whole mesh, as <see cref="Renderer3D.Posed"/> gives them.</summary>
    static uint[] Indices(GpuDevice device, Mesh mesh)
    {
        var indices = new uint[mesh.IndexCount];
        using var readback = GpuBuffer.Create(device, (ulong)indices.Length * 4, 0, MemoryKind.Readback);
        device.Immediate(c => c.CopyBuffer(mesh.Indices, readback, (ulong)indices.Length * 4, (ulong)mesh.FirstIndex * 4));
        readback.Read<uint>(indices);
        return indices;
    }

    /// <summary>The angle between two directions, in double precision (the arc cosine of a single-precision dot can't tell apart directions under 0.03°).</summary>
    static double Degrees(Vector3 a, Vector3 b)
    {
        double ax = a.X, ay = a.Y, az = a.Z, bx = b.X, by = b.Y, bz = b.Z;
        double cx = ay * bz - az * by, cy = az * bx - ax * bz, cz = ax * by - ay * bx;
        return Math.Atan2(Math.Sqrt(cx * cx + cy * cy + cz * cz), ax * bx + ay * by + az * bz) * 180 / Math.PI;
    }

    /// <summary>
    /// The band's ramp reads how fast the light changes across a pixel; on a small triangle whose corners' normals spread
    /// 71.6° about the sun the light changes fast, yet each corner is past the band edge (N·L 0.3156, the edge at 0.3142), so
    /// every point is (the normal anywhere a normalized mix of the corners'), and every sample on it is the lit tone, as
    /// Blender's samples are. Drawn over a background of that tone, the whole picture is that tone; without the rule,
    /// the pixels at the corners are partly shadow (and hatched). Also seen from behind (double-sided), its normals
    /// turned toward the viewer as the shading turns them, the sun behind it too.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ATriangleLitAtItsCornersIsLitThroughout(bool fromBehind)
    {
        var (pixels, expected) = RenderTriangle(_ => 71.6f, fromBehind);
        for (var i = 0; i < pixels.Length / 4; i++)
            Assert.True(Math.Abs(pixels[i * 4] - expected.X) <= 1 && Math.Abs(pixels[i * 4 + 1] - expected.Y) <= 1 && Math.Abs(pixels[i * 4 + 2] - expected.Z) <= 1,
                $"pixel ({i % TriangleSize}, {i / TriangleSize}) is ({pixels[i * 4]}, {pixels[i * 4 + 1]}, {pixels[i * 4 + 2]}), not the lit tone {expected}");
    }

    /// <summary>
    /// The same triangle with one corner turned past the band edge (80° from the sun, N·L 0.174): the band crosses it, so
    /// the ramp shades it (some pixels toward the shadow tone, more than the lit picture's level from it), whichever corner
    /// it is.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void ATriangleWithACornerInShadowKeepsItsBand(int corner)
    {
        var (pixels, expected) = RenderTriangle(k => k == corner ? 80 : 70, false);
        var darker = Enumerable.Range(0, pixels.Length / 4).Count(i => expected.X - pixels[i * 4] > 2);
        Assert.True(darker > 0, "no pixel toward the shadow tone");
    }

    /// <summary>
    /// A corner only just past the band edge counts as past it: the corners' normals tilted the same way, one 72.5° from the
    /// sun (N·L 0.3007, within 5 % of the edge's 0.3142), the others 71.5° (0.3173), so the light changes slowly across
    /// the triangle and the band crosses it near the lit corners: most of it toward the shadow tone.
    /// </summary>
    [Fact]
    public void ATriangleWithACornerJustPastTheBandEdgeKeepsItsBand()
    {
        var (pixels, expected) = RenderTriangle(k => k == 0 ? 72.5f : 71.5f, false, Vector3.UnitX);
        var darker = Enumerable.Range(0, pixels.Length / 4).Count(i => expected.X - pixels[i * 4] > 2);
        Assert.True(darker > 0, "no pixel toward the shadow tone");
    }

    const int TriangleSize = 24;

    /// <summary>
    /// A triangle 1.73 units on a side drawn about 6 pixels on a side, its corners' normals spread about the sun (each
    /// tilted this many degrees from it, toward its corner, or all toward <paramref name="towards"/>), over a background
    /// of its lit tone; the picture's bytes and the lit tone in sRGB levels.
    /// </summary>
    (byte[] Pixels, Vector3 Lit) RenderTriangle(Func<int, float> tiltDegrees, bool fromBehind, Vector3? towards = null)
    {
        var device = gpu.Device;
        Vector3 Corner(int k) => new(MathF.Cos(2 * MathF.PI * k / 3 + 0.3f), MathF.Sin(2 * MathF.PI * k / 3 + 0.3f), 0);
        Vector3 Normal(int k)
        {
            var tilt = tiltDegrees(k) * MathF.PI / 180;
            return Vector3.Normalize((towards ?? Corner(k)) * MathF.Sin(tilt) + Vector3.UnitZ * MathF.Cos(tilt));
        }
        using var mesh = Mesh.Create(device, [.. Enumerable.Range(0, 3).Select(k => new Vertex3D(Corner(k), Normal(k), default))], [0, 1, 2]);
        var lit = Colors.LinearFromHex("#c8a070");
        var side = fromBehind ? -1 : 1;
        var camera = new Camera { Projection = Projection.Orthographic, Position = new(0, 0, 5 * side), Target = Vector3.Zero, OrthographicHeight = 6.9f };
        using var target = new RenderTarget3D(device, TriangleSize, TriangleSize);
        var renderer = new Renderer3D(device);
        var frame = device.BeginFrame();
        var item = new DrawItem(mesh, Matrix4x4.Identity, lit, DoubleSided: fromBehind) { Shading = Shading.Cel, Shadow = CelStyle.Default.ShadowOf(lit), Hatch = true };
        renderer.Render(frame, target, camera, [item], lit, new SunLight(Vector3.UnitZ * side, 3), CelStyle.Default with { OutlineWidth = 0, InnerWidth = 0 });
        device.EndFrame(frame);
        device.WaitIdle();
        var srgb = Colors.ToSrgb(lit) * 255;
        return (target.Resolved.ReadPixels(), new Vector3(srgb.X, srgb.Y, srgb.Z));
    }
}
