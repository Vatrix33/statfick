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
/// √: the same inputs give the same bytes on every machine.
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
        for (var j = 0; j < n; j++)
        {
            var joint = _joints[j];
            _initialLocal[j] = DAffine.Compose(joint.Translation, joint.Rotation, joint.Scale);
            _axis[j] = joint.Tail.Normalized();
            // three-vrm's turn of the limit's Y onto the bone's axis: about X for an axis straight down (its sin and cos
            // of π/2 as JavaScript gives them), else the shortest.
            _limitAxis[j] = _axis[j] == new DVector3(0, -1, 0) ? new DQuaternion(1, 0, 0, 6.123233995736766e-17) : DQuaternion.FromTo(new(0, 1, 0), _axis[j]);
        }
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
    public void Step(ReadOnlySpan<DAffine> slots, double seconds)
    {
        for (var j = 0; j < _joints.Length; j++)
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
            var inertia = (_current[j] - _previous[j]) * (1 - joint.Drag);
            var next = _current[j] + inertia;
            next += axis * (joint.Stiffness * seconds);
            next += joint.Gravity * (joint.GravityPower * seconds);
            next = position + Held(limit, space, back, (next - position).Normalized()) * _length[j];
            foreach (var c in joint.Colliders)
            {
                var (distance, direction) = Collide(_colliders[c], slots, next, joint.HitRadius);
                if (distance < 0)
                {
                    next += direction * -distance;
                    next = position + Held(limit, space, back, (next - position).Normalized()) * _length[j];
                }
            }
            if (LastPass)
                next = TurnOut(joint, slots, position, axis, next, _length[j], limit, space, back);
            _previous[j] = _current[j];
            _current[j] = next;
            var to = initial.Inverse().Point(next).Normalized();
            _lastRotation[j] = _rotation[j];
            _rotation[j] = joint.Rotation * DQuaternion.FromTo(_axis[j], to);
            _world[j] = parent * DAffine.Compose(joint.Translation, _rotation[j], joint.Scale);
            _position[j] = position;
        }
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
                if (Collide(collider, slots, tail, joint.HitRadius).Distance >= 0)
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

    /// <summary>How deep <paramref name="tail"/> is in the deepest of the joint's colliders (with its hit radius); 0 or less: inside none.</summary>
    double Depth(SpringJointSetup joint, ReadOnlySpan<DAffine> slots, DVector3 tail)
    {
        var deepest = double.NegativeInfinity;
        foreach (var c in joint.Colliders)
            deepest = Math.Max(deepest, -Collide(_colliders[c], slots, tail, joint.HitRadius).Distance);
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
