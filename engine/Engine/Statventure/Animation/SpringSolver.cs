// The step of this file is a port to C# of pixiv's three-vrm 3.6.1 (https://github.com/pixiv/three-vrm at v3.6.1,
// packages/three-vrm-springbone/src; GM3-P2, GM3-P53; Docs/Animation.md, "Spring bones"): SpringSolver's constructor
// and Step follow VRMSpringBoneJoint.ts (setInitState and update, the tail's inertia, stiffness, gravity, drag, length
// and collisions, then the bone's turn) and VRMSpringBoneManager.ts (the joints' order), with the limits' space from
// VRMSpringBoneLimit.ts (internalPrecalcRotation); Held follows VRMSpringBoneLimitCone.ts and VRMSpringBoneLimitHinge.ts
// (calculateLimit); Collide follows VRMSpringBoneColliderShapeSphere.ts, VRMSpringBoneColliderShapeCapsule.ts and
// VRMSpringBoneColliderShapePlane.ts (calculateCollision). three-vrm's licence, as its LICENSE at v3.6.1 gives it:
//
// Copyright (c) 2019-2026 pixiv Inc.
//
// MIT License
//
// Permission is hereby granted, free of charge, to any person obtaining
// a copy of this software and associated documentation files (the
// "Software"), to deal in the Software without restriction, including
// without limitation the rights to use, copy, modify, merge, publish,
// distribute, sublicense, and/or sell copies of the Software, and to
// permit persons to whom the Software is furnished to do so, subject to
// the following conditions:
//
// The above copyright notice and this permission notice shall be
// included in all copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND,
// EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF
// MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND
// NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE
// LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION
// OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION
// WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.

namespace Statventure.Animation;

/// <summary>
/// A spring joint as the step sees it (VRMC_springBone 1.0's joint and its settings; Docs/Animation.md, "Spring bones"): its
/// parent, its rest transform, its tail's rest place, the preset's numbers, the colliders it meets in order and its limit.
/// </summary>
public sealed record SpringJointSetup
{
    /// <summary>The joint before it in the solver's order that is its parent, or −1: its parent's world is <see cref="Slot"/>'s.</summary>
    public int Parent { get; init; } = -1;
    /// <summary>The slot whose world is its parent's (when <see cref="Parent"/> is −1): what moves the chain.</summary>
    public int Slot { get; init; } = -1;
    public required DVector3 Translation { get; init; }
    /// <summary>Its rotation at rest, unit.</summary>
    public required DQuaternion Rotation { get; init; }
    public required DVector3 Scale { get; init; }
    /// <summary>Its tail's place at rest in the joint's own space (its child's translation): the bone's direction and length.</summary>
    public required DVector3 Tail { get; init; }
    public required double Stiffness { get; init; }
    public required double GravityPower { get; init; }
    /// <summary>The way gravity pulls, in the world, unit.</summary>
    public required DVector3 Gravity { get; init; }
    public required double Drag { get; init; }
    public required double HitRadius { get; init; }
    /// <summary>The colliders it meets, in order (indices into the solver's).</summary>
    public IReadOnlyList<int> Colliders { get; init; } = [];
    /// <summary>Its limit (GM3-P47), or null.</summary>
    public SpringLimit? Limit { get; init; }
}

/// <summary>The kind of a joint's limit (VRMC_springBone_limit 1.0): a cone, or a hinge.</summary>
public enum SpringLimitShape { Cone, Hinge }

/// <summary>
/// A joint's limit as the step sees it (VRMC_springBone_limit 1.0 as three-vrm 3.6.1's VRMSpringBoneLimitCone and
/// VRMSpringBoneLimitHinge do it; GM3-P47): its space is the joint's turn at rest under its parent now, turned so its Y is
/// the bone's axis at rest, then by <see cref="Rotation"/>. A cone keeps the bone within <see cref="Angle"/> of that Y; a
/// hinge keeps it in the space's YZ plane, within the angle of Y either way. The angle's cosine is taken once, here
/// (<see cref="SpringMath.Cos"/>: + − × ÷ alone, the same bits on every machine).
/// </summary>
public sealed record SpringLimit
{
    readonly double _angle;

    public required SpringLimitShape Shape { get; init; }
    /// <summary>The limit's turn from the bone's rest axis, unit.</summary>
    public required DQuaternion Rotation { get; init; }
    /// <summary>The angle in radians, held from 0 to π (three-vrm's clamp).</summary>
    public required double Angle
    {
        get => _angle;
        init
        {
            _angle = Math.Clamp(value, 0, Math.PI);
            Cos = SpringMath.Cos(_angle);
        }
    }
    /// <summary>The angle's cosine.</summary>
    public double Cos { get; private init; }
}

