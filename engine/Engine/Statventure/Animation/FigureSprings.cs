using System.Numerics;
using Statventure.Render3D;

namespace Statventure.Animation;

/// <summary>
/// A figure's spring chains and what it wears, on the scene's clock (Docs/Animation.md, "Spring bones"; GM3-P2–GM3-P10,
/// GM3-P39–GM3-P43): the body's chains and each worn model's own (their roots hung from the body's bones by name, through
/// <see cref="Garment"/>'s seam), meeting the body's colliders of the groups they name and the figure's ground. The
/// actor gives it its pose each frame (<see cref="Update"/>): the chains step at a fixed 1/60 s with the time carried
/// between frames (at most <see cref="MostSteps"/> a frame, a longer gap dropping the rest), the body between this frame
/// and the last taken as moving evenly (each step at its time: GM3-P42); a figure moved or turned faster than
/// <see cref="CarrySpeed"/> or <see cref="CarryTurns"/> carries its chains along (GM3-P40); after a jump of the clips'
/// clock and for a chain met for the first time the last second is replayed (GM3-P5, GM3-P43); the turns drawn are the
/// last two steps' blended by the time left over (GM3-P41), never fed back into the state.
/// </summary>
public sealed class FigureSprings
{
    /// <summary>The fixed step (GM3-P3).</summary>
    public const double Step = 1.0 / 60;

    /// <summary>The most steps one frame takes (GM3-P3): a longer gap drops the rest of its time.</summary>
    public const int MostSteps = 6;

    /// <summary>How long a jump or a chain met for the first time is replayed (GM3-P5, GM3-P43).</summary>
    public const double ReplaySeconds = 1;

    /// <summary>
    /// How fast the figure's node may move (metres a second) before its chains are carried rather than swung (GM3-P40): a
    /// value to tune when battles move figures (GM5).
    /// </summary>
    public const double CarrySpeed = 15;

    /// <summary>How fast the figure's node may turn (turns a second) before its chains are carried (GM3-P40; tuned at GM5).</summary>
    public const double CarryTurns = 2;

    /// <summary>A chain whose every tail moved less than this in its last step (metres) has settled: it no longer asks for a redraw.</summary>
    public const double SettledMove = 1e-6;

    /// <summary>The frame's step count is floored with this much of a step to spare: a clock that adds 1/60 a frame steps once a frame.</summary>
    const double StepSlack = 1e-9;

    sealed class Chain
    {
        public required ModelData Owner { get; init; }
        public Garment? Garment { get; init; }
        public required int Root { get; init; }
        public required int[] Joints { get; init; }
        public required SpringSolver Solver { get; init; }
        public double Leftover { get; set; }
        public bool Started { get; set; }
        public Quaternion[] Shown { get; set; } = [];
    }

    readonly ModelData _body;
    readonly Matrix4x4[] _bodyRest;
    readonly (ModelData Model, Garment Garment)[] _worn;
    readonly List<(ModelData? Model, int Node)> _slots = [(null, -1)];
    readonly List<SpringColliderSetup> _colliders = [];
    readonly List<Chain> _chains = [];
    DAffine[] _before = [];
    DAffine _figureBefore = DAffine.Identity;
    bool _started;
    int _seeks;

