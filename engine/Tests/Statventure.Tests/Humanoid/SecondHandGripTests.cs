using System.Numerics;
using Statventure.Animation;
using Statventure.Render3D;
using Statventure.Tests.Anime;
using Xunit.Abstractions;

namespace Statventure.Tests.Humanoid;

/// <summary>
/// The second hand's grip (GM3-P51; Docs/Animation.md, "The second hand's grip"; Docs/Game/Arms.md, "How it works", step
/// 22): the six clips that hold an item in both hands carry their grip, and on a body other than the one they were keyed on
/// the second arm is solved, two bones, so that the hand's socket takes the place and turn it has in the main socket's frame
/// on the keyed body, the place's offsets times the item's size in the hand (Q2); out of reach the arm points straight at
/// it, clamped and counted; while the bow is drawn the string hand takes its own distance behind the grip (the user's Q102 of
/// GM3); it holds until the shot and lets go over a tenth of a second (Q103); nothing changes on the keyed body. Held on
/// GM2's bodies and the six fit mannequins.
/// </summary>
public class SecondHandGripTests(ITestOutputHelper output)
{
    const double Fps = 60;
    const string KeyedOn = "models/humanoid/bodies/human-male-average";

    /// <summary>The six clips' grips: the main socket, the second hand's side, the event it holds until, the draw's frames.</summary>
    static readonly (string Clip, string Main, string Side, string? Until, (int From, int To)? Draw)[] Held =
    [
        ("hold-two-handed", "socket.hand.R", "L", null, null),
        ("swing-two-handed", "socket.hand.R", "L", null, null),
        ("hold-crossbow", "socket.hand.R", "L", null, null),
        ("crossbow", "socket.hand.R", "L", null, null),
        ("hold-bow", "socket.hand.L", "R", null, null),
        ("bow", "socket.hand.L", "R", "shoot", (0, 25)),
    ];

    /// <summary>A place and a turn within these count as the place and the turn (metres, degrees): float32 poses.</summary>
    const double Near = 5e-5, NearTurn = 0.01;

    static ModelData Body(string name) => name.StartsWith("fit/", StringComparison.Ordinal) ? AnimeFiles.Load($"mannequins/{name[4..]}") : HumanoidFiles.Load($"bodies/{name}");

    public static TheoryData<string> OtherBodies => new(
        "human-female-average", "hobbit-male-slender", "goliath-male-strong",
        "fit/human-female-average", "fit/human-female-slender", "fit/human-female-strong", "fit/human-male-average", "fit/human-male-slender", "fit/human-male-strong");

    /// <summary>
    /// The six clips carry their grip (the library's table, library.py's GRIPS), keyed on the man, the second arm's upper arm,
    /// forearm and hand, its socket under the hand; the bow's until the shot, drawn from frame 0 to frame 25 (its keys: the
    /// string at rest, the full draw); no other clip of the library or the test library has one.
    /// </summary>
    [Fact]
    public void TheSixClipsCarryTheirGrips()
    {
        foreach (var clip in HumanoidClipList.Clips())
        {
            var entry = Held.SingleOrDefault(h => h.Clip == clip.Name);
            if (entry.Clip is null)
            {
                Assert.True(clip.Grip == null, $"{clip.Name} has a grip");
                continue;
            }
            var grip = clip.Grip;
            Assert.True(grip != null, $"{clip.Name} has no grip");
            var s = entry.Side;
            Assert.Equal((KeyedOn, entry.Main, $"socket.hand.{s}", $"upper_arm.{s} forearm.{s} hand.{s}", entry.Until),
                (grip.Data.KeyedOn, grip.Data.Main, grip.Data.Socket, string.Join(" ", grip.Data.Chain), grip.Data.Until));
            Assert.NotNull(grip.KeyedBody);
            Assert.Equal(HumanoidClipList.Of(clip.Name).Frames + 1, grip.Times.Length);
            Assert.Equal(entry.Until is null ? double.PositiveInfinity : clip.Events.Single(e => e.Name == "shoot").Time, grip.Until);
            Assert.Equal(entry.Draw is { } draw ? (Math.Round(draw.From / Fps, 6), Math.Round(draw.To / Fps, 6)) : ((double, double)?)null,
                grip.Data.DrawFrom is { } from ? (Math.Round(from, 6), Math.Round(grip.Data.DrawTo!.Value, 6)) : null);
            Assert.Equal(entry.Draw ?? (-1, -1), (grip.DrawFrom, grip.DrawTo));
        }
        Assert.All(AnimationClip.AllOf(HumanoidFiles.TestClips), c => Assert.Null(c.Grip));
    }

