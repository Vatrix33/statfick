using Statventure.Animation;
using Statventure.Tests.Humanoid;

namespace Statventure.Tests.Animation;

/// <summary>
/// A strip of a layered scene, as an NLA strip in Blender (Docs/Animation.md): times in seconds on
/// the scene's clock, the clip's part in seconds of the clip.
/// </summary>
public sealed record StripScene(string Clip, double Start, double ClipStart = 0, double? ClipEnd = null, double Scale = 1, double Repeat = 1,
    double BlendIn = 0, double BlendOut = 0, double? Influence = null, BlendMode Mode = BlendMode.Replace,
    Extrapolation Extrapolation = Extrapolation.HoldForward, bool Reversed = false);

/// <summary>
/// An animation reference scene (Docs/Animation.md, "Method"): a test model (Data/Models, built by
/// Tools/BlenderReference/make_models.py), a clip of it, and the times (seconds from the clip's
/// start) at which Blender evaluates its action (Tools/BlenderReference/evaluate_animations.py,
/// Golden/anim-&lt;name&gt;.json) and the engine samples the exported clip. With a
/// <see cref="Target"/> the clip plays on that model (found by bone names, on its own rest pose), as
/// Blender plays the action on the target's armature. With <see cref="Layers"/> the scene is an NLA
/// stack instead (layers bottom first, each a list of strips), and <see cref="Clip"/> is unused; the
/// layers <see cref="Transitions"/> lists have a transition strip in each gap between their strips
/// in Blender, a fade layer in the engine (each strip fading in over the gap before it, strips held
/// outside their ranges); <see cref="Masks"/> has the bones each layer plays on alone, with all under them (null: the whole
/// body), which in Blender are the only ones its actions have F-curves for. <see cref="Items"/> are item models on socket bones of the wearer (the
/// target, else the model) and <see cref="Clothing"/> garments made on the figure, skinned to the
/// wearer by bone names (Docs/Animation.md, "Gear in detail"). <see cref="Composites"/> are composite items (GM3 step 11:
/// parts joined at points, at a size, a bone following a socket by state, a part aimed; Docs/Animation.md, "Composite
/// items"). <see cref="ItemSize"/> is the size in the hand its clips are bound at, which a clip's second hand's grip takes
/// (GM3 step 22: the place times the size; Q2).
/// </summary>
public sealed record AnimationScene(string Name, string Model, string Clip, double[] Times, string? Target = null, StripScene[][]? Layers = null,
    int[]? Transitions = null, (string Model, string Socket)[]? Items = null, string[]? Clothing = null, CompositeScene[]? Composites = null,
    double ItemSize = 1, string[]?[]? Masks = null)
{
    /// <summary>
    /// A time that falls on one of the clip's 60 fps frames, where Blender's evaluation and the
    /// exported samples agree exactly (within 10⁻⁴ of a frame: clip lengths come as float32 seconds,
    /// 0.6 s being 36.0000014 frames).
    /// </summary>
    public static bool OnFrame(double time) => Math.Abs(time * AnimationScenes.Fps - Math.Round(time * AnimationScenes.Fps)) < 1e-4;
}

/// <summary>
/// A composite item of a scene (GM3 step 11): its parts (the first the root, on <see cref="Socket"/> at
/// <see cref="Scale"/>; each other joined at its join of an earlier part, <see cref="ItemJoin"/>), and its follows
/// (<see cref="ItemFollow"/>: a bone of a part following a socket of the wearer in the clips named, each until its marker).
/// </summary>
public sealed record CompositeScene(string Socket, CompositePartScene[] Parts, float Scale = 1)
{
    public CompositeFollowScene[] Follows { get; init; } = [];
}

/// <summary>A part of a composite item: a test model joined at the node <see cref="Join"/> of the part <see cref="On"/> (none for the root), aimed at a node of an earlier part along its <see cref="ItemAim.Along"/>.</summary>
public sealed record CompositePartScene(string Model, string? Join = null, int On = 0)
{
    public (int Part, string Node)? Aim { get; init; }
    public bool WhileFollowed { get; init; }
}

