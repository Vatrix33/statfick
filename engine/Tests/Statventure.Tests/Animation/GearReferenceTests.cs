using System.Numerics;
using System.Text.Json;
using Statventure.Animation;
using Statventure.Render3D;
using Statventure.Tests.Infrastructure;
using Statventure.Tests.Render3D;
using Xunit.Abstractions;

namespace Statventure.Tests.Animation;

/// <summary>
/// Gear follows its wearer as in Blender (Golden/anim-gear-*.json, from evaluate_animations.py): items
/// parented to socket bones (Blender places them by the bone, the exporter converts their axes but
/// not the bone's: <see cref="Socket"/>) and a garment skinned to the wearer by bone names (Blender's
/// Armature modifier on the wearer: <see cref="Garment"/>), on the figure it was made on and on the
/// stocky figure. Every item root's origin and axes and every garment vertex within the on-frame
/// tolerance. Composite items (GM3 step 11; <see cref="ItemAssembly"/>): every part's root and every followed bone
/// within it too, and each follow's weight Blender's NLA mixed from its keyed steps (to 10⁻⁶).
/// </summary>
public class GearReferenceTests(ITestOutputHelper output)
{
    static string Golden(string name) => Path.Combine(Path.GetDirectoryName(Infrastructure.Golden.GoldenPath("x"))!, "anim-" + name + ".json");
    static ModelData Model(string name) => ModelData.Load(Path.Combine(Render3DReferenceTests.ModelDirectory, name + ".glb"));

    public static TheoryData<string> GearScenes => new(AnimationScenes.All.Where(s => s.Items != null || s.Clothing != null || s.Composites != null).Select(s => s.Name));

    /// <summary>How far a follow's weight may be from Blender's: the float32 property Blender's NLA mixes.</summary>
    const double WeightTolerance = 1e-6;

    [Theory]
    [MemberData(nameof(GearScenes))]
    public void GearFollowsItsWearerAsInBlender(string name)
    {
        var scene = AnimationScenes.All.Single(s => s.Name == name);
        using var document = JsonDocument.Parse(File.ReadAllBytes(Golden(name)));
        var root = document.RootElement;
        var wearer = ModelData.Load(AnimationScenes.ModelPath(scene.Target ?? scene.Model));
        var skeleton = new Skeleton(wearer);
        // A clip's keyed body (its contacts', GM2-P37) found beside the library, as AnimationReferenceTests reads them.
        var clips = AnimationClip.AllOf(AnimationScenes.ModelPath(scene.Model));
        // The scene's stack: its layers, or its clip alone (held before and after, as an action plays); its clips bound at
        // the scene's size in the hand, which the second hand's grip takes (GM3 step 22, as AnimationReferenceTests binds).
        AnimationStack stack;
        if (scene.Layers != null)
            stack = AnimationReferenceTests.Stack(scene, clips, skeleton);
        else
        {
            stack = new AnimationStack(skeleton);
            stack.Add(new ClipBinding(clips.Single(c => c.Name == scene.Clip), skeleton, scene.ItemSize), 0, s => s.Extrapolation = Extrapolation.Hold);
        }
        var binding = scene.Layers == null ? new ClipBinding(clips.Single(c => c.Name == scene.Clip), skeleton, scene.ItemSize) : null;
        var rest = wearer.WorldMatrices();
        double worstItem = 0, worstCloth = 0, worstWeight = 0;
        var items = (scene.Items ?? []).Select(i => (Model: Model(i.Model), i.Model, Socket: new Socket(skeleton, i.Socket))).ToArray();
        var composites = (scene.Composites ?? []).Select(Assembled).ToArray();
        (ItemAssembly Assembly, Socket Socket, float Scale, ItemFollow[] Follows) Assembled(CompositeScene composite)
        {
            var models = composite.Parts.Select(p => Model(p.Model)).ToArray();
            var follows = composite.Follows.Select(f => new ItemFollow(f.Part, f.Node, new Socket(skeleton, f.Target), f.Clips)).ToArray();
            var joins = composite.Parts.Skip(1).Select((p, i) => new ItemJoin(models[i + 1], p.Join!, p.On)
            {
                Aim = p.Aim is { } aim ? new ItemAim(aim.Part, aim.Node, ItemAim.Along) : null, WhileFollowed = p.WhileFollowed,
            }).ToArray();
            return (new ItemAssembly(models[0], joins, follows), new Socket(skeleton, composite.Socket), composite.Scale, follows);
        }
        var garments = (scene.Clothing ?? []).Select(c => (Name: c, Garment: new Garment(Model(c), skeleton))).ToArray();
        // Each engine vertex of a garment matched to Blender's vertex at its rest position.
        var matches = garments.ToDictionary(g => g.Name, g => Match(g.Garment, root.GetProperty("clothing").GetProperty(g.Name).GetProperty("rest")));
        for (var t = 0; t < scene.Times.Length; t++)
        {
            var posed = wearer.WorldMatrices(binding?.Pose(scene.Times[t]) ?? stack.Pose(scene.Times[t]));
            foreach (var (model, itemName, socket) in items)
            {
                var transform = socket.ItemTransform(posed, Matrix4x4.Identity);
                var itemRest = model.WorldMatrices();
                foreach (var entry in root.GetProperty("items").EnumerateObject().Where(e => e.Name.StartsWith(itemName + "/")))
                {
                    var node = model.Nodes.Select((n, i) => (n, i)).Single(x => x.n.Name == entry.Name[(itemName.Length + 1)..] && x.n.Parent < 0).i;
                    worstItem = Math.Max(worstItem, Off(itemRest[node] * transform, entry.Value[t]));
                }
            }
            var follow = 0;
            for (var c = 0; c < composites.Length; c++)
            {
                var (assembly, socket, scale, follows) = composites[c];
                var weights = follows.Select(f => f.WeightAt(stack, scene.Times[t])).ToArray();
                var placed = assembly.Place(socket.ItemTransform(posed, Matrix4x4.Identity, scale), null, posed, Matrix4x4.Identity, weights);
                for (var k = 0; k < assembly.Count; k++)
                {
                    var model = assembly.ModelOf(k);
                    var node = Assert.Single(model.Roots);
                    worstItem = Math.Max(worstItem, Off(placed.Worlds[k][node] * placed.Transforms[k], root.GetProperty("composites")[c][k][t]));
                }
                foreach (var (f, item) in follows.Select((f, i) => (f, i)))
                {
                    var node = assembly.ModelOf(f.Part).Nodes.Select((n, i) => (n, i)).Single(x => x.n.Name == f.Node).i;
                    worstItem = Math.Max(worstItem, Off(placed.Worlds[f.Part][node] * placed.Transforms[f.Part], root.GetProperty("followed")[follow + item][t]));
                    worstWeight = Math.Max(worstWeight, Math.Abs(weights[item] - root.GetProperty("weights")[follow + item][t].GetDouble()));
                }
                // A part drawn while its join is followed (the arrow) is drawn exactly while the weight is above 0.
                for (var k = 1; k < assembly.Count; k++)
                    if (scene.Composites![c].Parts[k].WhileFollowed)
                        Assert.Equal(weights.Any(w => w > 0), placed.Shown[k]);
                follow += follows.Length;
            }
            foreach (var (garmentName, garment) in garments)
            {
                var world = garment.WorldMatrices(rest, posed);
                var blender = root.GetProperty("clothing").GetProperty(garmentName).GetProperty("posed")[t];
                foreach (var (position, index) in Skinned(garment.Clothing, world).Zip(matches[garmentName]))
                {
                    var b = blender[index];
                    worstCloth = Math.Max(worstCloth, Vector3.Distance(position, new Vector3(b[0].GetSingle(), b[1].GetSingle(), b[2].GetSingle())));
                }
            }
        }
        output.WriteLine($"{name}: items within {worstItem * 1000:F5} mm, garment vertices within {worstCloth * 1000:F5} mm, weights within {worstWeight:G3}");
        Assert.True(worstItem <= AnimationReferenceTests.OnFrameTolerance, $"{name}: an item is {worstItem * 1000:F4} mm off");
        Assert.True(worstWeight <= WeightTolerance, $"{name}: a follow's weight is {worstWeight:G3} off");
        Assert.True(worstCloth <= AnimationReferenceTests.OnFrameTolerance, $"{name}: a garment vertex is {worstCloth * 1000:F4} mm off");
    }

