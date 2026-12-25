using System.Numerics;
using System.Text.Json;
using Statventure.Animation;
using Statventure.Render3D;
using Statventure.Tests.Infrastructure;
using Statventure.Tests.Render3D;
using Xunit.Abstractions;

namespace Statventure.Tests.Animation;

/// <summary>
/// The engine's clips pose the test models as Blender 5.2 evaluates the same actions
/// (Golden/anim-&lt;scene&gt;.json, from Tools/Scripts/make-blender-references.sh, which evaluates
/// Reference/anim-scenes.json). On the clip's frames every bone's rest head and tail must land where
/// Blender's deformation (posed after the inverse of rest, model space) takes them, exactly: Blender
/// evaluates the keys the exporter sampled. Between frames Blender evaluates its curves while the
/// engine interpolates each channel's samples as glTF says, which errs by what interpolating samples
/// h apart errs: at most h²/8 times the curve's second derivative. So each bone is judged by its own
/// channels: its head and tail in its parent's posed frame (where only its own translation, rotation
/// and scale move them) may be off by 1.5/8 of the larger second difference of those points at the
/// frames around (h² f'' there), the 1.5 a margin for f'' changing within the frame. (Points in
/// model space would mix the bones of a chain, whose curvatures can cancel: an IK chain's end follows
/// its target smoothly while each bone's rotation bends.)
/// </summary>
public class AnimationReferenceTests(ITestOutputHelper output)
{
    /// <summary>Metres a bone's end may be off on a frame: float rounding (the exporter's float32 samples, Blender's float32 matrices).</summary>
    public const double OnFrameTolerance = 2e-5;
    /// <summary>Of the second difference over 8 that a point between frames may be off (Docs/Animation.md, "Status").</summary>
    public const double BetweenFramesMargin = 1.5;

    static string ReferenceDirectory => Path.Combine(Path.GetDirectoryName(Golden.GoldenPath("x"))!, "..", "Reference");
    static string GoldenDirectory => Path.GetDirectoryName(Golden.GoldenPath("x"))!;

    public static TheoryData<string> SceneNames => new(AnimationScenes.All.Select(s => s.Name));

    [Fact]
    public void TheSceneFileIsUpToDate()
    {
        var path = Path.Combine(ReferenceDirectory, "anim-scenes.json");
        var text = JsonSerializer.Serialize(new
        {
            scenes = AnimationScenes.All.Select(s => new
            {
                name = s.Name, model = s.Model, clip = s.Layers == null ? s.Clip : null, target = s.Target, times = s.Times,
                itemSize = s.ItemSize == 1 ? (double?)null : s.ItemSize,
                transitions = s.Transitions,
                items = s.Items?.Select(i => new { model = i.Model, socket = i.Socket }),
                clothing = s.Clothing,
                composites = s.Composites?.Select(c => new
                {
                    socket = c.Socket, scale = c.Scale,
                    parts = c.Parts.Select(p => new
                    {
                        model = p.Model, join = p.Join, on = p.Join == null ? (int?)null : p.On,
                        aim = p.Aim is { } aim ? new { part = aim.Part, node = aim.Node, axis = new[] { ItemAim.Along.X, ItemAim.Along.Y, ItemAim.Along.Z } } : null,
                    }),
                    follows = c.Follows.Select(f => new { part = f.Part, node = f.Node, target = f.Target, clips = f.Clips }),
                }),
                layers = s.Layers?.Select(layer => layer.Select(strip => new
                {
                    clip = strip.Clip, start = strip.Start, clipStart = strip.ClipStart, clipEnd = strip.ClipEnd, scale = strip.Scale,
                    repeat = strip.Repeat, blendIn = strip.BlendIn, blendOut = strip.BlendOut, influence = strip.Influence,
                    mode = strip.Mode == BlendMode.Replace ? "REPLACE" : "COMBINE",
                    extrapolation = strip.Extrapolation switch { Extrapolation.Hold => "HOLD", Extrapolation.HoldForward => "HOLD_FORWARD", _ => "NOTHING" },
                    reversed = strip.Reversed,
                })),
                masks = s.Masks,
            }),
        }, new JsonSerializerOptions { WriteIndented = true, DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull }) + "\n";
        if (!File.Exists(path) || File.ReadAllText(path) != text)
            File.WriteAllText(path, text);
        Assert.NotEmpty(AnimationScenes.All);
    }

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void ClipsPoseTheModelAsBlenderEvaluatesItsActions(string name)
    {
        var scene = AnimationScenes.All.Single(s => s.Name == name);
        var result = Compare(scene);
        if (scene.Layers != null)
        {
            output.WriteLine($"{name}: largest distance {result.OnFrame * 1000:F5} mm, at most {result.Ratio:F2} of the allowance ({result.Worst})");
            Assert.True(result.Ratio <= 1, $"{name}: a bone is off by {result.Ratio:F2} times its allowance ({result.Worst})");
            return;
        }
        output.WriteLine($"{name}: on frames {result.OnFrame * 1000:F5} mm; between frames {result.Between * 1000:F4} mm, at most {result.Ratio:F2} of the allowance ({result.Worst})");
        Assert.True(result.OnFrame <= OnFrameTolerance, $"{name}: a bone is {result.OnFrame * 1000:F4} mm off on a frame ({result.Worst})");
        Assert.True(result.Ratio <= 1, $"{name}: a bone is off between frames by {result.Ratio:F2} times what interpolating the samples allows ({result.Worst})");
    }

