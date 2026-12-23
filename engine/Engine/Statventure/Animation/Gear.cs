using System.Numerics;
using Statventure.Render3D;

namespace Statventure.Animation;

/// <summary>
/// A socket bone of a wearer (Docs/Animation.md, "Gear in detail"): a non-deforming bone named
/// <c>socket.&lt;slot&gt;</c>; an item's origin is its grip and its axes line up with the socket's.
/// Blender's glTF exporter keeps a bone's own axes in its joint node but converts an object's axes
/// to glTF's (x, y, z) → (x, z, −y), so an item parented to a socket in Blender (its axes the bone's)
/// sits in glTF at the socket's world after that conversion is undone: item model space through C⁻¹
/// ((x, y, z) → (x, −z, y)), then the socket's posed world.
/// </summary>
public sealed class Socket
{
    /// <summary>C⁻¹ as a row-vector matrix: glTF object axes back to Blender's, as a bone's axes are.</summary>
    public static readonly Matrix4x4 ObjectAxesToBone = new(
        1, 0, 0, 0,
        0, 0, 1, 0,
        0, -1, 0, 0,
        0, 0, 0, 1);

    public Socket(Skeleton wearer, string name)
    {
        Node = wearer.Find(name);
        if (Node < 0)
            throw new ArgumentException($"the wearer has no socket {name}");
        Name = name;
    }

    public string Name { get; }
    public int Node { get; }

    /// <summary>The item's model-to-world transform: the socket's world in <paramref name="wearerWorld"/> (the wearer's posed node matrices), then the wearer's own transform.</summary>
    public Matrix4x4 ItemTransform(Matrix4x4[] wearerWorld, Matrix4x4 wearerTransform) => ObjectAxesToBone * wearerWorld[Node] * wearerTransform;

    /// <summary>
    /// The item's model-to-world transform at a size (GM3 step 11; Q2: the race's size in the hand, <c>race.itemSize</c>):
    /// the item scaled by <paramref name="scale"/> about its origin, its grip, then placed as <see cref="ItemTransform(Matrix4x4[], Matrix4x4)"/>
    /// places it (Blender: the item's root under the socket scaled so).
    /// </summary>
    public Matrix4x4 ItemTransform(Matrix4x4[] wearerWorld, Matrix4x4 wearerTransform, float scale) =>
        scale == 1 ? ItemTransform(wearerWorld, wearerTransform) : Matrix4x4.CreateScale(scale) * ObjectAxesToBone * wearerWorld[Node] * wearerTransform;
}

/// <summary>
/// A part of a composite item (GM3 step 11; Docs/Animation.md, "Composite items"): its model joined at the node named
/// <see cref="Join"/> of the part <see cref="On"/> (0 the item's own model, the root; k the item's k-th part, an earlier
/// one). The part's model space is that node's, as an object parented to it in Blender: an empty's as it is (glTF
/// converts an object's axes alike), a bone's with glTF's object axes undone first as on a socket
/// (<see cref="Socket.ObjectAxesToBone"/>). It moves with the node, posed (a followed bone, <see cref="ItemFollow"/>), and
/// takes the item's size. <see cref="Aim"/> turns it to point at a node of an earlier part; with
/// <see cref="WhileFollowed"/> it is drawn only while a follow moves the node it is joined at (the arrow on a drawn string).
/// </summary>
public sealed record ItemJoin(ModelData Model, string Join, int On = 0)
{
    public ItemAim? Aim { get; init; }
    public bool WhileFollowed { get; init; }
}

/// <summary>
/// A part turned to point at a node (GM3 step 11; Q83: the arrow's shaft at the rest on the bow's grip): Blender's Damped
/// Track, the least turn about the part's origin, in the world, that points its <see cref="Axis"/> (a direction in its own
/// model space) at the node <see cref="Node"/> of the part <see cref="Part"/> (an earlier one).
/// </summary>
public sealed record ItemAim(int Part, string Node, Vector3 Axis)
{
    /// <summary>The item frame's way along the weapon (Blender's +Y: from the grip to the point, from an arrow's nock to its head) in glTF's model space.</summary>
    public static readonly Vector3 Along = new(0, 0, -1);
}

