using System.Numerics;
using System.Text;
using System.Text.Json.Nodes;
using Statventure.Animation;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Render3D;
using Statventure.Scene;
using Statventure.Tests.Packs;
using Statventure.Tests.Records;
using Statventure.Tests.Render3D;

namespace Statventure.Tests.Animation;

/// <summary>
/// Model records with spring chains, colliders and limits (GM3-P4, GM3-P47; <c>model.node</c> version 3's fixture, a collider
/// at most on a node, and version 4's, several on one: GM3-P62): the small model with a tassel.
/// </summary>
public static class SpringRecordSamples
{
    /// <summary>
    /// The small model (<see cref="ModelRecordSamples.Small"/>) with a capsule on its rig, a sphere on its bone and a tassel
    /// of two bones hung from the bone (Tassel, Tassel.1, its tail Tassel.end), a spring chain meeting the body's group and
    /// the ground, its first bone on a cone, its second on a hinge turned about its axis.
    /// </summary>
    public static ModelData Sprung()
    {
        var small = ModelRecordSamples.Small();
        return new ModelData
        {
            Nodes =
            [
                small.Nodes[0] with { Colliders = [new ModelCollider { Shape = ColliderShape.Capsule, Radius = 0.125f, Offset = new(0, 0.25f, 0), Tail = new(0, 1, 0), Group = "body" }] },
                small.Nodes[1] with { Children = [3], Colliders = [new ModelCollider { Shape = ColliderShape.Sphere, Radius = 0.5f, Offset = new(0.25f, 0, 0), Group = "head" }] },
                small.Nodes[2],
                new ModelNode("Tassel", 1, [4], Matrix4x4.CreateTranslation(0, 0.25f, 0), new(0, 0.25f, 0), Quaternion.Identity, Vector3.One, -1, -1)
                {
                    Spring = new ModelSpring { Preset = "tassel", Colliders = ["body", ModelSpring.Ground] },
                    Limit = new ModelLimit { Shape = LimitShape.Cone },
                },
                new ModelNode("Tassel.1", 3, [5], Matrix4x4.CreateTranslation(0, -0.5f, 0), new(0, -0.5f, 0), Quaternion.Identity, Vector3.One, -1, -1)
                {
                    Limit = new ModelLimit { Shape = LimitShape.Hinge, Rotation = new(0, 0.6f, 0, 0.8f) },
                },
                new ModelNode("Tassel.end", 4, [], Matrix4x4.CreateTranslation(0, -0.25f, 0), new(0, -0.25f, 0), Quaternion.Identity, Vector3.One, -1, -1),
            ],
            Meshes = small.Meshes,
            Materials = small.Materials,
            Skins = small.Skins,
            Animations = small.Animations,
            Roots = small.Roots,
        };
    }

    /// <summary>
    /// <see cref="Sprung"/> with three colliders on its bone (GM3-P62): the sphere, a capsule across it and a small sphere
    /// below, in two groups.
    /// </summary>
    public static ModelData Colliders()
    {
        var sprung = Sprung();
        var bone = sprung.Nodes[1];
        return new ModelData
        {
            Nodes =
            [
                sprung.Nodes[0],
                bone with
                {
                    Colliders =
                    [
                        bone.Colliders[0],
                        new ModelCollider { Shape = ColliderShape.Capsule, Radius = 0.25f, Offset = new(-0.5f, 0.125f, 0), Tail = new(0.5f, 0.125f, 0), Group = "body" },
                        new ModelCollider { Shape = ColliderShape.Sphere, Radius = 0.0625f, Offset = new(0, -0.375f, 0.125f), Group = "head" },
                    ],
                },
                .. sprung.Nodes.Skip(2),
            ],
            Meshes = sprung.Meshes,
            Materials = sprung.Materials,
            Skins = sprung.Skins,
            Animations = sprung.Animations,
            Roots = sprung.Roots,
        };
    }

    /// <summary>
    /// <see cref="Sprung"/> with a second tassel beside the first (Tassel2, Tassel2.1, its tail Tassel2.end, hung from the
    /// bone), the first tied to it (GM3-P66, <c>model.spring</c> 2).
    /// </summary>
    public static ModelData Tied()
    {
        var sprung = Sprung();
        return new ModelData
        {
            Nodes =
            [
                sprung.Nodes[0],
                sprung.Nodes[1] with { Children = [3, 6] },
                sprung.Nodes[2],
                sprung.Nodes[3] with { Spring = sprung.Nodes[3].Spring! with { Ties = ["Tassel2"] } },
                sprung.Nodes[4],
                sprung.Nodes[5],
                new ModelNode("Tassel2", 1, [7], Matrix4x4.CreateTranslation(0.125f, 0.25f, 0), new(0.125f, 0.25f, 0), Quaternion.Identity, Vector3.One, -1, -1)
                {
                    Spring = new ModelSpring { Preset = "tassel", Colliders = ["body"] },
                },
                new ModelNode("Tassel2.1", 6, [8], Matrix4x4.CreateTranslation(0, -0.5f, 0), new(0, -0.5f, 0), Quaternion.Identity, Vector3.One, -1, -1),
                new ModelNode("Tassel2.end", 7, [], Matrix4x4.CreateTranslation(0, -0.25f, 0), new(0, -0.25f, 0), Quaternion.Identity, Vector3.One, -1, -1),
            ],
            Meshes = sprung.Meshes,
            Materials = sprung.Materials,
            Skins = sprung.Skins,
            Animations = sprung.Animations,
            Roots = sprung.Roots,
        };
    }

    /// <summary>A preset with a value in every field.</summary>
    public static SpringPreset Hair() => new() { Stiffness = 0.75, GravityPower = 0.5, GravityDirection = new(0, -1, 0.25f), Drag = 0.375, HitRadius = 0.0125, LimitAngle = 30 };
}

/// <summary>
/// The springs in the models and the data (GM3-P4–GM3-P8; Docs/Animation.md, "Spring bones"): the chains and colliders a
/// model brings from its bones' custom properties, what the importer refuses there, the model's rules for them, the
/// records (<c>model.node</c> 3 and 4, <c>model.spring</c>, <c>model.collider</c>, <c>spring.preset</c>) and the presets' rules;
/// what a chain moves is the springs' alone (clips leave it, the figure's ground and the contacts leave it out); a worn
/// model's chains join the body's by bone names.
/// </summary>
public class SpringModelTests
{
    static string Glb(string name) => Path.Combine(Render3DReferenceTests.ModelDirectory, name + ".glb");

    static ModelData WithNodes(ModelData model, IReadOnlyList<ModelNode> nodes) => new()
    {
        Nodes = nodes, Meshes = model.Meshes, Materials = model.Materials, Skins = model.Skins, Animations = model.Animations,
        Roots = model.Roots, Cameras = model.Cameras, Lights = model.Lights,
    };

    static ModelData Node(ModelData model, string name, Func<ModelNode, ModelNode> change) =>
        WithNodes(model, [.. model.Nodes.Select(n => n.Name == name ? change(n) : n)]);