    /// <summary>
    /// On the keyed body the second hand is on the item: on the two-handed weapon's line 140 mm below the main hand, on the
    /// crossbow's stock at across 0, up 40, ahead 180 mm, at the bow's string 160 mm behind the grip while the bow is held
    /// (GM3-P51's measure), so the grip is the item's.
    /// </summary>
    [Fact]
    public void OnTheKeyedBodyTheSecondHandIsOnTheItem()
    {
        foreach (var (name, _, _, _, _) in Held)
        {
            var grip = HumanoidClipList.Clip(name).Grip!;
            for (var k = 0; k < grip.Times.Length; k++)
            {
                var (place, turn) = grip.KeyedAt(k);
                Vector3? expected = name switch
                {
                    "hold-two-handed" or "swing-two-handed" => new Vector3(0, place.Y, 0),
                    "hold-crossbow" or "crossbow" => new Vector3(0, 0.040f, 0.180f),
                    "hold-bow" => new Vector3(0, 0, -0.160f),
                    _ => null,
                };
                if (expected is { } at)
                    Assert.True(Vector3.Distance(place, at) < 0.001, $"{name} at key {k}: {place}");
                if (name.EndsWith("two-handed", StringComparison.Ordinal))
                    Assert.InRange(place.Y, -0.143f, -0.137f);
                Assert.Equal(1, turn.Length(), 5);
            }
        }
    }

    /// <summary>
    /// On the body the clips were keyed on nothing changes: each grip clip's binding on the man has no grip, and its poses
    /// are the clip's without it to the bit, on frames and between them.
    /// </summary>
    [Fact]
    public void OnTheKeyedBodyNothingChanges()
    {
        var skeleton = new Skeleton(HumanoidFiles.Load("bodies/human-male-average"));
        foreach (var (name, _, _, _, _) in Held)
        {
            var clip = HumanoidClipList.Clip(name);
            var held = new ClipBinding(clip, skeleton);
            Assert.True(held.Grip == null, $"{name}: the man's grip moves {held.Grip?.Changed} keys");
            var free = new ClipBinding(clip, skeleton, contacts: true, grip: false);
            var (a, b) = (new PoseBuffer(skeleton), new PoseBuffer(skeleton));
            for (var t = 0.0; t <= clip.Duration + 1e-9; t += 0.5 / Fps)
            {
                a.Clear();
                b.Clear();
                held.Sample(t, a);
                free.Sample(t, b);
                Assert.True(a.Translation.AsSpan().SequenceEqual(b.Translation) && a.Rotation.AsSpan().SequenceEqual(b.Rotation), $"{name} at {t}");
            }
        }
    }