/// <summary>
/// A node of a composite item's part that follows a socket of the wearer by the wearer's state (GM3-P13: the bow string's
/// nock follows the drawing hand in <c>hold-bow</c> and in <c>bow</c> until its marker <c>shoot</c>): Blender's Copy
/// Location in world space, the node's place only (its turn and size kept), toward the socket's head by a weight
/// (<see cref="WeightAt"/>). <see cref="Clips"/> are the clips it follows in, each with the marker it follows until (null:
/// the whole clip; a marker the clip hasn't: the whole clip too).
/// </summary>
public sealed record ItemFollow(int Part, string Node, Socket Target, IReadOnlyDictionary<string, string?> Clips)
{
    /// <summary>Whether a strip of <paramref name="clip"/> at <paramref name="clipTime"/> follows: a listed clip before its marker's time (at the marker it has let go).</summary>
    public bool Follows(AnimationClip clip, double clipTime)
    {
        if (!Clips.TryGetValue(clip.Name, out var marker))
            return false;
        if (marker is null)
            return true;
        foreach (var e in clip.Events)
            if (e.Name == marker)
                return clipTime < e.Time - AnimationStrip.Epsilon;
        return true;
    }

    /// <summary>
    /// The weight at <paramref name="time"/> of the wearer's stack: 1 where its acting strip follows (<see cref="Follows"/>),
    /// 0 where it doesn't, mixed over the layers as the clips' channels mix (<see cref="AnimationStack.MixAt"/>): a fade
    /// from <c>bow</c> into <c>idle</c> lets go as the fade goes. A layer whose mask leaves the followed socket out has no say.
    /// </summary>
    public double WeightAt(AnimationStack wearer, double time) =>
        wearer.MixAt(time, (strip, clipTime) => Follows(strip.Clip.Clip, clipTime) ? 1 : 0, Target.Node);
}

/// <summary>
/// A composite item's parts placed together (GM3 step 11; Docs/Animation.md, "Composite items"): the root model, then each
/// part joined at its point (<see cref="ItemJoin"/>), its nodes following sockets of the wearer (<see cref="ItemFollow"/>)
/// and aimed (<see cref="ItemAim"/>), in the order Blender evaluates them: a part's place, then its follows, then the
/// parts joined to it.
/// </summary>
public sealed class ItemAssembly
{
    readonly ModelData[] _models;
    readonly ItemJoin?[] _joins;
    readonly int[] _joinNode;
    readonly bool[] _joinBone;
    readonly int[] _aimNode;
    readonly (int Part, int Node, int Target)[] _follows;
    readonly int[][] _shownBy;

    public ItemAssembly(ModelData root, IReadOnlyList<ItemJoin>? parts = null, IReadOnlyList<ItemFollow>? follows = null)
    {
        parts ??= [];
        follows ??= [];
        var count = parts.Count + 1;
        _models = [root, .. parts.Select(p => p.Model)];
        _joins = [null, .. parts];
        _joinNode = new int[count];
        _joinBone = new bool[count];
        _aimNode = new int[count];
        _joinNode[0] = _aimNode[0] = -1;
        for (var k = 1; k < count; k++)
        {
            var join = parts[k - 1];
            if (join.On < 0 || join.On >= k)
                throw new ArgumentException($"the part {k} joins the part {join.On}: a part joins the root (0) or an earlier part");
            _joinNode[k] = NodeOf(join.On, join.Join, $"the part {k}'s join");
            _joinBone[k] = _models[join.On].Skins.Any(s => s.Joints.Contains(_joinNode[k]));
            _aimNode[k] = -1;
            if (join.Aim is { } aim)
            {
                if (aim.Part < 0 || aim.Part >= k)
                    throw new ArgumentException($"the part {k} aims at the part {aim.Part}: a part aims at the root (0) or an earlier part");
                if (aim.Axis.LengthSquared() == 0)
                    throw new ArgumentException($"the part {k}'s aim has no axis");
                _aimNode[k] = NodeOf(aim.Part, aim.Node, $"the part {k}'s aim");
            }
        }
        _follows = new (int, int, int)[follows.Count];
        for (var f = 0; f < follows.Count; f++)
        {
            var follow = follows[f];
            if (follow.Part < 0 || follow.Part >= count)
                throw new ArgumentException($"a follow names the part {follow.Part}: the item has {count}");
            _follows[f] = (follow.Part, NodeOf(follow.Part, follow.Node, "a follow"), follow.Target.Node);
        }
        _shownBy = new int[count][];
        _shownBy[0] = [];
        for (var k = 1; k < count; k++)
        {
            _shownBy[k] = [];
            if (!parts[k - 1].WhileFollowed)
                continue;
            var (on, node) = (parts[k - 1].On, _joinNode[k]);
            _shownBy[k] = [.. Enumerable.Range(0, _follows.Length).Where(f => _follows[f].Part == on && _follows[f].Node == node)];
            if (_shownBy[k].Length == 0)
                throw new ArgumentException($"the part {k} is drawn while its join is followed, and no follow moves {parts[k - 1].Join}");
        }
    }