/// <summary>A collider's shape: VRMC_springBone's sphere and capsule, and the extended collider's plane (the ground).</summary>
public enum SpringShape { Sphere, Capsule, Plane }

/// <summary>
/// A collider as the step sees it: its shape on a slot (the node that carries it), its offset in the slot's space, its
/// capsule's other end (<see cref="Tail"/>) or its plane's normal (<see cref="Tail"/> too, in the slot's space), and its
/// radius (in the world, not scaled: VRMC_springBone's and three-vrm's).
/// </summary>
public sealed record SpringColliderSetup(SpringShape Shape, int Slot, DVector3 Offset, DVector3 Tail, double Radius);

/// <summary>
/// The springs' step (VRMC_springBone 1.0, "Update procedure"; Docs/Animation.md, "Spring bones"): for each joint in order,
/// root to tip, its tail moved by inertia (its last move times one less the drag), stiffness (back toward its shape at
/// rest, in its parent's turn) and gravity, kept at the joint's length and within its limit, pushed out of each collider
/// in turn (and kept at the length and within the limit again after each push), then the joint turned so its bone points
/// at the tail. A joint's length is taken once, at rest, in the world (the specification's; three-vrm takes it again every
/// update from the child's place before that child moved, so its length follows the frame's movement: Docs/Animation.md).
/// Then, unless <see cref="LastPass"/> is off, the last pass (GM3-P48): a tail the step left inside one of its colliders
/// or under the ground is turned out by the smallest turn of its bone about its head. Double precision, only + − × ÷ and
/// √: the same inputs give the same bytes on every machine. A bone's colliders are looked at only when the tail is within
/// reach of the sphere about them all (<see cref="BroadPhase"/>, GM3-P64), which changes no bit.
/// </summary>
public sealed class SpringSolver
{
    readonly SpringJointSetup[] _joints;
    readonly SpringColliderSetup[] _colliders;
    readonly DAffine[] _initialLocal, _world;
    readonly DVector3[] _axis, _current, _previous, _position;
    readonly double[] _length;
    readonly DQuaternion[] _rotation, _lastRotation, _limitAxis;

    /// <summary>
    /// Each joint's frame in the step under way (<see cref="Advance"/> to <see cref="Settle"/>): its parent's world, its rest
    /// transform under it, the way its bone points at rest, its limit's space and that space's inverse; and whether its
    /// tail was pushed out of a collider (or turned out) the last time it was placed.
    /// </summary>
    readonly DAffine[] _stepParent, _stepInitial;
    readonly DVector3[] _stepAxis;
    readonly DQuaternion[] _stepSpace, _stepBack;
    readonly bool[] _pushed;

    /// <summary>
    /// A bone's colliders as the broad phase sees them (GM3-P64): the slot that carries them, the middle of their ends in the
    /// slot's space (a sphere's centre, a capsule's two), the farthest end from it there, and the largest radius.
    /// </summary>
    readonly record struct Bound(int Slot, DVector3 Middle, double Extent, double Radius);

    readonly Bound[] _bounds;
    /// <summary>Each collider's bound, or −1 (a plane, the ground: no sphere holds it, so always looked at).</summary>
    readonly int[] _boundOf;
    /// <summary>The bounds at the step's slots: the middle in the world and the radius of the sphere about every collider.</summary>
    readonly DVector3[] _boundCentre;
    readonly double[] _boundReach;
    /// <summary>The last tail (and hit radius) each bound was asked about since the slots were placed, and the answer.</summary>
    readonly DVector3[] _askedTail;
    readonly double[] _askedHit;
    readonly bool[] _asked, _outOfReach;

    /// <summary>
    /// The last pass's rounds over a joint's colliders (and its limit after each): what one turn out of a collider puts
    /// into another is turned out again, and a capsule's nearest point taken again (it moves as the bone turns). Between
    /// two colliders meeting at a narrow angle (a tail on the ground against a shin) the rounds close in on their corner.
    /// </summary>
    public const int PassRounds = 16;

    /// <summary>How far outside a collider the last pass puts a tail (metres): past the distance's rounding, so a tail turned out tests outside.</summary>
    public const double Clearance = 1e-12;

    /// <summary>Under this squared sine between the bone and a collider's way out, the bone points straight into it: no turn is the smallest.</summary>
    const double StraightOn = 1e-12;