    /// <summary>
    /// The springs' test figure brings its chains (each root's preset and collider groups, the line of bones below it, the
    /// end bone its tail) and its body's colliders from its bones' custom properties; the springs move the chains' bones
    /// and nothing else.
    /// </summary>
    [Fact]
    public void TheTestFigureBringsItsChainsAndColliders()
    {
        var body = SpringTesting.Body;
        var chains = body.SpringChains().Select(c => (
            Root: body.Nodes[c.Root].Name,
            Joints: string.Join(" ", c.Joints.Select(j => body.Nodes[j].Name)),
            Tail: body.Nodes[c.Tail].Name,
            body.Nodes[c.Root].Spring!.Preset,
            Colliders: string.Join(" ", body.Nodes[c.Root].Spring!.Colliders))).ToList();
        Assert.Equal(13, chains.Count);
        Assert.Contains(("rope.0", "rope.0 rope.1 rope.2 rope.3 rope.4", "rope.end", "test-rope", "legs ground"), chains);
        Assert.Contains(("tail.0", "tail.0 tail.1 tail.2 tail.3", "tail.end", "test-tail", "legs ground"), chains);
        for (var k = 0; k < 8; k++)
            Assert.Contains(($"skirt.{k}.0", $"skirt.{k}.0 skirt.{k}.1", $"skirt.{k}.end", "test-skirt", "hips legs"), chains);
        for (var k = 0; k < 3; k++)
            Assert.Contains(($"hair.{k}.0", $"hair.{k}.0 hair.{k}.1 hair.{k}.2", $"hair.{k}.end", "test-hair", "head body"), chains);
        // Its bones' colliders in step 1's form (GM3-P4: "collider", one a bone) still read (GM3-P62), each a list of one.
        var colliders = body.Nodes.SelectMany(n => n.Colliders.Select(c => (n.Name, c.Shape, c.Group, MathF.Round(c.Radius, 3)))).ToList();
        Assert.Equal(
            [("chest", ColliderShape.Capsule, "body", 0.13f), ("head", ColliderShape.Sphere, "head", 0.13f), ("hips", ColliderShape.Capsule, "hips", 0.15f),
             ("shin.L", ColliderShape.Capsule, "legs", 0.06f), ("shin.R", ColliderShape.Capsule, "legs", 0.06f),
             ("thigh.L", ColliderShape.Capsule, "legs", 0.075f), ("thigh.R", ColliderShape.Capsule, "legs", 0.075f)],
            colliders.OrderBy(c => c.Name, StringComparer.Ordinal).ToList());
        var head = Assert.Single(body.Nodes.Single(n => n.Name == "head").Colliders);
        Assert.True(Vector3.Distance(head.Offset, new(0, 0.12f, 0)) < 1e-6f && head.Tail == Vector3.Zero);
        var chest = Assert.Single(body.Nodes.Single(n => n.Name == "chest").Colliders);
        Assert.True(chest.Offset == Vector3.Zero && MathF.Abs(chest.Tail.Y - 0.2f) < 1e-5f, $"{chest}");
        var moved = body.SpringMoved();
        for (var n = 0; n < body.Nodes.Count; n++)
        {
            var name = body.Nodes[n].Name;
            Assert.True(moved[n] == (name.StartsWith("rope.") || name.StartsWith("tail.") || name.StartsWith("skirt.") || name.StartsWith("hair.")), name);
        }
        // The cape brings three chains of four bones under the chest, the pendulum one of three.
        Assert.Equal(["cape.L.0", "cape.M.0", "cape.R.0"], SpringTesting.Cape.SpringChains().Select(c => SpringTesting.Cape.Nodes[c.Root].Name));
        Assert.All(SpringTesting.Cape.SpringChains(), c => Assert.Equal(4, c.Joints.Length));
        Assert.Equal(3, Assert.Single(SpringTesting.Pendulum.SpringChains()).Joints.Length);
        // A model without springs has none, and nothing moved.
        var figure = GltfImport.Load(Glb("figure"));
        Assert.Empty(figure.SpringChains());
        Assert.DoesNotContain(true, figure.SpringMoved());
    }

    /// <summary>
    /// GM3-P47: the limits' test model brings each chain bone's limit from its custom property (the kind and the turn,
    /// the exporter's numbers), and the figure's springs give each joint its limit with the preset's angle: 20° for the
    /// cones, 45° for the hinges, in radians, the turn made unit in double precision.
    /// </summary>
    [Fact]
    public void TheLimitsComeFromTheBonesAndTheirAngleFromThePreset()
    {
        var model = SpringTesting.Limits;
        var limits = model.Nodes.Where(n => n.Limit != null).ToDictionary(n => n.Name, n => n.Limit!);
        Assert.Equal(["cone.0", "cone.1", "hinge.0", "hinge.1"], limits.Keys.Order(StringComparer.Ordinal));
        var half = MathF.PI / 18;
        foreach (var (name, shape, turn) in new[]
        {
            ("cone.0", LimitShape.Cone, Quaternion.Identity), ("cone.1", LimitShape.Cone, new Quaternion(MathF.Sin(half), 0, 0, MathF.Cos(half))),
            ("hinge.0", LimitShape.Hinge, Quaternion.Identity), ("hinge.1", LimitShape.Hinge, new Quaternion(0, MathF.Sqrt(0.5f), 0, MathF.Sqrt(0.5f))),
        })
        {
            Assert.Equal(shape, limits[name].Shape);
            Assert.True(Quaternion.Dot(turn, limits[name].Rotation) > 1 - 1e-6f, $"{name}: {limits[name].Rotation}");
        }
        var springs = new FigureSprings(model, [], SpringTesting.Presets);
        var joints = springs.Chains.SelectMany(c => c.Joints.Select((n, j) => (Name: model.Nodes[n].Name, Setup: c.Solver.Joints[j]))).ToDictionary(p => p.Name, p => p.Setup);
        foreach (var (name, degrees) in new[] { ("cone.0", 20.0), ("cone.1", 20.0), ("hinge.0", 15.0), ("hinge.1", 15.0) })
        {
            var limit = joints[name].Limit!;
            Assert.Equal(limits[name].Shape == LimitShape.Cone ? SpringLimitShape.Cone : SpringLimitShape.Hinge, limit.Shape);
            Assert.Equal(degrees * (Math.PI / 180), limit.Angle);
            Assert.Equal(SpringMath.Cos(limit.Angle), limit.Cos);
            Assert.Equal(1, limit.Rotation.Length, 15);
            Assert.True(limit.Rotation.Dot(DQuaternion.From(limits[name].Rotation)) > 1 - 1e-7);
        }
        // A chain without limits has none; the springs' test figure has none.
        Assert.All(new FigureSprings(SpringTesting.Body, [], SpringTesting.Presets).Chains, c => Assert.All(c.Solver.Joints, j => Assert.Null(j.Limit)));
    }

    static JsonNode GltfNode(JsonNode gltf, string name) => gltf["nodes"]!.AsArray().Single(n => (string?)n!["name"] == name)!;

    static int GltfIndex(JsonNode gltf, string name) => gltf["nodes"]!.AsArray().Select((n, i) => ((string?)n!["name"], i)).Single(p => p.Item1 == name).i;