    /// <summary>The root and its parts.</summary>
    public int Count => _models.Length;

    /// <summary>The model of part <paramref name="part"/> (0 the root).</summary>
    public ModelData ModelOf(int part) => _models[part];

    /// <summary>Whether a follow is on the root's nodes (a garment's parts, placed on its given node worlds, can't have one).</summary>
    public bool FollowsTheRoot => _follows.Any(f => f.Part == 0);

    int NodeOf(int part, string name, string what)
    {
        var nodes = _models[part].Nodes;
        for (var n = 0; n < nodes.Count; n++)
            if (nodes[n].Name == name)
                return n;
        throw new ArgumentException($"{what}: the part {part} has no node \"{name}\"");
    }

    /// <summary>
    /// Every part's place: the root's model-to-world <paramref name="rootTransform"/> (the socket's, at the item's size), its
    /// pose <paramref name="rootPose"/> (its clips' and chains'; the follows on the root are set into it) or its node worlds
    /// <paramref name="rootWorld"/> as given (a garment's, with no follow on the root); each follow toward its socket in
    /// <paramref name="wearerWorld"/> (the wearer's posed node matrices) placed by <paramref name="wearerTransform"/>, by its
    /// weight in <paramref name="weights"/> (<see cref="ItemFollow.WeightAt"/>, in the follows' order).
    /// </summary>
    public ItemPlacement Place(Matrix4x4 rootTransform, ModelPose? rootPose, Matrix4x4[] wearerWorld, Matrix4x4 wearerTransform,
        IReadOnlyList<double>? weights = null, Matrix4x4[]? rootWorld = null)
    {
        if (rootWorld != null && FollowsTheRoot)
            throw new InvalidOperationException("a follow on the root moves its pose: the root's node worlds can't be given");
        if ((weights?.Count ?? 0) != _follows.Length)
            throw new ArgumentException($"{weights?.Count ?? 0} weights for {_follows.Length} follows");
        var placed = new ItemPlacement(Count);
        for (var k = 0; k < Count; k++)
        {
            if (k == 0)
            {
                placed.Transforms[0] = rootTransform;
                placed.Poses[0] = rootPose;
                placed.Worlds[0] = rootWorld ?? _models[0].WorldMatrices(rootPose);
            }
            else
            {
                var on = _joins[k]!.On;
                var join = placed.Worlds[on][_joinNode[k]];
                var transform = (_joinBone[k] ? Socket.ObjectAxesToBone * join : join) * placed.Transforms[on];
                if (_aimNode[k] >= 0)
                {
                    var aim = _joins[k]!.Aim!;
                    var target = (placed.Worlds[aim.Part][_aimNode[k]] * placed.Transforms[aim.Part]).Translation;
                    transform = DampedTrack(transform, aim.Axis, target);
                }
                placed.Transforms[k] = transform;
                placed.Worlds[k] = _models[k].WorldMatrices();
            }
            for (var f = 0; f < _follows.Length; f++)
                if (_follows[f].Part == k && weights![f] > 0)
                    Follow(placed, k, _follows[f].Node, (wearerWorld[_follows[f].Target] * wearerTransform).Translation, weights[f]);
            placed.Shown[k] = _shownBy[k].Length == 0 || _shownBy[k].Any(f => weights![f] > 0);
        }
        return placed;
    }

    /// <summary>
    /// Blender's Copy Location (world space, location only) at <paramref name="weight"/>: the node's world place moved that
    /// far toward <paramref name="target"/> (Blender mixes the constrained matrix in by the influence: the turn and size are
    /// the same, the place mixed), set into the part's pose as its local translation under its parent, and the part's node
    /// worlds made again.
    /// </summary>
    void Follow(ItemPlacement placed, int part, int node, Vector3 target, double weight)
    {
        var model = _models[part];
        var world = placed.Worlds[part];
        var transform = placed.Transforms[part];
        var parent = model.Nodes[node].Parent;
        var under = (parent >= 0 ? world[parent] : Matrix4x4.Identity) * transform;
        var from = (world[node] * transform).Translation;
        var w = (float)weight;
        var place = from * (1 - w) + target * w;
        Matrix4x4.Invert(under, out var back);
        var pose = placed.Poses[part] ??= new ModelPose();
        var rest = model.Nodes[node];
        var (_, rotation, scale) = pose.TryGet(node, out var set) ? set : (rest.Translation, rest.Rotation, rest.Scale);
        pose.Set(node, Vector3.Transform(place, back), rotation, scale);
        placed.Worlds[part] = model.WorldMatrices(pose);
    }