    /// <summary>three-vrm's singular case in its limits: √ of a double's epsilon (2^−26).</summary>
    const double Singular = 1.4901161193847656e-8;

    /// <summary>
    /// Whether the last pass runs (GM3-P48): on for the figures, the sandbox and the game; off only to hold the step to
    /// three-vrm, which has no such pass.
    /// </summary>
    public bool LastPass { get; set; } = true;

    /// <summary>
    /// Whether a bone's colliders are skipped when the tail (with its hit radius) is out of reach of the sphere about them all
    /// (GM3-P64, the broad phase): on for every use; off only to show that it changes no bit. A collider out of the
    /// sphere's reach is outside the tail by more than <see cref="BoundMargin"/>, so testing it would push nothing, turn
    /// nothing and leave the depth's answer as it is.
    /// </summary>
    public bool BroadPhase { get; set; } = true;

    /// <summary>
    /// How far past a bound's sphere a tail must be for its colliders to be skipped (metres): a micrometre, far past the
    /// rounding of a figure's distances (about 1e−15 m), so a skipped collider could never have tested inside.
    /// </summary>
    public const double BoundMargin = 1e-6;

    /// <summary>How many times the steps tested a tail against each collider (the skipped ones not counted).</summary>
    readonly long[] _tests;

    /// <summary>How many times the steps tested a tail against any collider (the broad phase's skips not counted).</summary>
    public long CollisionTests => _tests.Sum();

    /// <summary>How many times the steps tested a tail against collider <paramref name="collider"/>.</summary>
    public long TestsOf(int collider) => _tests[collider];

    public SpringSolver(IReadOnlyList<SpringJointSetup> joints, IReadOnlyList<SpringColliderSetup> colliders)
    {
        _joints = [.. joints];
        _colliders = [.. colliders];
        var n = _joints.Length;
        for (var j = 0; j < n; j++)
        {
            var joint = _joints[j];
            if (joint.Parent >= j || joint.Parent < -1 || joint.Parent < 0 && joint.Slot < 0)
                throw new ArgumentException($"spring joint {j}: its parent must be a joint before it, or a slot");
            if (joint.Tail.LengthSquared == 0)
                throw new ArgumentException($"spring joint {j}: its tail is where it is (a bone of no length has no direction)");
            if (joint.Colliders.Any(c => c < 0 || c >= _colliders.Length))
                throw new ArgumentException($"spring joint {j}: a collider that isn't one of the solver's");
        }
        _initialLocal = new DAffine[n];
        _world = new DAffine[n];
        _axis = new DVector3[n];
        _current = new DVector3[n];
        _previous = new DVector3[n];
        _position = new DVector3[n];
        _length = new double[n];
        _rotation = new DQuaternion[n];
        _lastRotation = new DQuaternion[n];
        _limitAxis = new DQuaternion[n];
        _stepParent = new DAffine[n];
        _stepInitial = new DAffine[n];
        _stepAxis = new DVector3[n];
        _stepSpace = new DQuaternion[n];
        _stepBack = new DQuaternion[n];
        _pushed = new bool[n];
        for (var j = 0; j < n; j++)
        {
            var joint = _joints[j];
            _initialLocal[j] = DAffine.Compose(joint.Translation, joint.Rotation, joint.Scale);
            _axis[j] = joint.Tail.Normalized();
            // three-vrm's turn of the limit's Y onto the bone's axis: about X for an axis straight down (its sin and cos
            // of π/2 as JavaScript gives them), else the shortest.
            _limitAxis[j] = _axis[j] == new DVector3(0, -1, 0) ? new DQuaternion(1, 0, 0, 6.123233995736766e-17) : DQuaternion.FromTo(new(0, 1, 0), _axis[j]);
        }
        // The broad phase's bounds: one per slot that carries a sphere or a capsule, about all of them (GM3-P64).
        _boundOf = new int[_colliders.Length];
        var bounds = new List<Bound>();
        foreach (var slot in _colliders.Where(c => c.Shape != SpringShape.Plane).Select(c => c.Slot).Distinct())
        {
            var held = _colliders.Where(c => c.Shape != SpringShape.Plane && c.Slot == slot).ToArray();
            var ends = held.SelectMany(c => c.Shape == SpringShape.Capsule ? new[] { c.Offset, c.Tail } : [c.Offset]).ToArray();
            var least = new DVector3(ends.Min(e => e.X), ends.Min(e => e.Y), ends.Min(e => e.Z));
            var most = new DVector3(ends.Max(e => e.X), ends.Max(e => e.Y), ends.Max(e => e.Z));
            var middle = (least + most) * 0.5;
            bounds.Add(new Bound(slot, middle, ends.Max(e => (e - middle).Length), held.Max(c => c.Radius)));
        }
        _bounds = [.. bounds];
        for (var c = 0; c < _colliders.Length; c++)
            _boundOf[c] = _colliders[c].Shape == SpringShape.Plane ? -1 : Array.FindIndex(_bounds, b => b.Slot == _colliders[c].Slot);
        _boundCentre = new DVector3[_bounds.Length];
        _boundReach = new double[_bounds.Length];
        _askedTail = new DVector3[_bounds.Length];
        _askedHit = new double[_bounds.Length];
        _asked = new bool[_bounds.Length];
        _outOfReach = new bool[_bounds.Length];
        _tests = new long[_colliders.Length];
    }

