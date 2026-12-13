using System.Globalization;
using System.Numerics;
using Statventure.Render3D;
using static Statventure.Animation.KeySolve;

namespace Statventure.Animation;

// The second hand on the item the main hand holds, on a body other than the one the clip was keyed on (GM3-P51, "the second
// hand's grip"; GM3-P12; Docs/Animation.md, "The second hand's grip"; Docs/Game/Arms.md, "How it works", step 22). A
// two-handed weapon, a crossbow or a bow is made to the clips' grips on the man they were keyed on, where the second hand
// lies exactly on the item; on another body the same turns put it off the item. Here the second arm is solved, two bones:
// at each of the clip's key times (straight between) the hand's socket takes the place and turn it has in the main socket's
// frame on the keyed body, the place's offsets times the item's size in the hand (Q2), its upper arm turned about the
// shoulder and its forearm bent in the arm's own plane; out of reach the arm points at the place, clamped and counted.
// While a bow is drawn the string hand keeps the place across and along the bow and takes its own distance behind the grip,
// its own anchor at the cheek (the user's Q102 of GM3); once the arrow is loosed the grip lets go over 0.1 s (Q103).
// Worked out once per skeleton, clip and size after the clip's contacts (GM2-P37), as corrected turns of the arm's three
// joints, so a frame costs what it did; nothing moves on the keyed body. Blender's side is
// Tools/BlenderReference/clip_grips.py, the same arithmetic.

/// <summary>The rule's numbers (GM3-P51; each with its reason in Docs/Game/Arms.md, "How it works", step 22).</summary>
public static class GripRule
{
    /// <summary>What counts as in place (metres): a socket within a micrometre of its place isn't moved for its place.</summary>
    public const double Settled = 1e-6;

    /// <summary>What counts as turned as it should be (radians): a hand within a microradian of its turn isn't turned.</summary>
    public const double SettledTurn = 1e-6;

    /// <summary>
    /// How near a key time is to the event the grip holds until to count as at it (seconds): key times are float32 seconds,
    /// an event's time double (bow's shoot at 0.6 s is the key at 0.60000002 s).
    /// </summary>
    public const double AtEvent = 1e-5;

    /// <summary>
    /// How long the hand takes to let go after the event it holds until (seconds; the user's Q103 of GM3): its arm's turns go
    /// from the grip's to the clip's own, by the share of this time gone (a bow's string hand after the shot, six frames).
    /// </summary>
    public const double Fade = 0.1;
}

/// <summary>
/// A clip's grip (<see cref="ModelAnimation.Grip"/>, GM3-P51): the main socket, the second hand's socket and arm, the event it
/// holds until, a draw's two key times, and the body it was keyed on, given by whoever loaded the clip
/// (<see cref="AnimationClip.AllOf(ModelData, Func{string, ModelData?})"/>). Where the second socket lies in the main
/// socket's frame on the keyed body at the clip's key times is worked out once, the first time a body binds the clip.
/// </summary>
public sealed class ClipGrip
{
    readonly Lazy<GripFrame[]> _keyed;

    internal ClipGrip(AnimationClip clip, ModelGrip data, ModelData? keyedBody)
    {
        Data = data;
        KeyedBody = keyedBody;
        Times = ClipContacts.KeyTimes(clip);
        Until = data.Until is not { } name ? double.PositiveInfinity
            : clip.Events.FirstOrDefault(e => e.Name == name)?.Time ?? throw new InvalidDataException(
                $"the clip {clip.Name}'s grip holds until {name}, which isn't one of its events");
        (DrawFrom, DrawTo) = (KeyAt(data.DrawFrom), KeyAt(data.DrawTo));
        if ((DrawFrom < 0) != (DrawTo < 0) || (DrawFrom >= 0 && DrawTo <= DrawFrom))
            throw new InvalidDataException($"the clip {clip.Name}'s grip draws from {Time(data.DrawFrom)} to {Time(data.DrawTo)}: a draw is two key times, the first before the second");
        _keyed = new Lazy<GripFrame[]>(() => Measure(clip), LazyThreadSafetyMode.ExecutionAndPublication);

        int KeyAt(double? time) => time is not { } t ? -1
            : Array.FindIndex(Times, k => Math.Abs(k - t) <= GripRule.AtEvent) is var index and >= 0 ? index
            : throw new InvalidDataException($"the clip {clip.Name}'s grip draws at {Time(t)} s, which isn't one of its key times");
        static string Time(double? time) => time?.ToString("0.#####", CultureInfo.InvariantCulture) ?? "nothing";
    }