    static readonly Dictionary<string, (string Node, string Key, JsonNode? Value)> RefusedExtras = new()
    {
        ["a spring that is a name"] = ("rope.0", "spring", JsonValue.Create("test-rope")),
        ["a spring without its colliders"] = ("rope.0", "spring", new JsonObject { ["preset"] = "test-rope" }),
        ["a spring with a key too many"] = ("rope.0", "spring", new JsonObject { ["preset"] = "test-rope", ["colliders"] = new JsonArray(), ["stiffness"] = 1 }),
        ["a preset that is a number"] = ("rope.0", "spring", new JsonObject { ["preset"] = 3, ["colliders"] = new JsonArray() }),
        ["collider groups that are a name"] = ("rope.0", "spring", new JsonObject { ["preset"] = "test-rope", ["colliders"] = "legs" }),
        ["a collider group that is a number"] = ("rope.0", "spring", new JsonObject { ["preset"] = "test-rope", ["colliders"] = new JsonArray("legs", 2) }),
        ["a collider that is a list"] = ("head", "collider", new JsonArray(0.13)),
        ["a box"] = ("head", "collider", new JsonObject { ["shape"] = "box", ["radius"] = 0.13, ["offset"] = new JsonArray(0, 0, 0), ["group"] = "head" }),
        ["a sphere with a tail"] = ("head", "collider", new JsonObject { ["shape"] = "sphere", ["radius"] = 0.13, ["offset"] = new JsonArray(0, 0, 0), ["tail"] = new JsonArray(0, 1, 0), ["group"] = "head" }),
        ["a capsule without a tail"] = ("head", "collider", new JsonObject { ["shape"] = "capsule", ["radius"] = 0.13, ["offset"] = new JsonArray(0, 0, 0), ["group"] = "head" }),
        ["a radius that is a name"] = ("head", "collider", new JsonObject { ["shape"] = "sphere", ["radius"] = "0.13", ["offset"] = new JsonArray(0, 0, 0), ["group"] = "head" }),
        ["an offset of two numbers"] = ("head", "collider", new JsonObject { ["shape"] = "sphere", ["radius"] = 0.13, ["offset"] = new JsonArray(0, 0), ["group"] = "head" }),
        ["a capsule's tail of names"] = ("chest", "collider", new JsonObject { ["shape"] = "capsule", ["radius"] = 0.13, ["offset"] = new JsonArray(0, 0, 0), ["tail"] = new JsonArray("0", "1", "0"), ["group"] = "body" }),
        ["a collider without a group"] = ("head", "collider", new JsonObject { ["shape"] = "sphere", ["radius"] = 0.13, ["offset"] = new JsonArray(0, 0, 0) }),
        ["colliders that are one collider"] = ("chest", "colliders", new JsonObject { ["shape"] = "sphere", ["radius"] = 0.13, ["offset"] = new JsonArray(0, 0, 0), ["group"] = "body" }),
        ["colliders with a box among them"] = ("chest", "colliders", new JsonArray(
            new JsonObject { ["shape"] = "sphere", ["radius"] = 0.13, ["offset"] = new JsonArray(0, 0, 0), ["group"] = "body" },
            new JsonObject { ["shape"] = "box", ["radius"] = 0.13, ["offset"] = new JsonArray(0, 0, 0), ["group"] = "body" })),
        ["colliders with a name among them"] = ("chest", "colliders", new JsonArray(
            new JsonObject { ["shape"] = "sphere", ["radius"] = 0.13, ["offset"] = new JsonArray(0, 0, 0), ["group"] = "body" }, "body")),
        ["a collider and colliders"] = ("head", "colliders", new JsonArray(
            new JsonObject { ["shape"] = "sphere", ["radius"] = 0.13, ["offset"] = new JsonArray(0, 0, 0), ["group"] = "head" })),
        ["ties that are a name"] = ("skirt.0.0", "spring", new JsonObject { ["preset"] = "test-skirt", ["colliders"] = new JsonArray("hips"), ["ties"] = "skirt.1.0" }),
        ["a tie that is a number"] = ("skirt.0.0", "spring", new JsonObject { ["preset"] = "test-skirt", ["colliders"] = new JsonArray("hips"), ["ties"] = new JsonArray("skirt.1.0", 2) }),
        ["a limit that is a name"] = ("rope.0", "limit", JsonValue.Create("cone")),
        ["a limit without its rotation"] = ("rope.0", "limit", new JsonObject { ["shape"] = "cone" }),
        ["a limit with a key too many"] = ("rope.0", "limit", new JsonObject { ["shape"] = "cone", ["rotation"] = new JsonArray(0, 0, 0, 1), ["angle"] = 20 }),
        ["a spherical limit"] = ("rope.0", "limit", new JsonObject { ["shape"] = "spherical", ["rotation"] = new JsonArray(0, 0, 0, 1) }),
        ["a limit's rotation of three numbers"] = ("rope.0", "limit", new JsonObject { ["shape"] = "hinge", ["rotation"] = new JsonArray(0, 0, 1) }),
        ["a limit's rotation of names"] = ("rope.0", "limit", new JsonObject { ["shape"] = "hinge", ["rotation"] = new JsonArray("0", "0", "0", "1") }),
    };

    public static TheoryData<string> RefusedExtrasNames => [.. RefusedExtras.Keys];

    /// <summary>
    /// A node's <c>spring</c>, <c>collider</c>, <c>colliders</c> or <c>limit</c> extras that aren't their form are refused,
    /// naming the file and the node, and so is a node with both forms of its colliders (GM3-P62).
    /// </summary>
    [Theory]
    [MemberData(nameof(RefusedExtrasNames))]
    public void TheImportRefusesSpringExtrasNotInTheirForm(string name)
    {
        var (node, key, value) = RefusedExtras[name];
        var both = name == "a collider and colliders";
        using var folder = new TempFolder();
        var index = -1;
        var path = ModelCameraLightTests.Patched(folder, "springs.glb", g =>
        {
            index = GltfIndex(g, node);
            var extras = GltfNode(g, node)["extras"]!.AsObject();
            // The test figure's colliders are in step 1's form: a list in their place is the new form.
            if (key == "colliders" && !both)
                Assert.True(extras.Remove("collider"));
            extras[key] = value;
        }, Glb("springs"));
        var problem = Assert.Throws<InvalidDataException>(() => GltfImport.Load(path)).Message;
        Assert.StartsWith(both ? $"{path}: node {index} has a collider and colliders: one or the other"
            : key == "colliders" ? $"{path}: node {index}'s colliders aren't a list of colliders, each {{" : $"{path}: node {index}'s {key} isn't {{", problem);
    }