    /// <summary>
    /// The bounds at <paramref name="slots"/> (GM3-P64): each one's middle in the world, and the radius of a sphere about it
    /// that holds every one of its colliders: the farthest end's distance stretched by the most the slot's turn and scale
    /// can stretch a length (the root of the largest row sum of AᵀA, Gershgorin's bound on its largest eigenvalue: 1 for a
    /// turn), then the largest radius (a radius isn't scaled). A capsule lies between its ends, inside the sphere too.
    /// </summary>
    void PlaceBounds(ReadOnlySpan<DAffine> slots)
    {
        for (var b = 0; b < _bounds.Length; b++)
        {
            var bound = _bounds[b];
            var slot = slots[bound.Slot];
            double xx = slot.X.Dot(slot.X), yy = slot.Y.Dot(slot.Y), zz = slot.Z.Dot(slot.Z);
            double xy = Math.Abs(slot.X.Dot(slot.Y)), xz = Math.Abs(slot.X.Dot(slot.Z)), yz = Math.Abs(slot.Y.Dot(slot.Z));
            var stretch = Math.Sqrt(Math.Max(xx + xy + xz, Math.Max(xy + yy + yz, xz + yz + zz)));
            _boundCentre[b] = slot.Point(bound.Middle);
            _boundReach[b] = stretch * bound.Extent + bound.Radius;
            _asked[b] = false;
        }
    }

    /// <summary>
    /// Whether collider <paramref name="c"/> is out of reach of <paramref name="tail"/> with <paramref name="hitRadius"/>:
    /// its bone's sphere lies farther than <see cref="BoundMargin"/> from it (GM3-P64; never with the broad phase off, never a
    /// plane). Each bound's answer is kept for the tail last asked about.
    /// </summary>
    bool OutOfReach(int c, DVector3 tail, double hitRadius)
    {
        var b = _boundOf[c];
        if (!BroadPhase || b < 0)
            return false;
        if (!_asked[b] || _askedTail[b] != tail || _askedHit[b] != hitRadius)
        {
            (_asked[b], _askedTail[b], _askedHit[b]) = (true, tail, hitRadius);
            _outOfReach[b] = (tail - _boundCentre[b]).Length - hitRadius > _boundReach[b] + BoundMargin;
        }
        return _outOfReach[b];
    }

    /// <summary>A collider tested (<see cref="Collide"/>), counted.</summary>
    (double Distance, DVector3 Direction) Test(int c, ReadOnlySpan<DAffine> slots, DVector3 tail, double hitRadius)
    {
        _tests[c]++;
        return Collide(_colliders[c], slots, tail, hitRadius);
    }

    public int Count => _joints.Length;
    public IReadOnlyList<SpringJointSetup> Joints => _joints;
    public IReadOnlyList<SpringColliderSetup> Colliders => _colliders;

    /// <summary>The joint's turn (local, after its rest transform's place) at the last step.</summary>
    public DQuaternion Rotation(int joint) => _rotation[joint];

    /// <summary>The joint's turn at the step before the last (the start of the blend between steps).</summary>
    public DQuaternion PreviousRotation(int joint) => _lastRotation[joint];

    /// <summary>The joint's tail in the world at the last step.</summary>
    public DVector3 Tail(int joint) => _current[joint];

    /// <summary>The joint's place in the world at the last step.</summary>
    public DVector3 Position(int joint) => _position[joint];

    /// <summary>The joint's length in the world (taken at the last <see cref="Reset"/>).</summary>
    public double Length(int joint) => _length[joint];