    /// <summary>
    /// On every other body (GM2's three, the six fit mannequins) the second hand's socket lands where it is on the man, in
    /// the main socket's frame, at every key the grip holds, its place and its turn, but while the bow is drawn at its own
    /// distance behind the grip as far as the man's draw has gone (Q102: the place's Z the keyed draw's share of the way from
    /// the keyed one to the body's own, the clip's turns' on that body); where it can't (out of the arm's reach) the arm is
    /// straight and points at where the wrist should be, the hand turned as it should be, and the key is counted. After the
    /// bow's shot each of the arm's turns is the grip's weight's share of the way from the clip's own to the turn that lands
    /// (Q103: that turn, found back from the share, lands or is clamped), and from 0.1 s after it on the clip's own. The fit
    /// mannequins and GM2's woman land everywhere.
    /// </summary>
    [Theory]
    [MemberData(nameof(OtherBodies))]
    public void OnEveryOtherBodyTheHandLandsOrIsClamped(string body)
    {
        var model = Body(body);
        var skeleton = new Skeleton(model);
        foreach (var (name, main, side, _, draw) in Held)
        {
            var clip = HumanoidClipList.Clip(name);
            var binding = new ClipBinding(clip, skeleton);
            var free = new ClipBinding(clip, skeleton, contacts: true, grip: false);
            var grip = clip.Grip!;
            var correction = binding.Grip;
            Assert.True(correction != null, $"{body} {name}: no grip");
            var (m, s) = (skeleton.Find(main), skeleton.Find($"socket.hand.{side}"));
            var (upper, fore, hand) = (skeleton.Find($"upper_arm.{side}"), skeleton.Find($"forearm.{side}"), skeleton.Find($"hand.{side}"));
            var (clamped, changed, largest, leftOver) = (0, 0, 0.0, 0.0);
            var (a, b) = (new PoseBuffer(skeleton), new PoseBuffer(skeleton));
            for (var k = 0; k < grip.Times.Length; k++)
            {
                var time = grip.Times[k];
                a.Clear();
                b.Clear();
                binding.Sample(time, a);
                free.Sample(time, b);
                var weight = grip.Weight(time);
                if (weight == 0)
                {
                    Assert.True(a.Rotation.AsSpan().SequenceEqual(b.Rotation), $"{body} {name} at key {k}, after the shot: the arm isn't the clip's");
                    continue;
                }
                var (keyedTurn, before) = (grip.KeyedAt(k).Turn, Relative(model.WorldMatrices(b.ToPose()), m, s));
                var target = Target(grip, k, draw, 1, before.Translation);
                var off = Vector3.Distance(before.Translation, target);
                largest = Math.Max(largest, off);
                if (off >= GripRule.Settled || Degrees(Quaternion.CreateFromRotationMatrix(before), keyedTurn) > 1e-4)
                    changed++;
                if (weight < 1)
                    Unfade(a, b, [upper, fore, hand], weight);
                var world = model.WorldMatrices(a.ToPose());
                var rel = Relative(world, m, s);
                Assert.True(Degrees(Quaternion.CreateFromRotationMatrix(rel), keyedTurn) < NearTurn, $"{body} {name} at key {k}: the hand turned {Degrees(Quaternion.CreateFromRotationMatrix(rel), keyedTurn):F4}° off");
                var miss = Vector3.Distance(rel.Translation, target);
                if (miss < Near)
                    continue;
                // Out of reach: the arm straight, pointing at where the wrist should be (the socket's place less its
                // offset from the wrist, the hand turned as it should be), which is beyond it.
                clamped++;
                leftOver = Math.Max(leftOver, miss);
                var goal = Vector3.Transform(target, MainFrame(world, m));
                var wristGoal = goal - (world[s].Translation - world[hand].Translation);
                var (shoulder, elbow, wrist) = (world[upper].Translation, world[fore].Translation, world[hand].Translation);
                Assert.True(Degrees(elbow - shoulder, wrist - elbow) < NearTurn, $"{body} {name} at key {k}: clamped with the elbow bent {Degrees(elbow - shoulder, wrist - elbow):F4}°");
                Assert.True(Degrees(wrist - shoulder, wristGoal - shoulder) < NearTurn, $"{body} {name} at key {k}: clamped, pointing {Degrees(wrist - shoulder, wristGoal - shoulder):F4}° off");
                Assert.True(Vector3.Distance(wristGoal, shoulder) > Vector3.Distance(wrist, shoulder), $"{body} {name} at key {k}: clamped within reach");
            }
            output.WriteLine($"{body} {name}: {correction.Changed} of {correction.Keys} keys moved, the most {correction.LargestMove * 1000:F1} mm; {correction.Clamped} clamped, left at most {correction.LeftOver * 1000:F1} mm");
            Assert.Equal((grip.Times.Length, changed, clamped), (correction.Keys, correction.Changed, correction.Clamped));
            Assert.Equal(largest, correction.LargestMove, 5);
            Assert.Equal(leftOver, correction.LeftOver, 5);
            if (body.StartsWith("fit/", StringComparison.Ordinal) || body == "human-female-average")
                Assert.True(clamped == 0, $"{body} {name}: {clamped} keys out of reach");
        }
    }