    public ModelGrip Data { get; }
    /// <summary>The model of the body the clip was keyed on (<see cref="ModelGrip.KeyedOn"/>), or null when the clip was loaded without it.</summary>
    public ModelData? KeyedBody { get; }
    /// <summary>The clip's key times (seconds): every key of every channel, in order, once each.</summary>
    public float[] Times { get; }
    /// <summary>The time of the event the hand holds until (seconds), or +∞ when it holds through the clip.</summary>
    public double Until { get; }

    /// <summary>The key at which a draw starts (the string at rest), or -1 for a clip without one.</summary>
    public int DrawFrom { get; }
    /// <summary>The key at which a draw is full, or -1 for a clip without one.</summary>
    public int DrawTo { get; }

    /// <summary>
    /// How much the hand holds at a time (the user's Q103 of GM3): 1 up to the event's time (within
    /// <see cref="GripRule.AtEvent"/>), then less by the share of <see cref="GripRule.Fade"/> gone, 0 from its end on.
    /// </summary>
    public double Weight(double time) =>
        time <= Until + GripRule.AtEvent ? 1 : time >= Until + GripRule.Fade - GripRule.AtEvent ? 0 : 1 - (time - Until) / GripRule.Fade;

    /// <summary>
    /// How far drawn the keyed body is at key <paramref name="index"/> (the user's Q102 of GM3): 0 before the draw and at its
    /// start, then the share of the way the keyed socket has gone behind the main socket (along its Z) from the draw's start to
    /// the full draw, 0 to 1 (1 also beyond it: the loose); 0 throughout for a clip without a draw.
    /// </summary>
    public double Drawn(int index)
    {
        if (DrawFrom < 0 || index < DrawFrom)
            return 0;
        var (rest, full) = (Keyed[DrawFrom].Place.Z, Keyed[DrawTo].Place.Z);
        return Math.Clamp((Keyed[index].Place.Z - rest) / (full - rest), 0, 1);
    }

    /// <summary>Where the second socket lies in the main socket's frame on the keyed body, per key time.</summary>
    internal GripFrame[] Keyed => _keyed.Value;

    /// <summary>The second socket in the main socket's frame on the keyed body, at time <paramref name="index"/>'s key.</summary>
    public (Vector3 Place, Quaternion Turn) KeyedAt(int index)
    {
        var f = Keyed[index];
        return (new Vector3((float)f.Place.X, (float)f.Place.Y, (float)f.Place.Z), new Quaternion((float)f.Turn.X, (float)f.Turn.Y, (float)f.Turn.Z, (float)f.Turn.W));
    }

    GripFrame[] Measure(AnimationClip clip)
    {
        var body = KeyedBody ?? throw new InvalidOperationException(
            $"the clip {clip.Name} has a grip keyed on {Data.KeyedOn}, which wasn't given: load it with its keyed body (AnimationClip.AllOf with the models)");
        var skeleton = new Skeleton(body);
        var (main, socket) = (skeleton.Find(Data.Main), skeleton.Find(Data.Socket));
        if (main < 0 || socket < 0)
            throw new InvalidDataException($"the clip {clip.Name}'s keyed body {Data.KeyedOn} lacks the socket {(main < 0 ? Data.Main : Data.Socket)} of its grip");
        var binding = new ClipBinding(clip, skeleton, contacts: false);
        var buffer = new PoseBuffer(skeleton);
        var result = new GripFrame[Times.Length];
        for (var k = 0; k < Times.Length; k++)
        {
            buffer.Clear();
            binding.Sample(Times[k], buffer);
            var world = body.WorldMatrices(buffer.ToPose());
            result[k] = GripFrame.Of(world[socket]).In(GripFrame.Of(world[main]));
        }
        return result;
    }
}

/// <summary>A place and a turn in double precision (a node's world without its scale, or one frame in another's).</summary>
readonly record struct GripFrame((double X, double Y, double Z) Place, (double X, double Y, double Z, double W) Turn)
{
    public static GripFrame Of(Matrix4x4 world) => new(KeySolve.Of(world.Translation), TurnOf(world));

    /// <summary>This frame seen from <paramref name="other"/>: its place and turn in the other's axes.</summary>
    public GripFrame In(GripFrame other) => new(Rotate(Conjugate(other.Turn), Sub(Place, other.Place)), Multiply(Conjugate(other.Turn), Turn));

    /// <summary>A frame given in this one's axes (its place's offsets times <paramref name="size"/>) in the world.</summary>
    public GripFrame Carry(GripFrame local, double size) =>
        new(Add(Place, Rotate(Turn, (local.Place.X * size, local.Place.Y * size, local.Place.Z * size))), Multiply(Turn, local.Turn));

    /// <summary>The angle (radians) of the turn between two unit turns, the short way: 2 atan2(|v|, |w|) of their difference.</summary>
    public static double Angle((double X, double Y, double Z, double W) a, (double X, double Y, double Z, double W) b)
    {
        var d = Multiply(Conjugate(a), b);
        return 2 * Math.Atan2(Math.Sqrt(d.X * d.X + d.Y * d.Y + d.Z * d.Z), Math.Abs(d.W));
    }
}