    /// <summary>
    /// GM3-P62: a bone's <c>colliders</c>, a list, bring each of its colliders, of their own shapes and places, in order (the
    /// test figure's chest given its capsule and two spheres), and the figure's springs meet each of them.
    /// </summary>
    [Fact]
    public void ABoneBringsAListOfColliders()
    {
        using var folder = new TempFolder();
        var path = ModelCameraLightTests.Patched(folder, "springs.glb", g =>
        {
            var extras = GltfNode(g, "chest")["extras"]!.AsObject();
            var capsule = extras["collider"]!.DeepClone();
            Assert.True(extras.Remove("collider"));
            extras["colliders"] = new JsonArray(
                new JsonObject { ["shape"] = "sphere", ["radius"] = 0.0625, ["offset"] = new JsonArray(0.125, 0.0625, -0.125), ["group"] = "body" },
                capsule,
                new JsonObject { ["shape"] = "sphere", ["radius"] = 0.25, ["offset"] = new JsonArray(0, 0.375, 0), ["group"] = "hips" });
        }, Glb("springs"));
        var model = GltfImport.Load(path);
        var chest = model.Nodes.Single(n => n.Name == "chest");
        var before = Assert.Single(SpringTesting.Body.Nodes.Single(n => n.Name == "chest").Colliders);
        RecordAssert.Equal(new[]
        {
            new ModelCollider { Shape = ColliderShape.Sphere, Radius = 0.0625f, Offset = new(0.125f, 0.0625f, -0.125f), Group = "body" },
            before,
            new ModelCollider { Shape = ColliderShape.Sphere, Radius = 0.25f, Offset = new(0, 0.375f, 0), Group = "hips" },
        }, chest.Colliders.ToArray());
        model.Validate();
        // The springs make a collider of each: two more than the figure's, the ground's plane apart.
        Assert.Equal(new FigureSprings(SpringTesting.Body, [], SpringTesting.Presets).Colliders.Count + 2, new FigureSprings(model, [], SpringTesting.Presets).Colliders.Count);
    }

    /// <summary>The springs' test figure written back as it is imports as it was (the patching itself changes nothing).</summary>
    [Fact]
    public void TheTestFigurePatchedWithNothingImportsTheSame()
    {
        using var folder = new TempFolder();
        RecordAssert.Equal(SpringTesting.Body, GltfImport.Load(ModelCameraLightTests.Patched(folder, "springs.glb", _ => { }, Glb("springs"))));
    }

    static readonly ModelData Sprung = SpringRecordSamples.Sprung();

    static ModelData At(int index, Func<ModelNode, ModelNode> change) => WithNodes(Sprung, [.. Sprung.Nodes.Select((n, i) => i == index ? change(n) : n)]);

    static ModelData Spring(Func<ModelSpring, ModelSpring> change) => At(3, n => n with { Spring = change(n.Spring!) });

    static ModelData Collider(int index, Func<ModelCollider, ModelCollider> change) => At(index, n => n with { Colliders = [change(n.Colliders[0])] });

    static readonly ModelData Several = SpringRecordSamples.Colliders();

    // The bone's colliders in the sample with three, the one at which changed.
    static ModelData OnBone(int which, Func<ModelCollider, ModelCollider> change) =>
        WithNodes(Several, [.. Several.Nodes.Select((n, i) => i == 1 ? n with { Colliders = [.. n.Colliders.Select((c, k) => k == which ? change(c) : c)] } : n)]);

    static readonly Dictionary<string, (Func<ModelData> Model, string Problem, string Path)> Broken = new()
    {
        ["a chain naming no preset"] = (() => Spring(s => s with { Preset = " " }), "node 3 (Tassel) starts a spring chain that names no preset", "$.nodes[3].spring.preset"),
        ["a collider group without a name"] = (() => Spring(s => s with { Colliders = ["body", ""] }),
            "node 3 (Tassel)'s spring chain names a collider group without a name", "$.nodes[3].spring.colliders[1]"),
        ["a collider group named twice"] = (() => Spring(s => s with { Colliders = ["body", "ground", "body"] }),
            "node 3 (Tassel)'s spring chain names the collider group body twice", "$.nodes[3].spring.colliders[2]"),
        ["a chain starting in a chain"] = (() => At(4, n => n with { Spring = new ModelSpring { Preset = "tassel" } }),
            "node 4 (Tassel.1) is in node 3 (Tassel)'s spring chain and starts another", "$.nodes[4].spring"),
        ["a collider on a chain"] = (() => At(4, n => n with { Colliders = Sprung.Nodes[1].Colliders }),
            "node 4 (Tassel.1) is moved by node 3 (Tassel)'s spring chain and carries a collider", "$.nodes[4].colliders"),
        ["a collider on a chain's tail"] = (() => At(5, n => n with { Colliders = Sprung.Nodes[1].Colliders }),
            "node 5 (Tassel.end) is moved by node 3 (Tassel)'s spring chain and carries a collider", "$.nodes[5].colliders"),
        ["a chain without a tail"] = (() => At(2, n => n with { Spring = new ModelSpring { Preset = "tassel" } }),
            "node 2 (Body) starts a spring chain with no tail (a chain needs a bone below its root)", "$.nodes[2].children"),
        ["a chain that branches"] = (() => WithNodes(Sprung, [.. Sprung.Nodes.Select((n, i) => i switch
            {
                3 => n with { Children = [4, 5] },
                4 => n with { Children = [] },
                5 => n with { Parent = 3 },
                _ => n,
            })]), "node 3 (Tassel)'s spring chain branches at node 3 (Tassel): a chain is a line of bones", "$.nodes[3].children"),
        ["a bone of no length"] = (() => At(5, n => n with { Translation = Vector3.Zero, Local = Matrix4x4.Identity }),
            "node 3 (Tassel)'s spring chain has a bone of no length (node 5 (Tassel.end) where its parent is)", "$.nodes[5].translation"),
        ["a collider's radius below 0"] = (() => Collider(0, c => c with { Radius = -0.125f }),
            "node 0 (Rig)'s collider 0 has the radius -0.125: a finite number, 0 or more", "$.nodes[0].colliders[0].radius"),
        ["a collider's radius not a number"] = (() => Collider(0, c => c with { Radius = float.NaN }),
            "node 0 (Rig)'s collider 0 has the radius NaN: a finite number, 0 or more", "$.nodes[0].colliders[0].radius"),
        ["a collider's offset not a number"] = (() => Collider(1, c => c with { Offset = new(0, float.NaN, 0) }),
            "node 1 (Bone)'s collider 0 has an offset that isn't three finite numbers", "$.nodes[1].colliders[0].offset"),
        ["a capsule's tail at infinity"] = (() => Collider(0, c => c with { Tail = new(0, float.PositiveInfinity, 0) }),
            "node 0 (Rig)'s collider 0 has a tail that isn't three finite numbers", "$.nodes[0].colliders[0].tail"),
        ["a sphere with a tail"] = (() => Collider(1, c => c with { Tail = new(0, 1, 0) }),
            "node 1 (Bone)'s collider 0 is a sphere with a tail (only a capsule has one)", "$.nodes[1].colliders[0].tail"),
        ["a collider in no group"] = (() => Collider(1, c => c with { Group = "" }), "node 1 (Bone)'s collider 0 is in no group", "$.nodes[1].colliders[0].group"),
        ["a collider in the ground's group"] = (() => Collider(0, c => c with { Group = "ground" }),
            "node 0 (Rig)'s collider 0 is in the group ground, which is the figure's ground", "$.nodes[0].colliders[0].group"),
        ["a third collider's radius below 0"] = (() => OnBone(2, c => c with { Radius = -0.0625f }),
            "node 1 (Bone)'s collider 2 has the radius -0.0625: a finite number, 0 or more", "$.nodes[1].colliders[2].radius"),
        ["a second collider in the ground's group"] = (() => OnBone(1, c => c with { Group = "ground" }),
            "node 1 (Bone)'s collider 1 is in the group ground, which is the figure's ground", "$.nodes[1].colliders[1].group"),
        ["a third sphere with a tail"] = (() => OnBone(2, c => c with { Tail = new(0, 0.5f, 0) }),
            "node 1 (Bone)'s collider 2 is a sphere with a tail (only a capsule has one)", "$.nodes[1].colliders[2].tail"),
        ["colliders on a chain"] = (() => WithNodes(Several, [.. Several.Nodes.Select((n, i) => i == 4 ? n with { Colliders = Several.Nodes[1].Colliders } : n)]),
            "node 4 (Tassel.1) is moved by node 3 (Tassel)'s spring chain and carries a collider", "$.nodes[4].colliders"),
        ["a limit on a chain's tail"] = (() => At(5, n => n with { Limit = new ModelLimit { Shape = LimitShape.Cone } }),
            "node 5 (Tassel.end) has a spring limit but isn't a spring chain's joint (a chain's root, or a bone below it with a bone below)", "$.nodes[5].limit"),
        ["a limit off any chain"] = (() => At(1, n => n with { Limit = new ModelLimit { Shape = LimitShape.Hinge } }),
            "node 1 (Bone) has a spring limit but isn't a spring chain's joint (a chain's root, or a bone below it with a bone below)", "$.nodes[1].limit"),
        ["a limit's rotation not of length 1"] = (() => At(4, n => n with { Limit = n.Limit! with { Rotation = new(0, 0.6f, 0, 0.79f) } }),
            "node 4 (Tassel.1)'s spring limit has a rotation that isn't four finite numbers of length 1", "$.nodes[4].limit.rotation"),
        ["a limit's rotation not a number"] = (() => At(3, n => n with { Limit = n.Limit! with { Rotation = new(float.NaN, 0, 0, 1) } }),
            "node 3 (Tassel)'s spring limit has a rotation that isn't four finite numbers of length 1", "$.nodes[3].limit.rotation"),
        ["a tie to no chain"] = (() => Tie(3, ["Bone"]),
            "node 3 (Tassel)'s spring chain is tied to Bone, which starts no spring chain of the model", "$.nodes[3].spring.ties[0]"),
        ["a tie to a chain's bone"] = (() => Tie(3, ["Tassel2.1"]),
            "node 3 (Tassel)'s spring chain is tied to Tassel2.1, which starts no spring chain of the model", "$.nodes[3].spring.ties[0]"),
        ["a chain tied to itself"] = (() => Tie(3, ["Tassel2", "Tassel"]),
            "node 3 (Tassel)'s spring chain is tied to itself", "$.nodes[3].spring.ties[1]"),
        ["a pair tied twice"] = (() => Tie(6, ["Tassel"]),
            "node 6 (Tassel2)'s spring chain is tied to Tassel twice (a pair is named once)", "$.nodes[6].spring.ties[0]"),
        ["a pair named twice by one chain"] = (() => Tie(3, ["Tassel2", "Tassel2"]),
            "node 3 (Tassel)'s spring chain is tied to Tassel2 twice (a pair is named once)", "$.nodes[3].spring.ties[1]"),
        ["tied chains of other lengths"] = (() => WithNodes(Tied, [.. Tied.Nodes.Take(6), Tied.Nodes[6] with { Children = [7] }, Tied.Nodes[8] with { Parent = 6 }]),
            "node 3 (Tassel)'s spring chain (2 joints) is tied to Tassel2 (1 joints): tied chains have as many joints", "$.nodes[3].spring.ties[0]"),
    };

