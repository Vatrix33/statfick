using Statventure.Animation;
using Statventure.Render3D;
using Statventure.Tests.Render3D;
using static Statventure.Animation.ConditionDefinition;

namespace Statventure.Tests.Animation;

/// <summary>
/// Bone masks (GM5 step B1; Docs/Animation.md, "Bone masks"): a layer with a mask plays on its mask's bones alone, there as
/// it would without one, and leaves every other node to the layers below to the bit, whatever it blends by, through its
/// fades and with its own time running. Blender's NLA has no masks, so the engine's own evaluation without the mask, which
/// is held to Blender's, is the reference on both sides; Blender's own of a layer whose actions have only the mask's bones'
/// curves: <see cref="AnimationReferenceTests"/>, <c>nla-mask</c>.
/// </summary>
public class BoneMaskTests
{
    static readonly ModelData Figure = ModelData.Load(Path.Combine(Render3DReferenceTests.ModelDirectory, "figure.glb"));
    static readonly AnimationClip[] Clips = AnimationClip.AllOf(Figure);
    const double Frame = 1 / 60.0;

    /// <summary>The right arm of the test figure: what the swing turns with its hips and its chest.</summary>
    static readonly string[] Arm = ["upper_arm.R"];
    static readonly string[] ArmNodes = ["upper_arm.R", "forearm.R", "hand.R", "socket.hand.R"];

    static readonly Skeleton Bones = new(Figure);

    static ClipBinding Clip(string name) => new(Clips.Single(c => c.Name == name), Bones);

    static PoseBuffer At(AnimationStack stack, double time)
    {
        var buffer = new PoseBuffer(Bones);
        stack.Evaluate(time, buffer);
        return buffer;
    }

    /// <summary>A node's channels, to the bit.</summary>
    static (ChannelSet, bool, string) Channels(PoseBuffer pose, int node) => (pose.Set[node], pose.Relative[node], string.Join(" ",
        pose.Translation[(3 * node)..(3 * node + 3)].Concat(pose.Rotation[(4 * node)..(4 * node + 4)]).Concat(pose.Scale[(3 * node)..(3 * node + 3)])
            .Select(v => BitConverter.DoubleToInt64Bits(v).ToString("X16"))));

    /// <summary>The arm's nodes as <paramref name="inside"/> has them, every other as <paramref name="outside"/>.</summary>
    static void ArmFrom(PoseBuffer inside, PoseBuffer outside, PoseBuffer actual, string when)
    {
        for (var n = 0; n < Bones.Count; n++)
        {
            var name = Figure.Nodes[n].Name;
            Assert.True(Channels(ArmNodes.Contains(name) ? inside : outside, n) == Channels(actual, n), $"{when}: {name}");
        }
    }

    [Fact]
    public void AMaskIsItsBonesAndAllUnderThem()
    {
        string[] Covered(params string[] bones)
        {
            var mask = new BoneMask(Bones, bones);
            return [.. Enumerable.Range(0, Bones.Count).Where(mask.Covers).Select(n => Figure.Nodes[n].Name).Order(StringComparer.Ordinal)];
        }
        Assert.Equal(ArmNodes.Order(StringComparer.Ordinal), Covered("upper_arm.R"));
        // Two parts, one named twice over by a bone under it; a bone this body hasn't is left out, as a clip's track is.
        Assert.Equal([.. new[] { "foot.L", "shin.L" }.Concat(ArmNodes).Order(StringComparer.Ordinal)], Covered("upper_arm.R", "hand.R", "tail.01", "shin.L"));
        Assert.Empty(Covered("tail.01"));
        Assert.Equal(["tail.01"], new BoneMask(Bones, ["tail.01"]).Bones);
    }

    /// <summary>A masked NLA layer over the idle, replacing and adding, whole and at a part of its influence.</summary>
    [Theory]
    [InlineData(BlendMode.Replace, 1)]
    [InlineData(BlendMode.Replace, 0.3)]
    [InlineData(BlendMode.Combine, 1)]
    [InlineData(BlendMode.Combine, 0.3)]
    public void AMaskedLayerPlaysOnItsBonesAlone(BlendMode mode, double influence)
    {
        AnimationStack Stack(bool swing, BoneMask? mask)
        {
            var stack = new AnimationStack(Bones);
            stack.Add(Clip("idle"), 0);
            if (swing)
            {
                stack.Add(Clip("swing"), 0, s => (s.Mode, s.Influence) = (mode, influence));
                stack.Layers[1].Mask = mask;
            }
            return stack;
        }
        foreach (var time in new[] { 0.05, 0.17, 0.32, 0.5 })
        {
            var (whole, under) = (At(Stack(true, null), time), At(Stack(false, null), time));
            // The swing turns the arm and more: without the mask its chest would show.
            Assert.NotEqual(Channels(whole, Bones.Find("chest")), Channels(under, Bones.Find("chest")));
            Assert.NotEqual(Channels(whole, Bones.Find("forearm.R")), Channels(under, Bones.Find("forearm.R")));
            ArmFrom(whole, under, At(Stack(true, new BoneMask(Bones, Arm)), time), $"{mode} {influence} at {time}");
        }
    }