/// <summary>A followed bone: the node of the part following the wearer's socket <see cref="Target"/> in <see cref="Clips"/> (each until its marker, or null: the whole clip).</summary>
public sealed record CompositeFollowScene(int Part, string Node, string Target, Dictionary<string, string?> Clips);

public static class AnimationScenes
{
    public const int Fps = 60;

    /// <summary>
    /// Times for a clip of <paramref name="frames"/> frames: every other frame (and the last), the
    /// middle of every frame and a quarter into every fifth (between the exported samples, where
    /// Blender evaluates its curves), and one time before the start and one after the end (clamped).
    /// </summary>
    static double[] TimesFor(int frames)
    {
        var times = new SortedSet<double> { -0.05, (frames + 3.0) / Fps, (double)frames / Fps };
        for (var k = 0; k <= frames; k += 2)
            times.Add((double)k / Fps);
        for (var k = 0; k < frames; k++)
            times.Add((k + 0.5) / Fps);
        for (var k = 0; k < frames; k += 5)
            times.Add((k + 0.25) / Fps);
        return [.. times];
    }

    /// <summary>Every other frame of a clip of <paramref name="frames"/> frames.</summary>
    static double[] EveryOtherFrame(int frames) => Enumerable.Range(0, frames / 2 + 1).Select(k => 2.0 * k / Fps).ToArray();

    /// <summary>Every frame from 0 to <paramref name="seconds"/>.</summary>
    static double[] Frames(double seconds) => Enumerable.Range(0, (int)Math.Round(seconds * Fps) + 1).Select(k => (double)k / Fps).ToArray();

    /// <summary>
    /// The stand-in forged sword (GM3 step 11): a blade of one maker (the root), a guard of another at its <c>join.guard</c>
    /// (a point turned a quarter about the blade), a handle of a third at its <c>join.handle</c>, and two rune glyphs on
    /// their slots on the two flats; in the right hand.
    /// </summary>
    static CompositeScene Sword(float scale = 1) => new("socket.hand.R",
    [
        new("composite-blade"), new("composite-guard", "join.guard"), new("composite-handle", "join.handle"),
        new("composite-glyph", "rune.1"), new("composite-glyph", "rune.2"),
    ], scale);

    /// <summary>
    /// The stand-in bow (GM3-P13; Q83): its limbs (the root) in the left hand, the grip at their <c>join.guard</c>, the
    /// string at their <c>join.string</c>, its bone <c>nock</c> following the right hand's socket in <c>hold-bow</c> and
    /// in <c>bow</c> until its marker <c>shoot</c>; the arrow on the nock, aimed at the grip's <c>rest</c>, drawn while the
    /// nock follows.
    /// </summary>
    static readonly CompositeScene Bow = new("socket.hand.L",
    [
        new("composite-limbs"), new("composite-grip", "join.guard"), new("composite-string", "join.string"),
        new("composite-arrow", "nock", 2) { Aim = (1, "rest"), WhileFollowed = true },
    ])
    {
        Follows = [new(2, "nock", "socket.hand.R", new() { ["hold-bow"] = null, ["bow"] = "shoot" })],
    };

    /// <summary>The stand-in shield with a glyph on its slot, on the shield socket.</summary>
    static CompositeScene Shield(float scale = 1) => new("socket.shield.L", [new("composite-shield"), new("composite-glyph", "rune.1")], scale);

    /// <summary>
    /// An idle loop under a swing that blends in and out over it (Replace): the swing replaces only
    /// the channels it keys (the idle's hips location, chest scale and legs go on), its influence
    /// ramps linearly, and after its end with a blend-out and no extrapolation it's gone.
    /// </summary>
    static readonly StripScene[][] ReplaceLayers =
    [
        [new("idle", 0, Repeat: 2, Extrapolation: Extrapolation.Hold)],
        [new("swing", 0.5, BlendIn: 0.15, BlendOut: 0.1, Extrapolation: Extrapolation.Nothing)],
    ];