    static readonly ModelData Tied = SpringRecordSamples.Tied();

    // The tied sample with node index's ties these.
    static ModelData Tie(int index, IReadOnlyList<string> ties) =>
        WithNodes(Tied, [.. Tied.Nodes.Select((n, i) => i == index ? n with { Spring = n.Spring! with { Ties = ties } } : n)]);

    public static TheoryData<string> BrokenNames => [.. Broken.Keys];

    [Fact]
    public void TheSampleAndTheTestModelsKeepTheSpringRules()
    {
        Sprung.Validate();
        Assert.Empty(RecordChecks.Check(Sprung));
        Several.Validate();
        Assert.Empty(RecordChecks.Check(Several));
        Tied.Validate();
        Assert.Empty(RecordChecks.Check(Tied));
        Assert.Equal([(3, "Tassel Tassel.1"), (6, "Tassel2 Tassel2.1")], Tied.SpringChains().Select(c => (c.Root, string.Join(" ", c.Joints.Select(j => Tied.Nodes[j].Name)))));
        foreach (var model in new[] { SpringTesting.Body, SpringTesting.Cape, SpringTesting.Pendulum, SpringTesting.Limits, SpringTesting.Flail })
            model.Validate();
        Assert.Equal([(3, "Tassel Tassel.1", "Tassel.end")], Sprung.SpringChains().Select(c => (c.Root, string.Join(" ", c.Joints.Select(j => Sprung.Nodes[j].Name)), Sprung.Nodes[c.Tail].Name)));
        // A chain of one bone: the root and its tail.
        var short_ = WithNodes(Sprung, [.. Sprung.Nodes.Take(3), Sprung.Nodes[3] with { Children = [4] }, Sprung.Nodes[5] with { Parent = 3 }]);
        short_.Validate();
        Assert.Equal([(3, "Tassel", "Tassel.end")], short_.SpringChains().Select(c => (c.Root, string.Join(" ", c.Joints.Select(j => short_.Nodes[j].Name)), short_.Nodes[c.Tail].Name)));
    }

    /// <summary>Each spring rule broken once in the sample is its own problem, at the path of what it names (as <see cref="ModelValidationTests"/>).</summary>
    [Theory]
    [MemberData(nameof(BrokenNames))]
    public void EachBrokenSpringRuleIsItsOwnProblem(string name)
    {
        var (model, problem, path) = Broken[name];
        Assert.Equal(problem, Assert.Throws<InvalidDataException>(() => model().Validate()).Message);
        var first = RecordChecks.Check(model())[0];
        Assert.Equal((path, problem), (first.Path.ToString(), first.Message));
    }

    /// <summary>A model with springs through the models pack's loader: a broken rule is a <see cref="DataFileException"/> naming the entry.</summary>
    [Fact]
    public void ABrokenSpringRuleInTheDataNamesTheFile()
    {
        using var folder = new TempFolder();
        folder.Write("models/tassel.json", RecordSerializer.ToJson(Broken["a collider in the ground's group"].Model()));
        using var files = new VirtualFileSystem([Mount.Folder(folder.Root)]);
        var problem = Assert.Throws<DataFileException>(() => ModelData.Load(files, "models/tassel"));
        Assert.Contains("tassel.json", problem.Message);
        Assert.Contains("node 0 (Rig)'s collider 0 is in the group ground", problem.Message);
    }

