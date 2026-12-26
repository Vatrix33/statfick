using System.Numerics;
using Statventure.Render3D;
using Statventure.Tests.Humanoid;
using Statventure.Tests.Infrastructure;

namespace Statventure.Tests.Render3D;

/// <summary>
/// A vertex follows eight joints where its model has a second set (GM3 step 18; <see cref="ModelPrimitive.MoreJoints"/>,
/// glTF's JOINTS_1 and WEIGHTS_1): the clothing's long skirts follow more than four bones about the knees, and the four
/// largest of them moved the cloth by centimetres. The GPU skins it by all eight (skin.comp): two flat triangles whose
/// vertices each follow eight joints, every one moved its own way, are where the blend of all eight puts them, and not where
/// the first four would; the two vertices they share are copied, one for each triangle's fan (<see cref="CornerFans"/>),
/// with all eight joints too. A mesh is skinned as one, all its primitives together (GM5 step B2), and one of four joints a
/// vertex may stand beside one of eight: each is posed as it is alone.
/// </summary>
[Collection("GPU")]
public class EightJointsTests(GpuFixture gpu)
{
    /// <summary>Each vertex's joints (into the skin's eight) and their weights, the first four then the next four.</summary>
    static readonly (int[] Joints, float[] Weights)[] Influences =
    [
        ([0, 1, 2, 3, 4, 5, 6, 7], [0.05f, 0.10f, 0.15f, 0.20f, 0.20f, 0.15f, 0.10f, 0.05f]),
        ([7, 6, 5, 4, 3, 2, 1, 0], [0.30f, 0.05f, 0.05f, 0.05f, 0.10f, 0.15f, 0.20f, 0.10f]),
        ([3, 5, 1, 7, 0, 2, 4, 6], [0.125f, 0.125f, 0.125f, 0.125f, 0.125f, 0.125f, 0.125f, 0.125f]),
        ([6, 4, 2, 0, 7, 5, 3, 1], [0.10f, 0.10f, 0.05f, 0.05f, 0.30f, 0.20f, 0.15f, 0.05f]),
    ];

    static readonly Vector3[] Points = [new(0, 0, 0), new(1, 0, 0), new(0, 1, 0), new(1, 1, 0)];

    /// <summary>The two triangles, moved by <paramref name="offset"/>: a vertex by its eight joints, or by its first four, which share its whole weight.</summary>
    static ModelPrimitive Triangles(Vector3 offset, bool eight)
    {
        static JointIndices Four(int[] j, int at) => new((ushort)j[at], (ushort)j[at + 1], (ushort)j[at + 2], (ushort)j[at + 3]);
        static Vector4 Weights(float[] w, int at) => new(w[at], w[at + 1], w[at + 2], w[at + 3]);
        return new ModelPrimitive
        {
            Positions = [.. Points.Select(p => p + offset)],
            Normals = [Vector3.UnitZ, Vector3.UnitZ, Vector3.UnitZ, Vector3.UnitZ],
            Joints = [.. Influences.Select(i => Four(i.Joints, 0))],
            Weights = [.. Influences.Select(i => Weights(i.Weights, 0) / (eight ? 1 : i.Weights.Take(4).Sum()))],
            MoreJoints = eight ? [.. Influences.Select(i => Four(i.Joints, 4))] : null,
            MoreWeights = eight ? [.. Influences.Select(i => Weights(i.Weights, 4))] : null,
            Indices = [0, 1, 2, 1, 3, 2],
        };
    }

    /// <summary>A root, its eight joints (at rest where the root is) and a node showing a mesh of the primitives with the skin of the eight.</summary>
    static ModelData Model(params ModelPrimitive[] primitives)
    {
        static ModelNode Node(string name, int parent, IReadOnlyList<int> children, int mesh = -1, int skin = -1) =>
            new(name, parent, children, Matrix4x4.Identity, Vector3.Zero, Quaternion.Identity, Vector3.One, mesh, skin);
        return new ModelData
        {
            Nodes = [Node("Root", -1, [.. Enumerable.Range(1, 9)]), .. Enumerable.Range(0, 8).Select(k => Node($"Joint{k}", 0, [])), Node("Cloth", 0, [], 0, 0)],
            Meshes = [new ModelMesh("Cloth", primitives)],
            Materials = [],
            Skins = [new ModelSkin("Armature", [.. Enumerable.Range(1, 8)], [.. Enumerable.Repeat(Matrix4x4.Identity, 8)], 0)],
            Roots = [0],
        };
    }

    /// <summary>Each joint moved and turned its own way (joint k: across by k/10 m, up by k²/100, about its own axis by 9k°).</summary>
    static ModelPose Pose()
    {
        var pose = new ModelPose();
        for (var k = 0; k < 8; k++)
            pose.Set(1 + k, new Vector3(0.1f * k, 0.01f * k * k, -0.05f * k),
                Quaternion.CreateFromAxisAngle(Vector3.Normalize(new Vector3(1, k, 8 - k)), MathF.PI / 20 * k), Vector3.One);
        return pose;
    }

    /// <summary>Where linear blend skinning puts each vertex by its first <paramref name="count"/> joints (model space, double precision).</summary>
    static Vector3[] Blended(ModelData model, ModelPose pose, int count)
    {
        var world = model.WorldMatrices(pose);
        var skin = model.Skins[0];
        return
        [
            .. Points.Select((p, v) =>
            {
                double x = 0, y = 0, z = 0;
                for (var k = 0; k < count; k++)
                {
                    var (joint, weight) = (Influences[v].Joints[k], Influences[v].Weights[k]);
                    var q = Vector3.Transform(p, skin.InverseBindMatrices[joint] * world[skin.Joints[joint]]);
                    (x, y, z) = (x + weight * (double)q.X, y + weight * (double)q.Y, z + weight * (double)q.Z);
                }
                return new Vector3((float)x, (float)y, (float)z);
            }),
        ];
    }