    /// <summary>
    /// How far a transform puts its origin and its axes' unit points from where Blender's matrix (3×4, rows, for column
    /// vectors) puts them: the largest distance.
    /// </summary>
    static double Off(Matrix4x4 engine, JsonElement matrix)
    {
        var blender = matrix.EnumerateArray().Select(v => v.GetSingle()).ToArray();
        double worst = 0;
        foreach (var point in new[] { Vector3.Zero, Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ })
        {
            var expected = new Vector3(
                blender[0] * point.X + blender[1] * point.Y + blender[2] * point.Z + blender[3],
                blender[4] * point.X + blender[5] * point.Y + blender[6] * point.Z + blender[7],
                blender[8] * point.X + blender[9] * point.Y + blender[10] * point.Z + blender[11]);
            worst = Math.Max(worst, Vector3.Distance(Vector3.Transform(point, engine), expected));
        }
        return worst;
    }

    /// <summary>A garment's skinned vertices (CPU, as skin.comp blends: weights times inverse bind, then joint world), every primitive in order.</summary>
    static IEnumerable<Vector3> Skinned(ModelData model, Matrix4x4[] world)
    {
        foreach (var node in model.Nodes.Where(n => n.Mesh >= 0 && n.Skin >= 0))
        {
            var skin = model.Skins[node.Skin];
            foreach (var primitive in model.Meshes[node.Mesh].Primitives)
                for (var v = 0; v < primitive.Positions.Length; v++)
                {
                    var (j, w) = (primitive.Joints![v], primitive.Weights![v]);
                    var sum = Vector3.Zero;
                    foreach (var (joint, weight) in new[] { (j.J0, w.X), (j.J1, w.Y), (j.J2, w.Z), (j.J3, w.W) })
                        if (weight != 0)
                            sum += weight * Vector3.Transform(primitive.Positions[v], skin.InverseBindMatrices[joint] * world[skin.Joints[joint]]);
                    yield return sum;
                }
        }
    }

    /// <summary>For each engine vertex (at the garment's rest) the index of Blender's vertex at the same place.</summary>
    static int[] Match(Garment garment, JsonElement blenderRest)
    {
        var points = blenderRest.EnumerateArray().Select(p => new Vector3(p[0].GetSingle(), p[1].GetSingle(), p[2].GetSingle())).ToArray();
        return Skinned(garment.Clothing, garment.Clothing.WorldMatrices()).Select(p =>
        {
            var best = Enumerable.Range(0, points.Length).MinBy(i => Vector3.DistanceSquared(points[i], p));
            Assert.True(Vector3.Distance(points[best], p) < 1e-5f, $"a garment vertex at {p} has no Blender vertex at its rest place");
            return best;
        }).ToArray();
    }
}