/// <summary>
/// What the second hand's grip does on one body (GM3-P51): the turns of the arm's three joints made again at each of the
/// clip's key times, as curves a binding plays instead of the clip's own (straight between keys), and what it met: the keys
/// it changed, the keys where the place was out of the arm's reach (clamped) and how far the socket was then left.
/// </summary>
public sealed class GripCorrection
{
    GripCorrection(Dictionary<int, AnimationCurve> rotations, int keys, int changed, int clamped, double leftOver, double largest)
    {
        Rotations = rotations;
        Keys = keys;
        Changed = changed;
        Clamped = clamped;
        LeftOver = leftOver;
        LargestMove = largest;
    }

    /// <summary>The corrected turns by skeleton node: the upper arm's, the forearm's and the hand's.</summary>
    internal IReadOnlyDictionary<int, AnimationCurve> Rotations { get; }
    /// <summary>The clip's key times.</summary>
    public int Keys { get; }
    /// <summary>Key times at which the grip moved the arm.</summary>
    public int Changed { get; }
    /// <summary>Key times at which the socket's place was out of the arm's reach (the arm straight, or folded, toward it).</summary>
    public int Clamped { get; }
    /// <summary>The farthest a clamped socket was left from its place (metres); 0 when nothing was clamped.</summary>
    public double LeftOver { get; }
    /// <summary>The farthest the socket was from its place before the solve, at a key it holds (metres).</summary>
    public double LargestMove { get; }

    /// <summary>What the correction keeps (bytes): its curves' values and their key times (shared, counted once).</summary>
    public long Bytes => Rotations.Values.Sum(c => 4L * c.Values.Length) + 4L * Rotations.Values.Select(c => c.Times).Distinct().Sum(t => t.Length);

    /// <summary>
    /// The grip's correction of <paramref name="clip"/> on <paramref name="skeleton"/> with the item <paramref name="size"/>
    /// times its keyed size in the hand, or null when it changes nothing (a skeleton without a mesh, such as a clip library's
    /// own, which isn't a body, as for the contacts; one that lacks a socket or a joint of the grip; or the hand already where
    /// it should be at every key: the keyed body).
    /// </summary>
    internal static GripCorrection? Compute(Skeleton skeleton, AnimationClip clip, ClipGrip grip, double size)
    {
        var (main, socket) = (skeleton.Find(grip.Data.Main), skeleton.Find(grip.Data.Socket));
        var arm = grip.Data.Chain.Select(skeleton.Find).ToArray();
        if (skeleton.Model.Nodes.All(n => n.Mesh < 0) || main < 0 || socket < 0 || arm.Length != 3 || arm.Any(j => j < 0))
            return null;
        var keyed = grip.Keyed;
        var times = grip.Times;
        // The clip as this body plays it without the grip: its contacts kept (GM2-P37).
        var binding = new ClipBinding(clip, skeleton, contacts: true);
        var buffer = new PoseBuffer(skeleton);
        var rotations = arm.ToDictionary(n => n, n => new float[times.Length * 4]);
        var own = new double[arm.Length * 4];
        var (changed, clamped, leftOver, largest) = (0, 0, 0.0, 0.0);
        for (var k = 0; k < times.Length; k++)
        {
            buffer.Clear();
            binding.Sample(times[k], buffer);
            var weight = grip.Weight(times[k]);
            if (weight > 0)
            {
                for (var j = 0; j < arm.Length; j++)
                    Array.Copy(buffer.Rotation, 4 * arm[j], own, 4 * j, 4);
                var solve = new GripSolve(skeleton.Model, buffer, arm, main, socket);
                solve.Run(keyed[k], size, grip.Drawn(k));
                if (solve.Moved)
                    changed++;
                if (solve.Clamped)
                {
                    clamped++;
                    leftOver = Math.Max(leftOver, solve.LeftOver);
                }
                largest = Math.Max(largest, solve.Off);
                // Letting go (Q103): each joint's turn the weight's share of the way from the clip's own to the grip's.
                if (solve.Moved && weight < 1)
                    for (var j = 0; j < arm.Length; j++)
                    {
                        var r = 4 * arm[j];
                        var turn = Slerp((own[4 * j], own[4 * j + 1], own[4 * j + 2], own[4 * j + 3]),
                            (buffer.Rotation[r], buffer.Rotation[r + 1], buffer.Rotation[r + 2], buffer.Rotation[r + 3]), weight);
                        (buffer.Rotation[r], buffer.Rotation[r + 1], buffer.Rotation[r + 2], buffer.Rotation[r + 3]) = turn;
                    }
            }
            // A turn as the sample gives it (w ≥ 0 after sampling) or as the solve set it (unit length).
            foreach (var node in arm)
                for (var c = 0; c < 4; c++)
                    rotations[node][4 * k + c] = (float)buffer.Rotation[4 * node + c];
        }
        if (changed == 0)
            return null;
        return new GripCorrection(rotations.ToDictionary(r => r.Key, r => new AnimationCurve(AnimationPath.Rotation, AnimationInterpolation.Linear, times, r.Value)),
            times.Length, changed, clamped, leftOver, largest);
    }

