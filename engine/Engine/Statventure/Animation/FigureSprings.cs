using System.Numerics;
using Statventure.Render3D;

namespace Statventure.Animation;

/// <summary>
/// A figure's spring chains and what it wears, on the scene's clock (Docs/Animation.md, "Spring bones"; GM3-P2–GM3-P10,
/// GM3-P39–GM3-P43): the body's chains, each worn model's own (their roots hung from the body's bones by name, through
/// <see cref="Garment"/>'s seam) and each held item's own (GM3 step 5: a flail's chain, hung from the item's node as the
/// item hangs on its socket, <see cref="HeldItem"/>), meeting the body's colliders of the groups they name and the
/// figure's ground. The
/// actor gives it its pose each frame (<see cref="Update"/>): the chains step at a fixed 1/60 s, each step in
/// <see cref="Parts"/> parts (GM3-P65), with the time carried between frames (at most <see cref="MostSteps"/> a frame, a longer gap dropping the rest), the body between this frame
/// and the last taken as moving evenly (each step at its time: GM3-P42); a figure moved or turned faster than
/// <see cref="CarrySpeed"/> or <see cref="CarryTurns"/> carries its chains along (GM3-P40); after a jump of the clips'
/// clock and for a chain met for the first time the last <see cref="ReplaySeconds"/> are replayed (GM3-P5, GM3-P43); the
/// turns drawn are the
/// last two steps' blended by the time left over (GM3-P41), never fed back into the state.
/// </summary>
public sealed class FigureSprings
{
    /// <summary>The fixed step (GM3-P3).</summary>
    public const double Step = 1.0 / 60;

    /// <summary>The most steps one frame takes (GM3-P3): a longer gap drops the rest of its time.</summary>
    public const int MostSteps = 6;

    /// <summary>
    /// How long a jump or a chain met for the first time is replayed (GM3-P5, GM3-P43): 1.25 s since the steps are taken in
    /// two parts (GM3-P5's amendment, 2026-12-11): they settle more slowly than whole steps, and a second left a far pose's
    /// chains swinging past GM3-P61's bound (1.7 mm a frame).
    /// </summary>
    public const double ReplaySeconds = 1.25;

