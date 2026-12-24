using System.Globalization;
using System.Numerics;
using Statventure.Packs;
using Statventure.Records;

namespace Statventure.Render3D;

// A model's data is a record (Docs/Assets.md, "How it works", "Models and state machines in packs"): one
// entry of models.pak per .glb holding what GltfImport reads from it (ModelImporter), its types model.*.
// Marks for tools (M11, Docs/Editor.md, step 6; P21, M11-14): what only an import changes is bulk (the
// meshes, skins, channels, the hierarchy's indices and transforms), shown as a summary; the materials'
// colours; the sun's limits its rule already holds (G4). The model's check reports the path of what it names.

/// <summary>Four joints a skinned vertex follows (glTF's JOINTS_0, or JOINTS_1 for its next four), as indices into its skin's joints.</summary>
[Record("model.joints", 1)]
public readonly record struct JointIndices([property: Field(1)] ushort J0, [property: Field(2)] ushort J1, [property: Field(3)] ushort J2,
    [property: Field(4)] ushort J3);

/// <summary>
/// Triangles with one material: vertex attributes as glTF gives them, 32-bit indices. A skinned vertex follows four joints
/// (<see cref="Joints"/>, <see cref="Weights"/>: glTF's first set), or eight where the file has a second set (since version
/// 2, GM3 step 18: <see cref="MoreJoints"/>, <see cref="MoreWeights"/>, glTF's JOINTS_1 and WEIGHTS_1; the clothing's long
/// skirts follow more than four bones about the knees, and the four largest of them moved the cloth by centimetres).
/// </summary>
[Record("model.primitive", 2)]
public sealed class ModelPrimitive
{
    [Field(1)] public required Vector3[] Positions { get; init; }
    /// <summary>The file's normals, or flat face normals when it has none (as glTF asks).</summary>
    [Field(2)] public required Vector3[] Normals { get; init; }
    [Field(3)] public Vector2[]? TexCoords { get; init; }
    [Field(4)] public JointIndices[]? Joints { get; init; }
    [Field(5)] public Vector4[]? Weights { get; init; }
    /// <summary>Counter-clockwise triangles (strips and fans are turned into lists).</summary>
    [Field(6)] public required uint[] Indices { get; init; }
    /// <summary>An index into <see cref="ModelData.Materials"/>, or −1 for glTF's default material.</summary>
    [Field(7)] public int Material { get; init; } = -1;
    /// <summary>Each vertex's next four joints (glTF's JOINTS_1), or null: it follows the four of <see cref="Joints"/> alone.</summary>
    [Field(8)] public JointIndices[]? MoreJoints { get; init; }
    /// <summary>Their weights (glTF's WEIGHTS_1), with <see cref="MoreJoints"/>.</summary>
    [Field(9)] public Vector4[]? MoreWeights { get; init; }

    /// <summary>How many joints and weights a vertex has: none unskinned, four, or eight with <see cref="MoreJoints"/>.</summary>
    public int Influences => Joints is null || Weights is null ? 0 : MoreJoints is null || MoreWeights is null ? 4 : 8;

    /// <summary>A vertex's joint and weight <paramref name="k"/> (from 0, below <see cref="Influences"/>), in the file's order.</summary>
    public (ushort Joint, float Weight) Influence(int vertex, int k)
    {
        var (joints, weights) = k < 4 ? (Joints!, Weights!) : (MoreJoints!, MoreWeights!);
        var (j, w) = (joints[vertex], weights[vertex]);
        return (k % 4) switch
        {
            0 => (j.J0, w.X),
            1 => (j.J1, w.Y),
            2 => (j.J2, w.Z),
            _ => (j.J3, w.W),
        };
    }

    /// <summary>A vertex's joints and weights, every one of its <see cref="Influences"/>, in the file's order.</summary>
    public (int Joint, float Weight)[] InfluencesOf(int vertex)
    {
        var pairs = new (int Joint, float Weight)[Influences];
        for (var k = 0; k < pairs.Length; k++)
            pairs[k] = Influence(vertex, k);
        return pairs;
    }

    /// <summary>Version 1 (M9): four joints a vertex.</summary>
    [Record("model.primitive", 1)]
    public sealed class V1
    {
        [Field(1)] public required Vector3[] Positions { get; init; }
        [Field(2)] public required Vector3[] Normals { get; init; }
        [Field(3)] public Vector2[]? TexCoords { get; init; }
        [Field(4)] public JointIndices[]? Joints { get; init; }
        [Field(5)] public Vector4[]? Weights { get; init; }
        [Field(6)] public required uint[] Indices { get; init; }
        [Field(7)] public int Material { get; init; } = -1;

        public ModelPrimitive Upgrade() => new()
        {
            Positions = Positions, Normals = Normals, TexCoords = TexCoords, Joints = Joints, Weights = Weights, Indices = Indices, Material = Material,
        };
    }
}

[Record("model.mesh", 1)]
public sealed record ModelMesh([property: Field(1)] string Name, [property: Field(2)] IReadOnlyList<ModelPrimitive> Primitives);

/// <summary>
/// A material: its name, which names a palette slot (Docs/Renderer-3D.md, "Colours: palette slots"),
/// its base colour (linear, glTF's baseColorFactor) for when the palette has no such slot, and
/// whether back faces show. From the Blender shader (Docs/Renderer-3D.md, "Glow"): its emission
/// (linear, glTF's emissiveFactor times KHR_materials_emissive_strength), which makes it glow, and
/// whether it's unlit (a Background shader, KHR_materials_unlit). <see cref="Hatch"/> is false for
/// a material with the custom property <c>hatch = 0</c> (material extras).
/// </summary>
[Record("model.material", 1)]
public sealed record ModelMaterial([property: Field(1)] string Name, [property: Field(2), Colour] Vector4 BaseColor, [property: Field(3)] bool DoubleSided)
{
    /// <summary>glTF's default material: white, one-sided.</summary>
    public static readonly ModelMaterial Default = new("", Vector4.One, false);

    public string Slot => Palette.SlotOf(Name);
    [Field(4), Colour] public Vector3 Emission { get; init; }
    [Field(5)] public bool Unlit { get; init; }
    [Field(6)] public bool Hatch { get; init; } = true;

    /// <summary>An Emission shader alone: no base colour, only emission (drawn flat in it, glowing).</summary>
    public bool EmissionOnly => !Unlit && Emission != Vector3.Zero && BaseColor.X == 0 && BaseColor.Y == 0 && BaseColor.Z == 0;
}