    /// <summary>
    /// Every joint at rest under its parents at <paramref name="slots"/> (the slots' worlds): its turn its rest's, its tail
    /// where that puts it, still (its last place the same), its length taken.
    /// </summary>
    public void Reset(ReadOnlySpan<DAffine> slots)
    {
        for (var j = 0; j < _joints.Length; j++)
        {
            var joint = _joints[j];
            var parent = joint.Parent >= 0 ? _world[joint.Parent] : slots[joint.Slot];
            _rotation[j] = _lastRotation[j] = joint.Rotation;
            _world[j] = parent * _initialLocal[j];
            _position[j] = _world[j].T;
            _current[j] = _previous[j] = _world[j].Point(joint.Tail);
            _length[j] = (_current[j] - _position[j]).Length;
        }
    }

    /// <summary>One step of <paramref name="seconds"/> with the slots' worlds at its end.</summary>
    public void Step(ReadOnlySpan<DAffine> slots, double seconds) => Step(slots, seconds, 1);

    /// <summary>
    /// One of <paramref name="parts"/> equal parts (1, 2, 4 or 8) of a step of <paramref name="seconds"/>, the slots' worlds at
    /// the part's end (GM3-P65, the user's Q43: the figures' steps in two parts). In whole steps a tail keeps 1 − drag of its last move a step
    /// and stiffness and gravity add their pull times the step, so its speed falls off by 1 − drag each 1/60 s and, under a
    /// steady pull, tends to the pull over the drag a second. A part keeps (1 − drag)^(1/parts) of the last part's move (one,
    /// two or three square roots) and adds the pull times seconds × (1 − that) / (parts × drag) (seconds / parts² without
    /// drag), so both come out the same per second. One part is the whole step, bit for bit.
    /// </summary>
    public void Step(ReadOnlySpan<DAffine> slots, double seconds, int parts)
    {
        Begin(slots, parts);
        for (var j = 0; j < _joints.Length; j++)
            Settle(j, Advance(j, slots, seconds, parts));
    }

    /// <summary>
    /// The start of a step (or a part of one, <see cref="Step(ReadOnlySpan{DAffine}, double, int)"/>) taken a joint at a time
    /// (GM3-P66: a garment's tied chains step together, joint by joint across them, <see cref="SpringTies"/>): the slots'
    /// bounds placed. Then each joint in order, its parent settled before it: <see cref="Advance"/>, its tail moved and held
    /// again as other chains need (<see cref="Hold"/>), <see cref="Settle"/>. Taken so, a step is the same bits as
    /// <see cref="Step(ReadOnlySpan{DAffine}, double, int)"/>'s.
    /// </summary>
    public void Begin(ReadOnlySpan<DAffine> slots, int parts)
    {
        if (parts is not (1 or 2 or 4 or 8))
            throw new ArgumentOutOfRangeException(nameof(parts), parts, "a step is taken whole or in 2, 4 or 8 parts");
        if (BroadPhase)
            PlaceBounds(slots);
    }

    /// <summary>
    /// Where joint <paramref name="j"/>'s tail goes in the step begun (<see cref="Begin"/>), its parent settled: VRM's
    /// inertia, stiffness and gravity, held to its length and limit, pushed out of its colliders and turned out (the last
    /// pass, GM3-P48). Not yet its state: <see cref="Settle"/> makes it so.
    /// </summary>
    public DVector3 Advance(int j, ReadOnlySpan<DAffine> slots, double seconds, int parts)
    {
        var joint = _joints[j];
        var parent = joint.Parent >= 0 ? _world[joint.Parent] : slots[joint.Slot];
        // The joint's rest transform under its parent now: where the joint is, and the way its bone points at rest.
        var initial = parent * _initialLocal[j];
        var position = initial.T;
        var axis = initial.Linear(_axis[j]).Normalized();
        // The limit's space now (three-vrm's internalPrecalcRotation): the parent's world turn, the joint's rest turn,
        // the bone's axis, the limit's own turn.
        var limit = joint.Limit;
        DQuaternion space = DQuaternion.Identity, back = DQuaternion.Identity;
        if (limit != null)
        {
            space = (parent.Decompose().Rotation * joint.Rotation).Normalized() * _limitAxis[j] * limit.Rotation;
            back = space.Conjugate;
        }
        (_stepParent[j], _stepInitial[j], _stepAxis[j], _stepSpace[j], _stepBack[j]) = (parent, initial, axis, space, back);
        var (keep, push) = PartOf(joint.Drag, seconds, parts);
        var inertia = (_current[j] - _previous[j]) * keep;
        var next = _current[j] + inertia;
        next += axis * (joint.Stiffness * push);
        next += joint.Gravity * (joint.GravityPower * push);
        next = position + Held(limit, space, back, (next - position).Normalized()) * _length[j];
        return PushedOut(j, slots, next);
    }