    /// <summary><c>model.node</c> 3's form of a node with a collider at most (the springs fixture's, frozen at that version).</summary>
    static object Version3(object value, int version) => value is ModelNode n && version == 3
        ? new ModelNode.V3(n.Name, n.Parent, n.Children, n.Local, n.Translation, n.Rotation, n.Scale, n.Mesh, n.Skin)
        {
            Ink = n.Ink, Camera = n.Camera, Light = n.Light, Spring = n.Spring, Collider = n.Colliders.SingleOrDefault(), Limit = n.Limit,
        }
        : value;

    [Fact]
    public void TheSpringsFixtureIsRecorded() =>
        RecordFixtures.Ensure("springs", SpringRecordSamples.Sprung(), new Dictionary<string, int> { ["model.node"] = 3 }, Version3);

    [Fact]
    public void TheCollidersFixtureIsRecorded() => RecordFixtures.Ensure("colliders", SpringRecordSamples.Colliders());

    [Fact]
    public void TheSpringPresetFixtureIsRecorded() => RecordFixtures.Ensure("hair", SpringRecordSamples.Hair());

    /// <summary><c>model.spring</c> 2's fixture (GM3-P66): the tied sample.</summary>
    [Fact]
    public void TheTiesFixtureIsRecorded() => RecordFixtures.Ensure("ties", SpringRecordSamples.Tied());

    /// <summary>
    /// GM3-P66: the ties fixture holds <c>model.spring</c> version 2 with the first tassel's tie; read back, the sample. The
    /// springs and colliders fixtures, of version 1, read with no ties.
    /// </summary>
    [Theory]
    [InlineData(".rec")]
    [InlineData(".json")]
    public void TheTiesFixtureHoldsATieAtVersion2(string form)
    {
        var (value, table) = RecordFixtures.Load("model", "ties", form);
        RecordAssert.Equal(SpringRecordSamples.Tied(), value);
        Assert.Equal(["Tassel2"], Assert.IsType<ModelData>(value).Nodes[3].Spring!.Ties);
        Assert.Equal(2, table.Single(e => e.Name == "model.spring").Version);
        foreach (var older in new[] { "springs", "colliders" })
        {
            var (model, olderTable) = RecordFixtures.Load("model", older, form);
            Assert.Equal(1, olderTable.Single(e => e.Name == "model.spring").Version);
            Assert.Empty(Assert.IsType<ModelData>(model).Nodes[3].Spring!.Ties);
        }
    }

    /// <summary>
    /// A chain root's <c>"ties"</c> extras (GM3-P66) come in as its spring's ties, in order: the test figure's eight skirt
    /// panels tied round in a ring, each to the next; the test figure without them has none.
    /// </summary>
    [Fact]
    public void TheImportReadsAChainsTies()
    {
        using var folder = new TempFolder();
        var path = ModelCameraLightTests.Patched(folder, "springs.glb", g =>
        {
            for (var k = 0; k < 8; k++)
                GltfNode(g, $"skirt.{k}.0")["extras"]!["spring"]!["ties"] = new JsonArray($"skirt.{(k + 1) % 8}.0");
        }, Glb("springs"));
        var model = GltfImport.Load(path);
        model.Validate();
        var roots = model.Nodes.Where(n => n.Spring != null && n.Name.StartsWith("skirt.", StringComparison.Ordinal)).ToArray();
        Assert.Equal(8, roots.Length);
        Assert.All(roots, n => Assert.Equal([$"skirt.{(int.Parse(n.Name.Split('.')[1]) + 1) % 8}.0"], n.Spring!.Ties));
        Assert.All(SpringTesting.Body.Nodes.Where(n => n.Spring != null), n => Assert.Empty(n.Spring!.Ties));
    }

    /// <summary>
    /// The springs fixture holds <c>model.node</c> version 3 with a chain, both colliders and both limits; read back, the sample
    /// (each collider its node's list of one: GM3-P62's upgrade).
    /// </summary>
    [Theory]
    [InlineData(".rec")]
    [InlineData(".json")]
    public void TheSpringsFixtureHoldsTheChainsAndCollidersAtVersion3(string form)
    {
        var (value, table) = RecordFixtures.Load("model", "springs", form);
        RecordAssert.Equal(SpringRecordSamples.Sprung(), value);
        var versions = table.ToDictionary(e => e.Name, e => e.Version);
        Assert.Equal((3, 1, 1, 1), (versions["model.node"], versions["model.spring"], versions["model.collider"], versions["model.limit"]));
        var (preset, presetTable) = RecordFixtures.Load("spring.preset", "hair", form);
        RecordAssert.Equal(SpringRecordSamples.Hair(), preset);
        Assert.Equal(1, presetTable.Single(e => e.Name == "spring.preset").Version);
    }

    /// <summary>GM3-P62: the colliders fixture holds <c>model.node</c> version 4 with three colliders on a node; read back, the sample.</summary>
    [Theory]
    [InlineData(".rec")]
    [InlineData(".json")]
    public void TheCollidersFixtureHoldsSeveralCollidersOnANodeAtVersion4(string form)
    {
        var (value, table) = RecordFixtures.Load("model", "colliders", form);
        RecordAssert.Equal(SpringRecordSamples.Colliders(), value);
        Assert.Equal(3, Assert.IsType<ModelData>(value).Nodes[1].Colliders.Count);
        var versions = table.ToDictionary(e => e.Name, e => e.Version);
        Assert.Equal((4, 1), (versions["model.node"], versions["model.collider"]));
    }

    /// <summary>The fixtures written before version 3 (M9's model, M10's stage) read as nodes without springs, colliders or limits.</summary>
    [Theory]
    [InlineData("model", ".rec")]
    [InlineData("model", ".json")]
    [InlineData("stage", ".rec")]
    [InlineData("stage", ".json")]
    public void OlderNodesReadWithoutSpringsOrColliders(string label, string form)
    {
        var (value, table) = RecordFixtures.Load("model", label, form);
        Assert.True(table.Single(e => e.Name == "model.node").Version < 3);
        var model = Assert.IsType<ModelData>(value);
        Assert.All(model.Nodes, n => Assert.Equal((null, 0, null), (n.Spring, n.Colliders.Count, n.Limit)));
        Assert.Empty(model.SpringChains());
    }