/// <summary>
/// A node of the hierarchy: its local transform (as the file's matrix, or translation, rotation and
/// scale, which animations later drive), the mesh it shows and the skin that deforms it (−1: none).
/// <see cref="Ink"/> is false for parts drawn without ink lines (the Blender object's custom
/// property <c>ink = 0</c>, exported as node extras). Since version 2 (Docs/Scene.md, step 3, Q9) the
/// camera it carries and its light, the model's sun (indices into <see cref="ModelData.Cameras"/> and
/// <see cref="ModelData.Lights"/>; −1: none). Since version 3 (GM3-P4; Docs/Animation.md, "Spring bones") the spring chain
/// it starts (<see cref="Spring"/>, on a chain's root), the collider it carries and its limit as a chain's joint
/// (<see cref="Limit"/>, GM3-P47), from its extras; since version 4 (GM3-P62) the colliders it carries, any number
/// (<see cref="Colliders"/>).
/// </summary>
[Record("model.node", 4)]
public sealed record ModelNode([property: Field(1)] string Name, [property: Field(2), Bulk] int Parent, [property: Field(3), Bulk("{0} children")] IReadOnlyList<int> Children,
    [property: Field(4), Bulk("a matrix, as imported")] Matrix4x4 Local, [property: Field(5), Bulk] Vector3 Translation, [property: Field(6), Bulk] Quaternion Rotation,
    [property: Field(7), Bulk] Vector3 Scale, [property: Field(8), Bulk] int Mesh, [property: Field(9), Bulk] int Skin)
{
    [Field(10)] public bool Ink { get; init; } = true;
    [Field(11), Bulk] public int Camera { get; init; } = -1;
    [Field(12), Bulk] public int Light { get; init; } = -1;

    /// <summary>
    /// The spring chain this node is the root of (GM3-P4: the bone's custom property <c>spring</c>, its joint's extras), or
    /// null: the node and the line of single children below it down to a leaf are the chain, the leaf its tail.
    /// </summary>
    [Field(13)] public ModelSpring? Spring { get; init; }

    /// <summary>
    /// The colliders the node carries (GM3-P62: any number, each with its own shape and place, as VRMC_springBone's colliders
    /// on one node; the bone's custom property <c>colliders</c>, or <c>collider</c>, one, as step 1 wrote it), none by default.
    /// </summary>
    [Field(16)] public IReadOnlyList<ModelCollider> Colliders { get; init; } = [];

    /// <summary>Its limit as a spring chain's joint (GM3-P47: the bone's custom property <c>limit</c>), or null: it swings any way.</summary>
    [Field(15)] public ModelLimit? Limit { get; init; }

    /// <summary>Version 3 (GM3 step 1): one collider at most on a node.</summary>
    [Record("model.node", 3)]
    public sealed record V3([property: Field(1)] string Name, [property: Field(2)] int Parent, [property: Field(3)] IReadOnlyList<int> Children,
        [property: Field(4)] Matrix4x4 Local, [property: Field(5)] Vector3 Translation, [property: Field(6)] Quaternion Rotation, [property: Field(7)] Vector3 Scale,
        [property: Field(8)] int Mesh, [property: Field(9)] int Skin)
    {
        [Field(10)] public bool Ink { get; init; } = true;
        [Field(11)] public int Camera { get; init; } = -1;
        [Field(12)] public int Light { get; init; } = -1;
        [Field(13)] public ModelSpring? Spring { get; init; }
        [Field(14)] public ModelCollider? Collider { get; init; }
        [Field(15)] public ModelLimit? Limit { get; init; }

        public ModelNode Upgrade() => new(Name, Parent, Children, Local, Translation, Rotation, Scale, Mesh, Skin)
        {
            Ink = Ink, Camera = Camera, Light = Light, Spring = Spring, Colliders = Collider is { } collider ? [collider] : [], Limit = Limit,
        };
    }

    /// <summary>Version 2 (M10, Docs/Scene.md, step 3): no spring chain or collider.</summary>
    [Record("model.node", 2)]
    public sealed record V2([property: Field(1)] string Name, [property: Field(2)] int Parent, [property: Field(3)] IReadOnlyList<int> Children,
        [property: Field(4)] Matrix4x4 Local, [property: Field(5)] Vector3 Translation, [property: Field(6)] Quaternion Rotation, [property: Field(7)] Vector3 Scale,
        [property: Field(8)] int Mesh, [property: Field(9)] int Skin)
    {
        [Field(10)] public bool Ink { get; init; } = true;
        [Field(11)] public int Camera { get; init; } = -1;
        [Field(12)] public int Light { get; init; } = -1;

        public V3 Upgrade() => new(Name, Parent, Children, Local, Translation, Rotation, Scale, Mesh, Skin) { Ink = Ink, Camera = Camera, Light = Light };
    }

    /// <summary>Version 1 (M9): no camera or light.</summary>
    [Record("model.node", 1)]
    public sealed record V1([property: Field(1)] string Name, [property: Field(2)] int Parent, [property: Field(3)] IReadOnlyList<int> Children,
        [property: Field(4)] Matrix4x4 Local, [property: Field(5)] Vector3 Translation, [property: Field(6)] Quaternion Rotation, [property: Field(7)] Vector3 Scale,
        [property: Field(8)] int Mesh, [property: Field(9)] int Skin)
    {
        [Field(10)] public bool Ink { get; init; } = true;

        public V2 Upgrade() => new(Name, Parent, Children, Local, Translation, Rotation, Scale, Mesh, Skin) { Ink = Ink };
    }
}

/// <summary>
/// A spring chain's root (GM3-P4; Docs/Animation.md, "Spring bones"): the preset it swings by (an entry's name under
/// <c>data/springs</c>) and the collider groups it meets, in order (a body's colliders of those groups, and the figure's
/// ground for <see cref="Ground"/>); since version 2 (GM3-P66, the user's Q44) the chains it is tied to.
/// </summary>
[Record("model.spring", 2)]
public sealed record ModelSpring
{
    /// <summary>The name of the figure's ground as a collider group: a plane at its feet.</summary>
    public const string Ground = "ground";

    [Field(1)] [Help("The spring preset the chain swings by (its name under data/springs).")] [References(typeof(Statventure.Animation.SpringPreset))]
    public required string Preset { get; init; }

    [Field(2)] [Help("The collider groups the chain meets, in order; \"ground\" is the figure's ground.")]
    public IReadOnlyList<string> Colliders { get; init; } = [];

    /// <summary>
    /// The roots (node names) of the chains of its model it is tied to (GM3-P66, the user's Q44: a garment's neighbouring
    /// chains, each pair named once): each of its links kept within its rest distance and a slack of theirs at the same
    /// place down. None by default.
    /// </summary>
    [Field(3)] [Help("The chains it is tied to (their roots' names): each link kept near theirs at the same place down, as cloth between them.")]
    public IReadOnlyList<string> Ties { get; init; } = [];

    /// <summary>Version 1 (GM3 step 1): no ties.</summary>
    [Record("model.spring", 1)]
    public sealed record V1
    {
        [Field(1)] public required string Preset { get; init; }
        [Field(2)] public IReadOnlyList<string> Colliders { get; init; } = [];

        public ModelSpring Upgrade() => new() { Preset = Preset, Colliders = Colliders };
    }
}

/// <summary>The shape of a collider: VRMC_springBone's sphere or capsule.</summary>
public enum ColliderShape { Sphere, Capsule }

/// <summary>
/// A collider on a node (GM3-P4; Docs/Animation.md, "Spring bones"): a sphere at <see cref="Offset"/>, or a capsule from
/// <see cref="Offset"/> to <see cref="Tail"/>, both in the node's own space (a bone's: y along it), of <see cref="Radius"/>
/// (in the world: not scaled with the node, as VRMC_springBone's), in a group the chains name.
/// </summary>
[Record("model.collider", 1)]
public sealed record ModelCollider
{
    [Field(1)] public required ColliderShape Shape { get; init; }
    [Field(2)] [Unit("m")] public required float Radius { get; init; }
    [Field(3)] public Vector3 Offset { get; init; }
    /// <summary>The capsule's other end; 0 for a sphere.</summary>
    [Field(4)] public Vector3 Tail { get; init; }
    [Field(5)] public required string Group { get; init; }
}

/// <summary>The kind of a spring joint's limit: VRMC_springBone_limit's cone or hinge.</summary>
public enum LimitShape { Cone, Hinge }

/// <summary>
/// A spring chain's joint's limit (GM3-P47; Docs/Animation.md, "Spring bones"): VRMC_springBone_limit 1.0's cone (the bone
/// kept within an angle of an axis) or hinge (the bone kept in a plane, within the angle of an axis either way). Its space is
/// the joint's turn at rest under its parent as it is now, turned so its Y is the bone's axis at rest, then by
/// <see cref="Rotation"/>: the identity keeps the axis along the bone at rest and a hinge's plane the bone's own Y and Z (it
/// bends about its X). The geometry is the model's; the angle is the chain's preset's (<see cref="Statventure.Animation.SpringPreset.LimitAngle"/>).
/// </summary>
[Record("model.limit", 1)]
public sealed record ModelLimit
{
    [Field(1)] public required LimitShape Shape { get; init; }
    /// <summary>The limit's turn from the bone's rest axis (x, y, z, w; unit).</summary>
    [Field(2)] public Quaternion Rotation { get; init; } = Quaternion.Identity;
}