    /// <summary>
    /// Joint <paramref name="j"/>'s tail, advanced (<see cref="Advance"/>) and then moved to <paramref name="tail"/> (by a
    /// tie, GM3-P66), placed as the step places it: held to its length and limit about its head, pushed out of its
    /// colliders, turned out.
    /// </summary>
    public DVector3 Hold(int j, ReadOnlySpan<DAffine> slots, DVector3 tail)
    {
        var position = _stepInitial[j].T;
        return PushedOut(j, slots, position + Held(_joints[j].Limit, _stepSpace[j], _stepBack[j], (tail - position).Normalized()) * _length[j]);
    }

    /// <summary>Whether joint <paramref name="j"/>'s tail was pushed out of a collider or turned out the last time it was placed (<see cref="Advance"/>, <see cref="Hold"/>).</summary>
    public bool Pushed(int j) => _pushed[j];

    /// <summary>Joint <paramref name="j"/>'s tail at <paramref name="next"/> (held) pushed out of each of its colliders in order and turned out (GM3-P48).</summary>
    DVector3 PushedOut(int j, ReadOnlySpan<DAffine> slots, DVector3 next)
    {
        var joint = _joints[j];
        var position = _stepInitial[j].T;
        var (limit, space, back) = (joint.Limit, _stepSpace[j], _stepBack[j]);
        var pushed = false;
        foreach (var c in joint.Colliders)
        {
            if (OutOfReach(c, next, joint.HitRadius))
                continue;
            var (distance, direction) = Test(c, slots, next, joint.HitRadius);
            if (distance < 0)
            {
                next += direction * -distance;
                next = position + Held(limit, space, back, (next - position).Normalized()) * _length[j];
                pushed = true;
            }
        }
        if (LastPass)
        {
            var turned = TurnOut(joint, slots, position, _stepAxis[j], next, _length[j], limit, space, back);
            pushed |= turned != next;
            next = turned;
        }
        _pushed[j] = pushed;
        return next;
    }

    /// <summary>Joint <paramref name="j"/>'s step ends with its tail at <paramref name="next"/>: its last place kept for the inertia, its turn and world set from it.</summary>
    public void Settle(int j, DVector3 next)
    {
        var joint = _joints[j];
        _previous[j] = _current[j];
        _current[j] = next;
        var to = _stepInitial[j].Inverse().Point(next).Normalized();
        _lastRotation[j] = _rotation[j];
        _rotation[j] = joint.Rotation * DQuaternion.FromTo(_axis[j], to);
        _world[j] = _stepParent[j] * DAffine.Compose(joint.Translation, _rotation[j], joint.Scale);
        _position[j] = _stepInitial[j].T;
    }

    /// <summary>
    /// What a part of a step keeps of the last part's move and how long it pulls for (<see cref="Step(ReadOnlySpan{DAffine}, double, int)"/>):
    /// (1 − <paramref name="drag"/>)^(1/<paramref name="parts"/>) by square roots, and <paramref name="seconds"/> × (1 − that) /
    /// (parts × drag), or seconds / parts² without drag; a whole step (one part) keeps 1 − drag and pulls for seconds.
    /// </summary>
    public static (double Keep, double Push) PartOf(double drag, double seconds, int parts)
    {
        var keep = 1 - drag;
        if (parts == 1)
            return (keep, seconds);
        for (var n = parts; n > 1; n /= 2)
            keep = Math.Sqrt(keep);
        return (keep, drag > 0 ? seconds * (1 - keep) / (parts * drag) : seconds / (parts * parts));
    }

    /// <summary>
    /// The unit direction <paramref name="d"/> kept within the limit (three-vrm 3.6.1's <c>calculateLimit</c>, in its order),
    /// <paramref name="space"/> the limit's space and <paramref name="back"/> its inverse; unchanged without a limit.
    /// </summary>
    static DVector3 Held(SpringLimit? limit, DQuaternion space, DQuaternion back, DVector3 d)
    {
        if (limit == null)
            return d;
        var t = back.Rotate(d);
        var cos = limit.Cos;
        if (limit.Shape == SpringLimitShape.Cone)
        {
            if (t.Y < cos)
            {
                var across = 1 - t.Y * t.Y;
                if (across < Singular)
                    t = new(0, cos, Math.Sqrt(1 - cos * cos));
                else
                {
                    var scale = Math.Sqrt((1 - cos * cos) / across);
                    t = new(t.X * scale, cos, t.Z * scale);
                }
            }
        }
        else
        {
            var projected = t.Y * t.Y + t.Z * t.Z;
            if (projected < Singular)
                t = new(0, 1, 0);
            else
            {
                if (t.X != 0)
                {
                    var scale = 1 / Math.Sqrt(projected);
                    t = new(0, t.Y * scale, t.Z * scale);
                }
                if (t.Y < cos)
                    t = new(0, cos, Math.Sqrt(1 - cos * cos) * (t.Z < 0 ? -1 : 1));
            }
        }
        return space.Rotate(t);
    }