    /// <summary>
    /// The item's size in the hand (Q2) scales the place's offsets and not the turn: on the fit woman with an item 0.8 and
    /// 1.25 times the keyed size the socket lands at the keyed place times the size, turned as keyed; on the man a size
    /// other than 1 moves his hand too. A size is a finite number above 0.
    /// </summary>
    [Fact]
    public void TheItemsSizeScalesThePlace()
    {
        foreach (var (body, size) in new[] { ("fit/human-female-average", 0.8), ("fit/human-female-average", 1.25), ("human-male-average", 0.8) })
        {
            var model = Body(body);
            var skeleton = new Skeleton(model);
            foreach (var name in new[] { "hold-two-handed", "crossbow" })
            {
                var clip = HumanoidClipList.Clip(name);
                var binding = new ClipBinding(clip, skeleton, size);
                Assert.Equal(size, binding.ItemSize);
                Assert.True(binding.Grip is { Clamped: 0 } grip && grip.Changed == grip.Keys, $"{body} {name} at {size}: {binding.Grip?.Changed} keys moved, {binding.Grip?.Clamped} clamped");
                var (m, s) = (skeleton.Find("socket.hand.R"), skeleton.Find("socket.hand.L"));
                var buffer = new PoseBuffer(skeleton);
                for (var k = 0; k < clip.Grip!.Times.Length; k += 7)
                {
                    buffer.Clear();
                    binding.Sample(clip.Grip.Times[k], buffer);
                    var rel = Relative(model.WorldMatrices(buffer.ToPose()), m, s);
                    var (place, turn) = clip.Grip.KeyedAt(k);
                    Assert.True(Vector3.Distance(rel.Translation, place * (float)size) < Near, $"{body} {name} at {size}, key {k}: {rel.Translation} for {place * (float)size}");
                    Assert.True(Degrees(Quaternion.CreateFromRotationMatrix(rel), turn) < NearTurn, $"{body} {name} at {size}, key {k}: turned off");
                }
            }
        }
        var man = new Skeleton(HumanoidFiles.Load("bodies/human-male-average"));
        var hold = HumanoidClipList.Clip("hold-two-handed");
        Assert.Equal(1.0, new ClipBinding(hold, man).ItemSize);
        foreach (var size in new[] { 0, -1, double.NaN, double.PositiveInfinity, double.NegativeInfinity })
            Assert.Throws<ArgumentOutOfRangeException>(() => new ClipBinding(hold, man, size));
    }

    /// <summary>
    /// While the bow is drawn the string hand keeps the keyed place across and along the bow and takes its own distance
    /// behind the grip (the user's Q102 of GM3), its own anchor at the cheek: the draw's keys 0 (the string at rest) and 25
    /// (the full draw); how far drawn the keyed draw's share, 0 at rest, a quarter at frame 12, 1 from the full draw to the
    /// shot, 0 throughout in the held stance. On the fit woman and the hobbit the hand at rest is at the keyed place (the
    /// string 160 mm behind the grip); drawn, its Z is the body's own (where the clip's turns put it there), more than 150 mm
    /// short of the man's 732, and its across and along offsets are the man's; with an item 0.8 times the keyed size those
    /// scale and the own distance doesn't.
    /// </summary>
    [Fact]
    public void WhileTheBowIsDrawnTheStringHandKeepsItsOwnAnchor()
    {
        var clip = HumanoidClipList.Clip("bow");
        var grip = clip.Grip!;
        Assert.Equal(0, grip.Drawn(0));
        Assert.InRange(grip.Drawn(12), 0.2, 0.25);
        for (var k = 25; k <= 36; k++)
            Assert.Equal(1, grip.Drawn(k));
        var held = HumanoidClipList.Clip("hold-bow").Grip!;
        Assert.Equal((-1, -1), (held.DrawFrom, held.DrawTo));
        Assert.All(Enumerable.Range(0, held.Times.Length), k => Assert.Equal(0, held.Drawn(k)));
        foreach (var (body, size) in new[] { ("fit/human-female-average", 1.0), ("hobbit-male-slender", 1.0), ("fit/human-female-average", 0.8) })
        {
            var model = Body(body);
            var skeleton = new Skeleton(model);
            var binding = new ClipBinding(clip, skeleton, size);
            var free = new ClipBinding(clip, skeleton, contacts: true, grip: false);
            var (m, s) = (skeleton.Find("socket.hand.L"), skeleton.Find("socket.hand.R"));
            var (a, b) = (new PoseBuffer(skeleton), new PoseBuffer(skeleton));
            foreach (var k in new[] { 0, 25, 30, 34, 36 })
            {
                a.Clear();
                b.Clear();
                binding.Sample(grip.Times[k], a);
                free.Sample(grip.Times[k], b);
                var (place, own) = (Relative(model.WorldMatrices(a.ToPose()), m, s).Translation, Relative(model.WorldMatrices(b.ToPose()), m, s).Translation);
                var keyed = grip.KeyedAt(k).Place * (float)size;
                var expected = k == 0 ? keyed : keyed with { Z = own.Z };
                Assert.True(Vector3.Distance(place, expected) < Near, $"{body} at {size}, key {k}: {place} for {expected}");
                if (k > 0)
                    Assert.True(grip.KeyedAt(k).Place.Z < -0.73f && place.Z - grip.KeyedAt(k).Place.Z > 0.15, $"{body} at {size}, key {k}: drawn to {place.Z}");
            }
        }
    }