/// <summary>
/// A camera (glTF's, Docs/Scene.md, step 3, S3-4), in the engine's terms (<see cref="Camera"/>): its
/// projection, the vertical field of view in radians (perspective: glTF's yfov, the exporter's vertical
/// angle for a camera with sensor fit Vertical, Q10) or the height of the world in view (orthographic:
/// twice glTF's ymag, which the stage export writes from the camera's own scale, S3-1), and the near
/// and far planes. glTF's aspect ratio and xmag aren't kept: the engine keeps the vertical extent and
/// widens with the view's aspect. A camera hangs on a node, which places it as glTF's cameras are
/// placed: looking down the node's −Z with +Y up.
/// </summary>
[Record("model.camera", 1)]
public sealed record ModelCamera
{
    [Field(1)] public required string Name { get; init; }
    [Field(2)] public required Projection Projection { get; init; }
    [Field(3)] public float VerticalFieldOfView { get; init; }
    [Field(4)] public float OrthographicHeight { get; init; }
    [Field(5)] public required float Near { get; init; }
    [Field(6)] public required float Far { get; init; }

    /// <summary>
    /// What makes no projection, or null: a perspective camera's field of view in (0, π) and its near
    /// plane beyond 0; an orthographic one's height above 0 and its near plane at 0 or beyond; the far
    /// plane finite and beyond the near one.
    /// </summary>
    public string? Problem() => Problems().Select(p => p.Message).FirstOrDefault();

    /// <summary><see cref="Problem"/>'s rules, each broken one with the field it names, in order.</summary>
    internal IEnumerable<(string Field, string Message)> Problems()
    {
        var at = CultureInfo.InvariantCulture;
        if (Projection == Projection.Perspective)
        {
            if (!(VerticalFieldOfView > 0 && VerticalFieldOfView < MathF.PI))
                yield return ("verticalFieldOfView", string.Create(at, $"a vertical field of view of {VerticalFieldOfView} radians (more than 0 and less than π)"));
            if (!(Near > 0))
                yield return ("near", string.Create(at, $"its near plane at {Near} (a perspective camera's is beyond 0)"));
        }
        else
        {
            if (!(OrthographicHeight > 0))
                yield return ("orthographicHeight", string.Create(at, $"a height of {OrthographicHeight} in view (more than 0)"));
            if (!(Near >= 0))
                yield return ("near", string.Create(at, $"its near plane at {Near} (at 0 or beyond)"));
        }
        if (!(Far > Near) || !float.IsFinite(Far))
            yield return ("far", string.Create(at, $"its far plane at {Far}, not finite and beyond its near plane at {Near}"));
    }
}

/// <summary>
/// The model's sun (glTF's directional light, KHR_lights_punctual; Docs/Scene.md, step 3, Q12, S3-2 to
/// S3-4): its strength as Blender's own (the exporter's lighting units raw) and its angle across in
/// degrees (Blender's sun angle, which the stage export copies into the light's extras). It hangs on a
/// node, which shines it down its −Z. Only suns: other kinds of light are refused at import.
/// </summary>
[Record("model.light", 1)]
public sealed record ModelLight([property: Field(1)] string Name, [property: Field(2), Limits(0, double.PositiveInfinity)] float Strength,
    [property: Field(3), Unit("°"), Limits(0, 180, MaxExclusive = true)] float Angle)
{
    /// <summary>What no sun can be, or null: its strength finite and not below 0, its angle from 0 to less than 180°.</summary>
    public string? Problem() => Problems().Select(p => p.Message).FirstOrDefault();

    /// <summary><see cref="Problem"/>'s rules, each broken one with the field it names, in order.</summary>
    internal IEnumerable<(string Field, string Message)> Problems()
    {
        if (!(Strength >= 0) || !float.IsFinite(Strength))
            yield return ("strength", string.Create(CultureInfo.InvariantCulture, $"a strength of {Strength} (finite, 0 or more)"));
        if (!(Angle >= 0 && Angle < 180))
            yield return ("angle", string.Create(CultureInfo.InvariantCulture, $"an angle of {Angle}° (0 or more, less than 180)"));
    }
}

/// <summary>
/// A pose (Docs/Renderer-3D.md, "GPU skinning"): local translation, rotation and scale for some
/// nodes; the rest keep the file's. Animations fill these (Docs/Animation.md).
/// </summary>
public sealed class ModelPose
{
    readonly Dictionary<int, (Vector3 Translation, Quaternion Rotation, Vector3 Scale)> _nodes = [];

    public ModelPose Set(int node, Vector3 translation, Quaternion rotation, Vector3 scale)
    {
        _nodes[node] = (translation, rotation, scale);
        return this;
    }

    public bool TryGet(int node, out (Vector3 Translation, Quaternion Rotation, Vector3 Scale) local) => _nodes.TryGetValue(node, out local);
}

/// <summary>A skin: the nodes acting as joints and their inverse bind matrices (model space to joint space).</summary>
[Record("model.skin", 1)]
public sealed record ModelSkin([property: Field(1)] string Name, [property: Field(2)] IReadOnlyList<int> Joints,
    [property: Field(3)] IReadOnlyList<Matrix4x4> InverseBindMatrices, [property: Field(4)] int Skeleton);

/// <summary>The node property a glTF animation channel drives (morph target weights are not read: the engine animates bones only).</summary>
public enum AnimationPath { Translation, Rotation, Scale }

/// <summary>How a glTF animation sampler interpolates between its keys (glTF 2.0, Appendix C).</summary>
public enum AnimationInterpolation { Step, Linear, CubicSpline }

/// <summary>
/// A glTF animation channel with its sampler, as the file gives them: the node, the property, the
/// keys' times in seconds from the animation's start, and their values (3 components per key for
/// translation and scale, 4 for rotation as x, y, z, w; with CUBICSPLINE each key holds its
/// in-tangent, value and out-tangent in that order).
/// </summary>
[Record("model.channel", 1)]
public sealed record ModelAnimationChannel([property: Field(1)] int Node, [property: Field(2)] AnimationPath Path,
    [property: Field(3)] AnimationInterpolation Interpolation, [property: Field(4)] float[] Times, [property: Field(5)] float[] Values)
{
    /// <summary>Components of the property: 4 for rotation, 3 otherwise.</summary>
    public int Components => Path == AnimationPath.Rotation ? 4 : 3;
}

/// <summary>A clip event: a Blender pose marker's name and its time in seconds from the clip's start (Docs/Animation.md, "Clip events").</summary>
[Record("model.event", 1)]
public sealed record ModelAnimationEvent([property: Field(1)] string Name, [property: Field(2)] double Time);

/// <summary>
/// A glTF animation: one clip (a Blender action, Docs/Animation.md), with the events its extras
/// list (the action's pose markers, which the export script copies there), in time order. Since
/// version 2 (GM2-P22, "the figure's ground"; Docs/Animation.md, "A clip's translations follow the
/// body's size") its <see cref="Measure"/>, also from its extras: the joints whose rest lengths
/// measure a body for its translations. Since version 3 (GM2-P37) its <see cref="Contacts"/>, since version 4 (GM3-P51) its
/// <see cref="Grip"/>.
/// </summary>
[Record("model.animation", 4)]
public sealed record ModelAnimation([property: Field(1)] string Name, [property: Field(2), Bulk("{0} channels")] IReadOnlyList<ModelAnimationChannel> Channels)
{
    [Field(3)] public IReadOnlyList<ModelAnimationEvent> Events { get; init; } = [];

    /// <summary>
    /// A chain of joints by name, top first (the humanoid family's: its left leg's thigh, shin and foot), whose length at
    /// rest (the distances from joint to joint) measures a body for the clip's translations: on a body whose chain is
    /// another length a bone's place is scaled by the ratio of its length to the length on the model the clip was keyed on
    /// (<see cref="Statventure.Animation.ClipBinding"/>). Empty: the translations are played as keyed on every body.
    /// </summary>
    [Field(4), Bulk("{0} joints")] public IReadOnlyList<string> Measure { get; init; } = [];