    /// <summary>
    /// The springs of <paramref name="body"/> wearing <paramref name="worn"/>, their numbers from <paramref name="presets"/> (by
    /// name, <see cref="SpringPreset.LoadAll"/>); the chains <paramref name="before"/> had (the same model's same root) keep
    /// their state, the others are replayed when first updated (GM3-P43). An <see cref="ArgumentException"/> when a chain names
    /// a preset the presets haven't, or a worn chain hangs from a bone the body's springs move.
    /// </summary>
    public FigureSprings(ModelData body, IReadOnlyList<(ModelData Model, Garment Garment)> worn, IReadOnlyDictionary<string, SpringPreset> presets,
        FigureSprings? before = null)
    {
        _body = body;
        _bodyRest = body.WorldMatrices();
        _worn = [.. worn];
        // Slot 0 is the figure's node (the ground); the others are the nodes whose worlds the chains and colliders hang from.
        var colliders = _colliders;
        var groups = new Dictionary<string, List<int>>(StringComparer.Ordinal);
        for (var n = 0; n < body.Nodes.Count; n++)
            if (body.Nodes[n].Collider is { } collider)
            {
                var shape = collider.Shape == ColliderShape.Sphere ? SpringShape.Sphere : SpringShape.Capsule;
                colliders.Add(new(shape, SlotOf(body, n), DVector3.From(collider.Offset), DVector3.From(collider.Tail), collider.Radius));
                (groups.TryGetValue(collider.Group, out var list) ? list : groups[collider.Group] = []).Add(colliders.Count - 1);
            }
        var ground = -1;
        var bodyMoved = body.SpringMoved();
        foreach (var (root, joints, tail) in body.SpringChains())
            Add(body, null, root, joints, tail, body.Nodes[root].Parent);
        foreach (var (model, garment) in _worn)
            foreach (var (root, joints, tail) in model.SpringChains())
            {
                // A worn chain whose root the body has follows the body's bone of its name: it is the body's to move.
                if (garment.WearerNodeOf(root) >= 0)
                    continue;
                var parent = model.Nodes[root].Parent;
                if (parent >= 0 && garment.WearerNodeOf(parent) is var wearer && wearer >= 0 && bodyMoved[wearer])
                    throw new ArgumentException($"the worn model's spring chain at {model.Nodes[root].Name} hangs from {model.Nodes[parent].Name}, which the body's springs move");
                Add(model, garment, root, joints, tail, parent);
            }
        _before = new DAffine[_slots.Count];
        if (before != null)
        {
            _started = before._started;
            _seeks = before._seeks;
            _figureBefore = before._figureBefore;
            for (var s = 0; s < _slots.Count; s++)
            {
                var old = before._slots.IndexOf(_slots[s]);
                _before[s] = old >= 0 ? before._before[old] : DAffine.Identity;
            }
            foreach (var chain in _chains)
                if (before._chains.FirstOrDefault(c => c.Owner == chain.Owner && c.Root == chain.Root && c.Started) is { } kept)
                {
                    chain.Solver.CopyStateFrom(kept.Solver);
                    chain.Leftover = kept.Leftover;
                    chain.Started = true;
                    chain.Shown = kept.Shown;
                }
        }

        void Add(ModelData model, Garment? garment, int root, int[] joints, int tail, int parent)
        {
            var spring = model.Nodes[root].Spring!;
            if (!presets.TryGetValue(spring.Preset, out var preset))
                throw new ArgumentException($"the spring chain at {model.Nodes[root].Name} names the preset {spring.Preset}, which the data hasn't (data/springs/{spring.Preset})");
            var met = new List<int>();
            foreach (var group in spring.Colliders)
                if (group == ModelSpring.Ground)
                {
                    if (ground < 0)
                    {
                        colliders.Add(new(SpringShape.Plane, 0, DVector3.Zero, new(0, 1, 0), 0));
                        ground = colliders.Count - 1;
                    }
                    met.Add(ground);
                }
                else if (groups.TryGetValue(group, out var list))
                    met.AddRange(list);
            var slot = SlotOf(model, parent);
            var setups = new SpringJointSetup[joints.Length];
            for (var j = 0; j < joints.Length; j++)
            {
                var node = model.Nodes[joints[j]];
                var child = j + 1 < joints.Length ? joints[j + 1] : tail;
                setups[j] = new SpringJointSetup
                {
                    Parent = j - 1,
                    Slot = j == 0 ? slot : -1,
                    Translation = DVector3.From(node.Translation),
                    Rotation = DQuaternion.From(node.Rotation).Normalized(),
                    Scale = DVector3.From(node.Scale),
                    Tail = DVector3.From(model.Nodes[child].Translation),
                    Stiffness = preset.Stiffness,
                    GravityPower = preset.GravityPower,
                    Gravity = preset.Gravity,
                    Drag = preset.Drag,
                    HitRadius = preset.HitRadius,
                    Colliders = met,
                    // The limit's kind and turn are the model's, its angle the preset's (GM3-P47).
                    Limit = node.Limit is { } limit
                        ? new SpringLimit
                        {
                            Shape = limit.Shape == LimitShape.Cone ? SpringLimitShape.Cone : SpringLimitShape.Hinge,
                            Rotation = DQuaternion.From(limit.Rotation).Normalized(),
                            Angle = preset.LimitRadians,
                        }
                        : null,
                };
            }
            _chains.Add(new Chain { Owner = model, Garment = garment, Root = root, Joints = joints, Solver = new SpringSolver(setups, colliders) });
        }
    }

    int SlotOf(ModelData model, int node)
    {
        var index = _slots.IndexOf((model, node));
        if (index >= 0)
            return index;
        _slots.Add((model, node));
        return _slots.Count - 1;
    }

    /// <summary>
    /// What the chains' and colliders' slots are, in order: the figure's node first (model null, node −1), then each a node
    /// of the body or of a worn model (<see cref="SpringJointSetup.Slot"/>, <see cref="SpringColliderSetup.Slot"/>).
    /// </summary>
    public IReadOnlyList<(ModelData? Model, int Node)> Slots => _slots;