    /// <summary>
    /// The bow's string hand holds until the shot (its event at 0.6 s, frame 36) and lets go over a tenth of a second (the
    /// user's Q103 of GM3): the grip's weight 1 up to the shot, 5/6 a frame after it, ½ at 0.05 s, 1/6 at frame 41, 0 from
    /// 0.1 s (frame 42) on. On the fit woman the 37 keys up to the shot and the five after it are moved, the hand on its way
    /// to the clip's own place nearer it at each of them (and still a millimetre off it or more), on it at frame 42; the
    /// held stance holds throughout.
    /// </summary>
    [Fact]
    public void TheStringHandLetsGoOverATenthOfASecondAfterTheShot()
    {
        var clip = HumanoidClipList.Clip("bow");
        var grip = clip.Grip!;
        Assert.Equal(0.6, grip.Until, 12);
        Assert.Equal(0.1, GripRule.Fade);
        var shot = Array.FindIndex(grip.Times, t => Math.Abs(t - grip.Until) < GripRule.AtEvent);
        Assert.Equal(36, shot);
        Assert.Equal(1, grip.Weight(grip.Times[shot]));
        Assert.Equal(1, grip.Weight(grip.Until + GripRule.AtEvent));
        Assert.Equal(5.0 / 6, grip.Weight(grip.Times[shot + 1]), 5);
        Assert.Equal(0.5, grip.Weight(grip.Until + GripRule.Fade / 2), 12);
        Assert.Equal(1.0 / 6, grip.Weight(grip.Times[shot + 5]), 5);
        Assert.Equal(0, grip.Weight(grip.Times[shot + 6]));
        Assert.Equal(0, grip.Weight(grip.Until + GripRule.Fade - GripRule.AtEvent));
        var model = Body("fit/human-female-average");
        var skeleton = new Skeleton(model);
        var binding = new ClipBinding(clip, skeleton);
        var free = new ClipBinding(clip, skeleton, contacts: true, grip: false);
        Assert.Equal(shot + 6, binding.Grip!.Changed);
        var (m, s) = (skeleton.Find("socket.hand.L"), skeleton.Find("socket.hand.R"));
        var (a, b) = (new PoseBuffer(skeleton), new PoseBuffer(skeleton));
        var last = double.PositiveInfinity;
        for (var k = shot; k <= shot + 6; k++)
        {
            a.Clear();
            b.Clear();
            binding.Sample(grip.Times[k], a);
            free.Sample(grip.Times[k], b);
            var away = Vector3.Distance(model.WorldMatrices(a.ToPose())[s].Translation, model.WorldMatrices(b.ToPose())[s].Translation);
            output.WriteLine($"key {k}: the string hand {away * 1000:F1} mm from the clip's own place");
            Assert.True(k < shot + 6 ? away < last && away > 0.001 : away == 0, $"key {k}: {away * 1000:F1} mm from the clip's own place after {last * 1000:F1}");
            last = away;
        }
        var hold = HumanoidClipList.Clip("hold-bow");
        Assert.Equal(double.PositiveInfinity, hold.Grip!.Until);
        Assert.Equal(1, hold.Grip.Weight(1e9));
    }

    /// <summary>
    /// A grip is worked out once per body, clip and size (the skeleton keeps it): two bindings share it, another size or
    /// another skeleton of the same body works out its own; the keyed body's places once per clip.
    /// </summary>
    [Fact]
    public void AGripIsWorkedOutOncePerBodyClipAndSize()
    {
        var model = Body("fit/human-male-average");
        var skeleton = new Skeleton(model);
        var clip = HumanoidClipList.Clip("hold-crossbow");
        var first = new ClipBinding(clip, skeleton).Grip;
        Assert.NotNull(first);
        Assert.Same(first, new ClipBinding(clip, skeleton).Grip);
        Assert.Same(first, new ClipBinding(clip, skeleton, 1.0).Grip);
        Assert.NotSame(first, new ClipBinding(clip, skeleton, 0.9).Grip);
        Assert.NotSame(first, new ClipBinding(clip, new Skeleton(model)).Grip);
        Assert.Same(clip.Grip!.Keyed, clip.Grip.Keyed);
    }

    /// <summary>
    /// A grip clip loaded without the body it was keyed on (its library alone) is refused when bound to a body, naming the
    /// clip and the body; a skeleton without the grip's sockets or joints (the library's own) plays it as keyed.
    /// </summary>
    [Fact]
    public void AGripWithoutItsKeyedBodyIsRefusedOnABody()
    {
        var library = HumanoidFiles.Load("clips");
        var hold = AnimationClip.AllOf(library).Single(c => c.Name == "hold-two-handed");
        Assert.Null(hold.Grip!.KeyedBody);
        var problem = Assert.Throws<InvalidOperationException>(() => new ClipBinding(hold, new Skeleton(Body("fit/human-female-average"))));
        Assert.Contains("hold-two-handed", problem.Message);
        Assert.Contains(KeyedOn, problem.Message);
        Assert.Null(new ClipBinding(hold, new Skeleton(library)).Grip);
    }