    public static readonly AnimationScene[] All =
    [
        // Translation, rotation and scale channels with Blender's eased keys, a two-second loop.
        new("figure-idle", "figure", "idle", TimesFor(120)),
        // Fast eased rotations (the arm turns 150° in 0.2 s). The exporter writes each quaternion with
        // w ≥ 0, so the upper arm's change sign where its local rotation passes 180°: only a slerp
        // that takes the short way follows them.
        new("figure-swing", "figure", "swing", TimesFor(36)),
        // A 270° turn about a bone's own axis (Blender interpolates the quaternion's components) and STEP keys.
        new("figure-twist", "figure", "twist", TimesFor(60)),
        // An IK constraint baked into the clip by the exporter's sampling.
        new("reach-reach", "reach", "reach", TimesFor(60)),
        // The figure's clips on the stocky figure: other proportions, rolled upper arms, no neck (the
        // idle's neck channel is left out), a beard bone no clip moves.
        new("stocky-idle", "figure", "idle", TimesFor(120), Target: "stocky"),
        new("stocky-swing", "figure", "swing", TimesFor(36), Target: "stocky"),
        new("nla-replace", "figure", "", Frames(2), Layers: ReplaceLayers),
        // An idle added over a held swing (Combine) at a fixed influence of 0.6, and a pulse added over
        // both at 0.5: locations added, scales multiplied by their powers, rotations multiplied (in
        // order) by the added ones raised to the influence.
        new("nla-combine", "figure", "", Frames(2), Layers:
        [
            [new("swing", 0.2, Extrapolation: Extrapolation.Hold)],
            [new("idle", 0, Influence: 0.6, Mode: BlendMode.Combine, Extrapolation: Extrapolation.Hold)],
            [new("pulse", 0.3, Influence: 0.5, Mode: BlendMode.Combine, Extrapolation: Extrapolation.Nothing)],
        ]),
        // Strip time: a part of the idle (0.5 s to 1.5 s) at half speed, 1.5 times, blending in, held
        // before it (its layer's first strip; held at its start, where its influence is 0); above, a
        // swing at double speed, twice and backwards, blending out, held forward over the gap to the
        // next strip (held at its end, where its influence is 0 again), then a part of a swing (0.1 s
        // to 0.4 s, ends unlike each other: at a strip's end with whole repeats the part's end) that
        // extrapolates nothing.
        new("nla-timing", "figure", "", Frames(3.2), Layers:
        [
            [new("idle", 0.1, ClipStart: 0.5, ClipEnd: 1.5, Scale: 2, Repeat: 1.5, BlendIn: 0.2, Extrapolation: Extrapolation.Hold)],
            [new("swing", 0.25, Scale: 0.5, Repeat: 2, Reversed: true, BlendOut: 0.1),
             new("swing", 1.5, ClipStart: 0.1, ClipEnd: 0.4, Extrapolation: Extrapolation.Nothing)],
        ]),
        // Blender's transition rule (the state machines' cross-fades): over an idle, the first half of
        // a swing (held mid-swing, not at rest) then a pulse with a transition between them: both
        // sides over the idle (the swing alone keys the forearm, the pulse alone the head's scale and
        // the hips' location, both the chest's rotation), mixed over every channel by the
        // transition's progress.
        new("nla-transition", "figure", "", Frames(2), Layers:
        [
            [new("idle", 0, Repeat: 2, Extrapolation: Extrapolation.Hold)],
            [new("swing", 0.2, ClipEnd: 0.3, Extrapolation: Extrapolation.Hold), new("pulse", 0.8)],
        ], Transitions: [1]),
        // The same with Combine strips on both sides over a held swing.
        new("nla-transition-combine", "figure", "", Frames(2), Layers:
        [
            [new("swing", 0, Extrapolation: Extrapolation.Hold)],
            [new("idle", 0, ClipEnd: 0.8, Mode: BlendMode.Combine, Extrapolation: Extrapolation.Hold), new("pulse", 1.2, Mode: BlendMode.Combine)],
        ], Transitions: [1]),
        // Bone masks: over the idle the swing on the right arm alone (it turns the hips and the chest too, which go on idling),
        // blending in and out, and the pulse added at half influence to the chest and all above it (its hips' location left
        // out).
        new("nla-mask", "figure", "", Frames(2), Layers:
        [
            [new("idle", 0, Repeat: 2, Extrapolation: Extrapolation.Hold)],
            [new("swing", 0.5, BlendIn: 0.15, BlendOut: 0.1, Extrapolation: Extrapolation.Nothing)],
            [new("pulse", 0.3, Influence: 0.5, Mode: BlendMode.Combine, Extrapolation: Extrapolation.Nothing)],
        ], Masks: [null, ["upper_arm.R"], ["chest"]]),
        // The machines' case: a transition on the masked layer, the swing held midway, then the pulse, which has nothing for the arm.
        new("nla-mask-transition", "figure", "", Frames(2), Layers:
        [
            [new("idle", 0, Repeat: 2, Extrapolation: Extrapolation.Hold)],
            [new("swing", 0.2, ClipEnd: 0.3, Extrapolation: Extrapolation.Hold), new("pulse", 0.8)],
        ], Transitions: [1], Masks: [null, ["upper_arm.R"]]),
        // Gear: a sword in the hand socket, a pennant (an item with bones) on the back socket and the
        // tabard, on the figure (the body the tabard is made on) and on the stocky figure (where
        // Blender's Armature modifier deforms it by the stocky bones relative to their rest).
        new("gear-figure", "figure", "swing", EveryOtherFrame(36), Items: [("sword", "socket.hand.R"), ("pennant", "socket.back")], Clothing: ["tabard"]),
        new("gear-stocky", "figure", "idle", EveryOtherFrame(120), Target: "stocky", Items: [("sword", "socket.hand.R")], Clothing: ["tabard"]),
        // Composite items (GM3 step 11): the forged sword of three makers' parts and two glyphs in the figure's swing; the
        // bow drawn on the human man in hold-bow (the nock on the right hand throughout), in bow (until shoot: then the
        // string straight, the arrow gone) and in a stack of both and the idle (hold-bow, bow cut before its shot, idle,
        // one after another with fades: the nock lets go as the fade into idle goes; above them, for a moment, an idle at
        // half influence over the bow: the nock halfway); and a sword and shield in the hobbit's and the Goliath's hands
        // at their races' sizes in the hand (Q2, Q82: race.itemSize, the builders' race sizes), the clips bound at those sizes
        // too, so the second hand's grip takes them (GM3 step 22).
        new("gear-composite", "figure", "swing", EveryOtherFrame(36), Composites: [Sword()]),
        new("gear-bow-hold", "humanoid/clips", "hold-bow", EveryOtherFrame(120), Target: "humanoid/bodies/human-male-average", Composites: [Bow]),
        new("gear-bow-shoot", "humanoid/clips", "bow", [.. EveryOtherFrame(70).Append(35.0 / Fps).Order()], Target: "humanoid/bodies/human-male-average",
            Composites: [Bow]),
        new("gear-bow-fades", "humanoid/clips", "", Frames(2.1).Where((_, k) => k % 3 == 0).ToArray(), Target: "humanoid/bodies/human-male-average", Layers:
        [
            [new("hold-bow", 0, ClipEnd: 0.5), new("bow", 0.7, ClipEnd: 0.5), new("idle", 1.45, ClipEnd: 0.5)],
            [new("idle", 0.85, ClipEnd: 0.2, Influence: 0.5, Extrapolation: Extrapolation.Nothing)],
        ], Transitions: [0], Composites: [Bow]),
        // (In a hold: a clip that keeps no contacts, GM2-P37, as only the holds do; on these bodies the contacts Blender's
        // side keeps aren't the engine's: a step's clip is tens of millimetres off on them, outside this step.)
        new("gear-hobbit", "humanoid/clips", "hold-two-handed", EveryOtherFrame(120), Target: "humanoid/bodies/hobbit-male-slender",
            Composites: [Sword(0.773f), Shield(0.773f)], ItemSize: 0.773),
        new("gear-goliath", "humanoid/clips", "hold-two-handed", EveryOtherFrame(120), Target: "humanoid/bodies/goliath-male-strong",
            Composites: [Sword(1.162f), Shield(1.162f)], ItemSize: 1.162),
        // The Replace stack on the stocky figure: clips found by bone names, then layered.
        new("stocky-nla", "figure", "", Frames(2), Target: "stocky", Layers: ReplaceLayers),
        // Ji'ruan's acting clips (Docs/Scene.md, step 7, phase 1b): a clip library (jiruan-acting.glb, the
        // armature alone) played on the test figure by bone names, as the sequence plays them.
        new("acting-rise", "jiruan-acting", "rise", TimesFor(84), Target: "figure"),
        new("acting-spread", "jiruan-acting", "spread", TimesFor(72), Target: "figure"),
        new("acting-settle", "jiruan-acting", "settle", TimesFor(72), Target: "figure"),
        new("acting-idle-king", "jiruan-acting", "idle-king", TimesFor(144), Target: "figure"),
        new("acting-fly-out", "jiruan-acting", "fly-out", TimesFor(102), Target: "figure"),
        new("acting-hover", "jiruan-acting", "hover", TimesFor(48), Target: "figure"),
        new("acting-idle-imp", "jiruan-acting", "idle-imp", TimesFor(96), Target: "figure"),
        // The humanoid family's clip frame (GM2 step 4a; Tools/Models/humanoid/clips/library.py, keying each clip's JSON
        // form on the human man's skeleton): its test library's clip (rest-sway, test data), a two-second loop with
        // Blender's eased keys, rotations and a location, as the library holds it and played by bone names on the man's
        // and the woman's bodies.
        new("humanoid-rest-sway", "humanoid/test-clips", "rest-sway", TimesFor(120)),
        new("humanoid-rest-sway-male", "humanoid/test-clips", "rest-sway", TimesFor(120), Target: "humanoid/bodies/human-male-average"),
        new("humanoid-rest-sway-female", "humanoid/test-clips", "rest-sway", TimesFor(120), Target: "humanoid/bodies/human-female-average"),
        // The family's clips (GM2 step 4b; Tools/Models/humanoid/clips/, the library models.pak holds), every one played by
        // bone names on the man's body (whose skeleton they are keyed on) and on the woman's, as the frame's test clip is.
        .. HumanoidClipList.All.SelectMany(clip => new[] { "male", "female" }.Select(sex =>
            new AnimationScene($"humanoid-{clip.Name}-{sex}", "humanoid/clips", clip.Name, ClipTimes(clip), Target: $"humanoid/bodies/human-{sex}-average"))),
        // Contacts kept (GM2-P37): the clips where a body's own thickness meets the ground most (the fall, the kneel, the
        // run's push-off, the lunge) on the strong man, whose legs are the man's (the measure's ratio 1) and whose girth
        // isn't, so his corrections are the contacts' alone and the largest of the repo's bodies (death's hips 23 mm).
        .. new[] { "death", "meditate", "advance", "flee" }.Select(name =>
            new AnimationScene($"humanoid-{name}-male-strong", "humanoid/clips", name, ClipTimes(HumanoidClipList.Of(name)), Target: "humanoid/bodies/human-male-strong")),
    ];