    /// <summary>
    /// What the clip keeps touching the ground on a body other than the one it was keyed on (GM2-P37, "contacts kept";
    /// Docs/Animation.md, "A clip keeps its contacts"): the body it was keyed on, the joint whose place carries the body,
    /// and the chains (legs, arms) whose ends reach the ground; since version 3, from the animation's extras. Null: the
    /// clip plays as keyed (and measured) on every body.
    /// </summary>
    [Field(5)] public ModelContacts? Contacts { get; init; }

    /// <summary>
    /// Where the second hand holds the item the main hand holds, on a body other than the one the clip was keyed on (GM3-P51,
    /// "the second hand's grip"; Docs/Animation.md, "The second hand's grip"): the body it was keyed on, the main socket, the
    /// second hand's socket and its arm (upper arm, forearm, hand), and the event up to which it holds (none: the whole
    /// clip); since version 4, from the animation's extras. Null: the clip plays its arms as keyed on every body.
    /// </summary>
    [Field(6)] public ModelGrip? Grip { get; init; }

    /// <summary>Version 3 (GM2-P37): no grip.</summary>
    [Record("model.animation", 3)]
    public sealed record V3([property: Field(1)] string Name, [property: Field(2)] IReadOnlyList<ModelAnimationChannel> Channels)
    {
        [Field(3)] public IReadOnlyList<ModelAnimationEvent> Events { get; init; } = [];
        [Field(4)] public IReadOnlyList<string> Measure { get; init; } = [];
        [Field(5)] public ModelContacts? Contacts { get; init; }

        public ModelAnimation Upgrade() => new(Name, Channels) { Events = Events, Measure = Measure, Contacts = Contacts };
    }

    /// <summary>Version 2 (GM2-P22): no contacts.</summary>
    [Record("model.animation", 2)]
    public sealed record V2([property: Field(1)] string Name, [property: Field(2)] IReadOnlyList<ModelAnimationChannel> Channels)
    {
        [Field(3)] public IReadOnlyList<ModelAnimationEvent> Events { get; init; } = [];
        [Field(4)] public IReadOnlyList<string> Measure { get; init; } = [];

        public V3 Upgrade() => new(Name, Channels) { Events = Events, Measure = Measure };
    }

    /// <summary>Version 1 (M9): no measure.</summary>
    [Record("model.animation", 1)]
    public sealed record V1([property: Field(1)] string Name, [property: Field(2)] IReadOnlyList<ModelAnimationChannel> Channels)
    {
        [Field(3)] public IReadOnlyList<ModelAnimationEvent> Events { get; init; } = [];

        public V2 Upgrade() => new(Name, Channels) { Events = Events };
    }
}

/// <summary>
/// A clip's ground contacts (GM2-P37; Docs/Animation.md, "A clip keeps its contacts"): <see cref="KeyedOn"/> the model of
/// the body the clip was keyed on (a data path, <c>models/humanoid/bodies/human-male-average</c>: its skin and the outfit it
/// is built with, whose lowest points touch the ground where the clip says), <see cref="Root"/> the joint whose place
/// carries the whole body (the hips), and <see cref="Chains"/> the limbs whose ends reach the ground, each three joints:
/// the top (stays), the middle (bends about its own X) and the end (keeps its turn in the world).
/// </summary>
[Record("model.contacts", 1)]
public sealed record ModelContacts([property: Field(1)] string KeyedOn, [property: Field(2)] string Root,
    [property: Field(3)] IReadOnlyList<ModelContactChain> Chains);

/// <summary>A limb of a clip's contacts: its joints by name, top, middle, end (a leg's thigh, shin and foot).</summary>
[Record("model.chain", 1)]
public sealed record ModelContactChain([property: Field(1)] IReadOnlyList<string> Joints);

/// <summary>
/// A clip's second hand on the item the main hand holds (GM3-P51; Docs/Animation.md, "The second hand's grip"):
/// <see cref="KeyedOn"/> the model of the body the clip was keyed on (a data path, <c>models/humanoid/bodies/human-male-average</c>),
/// where the second hand's socket <see cref="Socket"/> lies in the main socket <see cref="Main"/>'s frame (the item's: its
/// grip and axes) at each key time; <see cref="Chain"/> the second arm, three joints: the upper arm (turned about its
/// head), the forearm (bent about its own X) and the hand (turned as the socket's place asks), the socket under the hand;
/// <see cref="Until"/> an event of the clip up to which the hand holds, then lets go over
/// <see cref="Statventure.Animation.GripRule.Fade"/> (a bow's string hand once the arrow is loosed), or null for the whole
/// clip; <see cref="DrawFrom"/> and <see cref="DrawTo"/> a draw's times (seconds; both or neither, the user's Q102 of GM3):
/// from the first the hand keeps the socket's across and along offsets as keyed and takes its own distance behind the
/// main socket (a bow's string hand at the body's own anchor), reached as the keyed draw reaches the second.
/// </summary>
[Record("model.grip", 1)]
public sealed record ModelGrip([property: Field(1)] string KeyedOn, [property: Field(2)] string Main, [property: Field(3)] string Socket,
    [property: Field(4)] IReadOnlyList<string> Chain)
{
    [Field(5)] public string? Until { get; init; }
    [Field(6)] public double? DrawFrom { get; init; }
    [Field(7)] public double? DrawTo { get; init; }
}

/// <summary>
/// A model as read from a .glb (<see cref="GltfImport"/>): in glTF's coordinates, right-handed, Y up,
/// metres. Also the record a models.pak entry holds (<c>model</c>; <see cref="ModelImporter"/>). Since
/// version 2 (Docs/Scene.md, step 3, Q9) a stage's cameras and its sun, carried by nodes.
/// </summary>
[Record("model", 2)]
[Kind("Model", "models")]
[Help("A model imported from a .glb file made in Blender: its parts, materials, bones, clips, and a stage's cameras and sun. Its shape changes only by importing the file again.")]
public sealed class ModelData
{
    [Field(1)] public required IReadOnlyList<ModelNode> Nodes { get; init; }
    [Field(2), Bulk("{0} meshes")] public required IReadOnlyList<ModelMesh> Meshes { get; init; }
    [Field(3)] public required IReadOnlyList<ModelMaterial> Materials { get; init; }
    [Field(4), Bulk("{0} skins")] public required IReadOnlyList<ModelSkin> Skins { get; init; }
    /// <summary>The file's animations (Docs/Animation.md), in file order.</summary>
    [Field(5)] public IReadOnlyList<ModelAnimation> Animations { get; init; } = [];
    /// <summary>The scene's root nodes.</summary>
    [Field(6), Bulk("{0} roots")] public required IReadOnlyList<int> Roots { get; init; }
    /// <summary>The file's cameras, in file order (<see cref="ModelNode.Camera"/> places them).</summary>
    [Field(7)] public IReadOnlyList<ModelCamera> Cameras { get; init; } = [];
    /// <summary>The file's light, the model's sun, or none (<see cref="ModelNode.Light"/> places it).</summary>
    [Field(8)] public IReadOnlyList<ModelLight> Lights { get; init; } = [];

    /// <summary>Version 1 (M9): no cameras or lights.</summary>
    [Record("model", 1)]
    public sealed class V1
    {
        [Field(1)] public required IReadOnlyList<ModelNode> Nodes { get; init; }
        [Field(2)] public required IReadOnlyList<ModelMesh> Meshes { get; init; }
        [Field(3)] public required IReadOnlyList<ModelMaterial> Materials { get; init; }
        [Field(4)] public required IReadOnlyList<ModelSkin> Skins { get; init; }
        [Field(5)] public IReadOnlyList<ModelAnimation> Animations { get; init; } = [];
        [Field(6)] public required IReadOnlyList<int> Roots { get; init; }

        public ModelData Upgrade() => new() { Nodes = Nodes, Meshes = Meshes, Materials = Materials, Skins = Skins, Animations = Animations, Roots = Roots };
    }

    /// <summary>Reads a .glb (or .gltf) file (<see cref="GltfImport"/>).</summary>
    public static ModelData Load(string path) => GltfImport.Load(path);