    static readonly Dictionary<string, (Func<SpringPreset, SpringPreset> Change, string Path, string Problem)> BrokenPresets = new()
    {
        ["a stiffness below 0"] = (p => p with { Stiffness = -0.5 }, "$.stiffness", "-0.5"),
        ["an infinite stiffness"] = (p => p with { Stiffness = double.PositiveInfinity }, "$.stiffness", "it must be a finite number, 0 or more (it is Infinity)"),
        ["a stiffness not a number"] = (p => p with { Stiffness = double.NaN }, "$.stiffness", "NaN"),
        ["a gravity's power below 0"] = (p => p with { GravityPower = -1 }, "$.gravityPower", "-1"),
        ["a drag past 1"] = (p => p with { Drag = 1.5 }, "$.drag", "it must be from 0 to 1 (it is 1.5)"),
        ["a drag below 0"] = (p => p with { Drag = -0.1 }, "$.drag", "it must be from 0 to 1 (it is -0.1)"),
        ["an infinite hit radius"] = (p => p with { HitRadius = double.PositiveInfinity }, "$.hitRadius", "it must be a finite number, 0 or more (it is Infinity)"),
        ["a hit radius below 0"] = (p => p with { HitRadius = -0.01 }, "$.hitRadius", "-0.01"),
        ["no gravity's direction"] = (p => p with { GravityDirection = Vector3.Zero }, "$.gravityDirection", "the gravity's direction must not be 0"),
        ["a gravity's direction not a number"] = (p => p with { GravityDirection = new(0, float.NaN, 0) }, "$.gravityDirection", "the gravity's direction must be three finite numbers"),
        ["a limits' angle past 180"] = (p => p with { LimitAngle = 181 }, "$.limitAngle", "it must be from 0 to 180 (it is 181)"),
        ["a limits' angle below 0"] = (p => p with { LimitAngle = -5 }, "$.limitAngle", "it must be from 0 to 180 (it is -5)"),
        ["a limits' angle not a number"] = (p => p with { LimitAngle = double.NaN }, "$.limitAngle", "it must be from 0 to 180 (it is NaN)"),
    };

    public static TheoryData<string> BrokenPresetNames => [.. BrokenPresets.Keys];

    /// <summary>Each preset rule broken once is a problem at its field, in the preset's own words first (G4).</summary>
    [Theory]
    [MemberData(nameof(BrokenPresetNames))]
    public void EachBrokenPresetRuleIsAProblem(string name)
    {
        var (change, path, problem) = BrokenPresets[name];
        var broken = change(SpringRecordSamples.Hair());
        var first = RecordChecks.Check(broken)[0];
        Assert.Equal(path, first.Path.ToString());
        Assert.Contains(problem, first.Message);
        Assert.Equal(first.Message, broken.Problem());
        Assert.Null(SpringRecordSamples.Hair().Problem());
    }

    /// <summary>
    /// The presets load from <c>data/springs</c> by name (the six test presets); a preset that breaks a rule or isn't a
    /// readable one is a <see cref="DataFileException"/> naming the file.
    /// </summary>
    [Fact]
    public void ThePresetsLoadByNameAndABrokenOneNamesItsFile()
    {
        Assert.Equal(["test-cape", "test-cone", "test-flail", "test-hair", "test-hinge", "test-pendulum", "test-rope", "test-skirt", "test-tail"], SpringTesting.Presets.Keys);
        Assert.Equal((20, 15, 180), (SpringTesting.Presets["test-cone"].LimitAngle, SpringTesting.Presets["test-hinge"].LimitAngle, SpringTesting.Presets["test-hair"].LimitAngle));
        Assert.Equal((0.8, 0.6, 0.4, 0.02), (SpringTesting.Presets["test-hair"].Stiffness, SpringTesting.Presets["test-hair"].GravityPower,
            SpringTesting.Presets["test-hair"].Drag, SpringTesting.Presets["test-hair"].HitRadius));
        using var folder = new TempFolder();
        folder.Write("data/springs/good.json", RecordSerializer.ToJson(SpringRecordSamples.Hair()));
        folder.Write("data/springs/heavy.json", RecordSerializer.ToJson(SpringRecordSamples.Hair() with { Drag = 2 }));
        using (var files = new VirtualFileSystem([Mount.Folder(folder.Root)]))
        {
            var problem = Assert.Throws<DataFileException>(() => SpringPreset.LoadAll(files)).Message;
            Assert.Contains("heavy.json", problem);
            Assert.Contains("not a valid spring preset", problem);
        }
        folder.Write("data/springs/heavy.json", "{\"$types\": {\"spring.preset\": 1}, \"drag\": \"much\"}");
        using (var files = new VirtualFileSystem([Mount.Folder(folder.Root)]))
            Assert.Contains("heavy.json", Assert.Throws<DataFileException>(() => SpringPreset.LoadAll(files)).Message);
        File.Delete(folder["data/springs/heavy.json"]);
        using (var files = new VirtualFileSystem([Mount.Folder(folder.Root)]))
            RecordAssert.Equal(SpringRecordSamples.Hair(), Assert.Single(SpringPreset.LoadAll(files)).Value);
    }

    /// <summary>
    /// GM3-P7: the figure's ground is its body's lowest point at rest without what the chains move: the rope let down a
    /// metre leaves it where it was (the feet), while the same body with the rope not a chain stands on the rope's end.
    /// </summary>
    [Fact]
    public void TheGroundLeavesOutWhatTheChainsMove()
    {
        var body = SpringTesting.Body;
        var ground = body.LowestAtRest()!.Value;
        Assert.InRange(ground, 0.005f, 0.015f);
        var lowered = Node(body, "rope.0", n => n with { Translation = n.Translation - new Vector3(0, 1, 0), Local = n.Local * Matrix4x4.CreateTranslation(0, -1, 0) });
        Assert.Equal(ground, lowered.LowestAtRest());
        var unsprung = WithNodes(lowered, [.. lowered.Nodes.Select(n => n with { Spring = null })]);
        Assert.True(unsprung.LowestAtRest() < ground - 0.5f, $"{unsprung.LowestAtRest()}");
        // Worn: a garment skinned to the body's chain bones by name (the lowered body over the body, its own springs' marks
        // taken off) leaves the figure's ground where the body's is; the same garment over a body without chains doesn't.
        Assert.Equal(Actor.GroundOf(body, []), Actor.GroundOf(body, [unsprung]));
        Assert.True(Actor.GroundOf(WithNodes(body, [.. body.Nodes.Select(n => n with { Spring = null })]), [unsprung]) < ground - 0.5f);
        // A mesh of its own on a chain's bone (a bead on the tassel's end, not skinned) is left out too.
        var beaded = WithNodes(Sprung, [.. Sprung.Nodes.Select((n, i) => i == 5 ? n with { Children = [6] } : n),
            new ModelNode("Bead", 5, [], Matrix4x4.CreateTranslation(0, -3, 0), new(0, -3, 0), Quaternion.Identity, Vector3.One, 0, -1)]);
        Assert.Equal(Sprung.LowestAtRest(), beaded.LowestAtRest());
        Assert.True(WithNodes(beaded, [.. beaded.Nodes.Select(n => n with { Spring = null })]).LowestAtRest() < Sprung.LowestAtRest() - 2);
    }