    /// <summary>The colliders the chains meet (the body's, then the ground's plane if a chain names it).</summary>
    public IReadOnlyList<SpringColliderSetup> Colliders => _colliders;

    /// <summary>Whether it has no chain (nothing to step).</summary>
    public bool IsEmpty => _chains.Count == 0;

    /// <summary>The chains, each its owner (the body or a worn model), its root, its joints and its solver (for tests and measures).</summary>
    public IEnumerable<(ModelData Owner, int Root, IReadOnlyList<int> Joints, SpringSolver Solver)> Chains =>
        _chains.Select(c => (c.Owner, c.Root, (IReadOnlyList<int>)c.Joints, c.Solver));

    /// <summary>
    /// Brings the chains up to the frame: <paramref name="seconds"/> of the scene's clock since the last update (its frame's
    /// time at its pace), the clips' clock at <paramref name="time"/> having jumped <paramref name="seeks"/> times
    /// (<see cref="Animator.Seeks"/>), the figure's node at <paramref name="figure"/>, its model space at
    /// <paramref name="placement"/>, posed as <paramref name="now"/>; <paramref name="poseAt"/> gives the pose at an earlier
    /// time of the clips' clock (for a replay). Whether what it draws changed (a chain not yet settled moved, or was
    /// replayed or carried).
    /// </summary>
    public bool Update(double seconds, double time, int seeks, Matrix4x4 figure, Matrix4x4 placement, ModelPose now, Func<double, ModelPose> poseAt)
    {
        var figureNow = DAffine.From(figure);
        var place = DAffine.From(placement);
        var slots = SlotsOf(now, place, figureNow);
        var changed = false;
        if (!_started || seeks != _seeks)
        {
            Replay(_chains, time, slots, place, figureNow, poseAt);
            changed = true;
        }
        else
        {
            var fresh = _chains.Where(c => !c.Started).ToList();
            if (fresh.Count > 0)
            {
                Replay(fresh, time, slots, place, figureNow, poseAt);
                changed = true;
            }
            if (Moved(_figureBefore, figureNow, seconds))
            {
                // Carried (GM3-P40): the tails, and the body's last frame, moved with the figure; what is left is the clips' motion.
                var jump = figureNow * _figureBefore.Inverse();
                foreach (var chain in _chains.Except(fresh))
                    chain.Solver.Carry(jump);
                for (var s = 0; s < _before.Length; s++)
                    _before[s] = jump * _before[s];
                changed = true;
            }
            if (seconds > 0)
            {
                var between = new Between(_before, slots);
                foreach (var chain in _chains.Except(fresh))
                {
                    StepChain(chain, seconds, between);
                    changed |= chain.Solver.LargestMove >= SettledMove;
                }
            }
        }
        _before = slots;
        _figureBefore = figureNow;
        _seeks = seeks;
        _started = true;
        foreach (var chain in _chains)
            if (changed || chain.Shown.Length == 0)
                chain.Shown = Shown(chain);
        return changed;
    }

    /// <summary>
    /// Sets the body's chain joints' drawn turns into <paramref name="body"/> (their place and size their rest's) and gives
    /// each worn model's (for <see cref="Garment.WorldMatrices"/>).
    /// </summary>
    public IReadOnlyDictionary<Garment, ModelPose> Apply(ModelPose body)
    {
        var worn = new Dictionary<Garment, ModelPose>();
        foreach (var chain in _chains)
        {
            if (chain.Shown.Length == 0)
                continue;
            var pose = chain.Garment is { } garment ? worn.TryGetValue(garment, out var own) ? own : worn[garment] = new ModelPose() : body;
            for (var j = 0; j < chain.Joints.Length; j++)
            {
                var node = chain.Owner.Nodes[chain.Joints[j]];
                pose.Set(chain.Joints[j], node.Translation, chain.Shown[j], node.Scale);
            }
        }
        return worn;
    }

    /// <summary>The drawn turns: the last two steps' blended by the time left over (GM3-P41: at most a step behind).</summary>
    static Quaternion[] Shown(Chain chain)
    {
        var shown = new Quaternion[chain.Joints.Length];
        var t = chain.Leftover / Step;
        for (var j = 0; j < shown.Length; j++)
            shown[j] = chain.Solver.PreviousRotation(j).Nlerp(chain.Solver.Rotation(j), t).ToSingle();
        return shown;
    }