    /// <summary>
    /// The model at <paramref name="path"/> in the game's data (a models.pak entry such as
    /// <c>models/figure</c>, made from <c>models/figure.glb</c> by <see cref="ModelImporter"/>, or its
    /// JSON form in the development folder), checked (<see cref="Validate"/>; S5-1): a
    /// <see cref="DataFileException"/> naming the pack and entry or the loose file when it isn't a
    /// readable model record or breaks a rule.
    /// </summary>
    public static ModelData Load(VirtualFileSystem files, string path)
    {
        var model = files.Load<ModelData>(path);
        try
        {
            model.Validate();
        }
        catch (InvalidDataException problem)
        {
            throw files.Problem(path, $"not a valid model: {problem.Message}", problem);
        }
        return model;
    }

    /// <summary>
    /// Throws an <see cref="InvalidDataException"/> when the model breaks a rule a model from
    /// <see cref="GltfImport"/> keeps (Docs/Assets.md, S5-1): each node the child of at most one node,
    /// never its own, its parent the node that lists it; nodes' meshes and skins, primitives' materials,
    /// roots (nodes without a parent), skins' joints and skeletons and channels' nodes that exist; a
    /// primitive's attributes one per vertex, whole triangles, indices within its vertices, the next four joints with their
    /// weights and after the first four, and joint indices within the skin of every node that shows it; a skin's inverse bind matrices for all its
    /// joints; a channel's values as many as its keys need, a cubic spline at least two keys, and key
    /// times that increase; nodes' cameras and lights that exist, one light at most and on one node at
    /// most (one sun per view), and cameras and lights whose values make a projection and a sun
    /// (<see cref="ModelCamera.Problem"/>, <see cref="ModelLight.Problem"/>; Docs/Scene.md, step 3); an animation's
    /// measure two joints or more, each a node of the model (GM2-P22); an animation's contacts naming the body they were
    /// keyed on, their root and each chain's three joints nodes of the model whose place or turn the animation keys
    /// (GM2-P37); a node's spring chain and collider (GM3-P4: a chain naming its preset and each collider group once, a
    /// line of bones with length down to its tail, no node of it starting another or carrying a collider; a collider's
    /// finite numbers, a sphere without a tail, a group named and not the figure's ground). A model
    /// from a pack or a loose folder breaks them only if it was edited. Also the limits its fields declare
    /// (G4). The first of <see cref="RecordChecks.Check"/>'s problems.
    /// </summary>
    public void Validate()
    {
        if (RecordChecks.Check(this).FirstOrDefault() is { } problem)
            throw new InvalidDataException(problem.Message);
    }