    /// <summary>The turn <paramref name="share"/> of the way from <paramref name="a"/> to <paramref name="b"/> on the short arc (unit turns).</summary>
    internal static (double X, double Y, double Z, double W) Slerp((double X, double Y, double Z, double W) a, (double X, double Y, double Z, double W) b, double share)
    {
        var dot = a.X * b.X + a.Y * b.Y + a.Z * b.Z + a.W * b.W;
        if (dot < 0)
            (b, dot) = ((-b.X, -b.Y, -b.Z, -b.W), -dot);
        var angle = Math.Acos(Math.Min(dot, 1));
        double s = 1 - share, t = share;
        if (angle > 1e-9)
            (s, t) = (Math.Sin((1 - share) * angle) / Math.Sin(angle), Math.Sin(share * angle) / Math.Sin(angle));
        var q = (X: s * a.X + t * b.X, Y: s * a.Y + t * b.Y, Z: s * a.Z + t * b.Z, W: s * a.W + t * b.W);
        var length = Math.Sqrt(q.X * q.X + q.Y * q.Y + q.Z * q.Z + q.W * q.W);
        return (q.X / length, q.Y / length, q.Z / length, q.W / length);
    }
}

/// <summary>
/// The rule at one key time (GM3-P51), on a buffer holding the clip's sample there (its contacts kept):
/// 1. The second socket's place and turn: the keyed one in the main socket's frame, its offsets times the size; while drawn
///    (<see cref="ClipGrip.Drawn"/>, the user's Q102 of GM3) its distance behind the main socket (along its Z) that share of
///    the way from the keyed one to the body's own (where the clip's turns put it on this body: its own anchor).
/// 2. The hand's place and turn that put the socket there (the socket fixed in the hand, as it is in this pose).
/// 3. The wrist to its place by two bones: the forearm bent about the normal of the arm's own plane (the upper arm's and
///    the forearm's directions) to the bend that puts the wrist at the place's distance from the shoulder, keeping the side
///    of straight it is on; then the arm turned about the shoulder by the smallest turn onto the place; out of reach the
///    arm straight (or folded) toward it, clamped. A straight arm (no plane) bends about the forearm's own X made square to
///    the upper arm.
/// 4. The hand turned in the world as the socket's turn asks.
/// </summary>
sealed class GripSolve(ModelData model, PoseBuffer buffer, int[] arm, int main, int socket)
{
    Matrix4x4[] _world = [];

    /// <summary>Whether the arm was moved (the socket off its place or its turn).</summary>
    public bool Moved { get; private set; }
    /// <summary>Whether the place was out of the arm's reach.</summary>
    public bool Clamped { get; private set; }
    /// <summary>How far the socket was from its place before (metres).</summary>
    public double Off { get; private set; }
    /// <summary>How far the socket is from its place after (metres).</summary>
    public double LeftOver { get; private set; }