    /// <summary>
    /// Where the second socket should be at key <paramref name="k"/> in the main socket's frame: the keyed place times the
    /// size, but while drawn (Q102) its Z the keyed draw's share of the way (from the draw's first key to its full one, 0 to 1)
    /// from the keyed Z to <paramref name="own"/>'s, the body's own.
    /// </summary>
    static Vector3 Target(ClipGrip grip, int k, (int From, int To)? draw, double size, Vector3 own)
    {
        var keyed = grip.KeyedAt(k).Place;
        var place = keyed * (float)size;
        if (draw is not { } d || k < d.From)
            return place;
        var (rest, full) = (grip.KeyedAt(d.From).Place.Z, grip.KeyedAt(d.To).Place.Z);
        var drawn = Math.Clamp(((double)keyed.Z - rest) / (full - rest), 0, 1);
        return place with { Z = (float)((1 - drawn) * place.Z + drawn * own.Z) };
    }

    /// <summary>
    /// The arm's turns the grip lets go of (Q103), found back from a fade's: each joint's in <paramref name="faded"/> is
    /// <paramref name="weight"/>'s share of the way from its own (<paramref name="own"/>) to the held one, so the held one is
    /// the own turned on by the turn between them over the share.
    /// </summary>
    static void Unfade(PoseBuffer faded, PoseBuffer own, int[] joints, double weight)
    {
        foreach (var j in joints)
        {
            var o = Quaternion.Normalize(new Quaternion((float)own.Rotation[4 * j], (float)own.Rotation[4 * j + 1], (float)own.Rotation[4 * j + 2], (float)own.Rotation[4 * j + 3]));
            var f = Quaternion.Normalize(new Quaternion((float)faded.Rotation[4 * j], (float)faded.Rotation[4 * j + 1], (float)faded.Rotation[4 * j + 2], (float)faded.Rotation[4 * j + 3]));
            var d = Quaternion.Conjugate(o) * f;
            if (d.W < 0)
                d = -d;
            var axis = new Vector3(d.X, d.Y, d.Z);
            var angle = 2 * Math.Atan2(axis.Length(), d.W);
            var held = axis.Length() < 1e-12 ? o : o * Quaternion.CreateFromAxisAngle(Vector3.Normalize(axis), (float)(angle / weight));
            (faded.Rotation[4 * j], faded.Rotation[4 * j + 1], faded.Rotation[4 * j + 2], faded.Rotation[4 * j + 3]) = (held.X, held.Y, held.Z, held.W);
        }
    }

    /// <summary>
    /// A second hand on its place but turned off its turn is turned (the solve's step 4 alone): on the keyed man at a key of
    /// the two-handed stance, the socket's keyed turn turned 10° about the line from the socket to the wrist moves the
    /// hand's turn only (the wrist stays where it is, so the upper arm and the forearm keep their turns to the bit), and the
    /// socket then lies on its place with that turn; as keyed nothing moves.
    /// </summary>
    [Fact]
    public void ASecondHandOnItsPlaceButTurnedOffItIsOnlyTurned()
    {
        var model = HumanoidFiles.Load("bodies/human-male-average");
        var skeleton = new Skeleton(model);
        var clip = HumanoidClipList.Clip("hold-two-handed");
        var grip = clip.Grip!;
        var binding = new ClipBinding(clip, skeleton, contacts: true);
        var (main, socket) = (skeleton.Find("socket.hand.R"), skeleton.Find("socket.hand.L"));
        int[] arm = [skeleton.Find("upper_arm.L"), skeleton.Find("forearm.L"), skeleton.Find("hand.L")];
        var buffer = new PoseBuffer(skeleton);
        binding.Sample(grip.Times[30], buffer);
        var asKeyed = new GripSolve(model, buffer, arm, main, socket);
        asKeyed.Run(grip.Keyed[30], 1, 0);
        Assert.False(asKeyed.Moved);
        var world = model.WorldMatrices(buffer.ToPose());
        var inHand = GripFrame.Of(world[socket]).In(GripFrame.Of(world[arm[2]]));
        var toWrist = KeySolve.Normalize(KeySolve.Rotate(KeySolve.Conjugate(inHand.Turn), inHand.Place));
        var keyed = grip.Keyed[30];
        var turned = keyed with { Turn = KeySolve.Multiply(keyed.Turn, KeySolve.AxisAngle(toWrist, 10 * Math.PI / 180)) };
        var before = buffer.Rotation.ToArray();
        var solve = new GripSolve(model, buffer, arm, main, socket);
        solve.Run(turned, 1, 0);
        Assert.True(solve.Moved && !solve.Clamped, $"moved {solve.Moved}, clamped {solve.Clamped}");
        for (var j = 0; j < 2; j++)
            Assert.True(buffer.Rotation.AsSpan(4 * arm[j], 4).SequenceEqual(before.AsSpan(4 * arm[j], 4)), $"joint {j} turned");
        var after = GripFrame.Of((world = model.WorldMatrices(buffer.ToPose()))[socket]).In(GripFrame.Of(world[main]));
        var off = Math.Sqrt(Math.Pow(after.Place.X - keyed.Place.X, 2) + Math.Pow(after.Place.Y - keyed.Place.Y, 2) + Math.Pow(after.Place.Z - keyed.Place.Z, 2));
        Assert.True(off < 1e-6, $"the socket moved {off * 1000:F4} mm");
        Assert.True(GripFrame.Angle(after.Turn, turned.Turn) * 180 / Math.PI < NearTurn, $"turned {GripFrame.Angle(after.Turn, turned.Turn) * 180 / Math.PI:F4}° off");
        Assert.True(GripFrame.Angle(after.Turn, keyed.Turn) * 180 / Math.PI > 9.99, "not turned");
    }