    /// <summary>
    /// GM3-P7: a clip's contacts leave out the vertices a spring chain moves (weighted to a chain's bone): the body's, and a
    /// worn cape's own.
    /// </summary>
    [Fact]
    public void TheContactsLeaveOutWhatTheChainsMove()
    {
        var body = SpringTesting.Body;
        var contacts = new ModelContacts("models/springs", "hips", [new(["thigh.L", "shin.L", "foot.L"])]);
        var walk = AnimationClip.From(body, body.Animations.Single(a => a.Name == "walk"));
        var clip = new ClipContacts(walk, contacts, body);
        static int Unmoved(ModelData model)
        {
            var moved = model.SpringMoved();
            var count = 0;
            foreach (var node in model.Nodes.Where(n => n.Mesh >= 0 && n.Skin >= 0))
                foreach (var primitive in model.Meshes[node.Mesh].Primitives)
                    for (var v = 0; v < primitive.Positions.Length; v++)
                    {
                        var (j, w) = (primitive.Joints![v], primitive.Weights![v]);
                        var on = new[] { (j.J0, w.X), (j.J1, w.Y), (j.J2, w.Z), (j.J3, w.W) };
                        if (!on.Any(p => p.Item2 != 0 && moved[model.Skins[node.Skin].Joints[p.Item1]]))
                            count++;
                    }
            return count;
        }
        static int All(ModelData model) => model.Nodes.Where(n => n.Mesh >= 0 && n.Skin >= 0).Sum(n => model.Meshes[n.Mesh].Primitives.Sum(p => p.Positions.Length));
        var bare = ContactShape.Of(new Skeleton(body), clip)!;
        Assert.Equal(Unmoved(body), bare.Count);
        Assert.True(Unmoved(body) < All(body) - 500, $"{Unmoved(body)} of {All(body)}");
        var dressed = ContactShape.Of(new Skeleton(body, [SpringTesting.Cape]), clip)!;
        Assert.Equal(Unmoved(body) + Unmoved(SpringTesting.Cape), dressed.Count);
        // A garment skinned to bones of the body's chains by name (the body over itself, its own springs' marks taken off)
        // leaves out what follows them too.
        var copy = WithNodes(body, [.. body.Nodes.Select(n => n with { Spring = null })]);
        Assert.Equal(2 * Unmoved(body), ContactShape.Of(new Skeleton(body, [copy]), clip)!.Count);
        Assert.True(Unmoved(SpringTesting.Cape) < All(SpringTesting.Cape) / 4, $"{Unmoved(SpringTesting.Cape)} of {All(SpringTesting.Cape)}");
    }

    /// <summary>GM3-P4: a clip's tracks on a node a spring chain moves are left out when it is bound: the springs turn it.</summary>
    [Fact]
    public void ClipsLeaveTheChainsToTheSprings()
    {
        var body = SpringTesting.Body;
        var (rope, thigh) = (SpringTesting.Find(body, "rope.1"), SpringTesting.Find(body, "thigh.L"));
        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitX, 0.5f);
        var swing = new ModelAnimation("swing",
        [
            new ModelAnimationChannel(rope, AnimationPath.Rotation, AnimationInterpolation.Linear, [0, 1], [0, 0, 0, 1, turn.X, turn.Y, turn.Z, turn.W]),
            new ModelAnimationChannel(thigh, AnimationPath.Rotation, AnimationInterpolation.Linear, [0, 1], [0, 0, 0, 1, turn.X, turn.Y, turn.Z, turn.W]),
        ]);
        var binding = new ClipBinding(AnimationClip.From(body, swing), new Skeleton(body));
        var pose = binding.Pose(0.5);
        Assert.True(pose.TryGet(thigh, out _));
        Assert.False(pose.TryGet(rope, out _));
        // The same clip on the body without the springs' marks turns the rope.
        var unsprung = WithNodes(body, [.. body.Nodes.Select(n => n with { Spring = null })]);
        Assert.True(new ClipBinding(AnimationClip.From(unsprung, swing), new Skeleton(unsprung)).Pose(0.5).TryGet(rope, out _));
    }

    /// <summary>
    /// GM3-P8: a worn model's own chains are posed by its own pose (a joint not the wearer's, under the hierarchy): the
    /// cape's strip turned by the springs carries the bones below it; without that pose they are at rest.
    /// </summary>
    [Fact]
    public void AGarmentsOwnChainsFollowItsOwnPose()
    {
        var (body, cape) = (SpringTesting.Body, SpringTesting.Cape);
        var garment = new Garment(cape, new Skeleton(body, [cape]));
        var rest = body.WorldMatrices();
        var (root, below, chest) = (SpringTesting.Find(cape, "cape.M.0"), SpringTesting.Find(cape, "cape.M.1"), SpringTesting.Find(cape, "chest"));
        Assert.Equal(-1, garment.WearerNodeOf(root));
        Assert.Equal(SpringTesting.Find(body, "chest"), garment.WearerNodeOf(chest));
        var still = garment.WorldMatrices(rest, rest);
        var node = cape.Nodes[root];
        var own = new ModelPose().Set(root, node.Translation, node.Rotation * Quaternion.CreateFromAxisAngle(Vector3.UnitX, 1), node.Scale);
        var swung = garment.WorldMatrices(rest, rest, own);
        Assert.Equal(still[root].Translation, swung[root].Translation);
        Assert.True(Vector3.Distance(still[below].Translation, swung[below].Translation) > 0.1f);
        Assert.Equal(still[chest], swung[chest]);
        Assert.Equal(still, garment.WorldMatrices(rest, rest, new ModelPose()));
    }

    /// <summary>
    /// E1 a (the user's): each piece brings its own chains, joined to the body by bone names: a worn model's chain whose root
    /// the body has is the body's (left out), its own chains are added; a chain naming a preset the data hasn't, or a worn
    /// chain hung from a bone the body's springs move, is refused.
    /// </summary>
    [Fact]
    public void AWornModelsChainsJoinTheBodysByName()
    {
        var (body, cape) = (SpringTesting.Body, SpringTesting.Cape);
        (ModelData, Garment)[] Wearing(params ModelData[] worn)
        {
            var skeleton = new Skeleton(body, worn);
            return [.. worn.Select(w => (w, new Garment(w, skeleton)))];
        }
        Assert.Equal(13, new FigureSprings(body, [], SpringTesting.Presets).Chains.Count());
        var caped = new FigureSprings(body, Wearing(cape), SpringTesting.Presets);
        Assert.Equal((13, 3), (caped.Chains.Count(c => c.Owner == body), caped.Chains.Count(c => c.Owner == cape)));
        // The body worn over itself: every chain's root is the body's by name, so it brings none.
        var twice = new FigureSprings(body, Wearing(body), SpringTesting.Presets);
        Assert.Equal(13, twice.Chains.Count());
        Assert.All(twice.Chains, c => Assert.Same(body, c.Owner));
        // The colliders: the body's seven, and the ground once (the rope and the tail name it).
        Assert.Equal(8, caped.Colliders.Count);
        Assert.Single(caped.Colliders, c => c.Shape == SpringShape.Plane);
        var missing = Assert.Throws<ArgumentException>(() => new FigureSprings(body, [], SpringTesting.Presets.Where(p => p.Key != "test-hair").ToDictionary()));
        Assert.Equal("the spring chain at hair.0.0 names the preset test-hair, which the data hasn't (data/springs/test-hair)", missing.Message);
        // A cape hung from the rope (its chest renamed so it follows the rope's bone) is refused.
        var hung = Node(cape, "chest", n => n with { Name = "rope.2" });
        var refused = Assert.Throws<ArgumentException>(() => new FigureSprings(body, Wearing(hung), SpringTesting.Presets));
        Assert.Equal("the worn model's spring chain at cape.L.0 hangs from rope.2, which the body's springs move", refused.Message);
        // No chains, no springs.
        Assert.True(new FigureSprings(GltfImport.Load(Glb("figure")), [], SpringTesting.Presets).IsEmpty);
    }
}