    /// <summary>
    /// Times for one of the family's clips (lighter than <see cref="TimesFor"/>, as 34 clips on two bodies are 4,728 frames):
    /// every other frame and the last, each marker's frame (where the game hears it), the middle of every other frame
    /// (between the exported samples, where Blender evaluates its curves), and one time before the start and one after the
    /// end (clamped).
    /// </summary>
    static double[] ClipTimes(HumanoidClipList.Entry clip)
    {
        var times = new SortedSet<double> { -0.05, (clip.Frames + 3.0) / Fps, (double)clip.Frames / Fps };
        for (var k = 0; k <= clip.Frames; k += 2)
            times.Add((double)k / Fps);
        foreach (var (_, frame) in clip.Markers)
            times.Add((double)frame / Fps);
        for (var k = 1; k < clip.Frames; k += 2)
            times.Add((k + 0.5) / Fps);
        return [.. times];
    }

    /// <summary>
    /// A scene's model file: a test model (Data/Models, made by make_models.py), or with "humanoid/" a model of the humanoid
    /// family's manifest by its name (Tools/Models/humanoid/manifest.json: the game's in engine/Assets/Models/humanoid,
    /// its test data beside the sample).
    /// </summary>
    public static string ModelPath(string name) => name.StartsWith("humanoid/", StringComparison.Ordinal)
        ? Humanoid.HumanoidFiles.Glb(name["humanoid/".Length..])
        : Path.Combine(Render3D.Render3DReferenceTests.ModelDirectory, name + ".glb");
}