    internal sealed record Comparison(double OnFrame, double Between, double Ratio, string Worst);

    /// <summary>
    /// How far bones land from Blender's: on frames the largest distance of a rest head or tail in
    /// model space; between frames the largest distance of a head or tail in its parent's frame, and
    /// the largest share of its allowance.
    /// </summary>
    internal static Comparison Compare(AnimationScene scene)
    {
        var reference = Load(scene.Name);
        var source = ModelData.Load(AnimationScenes.ModelPath(scene.Model));
        // A clip's keyed body (its contacts', GM2-P37) found beside the library (Assets/Models).
        var clips = AnimationClip.AllOf(AnimationScenes.ModelPath(scene.Model));
        var model = scene.Target == null ? source : ModelData.Load(AnimationScenes.ModelPath(scene.Target));
        var skeleton = new Skeleton(model);
        if (scene.Layers != null)
            return CompareLayers(scene, reference, clips, model, skeleton);
        var clip = clips.Single(c => c.Name == scene.Clip);
        var binding = new ClipBinding(clip, skeleton, scene.ItemSize);
        var rest = model.WorldMatrices();
        var inverseRest = rest.Select(Inverse).ToArray();
        var lastFrame = (int)Math.Round(clip.Duration * AnimationScenes.Fps);
        var frames = new Dictionary<int, Matrix4x4[]>();
        Matrix4x4[] Frame(int k) => frames.TryGetValue(k = Math.Clamp(k, 0, lastFrame), out var m) ? m : frames[k] = Deformations(binding.Pose((double)k / AnimationScenes.Fps));
        Matrix4x4[] Deformations(ModelPose pose) => model.WorldMatrices(pose).Select((m, i) => inverseRest[i] * m).ToArray();
        // A point of a bone in its parent's posed frame: through the bone's deformation, back through
        // the parent's, then into the parent's rest frame. Only the bone's own channels move it.
        Vector3 InParent(Vector3 point, Matrix4x4 bone, Matrix4x4 parent, int parentNode) =>
            Vector3.Transform(point, bone * Inverse(parent) * (parentNode >= 0 ? inverseRest[parentNode] : Matrix4x4.Identity));

        double onFrame = 0, between = 0, ratio = 0, worstScore = -1;
        var worst = "";
        for (var i = 0; i < scene.Times.Length; i++)
        {
            var time = scene.Times[i];
            var deformations = Deformations(binding.Pose(time));
            var frame = time * AnimationScenes.Fps;
            var exact = AnimationScene.OnFrame(time);
            var k = (int)Math.Floor(frame);
            foreach (var (bone, ends) in reference.Bones)
            {
                var node = skeleton.Find(bone);
                Assert.True(node >= 0, $"{scene.Name}: the model has no node {bone}");
                var blender = Deformation(reference.Poses[i][bone]);
                var parent = model.Nodes[node].Parent;
                var parentName = parent >= 0 ? model.Nodes[parent].Name : null;
                var blenderParent = parentName != null && reference.Poses[i].TryGetValue(parentName, out var p) ? Deformation(p) : Matrix4x4.Identity;
                foreach (var end in ends)
                {
                    double error, score;
                    if (exact)
                    {
                        error = Vector3.Distance(Vector3.Transform(end, deformations[node]), Vector3.Transform(end, blender));
                        onFrame = Math.Max(onFrame, error);
                        score = error / OnFrameTolerance;
                    }
                    else
                    {
                        Vector3 At(int f) => InParent(end, Frame(f)[node], parent >= 0 ? Frame(f)[parent] : Matrix4x4.Identity, parent);
                        error = Vector3.Distance(InParent(end, deformations[node], parent >= 0 ? deformations[parent] : Matrix4x4.Identity, parent),
                            InParent(end, blender, blenderParent, parent));
                        var curvature = Math.Max((At(k - 1) - 2 * At(k) + At(k + 1)).Length(), (At(k) - 2 * At(k + 1) + At(k + 2)).Length());
                        var allowed = BetweenFramesMargin * curvature / 8 + OnFrameTolerance;
                        between = Math.Max(between, error);
                        score = error / allowed;
                        ratio = Math.Max(ratio, score);
                    }
                    if (score > worstScore)
                    {
                        worstScore = score;
                        worst = $"worst: {bone} at {frame:F2} frames, {error * 1000:F4} mm, {score:F2} of its allowance";
                    }
                }
            }
        }
        return new Comparison(onFrame, between, ratio, worst);
    }