    /// <summary>
    /// A place too near the shoulder for the arm (inside its fold: the wrist asked closer to the shoulder than the upper arm's
    /// length less the forearm's) is out of reach too, clamped and counted: on the keyed man at a key of the two-handed stance,
    /// the socket asked where it puts the wrist half that difference from the shoulder, the arm folds shut toward it, the wrist
    /// that difference from the shoulder, and the socket is left the other half short.
    /// </summary>
    [Fact]
    public void APlaceInsideTheArmsFoldIsClampedAndCounted()
    {
        var model = HumanoidFiles.Load("bodies/human-male-average");
        var skeleton = new Skeleton(model);
        var clip = HumanoidClipList.Clip("hold-two-handed");
        var grip = clip.Grip!;
        var binding = new ClipBinding(clip, skeleton, contacts: true);
        var (main, socket) = (skeleton.Find("socket.hand.R"), skeleton.Find("socket.hand.L"));
        int[] arm = [skeleton.Find("upper_arm.L"), skeleton.Find("forearm.L"), skeleton.Find("hand.L")];
        var buffer = new PoseBuffer(skeleton);
        binding.Sample(grip.Times[30], buffer);
        var world = model.WorldMatrices(buffer.ToPose());
        var (shoulder, elbow, wrist) = (KeySolve.Of(world[arm[0]].Translation), KeySolve.Of(world[arm[1]].Translation), KeySolve.Of(world[arm[2]].Translation));
        static double Length((double X, double Y, double Z) v) => Math.Sqrt(KeySolve.Dot(v, v));
        var fold = Math.Abs(Length(KeySolve.Sub(elbow, shoulder)) - Length(KeySolve.Sub(wrist, elbow)));
        Assert.True(fold > 0.002, $"the arm's fold {fold * 1000:F2} mm");
        var frame = GripFrame.Of(world[main]);
        var inHand = GripFrame.Of(world[socket]).In(GripFrame.Of(world[arm[2]]));
        var goalTurn = KeySolve.Multiply(frame.Turn, grip.Keyed[30].Turn);
        var handTurn = KeySolve.Multiply(goalTurn, KeySolve.Conjugate(inHand.Turn));
        var toWrist = KeySolve.Normalize(KeySolve.Sub(wrist, shoulder));
        var asked = KeySolve.Add(shoulder, (toWrist.X * fold / 2, toWrist.Y * fold / 2, toWrist.Z * fold / 2));
        var place = new GripFrame(KeySolve.Add(asked, KeySolve.Rotate(handTurn, inHand.Place)), goalTurn).In(frame);
        var solve = new GripSolve(model, buffer, arm, main, socket);
        solve.Run(place, 1, 0);
        Assert.True(solve.Moved && solve.Clamped, $"moved {solve.Moved}, clamped {solve.Clamped}");
        world = model.WorldMatrices(buffer.ToPose());
        var folded = Length(KeySolve.Sub(KeySolve.Of(world[arm[2]].Translation), shoulder));
        Assert.True(Math.Abs(folded - fold) < 1e-5, $"the wrist {folded * 1000:F3} mm from the shoulder, the fold {fold * 1000:F3}");
        Assert.True(Math.Abs(solve.LeftOver - fold / 2) < 1e-5, $"left {solve.LeftOver * 1000:F3} mm short, not {fold / 2 * 1000:F3}");
    }