    /// <summary>
    /// The model's own check (P20): every rule of <see cref="Validate"/>, in its order and with its words, at
    /// the path of what it names (a node's child, parent, mesh, skin, camera or light; a camera's or the sun's
    /// value; a root; a primitive's attribute, index or material; a skin's joint, matrices or skeleton; a
    /// vertex's joints; a channel's node, values or times). A rule that would read past what an earlier one
    /// found broken skips that part.
    /// </summary>
    [Check]
    static void Rules(ModelData model, CheckContext check)
    {
        static RecordPath F(string field) => RecordPath.Root.Field(field);
        var nodes = model.Nodes;
        var count = nodes.Count;
        var parents = new int[count];
        Array.Fill(parents, -1);
        for (var i = 0; i < count; i++)
            for (var k = 0; k < nodes[i].Children.Count; k++)
            {
                var child = nodes[i].Children[k];
                var at = F("nodes").Index(i).Field("children").Index(k);
                if (child < 0 || child >= count)
                    check.Report(at, $"node {i} ({nodes[i].Name}) has a child {child} that doesn't exist");
                else if (child == i || parents[child] >= 0)
                    check.Report(at, $"node {child} ({nodes[child].Name}) is its own child or the child of two nodes");
                else
                    parents[child] = i;
            }
        for (var i = 0; i < count; i++)
        {
            var node = nodes[i];
            var at = F("nodes").Index(i);
            if (node.Parent != parents[i])
                check.Report(at.Field("parent"), $"node {i} ({node.Name}) has the parent {node.Parent}, but {(parents[i] < 0 ? "no node" : $"node {parents[i]}")} lists it as a child");
            if (node.Mesh < -1 || node.Mesh >= model.Meshes.Count)
                check.Report(at.Field("mesh"), $"node {i} ({node.Name}) shows mesh {node.Mesh}, which doesn't exist");
            if (node.Skin < -1 || node.Skin >= model.Skins.Count)
                check.Report(at.Field("skin"), $"node {i} ({node.Name}) has skin {node.Skin}, which doesn't exist");
            if (node.Camera < -1 || node.Camera >= model.Cameras.Count)
                check.Report(at.Field("camera"), $"node {i} ({node.Name}) carries camera {node.Camera}, which doesn't exist");
            if (node.Light < -1 || node.Light >= model.Lights.Count)
                check.Report(at.Field("light"), $"node {i} ({node.Name}) carries light {node.Light}, which doesn't exist");
        }
        SpringRules(model, check);
        // One sun per view (Docs/Scene.md, Q12): a model has one light or none, on one node.
        if (model.Lights.Count > 1)
            check.Report(F("lights"), $"{model.Lights.Count} lights: a model has one sun or none");
        if (Enumerable.Range(0, count).Where(i => nodes[i].Light >= 0).Take(2).ToArray() is [var first, var second])
            check.Report(F("nodes").Index(second).Field("light"), $"nodes {first} ({nodes[first].Name}) and {second} ({nodes[second].Name}) both carry the sun: a model has one sun or none");
        for (var c = 0; c < model.Cameras.Count; c++)
            foreach (var (field, problem) in model.Cameras[c].Problems())
                check.Report(F("cameras").Index(c).Field(field), $"camera {c} ({model.Cameras[c].Name}) has {problem}");
        for (var l = 0; l < model.Lights.Count; l++)
            foreach (var (field, problem) in model.Lights[l].Problems())
                check.Report(F("lights").Index(l).Field(field), $"light {l} ({model.Lights[l].Name}) has {problem}");
        for (var r = 0; r < model.Roots.Count; r++)
        {
            var root = model.Roots[r];
            if (root < 0 || root >= count || nodes[root].Parent >= 0)
                check.Report(F("roots").Index(r), $"the root {root} isn't a node without a parent");
        }
        for (var m = 0; m < model.Meshes.Count; m++)
            for (var p = 0; p < model.Meshes[m].Primitives.Count; p++)
            {
                var primitive = model.Meshes[m].Primitives[p];
                var at = F("meshes").Index(m).Field("primitives").Index(p);
                var where = $"mesh {m} ({model.Meshes[m].Name}), primitive {p}";
                var vertices = primitive.Positions.Length;
                foreach (var (name, length) in new[] { ("normals", (int?)primitive.Normals.Length), ("texCoords", primitive.TexCoords?.Length),
                             ("joints", primitive.Joints?.Length), ("weights", primitive.Weights?.Length),
                             ("moreJoints", primitive.MoreJoints?.Length), ("moreWeights", primitive.MoreWeights?.Length) })
                    if (length is { } l && l != vertices)
                        check.Report(at.Field(name), $"{where} has {l} {name} for {vertices} vertices");
                // The next four joints come with their weights, after the first four's.
                foreach (var (name, has, other, otherHas) in new[]
                         {
                             ("moreJoints", primitive.MoreJoints != null, "moreWeights", primitive.MoreWeights != null),
                             ("moreWeights", primitive.MoreWeights != null, "moreJoints", primitive.MoreJoints != null),
                             ("moreJoints", primitive.MoreJoints != null, "joints and weights", primitive.Joints != null && primitive.Weights != null),
                         })
                    if (has && !otherHas)
                    {
                        check.Report(at.Field(name), $"{where} has {name} but no {other}");
                        break;
                    }
                if (primitive.Indices.Length % 3 != 0)
                    check.Report(at.Field("indices"), $"{where} has {primitive.Indices.Length} indices, not whole triangles");
                // The first index past the vertices (the message names one).
                var past = Array.FindIndex(primitive.Indices, index => index >= vertices);
                if (past >= 0)
                    check.Report(at.Field("indices").Index(past), $"{where} has the index {primitive.Indices[past]} beyond its {vertices} vertices");
                if (primitive.Material < -1 || primitive.Material >= model.Materials.Count)
                    check.Report(at.Field("material"), $"{where} has material {primitive.Material}, which doesn't exist");
            }
        for (var s = 0; s < model.Skins.Count; s++)
        {
            var skin = model.Skins[s];
            var at = F("skins").Index(s);
            for (var k = 0; k < skin.Joints.Count; k++)
                if (skin.Joints[k] < 0 || skin.Joints[k] >= count)
                    check.Report(at.Field("joints").Index(k), $"skin {s} ({skin.Name}) has the joint {skin.Joints[k]}, which isn't a node");
            if (skin.InverseBindMatrices.Count < skin.Joints.Count)
                check.Report(at.Field("inverseBindMatrices"), $"skin {s} ({skin.Name}) has {skin.Joints.Count} joints but {skin.InverseBindMatrices.Count} inverse bind matrices");
            if (skin.Skeleton < -1 || skin.Skeleton >= count)
                check.Report(at.Field("skeleton"), $"skin {s} ({skin.Name}) has the skeleton {skin.Skeleton}, which isn't a node");
        }
        // Joint indices index the skin of each node showing the mesh: the GPU reads its joint matrices by them.
        for (var i = 0; i < count; i++)
        {
            var (mesh, skin) = (nodes[i].Mesh, nodes[i].Skin);
            if (mesh < 0 || skin < 0 || mesh >= model.Meshes.Count || skin >= model.Skins.Count)
                continue;
            var joints = model.Skins[skin].Joints.Count;
            var primitives = model.Meshes[mesh].Primitives;
            for (var p = 0; p < primitives.Count; p++)
                foreach (var (field, vertexJoints) in new[] { ("joints", primitives[p].Joints), ("moreJoints", primitives[p].MoreJoints) })
                    for (var v = 0; v < (vertexJoints?.Length ?? 0); v++)
                    {
                        var j = vertexJoints![v];
                        if (Math.Max(Math.Max(j.J0, j.J1), Math.Max(j.J2, j.J3)) is var highest && highest >= joints)
                        {
                            check.Report(F("meshes").Index(mesh).Field("primitives").Index(p).Field(field).Index(v),
                                $"node {i} ({nodes[i].Name}) shows mesh {mesh}, whose primitive {p} has the joint index {highest} beyond its skin's {joints} joints");
                            break;
                        }
                    }
        }
        for (var a = 0; a < model.Animations.Count; a++)
            for (var c = 0; c < model.Animations[a].Channels.Count; c++)
            {
                var channel = model.Animations[a].Channels[c];
                var at = F("animations").Index(a).Field("channels").Index(c);
                var where = $"animation {a} ({model.Animations[a].Name}), channel {c}";
                if (channel.Node < 0 || channel.Node >= count)
                    check.Report(at.Field("node"), $"{where} drives node {channel.Node}, which doesn't exist");
                var cubic = channel.Interpolation == AnimationInterpolation.CubicSpline;
                var perKey = channel.Components * (cubic ? 3 : 1);
                if (channel.Times.Length == 0 || channel.Values.Length != channel.Times.Length * perKey)
                    check.Report(at.Field("values"), $"{where} has {channel.Values.Length} values for {channel.Times.Length} keys");
                if (cubic && channel.Times.Length < 2)
                    check.Report(at.Field("times"), $"{where} is a cubic spline with fewer than 2 keys");
                for (var k = 1; k < channel.Times.Length; k++)
                    if (!(channel.Times[k] > channel.Times[k - 1]))
                    {
                        check.Report(at.Field("times"), $"{where} has key times that don't increase");
                        break;
                    }
            }
        // A clip's measure (GM2-P22): a chain of two joints or more, each a node of the model it was keyed on.
        var names = nodes.Select(n => n.Name).ToHashSet(StringComparer.Ordinal);
        for (var a = 0; a < model.Animations.Count; a++)
        {
            var measure = model.Animations[a].Measure;
            if (measure.Count == 0)
                continue;
            var at = F("animations").Index(a).Field("measure");
            var where = $"animation {a} ({model.Animations[a].Name})";
            if (measure.Count < 2)
                check.Report(at, $"{where} is measured by {measure.Count} joint: a measure is a chain of two joints or more");
            for (var k = 0; k < measure.Count; k++)
                if (!names.Contains(measure[k]))
                    check.Report(at.Index(k), $"{where} is measured by the joint {measure[k]}, which isn't a node of the model");
        }
        // A clip's contacts (GM2-P37): the body it was keyed on named; the root and each chain's three joints nodes of the
        // model; and the clip keys what the correction changes (the root's place, each chain joint's turn), so it never
        // adds a channel the clip doesn't drive (a stance laid over another clip stays the arms alone).
        for (var a = 0; a < model.Animations.Count; a++)
        {
            if (model.Animations[a].Contacts is not { } contacts)
                continue;
            var animation = model.Animations[a];
            var at = F("animations").Index(a).Field("contacts");
            var where = $"animation {a} ({animation.Name})";
            bool Keys(string joint, AnimationPath path) => animation.Channels.Any(c => c.Path == path && c.Node >= 0 && c.Node < count && nodes[c.Node].Name == joint);
            if (string.IsNullOrWhiteSpace(contacts.KeyedOn))
                check.Report(at.Field("keyedOn"), $"{where} keeps contacts but names no body it was keyed on");
            if (!names.Contains(contacts.Root))
                check.Report(at.Field("root"), $"{where} keeps contacts carried by the joint {contacts.Root}, which isn't a node of the model");
            else if (!Keys(contacts.Root, AnimationPath.Translation))
                check.Report(at.Field("root"), $"{where} keeps contacts carried by {contacts.Root}, whose place it doesn't key");
            if (contacts.Chains.Count == 0)
                check.Report(at.Field("chains"), $"{where} keeps contacts with no chain");
            for (var c = 0; c < contacts.Chains.Count; c++)
            {
                var joints = contacts.Chains[c].Joints;
                var chainAt = at.Field("chains").Index(c).Field("joints");
                if (joints.Count != 3)
                {
                    check.Report(chainAt, $"{where}'s contact chain {c} has {joints.Count} joints: a chain is three, top, middle and end");
                    continue;
                }
                for (var k = 0; k < 3; k++)
                    if (!names.Contains(joints[k]))
                        check.Report(chainAt.Index(k), $"{where}'s contact chain {c} names the joint {joints[k]}, which isn't a node of the model");
                    else if (!Keys(joints[k], AnimationPath.Rotation))
                        check.Report(chainAt.Index(k), $"{where}'s contact chain {c} names {joints[k]}, whose turn it doesn't key");
            }
        }
        // A clip's grip (GM3-P51): the body it was keyed on named; the main socket and the second hand's socket nodes of the
        // model; the arm three joints, each the parent of the next, whose turns the clip keys (the solve never adds a channel
        // the clip doesn't drive), the second socket under its hand and the main socket not on that arm; the event it holds
        // until one of the clip's; a draw both its times, key times of the clip, the first before the second.
        for (var a = 0; a < model.Animations.Count; a++)
        {
            if (model.Animations[a].Grip is not { } grip)
                continue;
            var animation = model.Animations[a];
            var at = F("animations").Index(a).Field("grip");
            var where = $"animation {a} ({animation.Name})";
            int Node(string name) => nodes.Select((n, i) => (n, i)).Where(x => x.n.Name == name).Select(x => x.i).DefaultIfEmpty(-1).First();
            bool Under(int node, int above)
            {
                for (var n = node; n >= 0 && n < count; n = nodes[n].Parent)
                    if (n == above)
                        return true;
                return false;
            }
            bool Keys(string joint) => animation.Channels.Any(c => c.Path == AnimationPath.Rotation && c.Node >= 0 && c.Node < count && nodes[c.Node].Name == joint);
            static string Time(double? time) => time?.ToString("0.#####", CultureInfo.InvariantCulture) ?? "nothing";
            if (string.IsNullOrWhiteSpace(grip.KeyedOn))
                check.Report(at.Field("keyedOn"), $"{where} has a grip but names no body it was keyed on");
            var (main, socket) = (Node(grip.Main), Node(grip.Socket));
            if (main < 0)
                check.Report(at.Field("main"), $"{where} has a grip in the socket {grip.Main}, which isn't a node of the model");
            if (socket < 0)
                check.Report(at.Field("socket"), $"{where} has a grip for the socket {grip.Socket}, which isn't a node of the model");
            if (grip.Chain.Count != 3)
            {
                check.Report(at.Field("chain"), $"{where}'s grip has an arm of {grip.Chain.Count} joints: an arm is three, upper arm, forearm and hand");
            }
            else
            {
                var arm = grip.Chain.Select(Node).ToArray();
                for (var k = 0; k < 3; k++)
                    if (arm[k] < 0)
                        check.Report(at.Field("chain").Index(k), $"{where}'s grip names the joint {grip.Chain[k]}, which isn't a node of the model");
                    else if (!Keys(grip.Chain[k]))
                        check.Report(at.Field("chain").Index(k), $"{where}'s grip names {grip.Chain[k]}, whose turn it doesn't key");
                    else if (k > 0 && arm[k - 1] >= 0 && nodes[arm[k]].Parent != arm[k - 1])
                        check.Report(at.Field("chain").Index(k), $"{where}'s grip names {grip.Chain[k]}, which isn't a child of {grip.Chain[k - 1]}");
                if (arm.All(n => n >= 0))
                {
                    if (socket >= 0 && !Under(socket, arm[2]))
                        check.Report(at.Field("socket"), $"{where}'s grip socket {grip.Socket} isn't under the hand {grip.Chain[2]}");
                    if (main >= 0 && Under(main, arm[0]))
                        check.Report(at.Field("main"), $"{where}'s grip main socket {grip.Main} is on the arm it moves");
                }
            }
            if (grip.Until is { } until && animation.Events.All(e => e.Name != until))
                check.Report(at.Field("until"), $"{where}'s grip holds until {until}, which isn't an event of the clip");
            if (grip.DrawFrom is not null || grip.DrawTo is not null)
            {
                if (grip.DrawFrom is not { } from || grip.DrawTo is not { } to || !(to > from))
                    check.Report(at.Field(grip.DrawFrom is null ? "drawFrom" : "drawTo"),
                        $"{where}'s grip draws from {Time(grip.DrawFrom)} to {Time(grip.DrawTo)}: a draw is two of the clip's key times, the first before the second");
                else
                    foreach (var (field, time) in new[] { ("drawFrom", from), ("drawTo", to) })
                        if (!animation.Channels.Any(c => c.Times.Any(t => Math.Abs(t - time) <= Statventure.Animation.GripRule.AtEvent)))
                            check.Report(at.Field(field), $"{where}'s grip draws at {Time(time)} s, which isn't one of the clip's key times");
            }
        }
    }