    [Fact]
    public void TheGpuSkinsAVertexByAllEightOfItsJoints()
    {
        var data = Model(Triangles(default, eight: true));
        data.Validate();
        Assert.Equal(8, data.Meshes[0].Primitives[0].Influences);
        var pose = Pose();
        var (all, four) = (Blended(data, pose, 8), Blended(data, pose, 4));
        using var model = Statventure.Render3D.Model.Create(gpu.Device, data);
        var items = new List<DrawItem>();
        model.Draw(items, Matrix4x4.Identity, pose: pose);
        var item = Assert.Single(items);
        using var renderer = new Renderer3D(gpu.Device);
        var posed = renderer.Posed(item.Skin!);
        // (the shared vertices 1 and 2 copied: each flat triangle its own fan)
        Assert.Equal(Points.Length + 2, posed.Length);
        // (the fans may put the vertices in another order: each posed vertex is matched to the nearest blend)
        foreach (var vertex in posed)
        {
            var nearest = all.Min(p => Vector3.Distance(p, vertex.Position));
            Assert.True(nearest <= 1e-5f, $"a posed vertex at {vertex.Position} is {nearest * 1000:F4} mm from the blend of all eight joints");
            Assert.True(four.Min(p => Vector3.Distance(p, vertex.Position)) > 0.05f, $"a posed vertex at {vertex.Position} is where its first four joints put it");
        }
    }

    /// <summary>
    /// A mesh of a primitive of four joints a vertex, one of eight and another of four, each at a place of its own: the mesh's
    /// posed vertices are those of the three alone, one after the other, to the bit.
    /// </summary>
    [Fact]
    public void APrimitiveOfFourJointsBesideOneOfEightIsPosedAsAlone()
    {
        ModelPrimitive[] primitives = [Triangles(default, eight: false), Triangles(new Vector3(0, 0, 2), eight: true), Triangles(new Vector3(0, 3, 0), eight: false)];
        var pose = Pose();
        using var renderer = new Renderer3D(gpu.Device);
        Vertex3D[] Posed(params ModelPrimitive[] shown)
        {
            var data = Model(shown);
            data.Validate();
            using var model = Statventure.Render3D.Model.Create(gpu.Device, data);
            var items = new List<DrawItem>();
            model.Draw(items, Matrix4x4.Identity, pose: pose);
            Assert.Equal(shown.Length, items.Count);
            return renderer.Posed(Assert.Single(items.Select(item => item.Skin!).Distinct()));
        }
        var alone = primitives.Select(p => Posed(p)).ToArray();
        // (moved by other joints they'd be elsewhere: the one of eight isn't where its first four put it, as the test above has it)
        Assert.Equal([4, 8, 4], primitives.Select(p => p.Influences));
        Assert.Equal(alone.SelectMany(a => a).Select(v => (v.Position, v.Normal)), Posed(primitives).Select(v => (v.Position, v.Normal)));
    }
}

/// <summary>
/// What the engine measures of a model at rest takes every joint of a vertex too (<see cref="ModelData.RestPoints(Matrix4x4)"/>,
/// <see cref="ModelData.LowestAtRest()"/>): the man with each vertex's last two joints moved to a second set
/// (<see cref="Spread"/>) has his points and his ground where they were.
/// </summary>
public class EightJointsAtRestTests
{
    /// <summary>
    /// The model with each skinned vertex's third and fourth joints and weights moved into its next four (the first set keeps
    /// its first two, the next four the other two, the rest of each nothing): its vertices follow the same bones by the same
    /// shares, through both sets.
    /// </summary>
    internal static ModelData Spread(ModelData model) => new()
    {
        Nodes = model.Nodes, Materials = model.Materials, Skins = model.Skins, Roots = model.Roots, Animations = model.Animations,
        Meshes = [.. model.Meshes.Select(mesh => mesh with
        {
            Primitives = [.. mesh.Primitives.Select(p => p.Joints == null || p.Weights == null ? p : new ModelPrimitive
            {
                Positions = p.Positions, Normals = p.Normals, TexCoords = p.TexCoords, Indices = p.Indices, Material = p.Material,
                Joints = [.. p.Joints.Select(j => new JointIndices(j.J0, j.J1, 0, 0))],
                Weights = [.. p.Weights.Select(w => new Vector4(w.X, w.Y, 0, 0))],
                MoreJoints = [.. p.Joints.Select(j => new JointIndices(j.J2, j.J3, 0, 0))],
                MoreWeights = [.. p.Weights.Select(w => new Vector4(w.Z, w.W, 0, 0))],
            })],
        })],
    };

    [Fact]
    public void ARestPointAndTheGroundTakeEveryJointOfAVertex()
    {
        var man = HumanoidFiles.Load("bodies/human-male-average");
        var spread = Spread(man);
        spread.Validate();
        // (the man has vertices of three and four bones: without them the test would hold nothing)
        Assert.Contains(man.Meshes.SelectMany(m => m.Primitives), p => p.Weights?.Any(w => w.Z > 0.05f) == true);
        var (before, after) = (man.RestPoints(Matrix4x4.Identity), spread.RestPoints(Matrix4x4.Identity));
        Assert.Equal(before.Count, after.Count);
        var worst = before.Zip(after).Max(pair => Vector3.Distance(pair.First, pair.Second));
        Assert.True(worst <= 1e-6f, $"a rest point moved {worst * 1000:F4} mm with its last two joints in the next four");
        Assert.Equal(man.LowestAtRest()!.Value, spread.LowestAtRest()!.Value, 1e-6f);
    }
}