    /// <summary>A figure that idles or twists below, and whose arm, or whole body, swings round and round above while <c>armed</c>.</summary>
    static StateMachineDefinition Machine(bool above, IReadOnlyList<string>? mask)
    {
        var machine = new StateMachineBuilder("masked").Bool("armed").Trigger("twist")
            .Layer("base", BlendMode.Replace, "idle", l => l
                .State("idle", "idle", loop: true)
                .State("twist", "pulse")
                .Transition("idle", "twist", 0.1, Trigger("twist"))
                .TransitionAfter("twist", "idle", 1, 0.1));
        if (above)
            machine.Layer("arm", BlendMode.Replace, "none", l => l
                .Empty("none")
                .State("swing", "swing", loop: true)
                .Transition("none", "swing", 0.15, Is("armed"))
                .Transition("swing", "none", 0.15, IsNot("armed")), mask);
        return machine.Build();
    }

    static (Animator Animator, List<string> Events) Player(StateMachineDefinition definition)
    {
        var stack = new AnimationStack(Bones);
        var animator = new Animator(stack, new StateMachine(definition, stack, Clip));
        var events = new List<string>();
        animator.Event += e => events.Add($"{e.Name}@{Math.Round(e.Time * 60)}");
        return (animator, events);
    }

    /// <summary>
    /// A machine's masked layer: eased in and out, its loop on its own time while the layer below goes from the idle through
    /// another clip and back. At every frame the arm is what the same machine without the mask shows, and the rest of the body
    /// what the layer below shows alone, to the bit; its clip's events come though its whoosh isn't an arm's alone.
    /// </summary>
    [Fact]
    public void AMachinesMaskedLayerKeepsItsOwnTimeOverTheBlendsBelow()
    {
        var (masked, events) = Player(Machine(true, Arm));
        var (whole, wholeEvents) = Player(Machine(true, null));
        var (under, _) = Player(Machine(false, null));
        Assert.Equal(Arm, masked.Machine!.FadesOf("arm").Mask!.Bones);
        Assert.Null(masked.Machine.FadesOf("base").Mask);
        Animator[] all = [masked, whole, under];
        for (var frame = 1; frame <= 150; frame++)
        {
            foreach (var animator in all)
            {
                if (frame is 5 or 110 && animator != under)
                    animator.Machine!.SetBool("armed", frame == 5);
                if (frame == 40)
                    animator.Machine!.SetTrigger("twist");
                animator.Advance(Frame);
                animator.DispatchEvents();
            }
            ArmFrom(At(whole.Stack, whole.Time), At(under.Stack, under.Time), At(masked.Stack, masked.Time), $"frame {frame}");
            // Its clip has run since it came in, not since the clip below did.
            if (frame is >= 5 and < 110)
                Assert.Equal((frame - 5) % 36 / 60.0, masked.Machine!.FadesOf("arm").Entries[^1].Strip!.ClipTimeAt(masked.Time), 6);
        }
        Assert.Equal(["whoosh@13", "hit@24", "whoosh@49", "hit@60", "whoosh@85", "hit@96"], events.Where(e => e.StartsWith('w') || e.StartsWith('h')));
        Assert.Equal(wholeEvents, events);
    }

    /// <summary>A number about a node (an item's follow of a hand) is mixed over the layers that play on that node.</summary>
    [Fact]
    public void AFollowHearsTheLayersOnItsSocketAlone()
    {
        var stack = new AnimationStack(Bones);
        stack.Add(Clip("idle"), 0);
        stack.Add(Clip("swing"), 0);
        stack.Layers[1].Mask = new BoneMask(Bones, Arm);
        var follow = new ItemFollow(0, "nock", new Socket(Bones, "socket.hand.R"), new Dictionary<string, string?> { ["swing"] = null });
        Assert.Equal(1, follow.WeightAt(stack, 0.2));
        Assert.Equal(0, (follow with { Target = new Socket(Bones, "socket.back") }).WeightAt(stack, 0.2));
        // The idle below, followed from the back: the swing's layer over it has no say there, and has at the hand.
        var idle = follow with { Clips = new Dictionary<string, string?> { ["idle"] = null } };
        Assert.Equal(0, idle.WeightAt(stack, 0.2));
        Assert.Equal(1, (idle with { Target = new Socket(Bones, "socket.back") }).WeightAt(stack, 0.2));
        // About no node every layer counts.
        Assert.Equal(1, stack.MixAt(0.2, (strip, _) => strip.Clip.Clip.Name == "swing" ? 1 : 0));
    }
}