    public void Run(GripFrame keyed, double size, double drawn)
    {
        _world = model.WorldMatrices(buffer.ToPose());
        var frame = GripFrame.Of(_world[main]);
        var now = GripFrame.Of(_world[socket]);
        if (drawn > 0)
        {
            var behind = (1 - drawn) * keyed.Place.Z * size + drawn * now.In(frame).Place.Z;
            keyed = keyed with { Place = (keyed.Place.X, keyed.Place.Y, behind / size) };
        }
        var goal = frame.Carry(keyed, size);
        Off = Length(Sub(goal.Place, now.Place));
        if (Off < GripRule.Settled && GripFrame.Angle(now.Turn, goal.Turn) < GripRule.SettledTurn)
            return;
        Moved = true;
        var (upper, forearm, hand) = (arm[0], arm[1], arm[2]);
        // The socket as it sits in the hand (this pose's: fixed to it), and the hand's place and turn that put it at the goal.
        var inHand = now.In(GripFrame.Of(_world[hand]));
        var handTurn = Multiply(goal.Turn, Conjugate(inHand.Turn));
        var wrist = Sub(goal.Place, Rotate(handTurn, inHand.Place));
        if (Length(Sub(wrist, KeySolve.Of(_world[hand].Translation))) >= GripRule.Settled)
            Clamped = Bend(upper, forearm, hand, wrist, handTurn);
        else
            SetTurn(hand, TurnOf(_world[forearm]), handTurn);
        _world = model.WorldMatrices(buffer.ToPose());
        LeftOver = Length(Sub(goal.Place, KeySolve.Of(_world[socket].Translation)));
    }

    static double Length((double X, double Y, double Z) v) => Math.Sqrt(Dot(v, v));

    /// <summary>The wrist (the hand's head) to <paramref name="target"/> by the upper arm and the forearm; the hand's world turn <paramref name="handTurn"/>. True when out of reach.</summary>
    bool Bend(int top, int middle, int end, (double X, double Y, double Z) target, (double X, double Y, double Z, double W) handTurn)
    {
        var h = KeySolve.Of(_world[top].Translation);
        var k = KeySolve.Of(_world[middle].Translation);
        var a = KeySolve.Of(_world[end].Translation);
        var p = Sub(a, k);
        var kh = Sub(k, h);
        // The arm's plane: its normal, or for a straight arm the forearm's X square to the upper arm.
        var normal = Cross(kh, p);
        var x = Dot(normal, normal) > 1e-18 * Dot(kh, kh) * Dot(p, p)
            ? Normalize(normal)
            : Normalize(Sub((_world[middle].M11, _world[middle].M12, _world[middle].M13), Scale(kh, Dot(kh, (_world[middle].M11, _world[middle].M12, _world[middle].M13)) / Dot(kh, kh))));
        double alpha = Dot(kh, p), beta = Dot(kh, Cross(x, p));
        var reach = Math.Sqrt(alpha * alpha + beta * beta);
        var toTarget = Sub(target, h);
        var cosine = (Dot(toTarget, toTarget) - Dot(kh, kh) - Dot(p, p)) / 2 / reach;
        var clamped = false;
        if (cosine > 1)
            (cosine, clamped) = (1, true);
        else if (cosine < -1)
            (cosine, clamped) = (-1, true);
        var straight = Math.Atan2(beta, alpha);
        // The bend is the turn away from straight: keep its side.
        var bendAngle = straight + (-straight >= 0 ? 1 : -1) * Math.Acos(cosine);
        var bend = AxisAngle(x, bendAngle);
        var a2 = Add(k, Rotate(bend, p));
        var swing = Between(Sub(a2, h), toTarget);
        var parentTurn = TurnOf(_world[model.Nodes[top].Parent]);
        var (topTurn, middleTurn) = (TurnOf(_world[top]), TurnOf(_world[middle]));
        var topNew = Multiply(swing, topTurn);
        var middleNew = Multiply(Multiply(swing, bend), middleTurn);
        SetTurn(top, parentTurn, topNew);
        SetTurn(middle, topNew, middleNew);
        SetTurn(end, middleNew, handTurn);
        return clamped;
    }

    static (double X, double Y, double Z) Scale((double X, double Y, double Z) v, double s) => (v.X * s, v.Y * s, v.Z * s);

    /// <summary>A joint's channel turn (rest-relative, Blender's pose channel) for a world turn under its parent's.</summary>
    void SetTurn(int node, (double X, double Y, double Z, double W) parentWorld, (double X, double Y, double Z, double W) world)
    {
        var rest = Quaternion.Normalize(model.Nodes[node].Rotation);
        var basis = Multiply(Conjugate(rest), Multiply(Conjugate(parentWorld), world));
        var length = Math.Sqrt(basis.X * basis.X + basis.Y * basis.Y + basis.Z * basis.Z + basis.W * basis.W);
        buffer.Rotation[4 * node] = basis.X / length;
        buffer.Rotation[4 * node + 1] = basis.Y / length;
        buffer.Rotation[4 * node + 2] = basis.Z / length;
        buffer.Rotation[4 * node + 3] = basis.W / length;
        buffer.Set[node] |= ChannelSet.Rotation;
    }
}