    /// <summary>
    /// The angle (radians) by which Blender's float32 quaternion power (pow_qt_fl_normalized) can
    /// miss: acosf of w is quantised near 1, where one float step below 1 (2⁻²⁴) is already
    /// acos(1 − 2⁻²⁴) ≈ √(2·2⁻²⁴) of a half angle, so the angle (twice it) can be off by 2·√(2·2⁻²⁴).
    /// </summary>
    public static readonly double CombineQuantum = 2 * Math.Sqrt(2 * Math.Pow(2, -24));

    /// <summary>
    /// A layered scene: the engine's stack against Blender's NLA at the times where every acting
    /// strip samples its clip on a frame (elsewhere Blender evaluates its curves between the
    /// exported samples); every bone's rest head and tail in model space within the on-frame
    /// tolerance, plus for each joint up its chain whose rotation a Combine strip sets, Blender's
    /// float32 quantum (<see cref="CombineQuantum"/>) times the point's distance from that joint.
    /// At least a third of the times must be such times.
    /// </summary>
    static Comparison CompareLayers(AnimationScene scene, Reference reference, AnimationClip[] clips, ModelData model, Skeleton skeleton)
    {
        var stack = Stack(scene, clips, skeleton);
        var rest = model.WorldMatrices();
        double onFrame = 0, worstError = -1;
        var worst = "";
        var compared = 0;
        for (var i = 0; i < scene.Times.Length; i++)
        {
            var time = scene.Times[i];
            var onFrames = Acting(stack, time).All(a => AnimationScene.OnFrame(a.Strip.ClipTimeAt(a.At)));
            if (!onFrames)
                continue;
            compared++;
            var posed = model.WorldMatrices(stack.Pose(time));
            var combined = Acting(stack, time).Where(a => a.Strip.Mode == BlendMode.Combine)
                .SelectMany(a => a.Strip.Clip.NodesDriving(ChannelSet.Rotation).Where(node => a.Mask?.Covers(node) != false)).ToHashSet();
            foreach (var (bone, ends) in reference.Bones)
            {
                var node = skeleton.Find(bone);
                Assert.True(node >= 0, $"{scene.Name}: the model has no node {bone}");
                var deformation = Inverse(rest[node]) * posed[node];
                var blender = Deformation(reference.Poses[i][bone]);
                foreach (var end in ends)
                {
                    var point = Vector3.Transform(end, deformation);
                    var allowed = OnFrameTolerance;
                    for (var joint = node; joint >= 0; joint = model.Nodes[joint].Parent)
                        if (combined.Contains(joint))
                            allowed += CombineQuantum * Vector3.Distance(point, posed[joint].Translation);
                    var error = (double)Vector3.Distance(point, Vector3.Transform(end, blender));
                    onFrame = Math.Max(onFrame, error);
                    if (error / allowed > worstError)
                    {
                        worstError = error / allowed;
                        worst = $"worst: {bone} at {time * AnimationScenes.Fps:F2} frames, {error * 1000:F4} mm, {error / allowed:F2} of its allowance";
                    }
                }
            }
        }
        Assert.True(compared * 3 >= scene.Times.Length, $"{scene.Name}: only {compared} of {scene.Times.Length} times have every strip on a frame");
        return new Comparison(onFrame, 0, worstError, worst + $" ({compared} of {scene.Times.Length} times compared)");
    }

    /// <summary>The strips that act at <paramref name="time"/>, the time each is evaluated at and its layer's mask.</summary>
    static IEnumerable<(AnimationStrip Strip, double At, BoneMask? Mask)> Acting(AnimationStack stack, double time)
    {
        foreach (var layer in stack.Layers)
            if (layer is AnimationLayer track && track.StripAt(time) is var (strip, at) && strip.InfluenceAt(at) > 0)
                yield return (strip, at, layer.Mask);
            else if (layer is FadeLayer fades)
                for (var e = 0; e < fades.Entries.Count; e++)
                    if (fades.Entries[e].Strip is { } faded && fades.ShareAt(e, time) > 0)
                        yield return (faded, Math.Clamp(time, faded.Start, faded.End), layer.Mask);
    }