    /// <summary>Whether the figure's node moved or turned faster than the chains swing with (GM3-P40); with no time passed, any move.</summary>
    static bool Moved(DAffine before, DAffine now, double seconds)
    {
        if (before == now)
            return false;
        var distance = (now.T - before.T).Length;
        var (_, from, _) = before.Decompose();
        var (_, to, _) = now.Decompose();
        var cosine = Math.Min(1, Math.Abs(from.Normalized().Dot(to.Normalized())));
        if (seconds <= 0)
            return distance > 0 || cosine < 1;
        var angle = 2 * Math.Acos(cosine);
        return distance > CarrySpeed * seconds || angle > CarryTurns * 2 * Math.PI * seconds;
    }

    /// <summary>
    /// The chain's steps in a frame of <paramref name="seconds"/>: one at each 1/60 s since its last, the body at each step's
    /// time between the frame before and this one (GM3-P42), at most <see cref="MostSteps"/> (then the last ones, ending now).
    /// </summary>
    static void StepChain(Chain chain, double seconds, Between between)
    {
        var total = chain.Leftover + seconds;
        var count = (int)Math.Floor(total / Step + StepSlack);
        if (count > MostSteps)
        {
            for (var k = 1; k <= MostSteps; k++)
                chain.Solver.Step(between.At(1 - (MostSteps - k) * Step / seconds), Step);
            chain.Leftover = 0;
            return;
        }
        for (var k = 1; k <= count; k++)
            chain.Solver.Step(between.At((k * Step - chain.Leftover) / seconds), Step);
        chain.Leftover = Math.Max(0, total - count * Step);
    }

    /// <summary>
    /// Every chain in <paramref name="chains"/> at rest a second before <paramref name="time"/>, then stepped through that
    /// second with the pose at each step's time (GM3-P5, GM3-P43), the figure where it is now.
    /// </summary>
    void Replay(List<Chain> chains, double time, DAffine[] slotsNow, DAffine place, DAffine figure, Func<double, ModelPose> poseAt)
    {
        var steps = (int)Math.Round(ReplaySeconds / Step);
        var start = time - ReplaySeconds;
        var first = SlotsOf(poseAt(start), place, figure);
        foreach (var chain in chains)
            chain.Solver.Reset(first);
        for (var k = 1; k <= steps; k++)
        {
            var slots = k == steps ? slotsNow : SlotsOf(poseAt(start + k * Step), place, figure);
            foreach (var chain in chains)
                chain.Solver.Step(slots, Step);
        }
        foreach (var chain in chains)
        {
            chain.Leftover = 0;
            chain.Started = true;
        }
    }

    /// <summary>The slots' worlds for a pose of the body: the figure's node, then each node a chain or collider hangs from, placed.</summary>
    DAffine[] SlotsOf(ModelPose pose, DAffine place, DAffine figure)
    {
        var slots = new DAffine[_slots.Count];
        slots[0] = figure;
        Matrix4x4[]? body = null;
        var worn = new Dictionary<ModelData, Matrix4x4[]>();
        for (var s = 1; s < slots.Length; s++)
        {
            var (model, node) = _slots[s];
            if (node < 0)
            {
                slots[s] = place;
                continue;
            }
            body ??= _body.WorldMatrices(pose);
            Matrix4x4[] world;
            if (model == _body)
                world = body;
            else if (!worn.TryGetValue(model!, out world!))
                worn[model!] = world = _worn.First(w => w.Model == model).Garment.WorldMatrices(_bodyRest, body);
            slots[s] = place * DAffine.From(world[node]);
        }
        return slots;
    }

    /// <summary>
    /// The slots between the frame before and this one: each node's place, turn and size mixed by the fraction of the frame
    /// (each fraction's worked out once: the chains that started together step at the same times).
    /// </summary>
    sealed class Between
    {
        readonly DAffine[] _before, _now;
        readonly (DVector3 T, DQuaternion R, DVector3 S)[] _from, _to;
        readonly Dictionary<double, DAffine[]> _at = [];

        public Between(DAffine[] before, DAffine[] now)
        {
            (_before, _now) = (before, now);
            _from = [.. before.Select(m => m.Decompose())];
            _to = [.. now.Select(m => m.Decompose())];
        }

        public DAffine[] At(double fraction)
        {
            if (_at.TryGetValue(fraction, out var known))
                return known;
            var slots = _at[fraction] = new DAffine[_now.Length];
            for (var s = 0; s < slots.Length; s++)
            {
                if (fraction >= 1 || _before[s] == _now[s])
                    slots[s] = _now[s];
                else if (fraction <= 0)
                    slots[s] = _before[s];
                else
                    slots[s] = DAffine.Compose(_from[s].T.Lerp(_to[s].T, fraction), _from[s].R.Nlerp(_to[s].R, fraction), _from[s].S.Lerp(_to[s].S, fraction));
            }
            return slots;
        }
    }
}