    /// <summary>
    /// The spring chains' rules (GM3-P4; Docs/Animation.md, "Spring bones"): a root names its preset and each collider group
    /// once; below it a line of single children down to a leaf, its tail (a chain has one bone at least), each bone's child
    /// away from it (a bone of no length has no direction); no node of a chain starts another or carries a collider (the
    /// springs move them). Each of a node's colliders (GM3-P62): its radius finite and 0 or more, its offset and tail finite, a sphere's tail 0, its
    /// group named and not the figure's ground. A limit only on a chain's joint (its root or a bone below it with a bone
    /// below), its rotation four finite numbers of length 1 (within 0.001: the step makes it exactly 1).
    /// </summary>
    static void SpringRules(ModelData model, CheckContext check)
    {
        static RecordPath At(int node) => RecordPath.Root.Field("nodes").Index(node);
        var nodes = model.Nodes;
        for (var i = 0; i < nodes.Count; i++)
        {
            if (nodes[i].Spring is not { } spring)
                continue;
            var where = $"node {i} ({nodes[i].Name})";
            if (string.IsNullOrWhiteSpace(spring.Preset))
                check.Report(At(i).Field("spring").Field("preset"), $"{where} starts a spring chain that names no preset");
            for (var k = 0; k < spring.Colliders.Count; k++)
                if (string.IsNullOrWhiteSpace(spring.Colliders[k]))
                    check.Report(At(i).Field("spring").Field("colliders").Index(k), $"{where}'s spring chain names a collider group without a name");
                else if (spring.Colliders.Take(k).Contains(spring.Colliders[k], StringComparer.Ordinal))
                    check.Report(At(i).Field("spring").Field("colliders").Index(k), $"{where}'s spring chain names the collider group {spring.Colliders[k]} twice");
            var node = i;
            var visited = new HashSet<int>();
            while (visited.Add(node))
            {
                if (node != i && nodes[node].Spring != null)
                    check.Report(At(node).Field("spring"), $"node {node} ({nodes[node].Name}) is in {where}'s spring chain and starts another");
                if (nodes[node].Colliders.Count > 0)
                    check.Report(At(node).Field("colliders"), $"node {node} ({nodes[node].Name}) is moved by {where}'s spring chain and carries a collider");
                var children = nodes[node].Children;
                if (children.Count == 0)
                {
                    if (node == i)
                        check.Report(At(i).Field("children"), $"{where} starts a spring chain with no tail (a chain needs a bone below its root)");
                    break;
                }
                if (children.Count > 1)
                {
                    check.Report(At(node).Field("children"), $"{where}'s spring chain branches at node {node} ({nodes[node].Name}): a chain is a line of bones");
                    break;
                }
                var child = children[0];
                if (child < 0 || child >= nodes.Count)
                    break;
                if (nodes[child].Translation == Vector3.Zero)
                    check.Report(At(child).Field("translation"), $"{where}'s spring chain has a bone of no length (node {child} ({nodes[child].Name}) where its parent is)");
                node = child;
            }
        }
        // The ties (GM3-P66): each names another chain's root in the model, of as many joints, each pair once.
        var chainsOf = model.SpringChains().ToDictionary(c => c.Root, c => c.Joints.Length);
        var tied = new HashSet<(int, int)>();
        for (var i = 0; i < nodes.Count; i++)
        {
            if (nodes[i].Spring is not { } spring)
                continue;
            var where = $"node {i} ({nodes[i].Name})'s spring chain";
            for (var k = 0; k < spring.Ties.Count; k++)
            {
                var at = At(i).Field("spring").Field("ties").Index(k);
                var other = -1;
                for (var n = 0; n < nodes.Count; n++)
                    if (nodes[n].Name == spring.Ties[k] && nodes[n].Spring != null)
                        other = n;
                if (other < 0)
                    check.Report(at, $"{where} is tied to {spring.Ties[k]}, which starts no spring chain of the model");
                else if (other == i)
                    check.Report(at, $"{where} is tied to itself");
                else if (!tied.Add((Math.Min(i, other), Math.Max(i, other))))
                    check.Report(at, $"{where} is tied to {spring.Ties[k]} twice (a pair is named once)");
                else if (chainsOf.TryGetValue(i, out var mine) && chainsOf.TryGetValue(other, out var theirs) && mine != theirs)
                    check.Report(at, $"{where} ({mine} joints) is tied to {spring.Ties[k]} ({theirs} joints): tied chains have as many joints");
            }
        }
        var joints = model.SpringChains().SelectMany(c => c.Joints).ToHashSet();
        for (var i = 0; i < nodes.Count; i++)
        {
            if (nodes[i].Limit is not { } limit)
                continue;
            var where = $"node {i} ({nodes[i].Name})";
            if (!joints.Contains(i))
                check.Report(At(i).Field("limit"), $"{where} has a spring limit but isn't a spring chain's joint (a chain's root, or a bone below it with a bone below)");
            var q = limit.Rotation;
            if (!(float.IsFinite(q.X) && float.IsFinite(q.Y) && float.IsFinite(q.Z) && float.IsFinite(q.W)
                && Math.Abs(Math.Sqrt((double)q.X * q.X + (double)q.Y * q.Y + (double)q.Z * q.Z + (double)q.W * q.W) - 1) <= 1e-3))
                check.Report(At(i).Field("limit").Field("rotation"), $"{where}'s spring limit has a rotation that isn't four finite numbers of length 1");
        }
        for (var i = 0; i < nodes.Count; i++)
        for (var c = 0; c < nodes[i].Colliders.Count; c++)
        {
            var collider = nodes[i].Colliders[c];
            var at = At(i).Field("colliders").Index(c);
            var where = $"node {i} ({nodes[i].Name})'s collider {c}";
            if (!(float.IsFinite(collider.Radius) && collider.Radius >= 0))
                check.Report(at.Field("radius"), $"{where} has the radius {collider.Radius.ToString(CultureInfo.InvariantCulture)}: a finite number, 0 or more");
            foreach (var (field, what, value) in new[] { ("offset", "an offset", collider.Offset), ("tail", "a tail", collider.Tail) })
                if (!(float.IsFinite(value.X) && float.IsFinite(value.Y) && float.IsFinite(value.Z)))
                    check.Report(at.Field(field), $"{where} has {what} that isn't three finite numbers");
            if (collider.Shape == ColliderShape.Sphere && collider.Tail != Vector3.Zero)
                check.Report(at.Field("tail"), $"{where} is a sphere with a tail (only a capsule has one)");
            if (string.IsNullOrWhiteSpace(collider.Group))
                check.Report(at.Field("group"), $"{where} is in no group");
            else if (collider.Group == ModelSpring.Ground)
                check.Report(at.Field("group"), $"{where} is in the group {ModelSpring.Ground}, which is the figure's ground");
        }
    }