    /// <summary>
    /// How long of a replay the body takes to come from its rest, where its garments were made to fit it, into the
    /// clips' pose (GM3-P61, 2026-12-06): a leg in a wide stance meets a skirt from inside and pushes it out, rather than
    /// starting through it. A quarter second, so the chains have settled from it by the replay's end (in a far pose under
    /// 1 mm a frame and 2 mm over the next half second; half a second left 4.4 mm).
    /// </summary>
    public const double RiseSeconds = 0.25;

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
        /// <summary>The held item it is one of (its index in the items given), or −1.</summary>
        public int Item { get; init; } = -1;
        public required int Root { get; init; }
        public required int[] Joints { get; init; }
        public required SpringSolver Solver { get; init; }
        public double Leftover { get; set; }
        public bool Started { get; set; }
        public Quaternion[] Shown { get; set; } = [];
        /// <summary>The slots' worlds its last step ended at (null when it was kept from springs before and hasn't stepped since).</summary>
        public DAffine[]? Last { get; set; }
        /// <summary>The ties it is held by with its garment's other chains (GM3-P66), or null.</summary>
        public SpringTies? Ties { get; set; }
    }

    /// <summary>
    /// The chains as they step (GM3-P66): a garment's chains tied together, directly or through others, one unit stepped a
    /// joint at a time across them by their ties; every other chain a unit of its own. A unit's chains share their clock
    /// (their time left over, whether they started, their last step's slots).
    /// </summary>
    readonly List<(Chain[] Chains, SpringTies? Ties)> _units = [];

    /// <summary>
    /// The parts each step is taken in (GM3-P65, the user's Q43): two, so the chains move as at 120 Hz, the second part
    /// with the slots at the step's end, the first with the body halfway from the last step's (the solver keeps a tail's
    /// drag and pull the same per second: <see cref="SpringSolver.Step(ReadOnlySpan{DAffine}, double, int)"/>).
    /// </summary>
    public const int Parts = 2;

    /// <summary>The slots between a step's start and end for its parts, worked out once for the chains that step together (cleared each update).</summary>
    readonly Dictionary<(DAffine[] From, DAffine[] To), Between> _partsOf = [];

    readonly ModelData _body;
    readonly Matrix4x4[] _bodyRest;
    readonly (ModelData Model, Garment Garment)[] _worn;
    readonly HeldItem[] _held;
    readonly List<(ModelData? Model, int Node, int Item)> _slots = [(null, -1, -1)];
    readonly List<SpringColliderSetup> _colliders = [];
    readonly List<Chain> _chains = [];
    DAffine[] _before = [];
    DAffine _figureBefore = DAffine.Identity;
    bool _started;
    int _seeks;

    /// <summary>
    /// The springs of <paramref name="body"/> wearing <paramref name="worn"/> and holding <paramref name="held"/>, their numbers
    /// from <paramref name="presets"/> (by name, <see cref="SpringPreset.LoadAll"/>); the chains <paramref name="before"/> had
    /// (the same model's same root, an item's in the same place of the items) keep their state, the others are replayed when
    /// first updated (GM3-P43). An <see cref="ArgumentException"/> when a chain names a preset the presets haven't, a worn
    /// chain hangs from a bone the body's springs move, or an item with a chain hangs on such a bone.
    /// </summary>
    public FigureSprings(ModelData body, IReadOnlyList<(ModelData Model, Garment Garment)> worn, IReadOnlyDictionary<string, SpringPreset> presets,
        FigureSprings? before = null, IReadOnlyList<HeldItem>? held = null)
    {
        _body = body;
        _bodyRest = body.WorldMatrices();
        _worn = [.. worn];
        _held = [.. held ?? []];
        // Slot 0 is the figure's node (the ground); the others are the nodes whose worlds the chains and colliders hang from.
        var colliders = _colliders;
        var groups = new Dictionary<string, List<int>>(StringComparer.Ordinal);
        for (var n = 0; n < body.Nodes.Count; n++)
            foreach (var collider in body.Nodes[n].Colliders)
            {
                var shape = collider.Shape == ColliderShape.Sphere ? SpringShape.Sphere : SpringShape.Capsule;
                colliders.Add(new(shape, SlotOf(body, n, -1), DVector3.From(collider.Offset), DVector3.From(collider.Tail), collider.Radius));
                (groups.TryGetValue(collider.Group, out var list) ? list : groups[collider.Group] = []).Add(colliders.Count - 1);
            }
        var ground = -1;
        var bodyMoved = body.SpringMoved();
        foreach (var (root, joints, tail) in body.SpringChains())
            Add(body, null, -1, root, joints, tail, body.Nodes[root].Parent);
        foreach (var (model, garment) in _worn)
            foreach (var (root, joints, tail) in model.SpringChains())
            {
                // A worn chain whose root the body has follows the body's bone of its name: it is the body's to move.
                if (garment.WearerNodeOf(root) >= 0)
                    continue;
                var parent = model.Nodes[root].Parent;
                if (parent >= 0 && garment.WearerNodeOf(parent) is var wearer && wearer >= 0 && bodyMoved[wearer])
                    throw new ArgumentException($"the worn model's spring chain at {model.Nodes[root].Name} hangs from {model.Nodes[parent].Name}, which the body's springs move");
                Add(model, garment, -1, root, joints, tail, parent);
            }
        // A held item's chains hang from its own nodes (or its model space), which follow its socket (GM3 step 5).
        for (var i = 0; i < _held.Length; i++)
        {
            var item = _held[i].Model;
            var chains = item.SpringChains();
            if (chains.Count > 0 && bodyMoved[_held[i].Socket.Node])
                throw new ArgumentException($"the held item with a spring chain at {item.Nodes[chains[0].Root].Name} hangs on {_held[i].Socket.Name}, which the body's springs move");
            foreach (var (root, joints, tail) in chains)
                Add(item, null, i, root, joints, tail, item.Nodes[root].Parent);
        }
        // The ties (GM3-P66, the user's Q44): each neighbour a chain names, the chain its model starts at the node of that
        // name; the chains tied together, directly or through others, one unit.
        var leader = Enumerable.Range(0, _chains.Count).ToArray();
        int Lead(int c)
        {
            while (leader[c] != c)
                c = leader[c] = leader[leader[c]];
            return c;
        }
        var pairs = new List<(int A, int B)>();
        for (var c = 0; c < _chains.Count; c++)
        {
            var chain = _chains[c];
            foreach (var name in chain.Owner.Nodes[chain.Root].Spring!.Ties)
            {
                var other = _chains.FindIndex(o => o.Owner == chain.Owner && o.Item == chain.Item && o.Owner.Nodes[o.Root].Name == name);
                if (other < 0)
                    throw new ArgumentException($"the spring chain at {chain.Owner.Nodes[chain.Root].Name} is tied to {name}, which starts no chain of its model");
                pairs.Add((c, other));
                leader[Lead(c)] = Lead(other);
            }
        }
        foreach (var unit in Enumerable.Range(0, _chains.Count).GroupBy(Lead))
        {
            var members = unit.ToArray();
            var tied = members.Select(c => _chains[c]).ToArray();
            SpringTies? ties = null;
            if (members.Length > 1)
            {
                ties = new SpringTies([.. tied.Select(c => c.Solver)],
                    [.. pairs.Where(t => Lead(t.A) == unit.Key).Select(t => (Array.IndexOf(members, t.A), Array.IndexOf(members, t.B)))]);
                foreach (var chain in tied)
                    chain.Ties = ties;
            }
            _units.Add((tied, ties));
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
            // A unit keeps its state when each of its chains was there and started (tied as now: the same ties).
            foreach (var (unit, ties) in _units)
            {
                var kept = unit.Select(chain => before._chains.FirstOrDefault(c => c.Owner == chain.Owner && c.Root == chain.Root && c.Item == chain.Item && c.Started)).ToArray();
                if (kept.Any(k => k == null) || (ties != null) != (kept[0]!.Ties != null) || ties != null && kept.Any(k => k!.Ties != kept[0]!.Ties))
                    continue;
                if (ties != null && kept[0]!.Ties is { } was)
                {
                    if (was.Solvers.Count != ties.Solvers.Count || !was.Pairs.SequenceEqual(ties.Pairs))
                        continue;
                    ties.CopyRestFrom(was);
                }
                for (var c = 0; c < unit.Length; c++)
                {
                    unit[c].Solver.CopyStateFrom(kept[c]!.Solver);
                    unit[c].Leftover = kept[c]!.Leftover;
                    unit[c].Started = true;
                    unit[c].Shown = kept[c]!.Shown;
                }
            }
        }

        void Add(ModelData model, Garment? garment, int item, int root, int[] joints, int tail, int parent)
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
            var slot = SlotOf(model, parent, item);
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
            _chains.Add(new Chain { Owner = model, Garment = garment, Item = item, Root = root, Joints = joints, Solver = new SpringSolver(setups, colliders) });
        }
    }

    int SlotOf(ModelData model, int node, int item)
    {
        var index = _slots.IndexOf((model, node, item));
        if (index >= 0)
            return index;
        _slots.Add((model, node, item));
        return _slots.Count - 1;
    }

    /// <summary>
    /// What the chains' and colliders' slots are, in order: the figure's node first (model null, node −1), then each a node
    /// of the body, of a worn model or of a held item (an item's node −1: its model space on its socket;
    /// <see cref="SpringJointSetup.Slot"/>, <see cref="SpringColliderSetup.Slot"/>).
    /// </summary>
    public IReadOnlyList<(ModelData? Model, int Node)> Slots => _slotList ??= [.. _slots.Select(s => (s.Model, s.Node))];

    (ModelData? Model, int Node)[]? _slotList;

    /// <summary>The held item each slot is of (its index in the items given), −1 for the figure's node, the body's and the worn models'.</summary>
    public IReadOnlyList<int> SlotItems => _slotItems ??= [.. _slots.Select(s => s.Item)];

    int[]? _slotItems;

    /// <summary>The slots' worlds at the last update (in <see cref="Slots"/>' order; empty before one): what a measure of the chains' depths into the colliders reads.</summary>
    public IReadOnlyList<DAffine> SlotWorlds => _before;

    /// <summary>The colliders the chains meet (the body's, then the ground's plane if a chain names it).</summary>
    public IReadOnlyList<SpringColliderSetup> Colliders => _colliders;

    /// <summary>Whether it has no chain (nothing to step).</summary>
    public bool IsEmpty => _chains.Count == 0;

    /// <summary>The ties between a garment's chains (GM3-P66), each unit's (for tests and measures).</summary>
    public IEnumerable<SpringTies> Ties => _units.Select(u => u.Ties).OfType<SpringTies>();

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
        var slots = SlotsOf(now, time, place, figureNow);
        var changed = false;
        _partsOf.Clear();
        if (!_started || seeks != _seeks)
        {
            Replay(_units, time, slots, place, figureNow, poseAt);
            changed = true;
        }
        else
        {
            var fresh = _units.Where(u => !u.Chains[0].Started).ToList();
            if (fresh.Count > 0)
            {
                Replay(fresh, time, slots, place, figureNow, poseAt);
                changed = true;
            }
            if (Moved(_figureBefore, figureNow, seconds))
            {
                // Carried (GM3-P40): the tails, and the body's last frame, moved with the figure; what is left is the clips' motion.
                var jump = figureNow * _figureBefore.Inverse();
                var carried = new Dictionary<DAffine[], DAffine[]>(ReferenceEqualityComparer.Instance);
                foreach (var chain in _units.Except(fresh).SelectMany(u => u.Chains))
                {
                    chain.Solver.Carry(jump);
                    // Its last step's slots too, each array once into a new one (the body's last frame may be one of them).
                    if (chain.Last is { } last)
                        chain.Last = carried.TryGetValue(last, out var moved) ? moved : carried[last] = [.. last.Select(s => jump * s)];
                }
                for (var s = 0; s < _before.Length; s++)
                    _before[s] = jump * _before[s];
                changed = true;
            }
            if (seconds > 0)
            {
                var between = new Between(_before, slots);
                foreach (var unit in _units.Except(fresh))
                {
                    StepUnit(unit, seconds, between);
                    foreach (var chain in unit.Chains)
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
            if (chain.Shown.Length == 0 || chain.Item >= 0)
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

    /// <summary>
    /// The held item <paramref name="item"/>'s pose (its own clips', or null: at rest) with its chains' drawn turns set into it
    /// (their place and size their rest's): <paramref name="pose"/>, or a new pose when it is null; <paramref name="pose"/> as
    /// it is when the item has no chain.
    /// </summary>
    public ModelPose? ApplyItem(int item, ModelPose? pose)
    {
        foreach (var chain in _chains)
        {
            if (chain.Item != item || chain.Shown.Length == 0)
                continue;
            pose ??= new ModelPose();
            for (var j = 0; j < chain.Joints.Length; j++)
            {
                var node = chain.Owner.Nodes[chain.Joints[j]];
                pose.Set(chain.Joints[j], node.Translation, chain.Shown[j], node.Scale);
            }
        }
        return pose;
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
    /// The unit's steps in a frame of <paramref name="seconds"/>: one at each 1/60 s since its last, the body at each step's
    /// time between the frame before and this one (GM3-P42), at most <see cref="MostSteps"/> (then the last ones, ending now).
    /// </summary>
    void StepUnit((Chain[] Chains, SpringTies? Ties) unit, double seconds, Between between)
    {
        var leftover = unit.Chains[0].Leftover;
        var total = leftover + seconds;
        var count = (int)Math.Floor(total / Step + StepSlack);
        if (count > MostSteps)
        {
            for (var k = 1; k <= MostSteps; k++)
                StepTo(unit, between.At(1 - (MostSteps - k) * Step / seconds));
            leftover = 0;
        }
        else
        {
            for (var k = 1; k <= count; k++)
                StepTo(unit, between.At((k * Step - leftover) / seconds));
            leftover = Math.Max(0, total - count * Step);
        }
        foreach (var chain in unit.Chains)
            chain.Leftover = leftover;
    }

    /// <summary>
    /// One step of the unit's chains to <paramref name="slots"/> (GM3-P3) in <see cref="Parts"/> parts (GM3-P65), the body at
    /// each part's end between the last step's slots and these (chains kept from springs before take their first step's
    /// parts all at these); tied chains a joint at a time across them (<see cref="SpringTies"/>, GM3-P66).
    /// </summary>
    void StepTo((Chain[] Chains, SpringTies? Ties) unit, DAffine[] slots)
    {
        var from = unit.Chains[0].Last ?? slots;
        if (!_partsOf.TryGetValue((from, slots), out var between))
            _partsOf[(from, slots)] = between = new Between(from, slots);
        for (var p = 1; p <= Parts; p++)
        {
            var at = between.At((double)p / Parts);
            if (unit.Ties is { } ties)
                ties.Step(at, Step, Parts);
            else
                unit.Chains[0].Solver.Step(at, Step, Parts);
        }
        foreach (var chain in unit.Chains)
            chain.Last = slots;
    }

    /// <summary>
    /// Every unit in <paramref name="units"/> replayed through the <see cref="ReplaySeconds"/> before <paramref name="time"/>
    /// (GM3-P5, GM3-P43), the figure where it is now: at rest with the body at its own rest, the pose its garments were made
    /// to fit (where a unit's ties take their rest distances, GM3-P66), the body coming from there into the clips' pose over
    /// the first <see cref="RiseSeconds"/> (GM3-P61), then stepped with the pose at each step's time; a time before the
    /// clips' clock began (under 0) is taken at 0.
    /// </summary>
    void Replay(IReadOnlyList<(Chain[] Chains, SpringTies? Ties)> units, double time, DAffine[] slotsNow, DAffine place, DAffine figure, Func<double, ModelPose> poseAt)
    {
        var steps = (int)Math.Round(ReplaySeconds / Step);
        var rising = (int)Math.Round(RiseSeconds / Step);
        var start = time - ReplaySeconds;
        var rest = SlotsOf(new ModelPose(), Math.Max(0, start), place, figure);
        _partsOf.Clear();
        foreach (var (chains, ties) in units)
        {
            foreach (var chain in chains)
            {
                chain.Solver.Reset(rest);
                chain.Last = rest;
            }
            ties?.MeasureRest();
        }
        for (var k = 1; k <= steps; k++)
        {
            var at = Math.Max(0, start + k * Step);
            var slots = k == steps ? slotsNow : SlotsOf(poseAt(at), at, place, figure);
            if (k < rising)
            {
                var f = (double)k / rising;
                slots = new Between(rest, slots).At(f * f * (3 - 2 * f));
            }
            foreach (var unit in units)
                StepTo(unit, slots);
        }
        foreach (var chain in units.SelectMany(u => u.Chains))
        {
            chain.Leftover = 0;
            chain.Started = true;
        }
    }

    /// <summary>
    /// The slots' worlds for a pose of the body at <paramref name="time"/> of the clips' clock: the figure's node, then each
    /// node a chain or collider hangs from, placed; a held item's as the actor draws the item (<see cref="Socket.ItemTransform"/>:
    /// the socket's world, its axes the item's), in the item's pose at that time.
    /// </summary>
    DAffine[] SlotsOf(ModelPose pose, double time, DAffine place, DAffine figure)
    {
        var slots = new DAffine[_slots.Count];
        slots[0] = figure;
        Matrix4x4[]? body = null;
        var worn = new Dictionary<ModelData, Matrix4x4[]>();
        Dictionary<int, Matrix4x4[]>? items = null;
        for (var s = 1; s < slots.Length; s++)
        {
            var (model, node, item) = _slots[s];
            if (item >= 0)
            {
                body ??= _body.WorldMatrices(pose);
                var held = _held[item];
                var on = place * DAffine.From(body[held.Socket.Node]) * AxesToBone;
                if (held.Scale != 1)
                    on *= DAffine.From(Matrix4x4.CreateScale(held.Scale));
                if (node < 0)
                {
                    slots[s] = on;
                    continue;
                }
                items ??= [];
                if (!items.TryGetValue(item, out var own))
                    items[item] = own = held.Model.WorldMatrices(held.PoseAt?.Invoke(time));
                slots[s] = on * DAffine.From(own[node]);
                continue;
            }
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

    /// <summary>glTF's object axes back to a bone's (<see cref="Socket.ObjectAxesToBone"/>): an item's model space on its socket.</summary>
    static readonly DAffine AxesToBone = DAffine.From(Socket.ObjectAxesToBone);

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

/// <summary>
/// An item a figure holds on one of its sockets, for its own spring chains (GM3 step 5; Docs/Animation.md, "Spring bones",
/// "An item's own chains"): its model, its socket, and its pose at a time of the clips' clock (its own clips, played with
/// the wearer's states, <see cref="ItemAnimation"/>; null, or a null pose: at rest), and its size (GM3 step 11, Q2: scaled
/// about its grip, <see cref="Socket.ItemTransform(Matrix4x4[], Matrix4x4, float)"/>; its chains hang from it so).
/// </summary>
public sealed record HeldItem(ModelData Model, Socket Socket, Func<double, ModelPose?>? PoseAt = null, float Scale = 1);