    /// <summary>The scene's layers as the engine's stack.</summary>
    internal static AnimationStack Stack(AnimationScene scene, AnimationClip[] clips, Skeleton skeleton)
    {
        var stack = new AnimationStack(skeleton);
        for (var l = 0; l < scene.Layers!.Length; l++)
        {
            var strips = scene.Layers[l].Select(s =>
            {
                var clip = clips.Single(c => c.Name == s.Clip);
                return new AnimationStrip(new ClipBinding(clip, skeleton, scene.ItemSize))
                {
                    Start = s.Start, ClipStart = s.ClipStart, ClipEnd = s.ClipEnd ?? clip.Duration, Scale = s.Scale, Repeat = s.Repeat,
                    BlendIn = s.BlendIn, BlendOut = s.BlendOut, Influence = s.Influence, Mode = s.Mode, Extrapolation = s.Extrapolation,
                    Reversed = s.Reversed,
                };
            }).ToList();
            if (scene.Transitions?.Contains(l) == true)
            {
                // Each strip fades in over the gap before it (Blender's transition strip there).
                var fades = new FadeLayer();
                for (var i = 0; i < strips.Count; i++)
                    fades.Entries.Add(i == 0 ? new FadeEntry(strips[i], double.NegativeInfinity, 0) : new FadeEntry(strips[i], strips[i - 1].End, strips[i].Start - strips[i - 1].End));
                stack.Layers.Add(fades);
            }
            else
            {
                var layer = new AnimationLayer();
                layer.Strips.AddRange(strips);
                stack.Layers.Add(layer);
            }
            if (scene.Masks?[l] is { } bones)
                stack.Layers[l].Mask = new BoneMask(skeleton, bones);
        }
        return stack;
    }

    static Matrix4x4 Inverse(Matrix4x4 m) => Matrix4x4.Invert(m, out var inverse) ? inverse : throw new InvalidOperationException("a singular transform");

    /// <summary>A golden deformation (3×4, rows, for column vectors) as System.Numerics' row-vector matrix.</summary>
    static Matrix4x4 Deformation(float[] d) => new(
        d[0], d[4], d[8], 0,
        d[1], d[5], d[9], 0,
        d[2], d[6], d[10], 0,
        d[3], d[7], d[11], 1);

    internal sealed record Reference(Dictionary<string, Vector3[]> Bones, double[] Times, List<Dictionary<string, float[]>> Poses, (string Name, double Frame)[]? Markers);

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void ClipEventsAreTheActionsMarkers(string name)
    {
        var scene = AnimationScenes.All.Single(s => s.Name == name);
        if (scene.Layers != null)
            return;
        var reference = Load(name);
        var source = ModelData.Load(AnimationScenes.ModelPath(scene.Model));
        var clip = AnimationClip.AllOf(AnimationScenes.ModelPath(scene.Model)).Single(c => c.Name == scene.Clip);
        Assert.NotNull(reference.Markers);
        Assert.Equal(reference.Markers!.Select(m => (m.Name, Math.Round(m.Frame / AnimationScenes.Fps, 9))), clip.Events.Select(e => (e.Name, Math.Round(e.Time, 9))));
    }

    internal static Reference Load(string scene)
    {
        var path = Path.Combine(GoldenDirectory, "anim-" + scene + ".json");
        Assert.True(File.Exists(path), $"no Blender reference for {scene}: run Tools/Scripts/make-blender-references.sh");
        using var document = JsonDocument.Parse(File.ReadAllBytes(path));
        var root = document.RootElement;
        var bones = new Dictionary<string, Vector3[]>();
        foreach (var bone in root.GetProperty("bones").EnumerateObject())
            bones[bone.Name] = [Point(bone.Value.GetProperty("head")), Point(bone.Value.GetProperty("tail"))];
        var times = root.GetProperty("times").EnumerateArray().Select(t => t.GetDouble()).ToArray();
        var poses = root.GetProperty("poses").EnumerateArray()
            .Select(p => p.EnumerateObject().ToDictionary(b => b.Name, b => b.Value.EnumerateArray().Select(v => v.GetSingle()).ToArray())).ToList();
        var markers = root.TryGetProperty("markers", out var list)
            ? list.EnumerateArray().Select(m => (m.GetProperty("name").GetString()!, m.GetProperty("frame").GetDouble())).ToArray()
            : null;
        return new Reference(bones, times, poses, markers);

        static Vector3 Point(JsonElement e) => new(e[0].GetSingle(), e[1].GetSingle(), e[2].GetSingle());
    }
}