    /// <summary>
    /// The model's spring chains (GM3-P4; Docs/Animation.md, "Spring bones"), in node order: each <see cref="ModelNode.Spring"/>
    /// root's line of single children down to a leaf, the joints all of it but the leaf, the tail the leaf. A chain that
    /// breaks the rules (one that branches, or has no tail) is left out: the model's check reports it.
    /// </summary>
    public IReadOnlyList<(int Root, int[] Joints, int Tail)> SpringChains()
    {
        var chains = new List<(int, int[], int)>();
        for (var i = 0; i < Nodes.Count; i++)
        {
            if (Nodes[i].Spring is null)
                continue;
            var joints = new List<int>();
            var node = i;
            while (Nodes[node].Children is [var child] && joints.Count < Nodes.Count)
            {
                joints.Add(node);
                node = child;
            }
            if (joints.Count > 0 && Nodes[node].Children.Count == 0)
                chains.Add((i, [.. joints], node));
        }
        return chains;
    }

    /// <summary>Whether a spring chain moves each node: a chain root, everything below it, never a node above.</summary>
    public bool[] SpringMoved()
    {
        var moved = new bool[Nodes.Count];
        var stack = new Stack<(int Node, bool Under)>();
        foreach (var root in Roots)
            stack.Push((root, false));
        while (stack.Count > 0)
        {
            var (node, under) = stack.Pop();
            if (node < 0 || node >= Nodes.Count || moved[node])
                continue;
            moved[node] = under || Nodes[node].Spring != null;
            foreach (var child in Nodes[node].Children)
                stack.Push((child, moved[node]));
        }
        return moved;
    }

    public ModelMaterial MaterialOf(ModelPrimitive primitive) =>
        primitive.Material < 0 ? ModelMaterial.Default : Materials[primitive.Material];

    /// <summary>
    /// Every vertex of the model's meshes where its rest pose puts it, then <paramref name="placement"/>: a skinned mesh's by
    /// its joints at rest as the renderer skins it (glTF ignores a skinned mesh node's own transform), any other's by its node.
    /// </summary>
    public List<Vector3> RestPoints(Matrix4x4 placement) => RestPoints(placement, null);

    /// <summary>
    /// <see cref="RestPoints(Matrix4x4)"/> without the meshes of the nodes <paramref name="meshesLeftOut"/> marks, skinned
    /// or not (a body's pieces a garment takes the place of: GM3 step 18, batch 2c).
    /// </summary>
    public List<Vector3> RestPointsWithout(Matrix4x4 placement, bool[] meshesLeftOut) => RestPoints(placement, null, meshesLeftOut);

    /// <summary>
    /// <see cref="RestPoints(Matrix4x4)"/> without the vertices that follow a node <paramref name="leaveOut"/> marks: a skinned
    /// one with any weight on such a joint, every vertex of a mesh on such a node; and without every mesh on a node
    /// <paramref name="meshesLeftOut"/> marks.
    /// </summary>
    List<Vector3> RestPoints(Matrix4x4 placement, bool[]? leaveOut, bool[]? meshesLeftOut = null)
    {
        var world = WorldMatrices();
        var points = new List<Vector3>();
        for (var n = 0; n < Nodes.Count; n++)
        {
            var node = Nodes[n];
            if (node.Mesh < 0)
                continue;
            var skinned = node.Skin >= 0;
            if (!skinned && leaveOut is { } rigid && rigid[n] || meshesLeftOut is { } hidden && hidden[n])
                continue;
            foreach (var primitive in Meshes[node.Mesh].Primitives)
                for (var v = 0; v < primitive.Positions.Length; v++)
                {
                    var p = primitive.Positions[v];
                    if (skinned && primitive.Influences > 0)
                    {
                        var skin = Skins[node.Skin];
                        var sum = Vector3.Zero;
                        var left = false;
                        for (var k = 0; k < primitive.Influences; k++)
                            if (primitive.Influence(v, k) is var (joint, weight) && weight != 0)
                            {
                                left |= leaveOut is { } chain && chain[skin.Joints[joint]];
                                sum += weight * Vector3.Transform(p, skin.InverseBindMatrices[joint] * world[skin.Joints[joint]]);
                            }
                        if (!left)
                            points.Add(Vector3.Transform(sum, placement));
                    }
                    else
                        points.Add(Vector3.Transform(p, world[n] * placement));
                }
        }
        return points;
    }

    /// <summary>
    /// The lowest point of the model's meshes at rest (glTF's Y, model space; <see cref="RestPoints"/>), or null without a
    /// mesh: a body's is where its soles are, its ground (GM2-P22, "the figure's ground"; <see cref="Statventure.Scene.Actor.Ground"/>).
    /// The vertices a spring chain moves are left out (GM3-P7: weighted to a chain's joints; a tail's lowest point would
    /// lift the figure).
    /// </summary>
    public float? LowestAtRest() => LowestAtRest(SpringMoved());

    /// <summary>
    /// <see cref="LowestAtRest()"/> without what follows a node <paramref name="leaveOut"/> marks (a garment's: its own chains'
    /// and the body's by name, <see cref="Statventure.Animation.Skeleton.SpringMovedOf"/>).
    /// </summary>
    public float? LowestAtRest(bool[] leaveOut)
    {
        float? lowest = null;
        foreach (var point in RestPoints(Matrix4x4.Identity, leaveOut))
            if (lowest is not { } y || point.Y < y)
                lowest = point.Y;
        return lowest;
    }

    /// <summary>
    /// Every node's transform to model space (its local transform after its ancestors'), in
    /// <paramref name="pose"/> where it gives a node's local transform.
    /// </summary>
    public Matrix4x4[] WorldMatrices(ModelPose? pose = null)
    {
        var world = new Matrix4x4[Nodes.Count];
        var stack = new Stack<(int Node, Matrix4x4 Parent)>();
        foreach (var root in Roots)
            stack.Push((root, Matrix4x4.Identity));
        while (stack.Count > 0)
        {
            var (node, parent) = stack.Pop();
            var local = pose != null && pose.TryGet(node, out var posed)
                ? Matrix4x4.CreateScale(posed.Scale) * Matrix4x4.CreateFromQuaternion(posed.Rotation) * Matrix4x4.CreateTranslation(posed.Translation)
                : Nodes[node].Local;
            world[node] = local * parent;
            foreach (var child in Nodes[node].Children)
                stack.Push((child, world[node]));
        }
        return world;
    }
}