    /// <summary>
    /// The last pass (GM3-P48) on a joint's tail after the step: while it is inside one of the joint's colliders (the ground
    /// among them when its chain names it), it is turned out by the smallest turn of the bone about its head
    /// (<paramref name="position"/>), the length kept; in rounds, each the colliders in order (each it is inside turns it)
    /// and then the limit, until a round leaves it inside none, at most <see cref="PassRounds"/>. A tail inside none is
    /// returned as it is (the same bits as without the pass); one the rounds can't clear (no way out within the limit, or
    /// none at all) ends at the least deep of three-vrm's tail and the rounds' (the first of equals), never deeper.
    /// </summary>
    DVector3 TurnOut(SpringJointSetup joint, ReadOnlySpan<DAffine> slots, DVector3 position, DVector3 rest, DVector3 tail, double length,
        SpringLimit? limit, DQuaternion space, DQuaternion back)
    {
        var shallowest = Depth(joint, slots, tail);
        if (shallowest <= 0)
            return tail;
        var best = tail;
        for (var round = 0; round < PassRounds; round++)
        {
            foreach (var c in joint.Colliders)
            {
                var collider = _colliders[c];
                if (OutOfReach(c, tail, joint.HitRadius) || Test(c, slots, tail, joint.HitRadius).Distance >= 0)
                    continue;
                var slot = slots[collider.Slot];
                var centre = slot.Point(collider.Offset);
                if (collider.Shape == SpringShape.Plane)
                {
                    // The tail on the plane's side at the hit radius: n·d ≥ (h − (head − point)·n) / length.
                    var normal = slot.Normal(collider.Tail);
                    var least = (joint.HitRadius + Clearance - (position - centre).Dot(normal)) / length;
                    tail = position + Turn((tail - position).Normalized(), normal, least, rest).Normalized() * length;
                    continue;
                }
                // A sphere, or a capsule by its point nearest the tail (a sphere there).
                var nearest = centre;
                if (collider.Shape == SpringShape.Capsule)
                {
                    var axis = (slot with { T = centre }).Point(collider.Tail - collider.Offset) - centre;
                    var dot = axis.Dot(tail - centre);
                    var lengthSquared = axis.LengthSquared;
                    nearest = dot <= 0 ? centre : lengthSquared <= dot ? centre + axis : centre + axis * (dot / lengthSquared);
                }
                // Outside the ball of reach r about c: |head − c + length·d|² ≥ r², so n·d ≥ (r² − D² − length²) / (2·length·D)
                // with n the unit from c to the head and D their distance (the head at c: no way is better than another).
                var reach = collider.Radius + joint.HitRadius + Clearance;
                var away = position - nearest;
                var apart = away.Length;
                if (apart > 0)
                {
                    var least = (reach * reach - apart * apart - length * length) / (2 * length * apart);
                    tail = position + Turn((tail - position).Normalized(), away * (1 / apart), least, rest).Normalized() * length;
                }
            }
            tail = position + Held(limit, space, back, (tail - position).Normalized()) * length;
            var depth = Depth(joint, slots, tail);
            if (depth <= 0)
                return tail;
            if (depth < shallowest)
                (best, shallowest) = (tail, depth);
        }
        return best;
    }

    /// <summary>
    /// How deep <paramref name="tail"/> is in the deepest of the joint's colliders (with its hit radius); 0 or less: inside
    /// none (a skipped collider, out of reach, is outside: only how far outside, which no caller reads, can differ).
    /// </summary>
    double Depth(SpringJointSetup joint, ReadOnlySpan<DAffine> slots, DVector3 tail)
    {
        var deepest = double.NegativeInfinity;
        foreach (var c in joint.Colliders)
            if (!OutOfReach(c, tail, joint.HitRadius))
                deepest = Math.Max(deepest, -Test(c, slots, tail, joint.HitRadius).Distance);
        return deepest;
    }