    /// <summary>
    /// A clip whose grip the model's checks would refuse is refused when it is loaded, naming the clip: its event not one of
    /// the clip's, a draw of one time, backwards or of no length, or at a time that isn't one of its keys (the gripped
    /// sample's swing, keys at 0, 0.25 and 0.5 s, its event "end"); a draw over two of its key times is their keys.
    /// </summary>
    [Fact]
    public void AGripTheChecksWouldRefuseIsRefusedWhenItsClipIsLoaded()
    {
        static AnimationClip Swing(ModelGrip grip)
        {
            var gripped = Render3D.ModelRecordSamples.Gripped();
            var model = new ModelData
            {
                Nodes = gripped.Nodes, Meshes = gripped.Meshes, Materials = gripped.Materials, Skins = gripped.Skins, Roots = gripped.Roots,
                Animations = [gripped.Animations[0] with { Grip = grip }, gripped.Animations[1]],
            };
            return AnimationClip.AllOf(model)[0];
        }
        var arm = new ModelGrip("models/body", "Bone", "Socket", ["Upper", "Fore", "Hand"]);
        foreach (var (grip, message) in new (ModelGrip, string)[]
        {
            (arm with { Until = "shoot" }, "the clip swing's grip holds until shoot, which isn't one of its events"),
            (arm with { DrawFrom = 0 }, "the clip swing's grip draws from 0 to nothing: a draw is two key times, the first before the second"),
            (arm with { DrawTo = 0.5 }, "the clip swing's grip draws from nothing to 0.5: a draw is two key times, the first before the second"),
            (arm with { DrawFrom = 0.5, DrawTo = 0.25 }, "the clip swing's grip draws from 0.5 to 0.25: a draw is two key times, the first before the second"),
            (arm with { DrawFrom = 0.25, DrawTo = 0.25 }, "the clip swing's grip draws from 0.25 to 0.25: a draw is two key times, the first before the second"),
            (arm with { DrawFrom = 0.3, DrawTo = 0.5 }, "the clip swing's grip draws at 0.3 s, which isn't one of its key times"),
            (arm with { DrawFrom = 0, DrawTo = 0.6 }, "the clip swing's grip draws at 0.6 s, which isn't one of its key times"),
        })
            Assert.Equal(message, Assert.Throws<InvalidDataException>(() => Swing(grip)).Message);
        var drawn = Swing(arm with { Until = "end", DrawFrom = 0.25, DrawTo = 0.5 }).Grip!;
        Assert.Equal((1, 2, 0.5), (drawn.DrawFrom, drawn.DrawTo, drawn.Until));
        Assert.Equal((-1, -1), (Swing(arm).Grip!.DrawFrom, Swing(arm).Grip!.DrawTo));
    }

    /// <summary>The second socket's world in the main socket's frame (row vectors: other × main⁻¹), the scale left out.</summary>
    static Matrix4x4 Relative(Matrix4x4[] world, int main, int socket) => Unscaled(world[socket]) * Inverse(MainFrame(world, main));

    static Matrix4x4 MainFrame(Matrix4x4[] world, int main) => Unscaled(world[main]);

    static Matrix4x4 Unscaled(Matrix4x4 m)
    {
        Matrix4x4.Decompose(m, out _, out var turn, out var place);
        return Matrix4x4.CreateFromQuaternion(Quaternion.Normalize(turn)) * Matrix4x4.CreateTranslation(place);
    }

    static Matrix4x4 Inverse(Matrix4x4 m) => Matrix4x4.Invert(m, out var inverse) ? inverse : throw new InvalidOperationException("no inverse");

    static double Degrees(Quaternion a, Quaternion b)
    {
        var d = Quaternion.Normalize(Quaternion.Conjugate(Quaternion.Normalize(a)) * Quaternion.Normalize(b));
        return 2 * Math.Atan2(new Vector3(d.X, d.Y, d.Z).Length(), Math.Abs(d.W)) * 180 / Math.PI;
    }

    static double Degrees(Vector3 a, Vector3 b) => Math.Atan2(Vector3.Cross(a, b).Length(), Vector3.Dot(a, b)) * 180 / Math.PI;
}