    /// <summary>
    /// Blender's Damped Track (damptrack_do_transform): the axis's direction in the world, the way to the target from the
    /// origin, and the least turn between them (about their cross product, by the angle between them) put after the
    /// transform's turn and size, its origin kept. Pointing straight away, half a turn about the cross product of the axis
    /// with the transform's next axis (after X Y, after Y Z, after Z −X), as Blender resolves it.
    /// </summary>
    public static Matrix4x4 DampedTrack(Matrix4x4 transform, Vector3 axis, Vector3 target)
    {
        var origin = transform.Translation;
        var to = target - origin;
        if (to.LengthSquared() == 0)
            return transform;
        to = Vector3.Normalize(to);
        var now = Vector3.TransformNormal(axis, transform);
        now = now.LengthSquared() == 0 ? Vector3.Normalize(axis) : Vector3.Normalize(now);
        var cross = Vector3.Cross(now, to);
        var angle = MathF.Acos(Math.Clamp(Vector3.Dot(now, to), -1, 1));
        Quaternion turn;
        if (cross.Length() < 1.1920929e-7f)
        {
            if (angle < MathF.PI - 0.01f)
                return transform;
            var next = Math.Abs(axis.X) > 0 ? Vector3.UnitY : Math.Abs(axis.Y) > 0 ? Vector3.UnitZ : -Vector3.UnitX;
            var about = Vector3.Cross(now, Vector3.TransformNormal(next, transform));
            if (about.LengthSquared() == 0)
                return transform;
            turn = Quaternion.CreateFromAxisAngle(Vector3.Normalize(about), MathF.PI);
        }
        else
            turn = Quaternion.CreateFromAxisAngle(Vector3.Normalize(cross), angle);
        var turned = transform with { M41 = 0, M42 = 0, M43 = 0 };
        turned *= Matrix4x4.CreateFromQuaternion(turn);
        turned.Translation = origin;
        return turned;
    }
}

/// <summary>A composite item's parts as <see cref="ItemAssembly.Place"/> left them: each part's model-to-world transform, its pose (null: at rest), its node worlds in its model space, and whether it is drawn.</summary>
public sealed class ItemPlacement(int count)
{
    public Matrix4x4[] Transforms { get; } = new Matrix4x4[count];
    public ModelPose?[] Poses { get; } = new ModelPose?[count];
    public Matrix4x4[][] Worlds { get; } = new Matrix4x4[count][];
    public bool[] Shown { get; } = new bool[count];
}

/// <summary>
/// Clothing skinned to a wearer's skeleton by bone names, deformed as Blender's Armature modifier
/// deforms a mesh bound to the wearer's armature (MOD_armature, armature_deform.cc): each joint moves
/// as the wearer's bone of its name moves from the wearer's rest to its pose (the deformation
/// rest⁻¹ · posed in model space), applied to the garment where it was made. On the body it was made
/// on this is glTF's skinning; on another body the garment doesn't refit (garments are made per body
/// type). Joints the wearer lacks stay at the garment's rest.
/// </summary>
public sealed class Garment
{
    readonly int[] _wearerNode;
    readonly Matrix4x4[] _rest;

    public Garment(ModelData clothing, Skeleton wearer)
    {
        Clothing = clothing;
        var joints = clothing.Skins.SelectMany(s => s.Joints).ToHashSet();
        _wearerNode = clothing.Nodes.Select((n, i) => joints.Contains(i) ? wearer.Find(n.Name) : -1).ToArray();
        _rest = clothing.WorldMatrices();
    }

    public ModelData Clothing { get; }

    /// <summary>The wearer's node a garment's joint follows by name, or −1 (a node that isn't a joint, or a name the wearer hasn't).</summary>
    public int WearerNodeOf(int node) => _wearerNode[node];