    /// <summary>
    /// The unit direction nearest <paramref name="d"/> with n·d ≥ <paramref name="least"/> (<paramref name="n"/> unit,
    /// <paramref name="d"/> short of it): on the circle n·d = least, toward <paramref name="d"/>. Straight into the
    /// collider (d along −n), no turn is the smallest: toward the bone's axis at rest (<paramref name="rest"/>), or when that
    /// too is along n, toward the world's X (Z when n is nearer X). Past 1, no direction clears it: straight out, n.
    /// </summary>
    static DVector3 Turn(DVector3 d, DVector3 n, double least, DVector3 rest)
    {
        if (least >= 1)
            return n;
        var across = d - n * n.Dot(d);
        if (across.LengthSquared < StraightOn)
        {
            across = rest - n * n.Dot(rest);
            if (across.LengthSquared < StraightOn)
            {
                var world = Math.Abs(n.X) <= Math.Abs(n.Z) ? new DVector3(1, 0, 0) : new DVector3(0, 0, 1);
                across = world - n * n.Dot(world);
            }
        }
        return n * least + across.Normalized() * Math.Sqrt(1 - least * least);
    }

    /// <summary>How far the tail that moved most moved in the last step (0 after a <see cref="Reset"/>): under a micrometre, the chain has settled.</summary>
    public double LargestMove
    {
        get
        {
            var largest = 0.0;
            for (var j = 0; j < _joints.Length; j++)
                largest = Math.Max(largest, (_current[j] - _previous[j]).Length);
            return largest;
        }
    }

    /// <summary>Takes the state (tails, turns, lengths) of <paramref name="other"/>, a solver of the same chain.</summary>
    public void CopyStateFrom(SpringSolver other)
    {
        if (other.Count != Count)
            throw new ArgumentException("the solvers' chains differ");
        Array.Copy(other._world, _world, Count);
        Array.Copy(other._current, _current, Count);
        Array.Copy(other._previous, _previous, Count);
        Array.Copy(other._position, _position, Count);
        Array.Copy(other._length, _length, Count);
        Array.Copy(other._rotation, _rotation, Count);
        Array.Copy(other._lastRotation, _lastRotation, Count);
    }

    /// <summary>Moves every tail (now and at the step before) by <paramref name="jump"/>: the chains carried with their figure.</summary>
    public void Carry(DAffine jump)
    {
        for (var j = 0; j < _joints.Length; j++)
        {
            _current[j] = jump.Point(_current[j]);
            _previous[j] = jump.Point(_previous[j]);
            _position[j] = jump.Point(_position[j]);
        }
    }

    /// <summary>How far <paramref name="tail"/> (with <paramref name="hitRadius"/>) is from the collider at the slots' worlds (below 0: inside by that much).</summary>
    public static double Distance(SpringColliderSetup collider, ReadOnlySpan<DAffine> slots, DVector3 tail, double hitRadius) =>
        Collide(collider, slots, tail, hitRadius).Distance;

    /// <summary>
    /// How far <paramref name="tail"/> (with its radius) is from the collider (below 0: inside by that much) and the way
    /// it is pushed out: three-vrm's shapes (VRMSpringBoneColliderShapeSphere, Capsule, Plane), in their order of operations.
    /// </summary>
    static (double Distance, DVector3 Direction) Collide(SpringColliderSetup collider, ReadOnlySpan<DAffine> slots, DVector3 tail, double hitRadius)
    {
        var slot = slots[collider.Slot];
        var centre = slot.Point(collider.Offset);
        switch (collider.Shape)
        {
            case SpringShape.Sphere:
            {
                var delta = tail - centre;
                var length = delta.Length;
                var distance = length - hitRadius - collider.Radius;
                return (distance, distance < 0 ? delta * (1 / length) : delta);
            }
            case SpringShape.Capsule:
            {
                // The capsule's axis in the world: its tail less its offset, through the slot's turn and scale.
                var axis = (slot with { T = centre }).Point(collider.Tail - collider.Offset) - centre;
                var lengthSquared = axis.LengthSquared;
                var delta = tail - centre;
                var dot = axis.Dot(delta);
                if (dot <= 0)
                {
                    // Nearest the offset's end.
                }
                else if (lengthSquared <= dot)
                    delta -= axis;
                else
                    delta -= axis * (dot / lengthSquared);
                var length = delta.Length;
                var distance = length - hitRadius - collider.Radius;
                return (distance, distance < 0 ? delta * (1 / length) : delta);
            }
            default:
            {
                var normal = slot.Normal(collider.Tail);
                return ((tail - centre).Dot(normal) - hitRadius, normal);
            }
        }
    }
}