    /// <summary>
    /// The garment's node world matrices for the wearer's pose: a joint matched by name at its rest
    /// world times the wearer bone's deformation; any other node by the hierarchy over them, at its local transform in
    /// <paramref name="own"/> where that gives one (the garment's own spring chains, GM3-P8: Docs/Animation.md, "Spring
    /// bones"), else at rest.
    /// </summary>
    public Matrix4x4[] WorldMatrices(Matrix4x4[] wearerRest, Matrix4x4[] wearerPosed, ModelPose? own = null)
    {
        var nodes = Clothing.Nodes;
        var world = new Matrix4x4[nodes.Count];
        var stack = new Stack<(int Node, Matrix4x4 Parent)>();
        foreach (var root in Clothing.Roots)
            stack.Push((root, Matrix4x4.Identity));
        while (stack.Count > 0)
        {
            var (node, parent) = stack.Pop();
            var w = _wearerNode[node];
            if (w >= 0)
            {
                Matrix4x4.Invert(wearerRest[w], out var inverse);
                world[node] = _rest[node] * (inverse * wearerPosed[w]);
            }
            else if (own != null && own.TryGet(node, out var local))
                world[node] = Matrix4x4.CreateScale(local.Scale) * Matrix4x4.CreateFromQuaternion(local.Rotation) * Matrix4x4.CreateTranslation(local.Translation) * parent;
            else
                world[node] = nodes[node].Local * parent;
            foreach (var child in nodes[node].Children)
                stack.Push((child, world[node]));
        }
        return world;
    }
}

/// <summary>
/// An item's own clips played with its wearer's state machine (Docs/Animation.md, "Gear in
/// detail"): the item mirrors each machine layer; whenever the wearer's layer has a state's entry,
/// the item has one with the same fade, playing its own clip of the state's name on the same clock
/// (start, speed and looping as the wearer's strip), or nothing when it has no such clip.
/// </summary>
public sealed class ItemAnimation
{
    readonly StateMachine _wearer;
    readonly Dictionary<string, ClipBinding> _clips;
    readonly (string Name, BlendMode Mode, FadeLayer Fades)[] _layers;
    readonly Dictionary<FadeEntry, FadeEntry> _mirror = [];
    readonly PoseBuffer _buffer;

    public ItemAnimation(ModelData item, StateMachine wearer)
    {
        _wearer = wearer;
        Skeleton = new Skeleton(item);
        _clips = AnimationClip.AllOf(item).ToDictionary(c => c.Name, c => new ClipBinding(c, Skeleton));
        Stack = new AnimationStack(Skeleton);
        _layers = wearer.Definition.Layers.Select(l => (l.Name, l.Mode, new FadeLayer())).ToArray();
        foreach (var (_, _, fades) in _layers)
            Stack.Layers.Add(fades);
        _buffer = new PoseBuffer(Skeleton);
    }

    public Skeleton Skeleton { get; }
    public AnimationStack Stack { get; }

    /// <summary>The item's pose at <paramref name="time"/> (the wearer's animator's clock), after bringing its layers in step with the wearer's.</summary>
    public ModelPose Pose(double time, ModelPose? into = null)
    {
        Evaluate(time, _buffer);
        return _buffer.ToPose(into);
    }

    /// <summary>The item's channels at <paramref name="time"/> into <paramref name="into"/>.</summary>
    public void Evaluate(double time, PoseBuffer into)
    {
        Sync();
        Stack.Evaluate(time, into);
    }

    void Sync()
    {
        var alive = new HashSet<FadeEntry>();
        foreach (var (name, mode, fades) in _layers)
        {
            fades.Entries.Clear();
            foreach (var entry in _wearer.FadesOf(name).Entries)
            {
                alive.Add(entry);
                if (!_mirror.TryGetValue(entry, out var mirrored))
                {
                    var clip = _clips.GetValueOrDefault(_wearer.StateNameOf(entry));
                    var strip = clip == null ? null : new AnimationStrip(clip) { Mode = mode, Extrapolation = Extrapolation.Hold };
                    _mirror[entry] = mirrored = new FadeEntry(strip, entry.FadeStart, entry.FadeDuration);
                }
                if (mirrored.Strip is { } own)
                {
                    // On the wearer's clock: its strip's start, speed (re-timed by a speed parameter)
                    // and looping; an empty wearer state has none, so the item's starts with the fade.
                    own.Start = entry.Strip?.Start ?? entry.FadeStart;
                    own.Scale = entry.Strip?.Scale ?? 1;
                    own.Repeat = entry.Strip?.Repeat ?? 1;
                }
                fades.Entries.Add(mirrored);
            }
        }
        foreach (var gone in _mirror.Keys.Where(k => !alive.Contains(k)).ToList())
            _mirror.Remove(gone);
    }
}
