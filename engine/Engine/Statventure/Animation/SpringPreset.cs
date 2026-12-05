using System.Globalization;
using System.Numerics;
using Statventure.Packs;
using Statventure.Records;

namespace Statventure.Animation;

/// <summary>
/// How a chain of spring bones swings (record <c>spring.preset</c>, the kind at <c>data/springs</c>; GM3-P4, Docs/Animation.md,
/// "Spring bones"): VRMC_springBone 1.0's joint settings, which a chain's root names by the preset's name (a model's chains
/// and colliders are its geometry, the numbers the data's, tuned and modded without building the model again), and the angle
/// of its joints' limits (GM3-P47: a limit's kind and turn are the model's). Its rules: every number finite, the stiffness,
/// the gravity's power and the hit radius 0 or more, the drag from 0 to 1, the limits' angle from 0 to 180°, the gravity's
/// direction not 0.
/// </summary>
[Record("spring.preset", 1)]
[Kind("Spring preset", "data/springs")]
[Help("How a hanging piece swings: how strongly it keeps its shape, how gravity pulls it, how quickly it calms, and how thick it is against colliders.")]
public sealed record SpringPreset
{
    [Field(1)] [Help("How strongly each bone turns back to its shape at rest (in the turn of the bone it hangs from).")] [Limits(0, double.PositiveInfinity)]
    public double Stiffness { get; init; } = 1;

    [Field(2)] [Help("How strongly gravity pulls the chain (0: not at all).")] [Limits(0, double.PositiveInfinity)]
    public double GravityPower { get; init; }

    [Field(3)] [Help("The way gravity pulls, in the world (x right, y up, z toward the front a figure faces); any length but 0.")]
    public Vector3 GravityDirection { get; init; } = new(0, -1, 0);

    [Field(4)] [Help("How much of its motion a bone loses each step (0: it swings on, 1: it stops at once).")] [Limits(0, 1)]
    public double Drag { get; init; } = 0.4;

    [Field(5)] [Help("How far from a collider each bone's tail keeps.")] [Unit("m")] [Limits(0, double.PositiveInfinity)]
    public double HitRadius { get; init; }

    [Field(6)] [Help("How far a bone with a limit may turn from its limit's axis: a cone's half angle, a hinge's swing either way (180: a cone holds nothing).")] [Unit("°")] [Limits(0, 180)]
    public double LimitAngle { get; init; } = 180;

    /// <summary>What breaks the preset's rules, or null (the first of <see cref="RecordChecks.Check"/>'s problems).</summary>
    public string? Problem() => RecordChecks.Check(this).FirstOrDefault()?.Message;

    /// <summary>The preset's rules (its limits in its own words, G4): every number finite, the stiffness, the gravity's power and the hit radius 0 or more, the drag from 0 to 1, the limits' angle from 0 to 180, the gravity's direction not 0.</summary>
    [Check]
    static void Rules(SpringPreset preset, CheckContext check)
    {
        foreach (var (field, value, most) in new (string, double, double)[]
        {
            ("stiffness", preset.Stiffness, double.MaxValue), ("gravityPower", preset.GravityPower, double.MaxValue), ("drag", preset.Drag, 1),
            ("hitRadius", preset.HitRadius, double.MaxValue),
        })
            if (!(value >= 0 && value <= most))
                check.Report(RecordPath.Root.Field(field), most == 1
                    ? $"it must be from 0 to 1 (it is {value.ToString(CultureInfo.InvariantCulture)})"
                    : $"it must be a finite number, 0 or more (it is {value.ToString(CultureInfo.InvariantCulture)})");
        if (!(preset.LimitAngle >= 0 && preset.LimitAngle <= 180))
            check.Report(RecordPath.Root.Field("limitAngle"), $"it must be from 0 to 180 (it is {preset.LimitAngle.ToString(CultureInfo.InvariantCulture)})");
        var d = preset.GravityDirection;
        if (!(float.IsFinite(d.X) && float.IsFinite(d.Y) && float.IsFinite(d.Z)))
            check.Report(RecordPath.Root.Field("gravityDirection"), "the gravity's direction must be three finite numbers");
        else if (d == Vector3.Zero)
            check.Report(RecordPath.Root.Field("gravityDirection"), "the gravity's direction must not be 0");
    }

    /// <summary>The limits' angle in radians (the degrees times π/180 in double precision: the same bits on every machine).</summary>
    public double LimitRadians => LimitAngle * (Math.PI / 180);

    /// <summary>The gravity's direction made unit, in double precision (the step's).</summary>
    public DVector3 Gravity => DVector3.From(GravityDirection).Normalized();

    /// <summary>
    /// Every preset under <c>data/springs</c> in the game's data, by name (the entry's name in the folder), each checked
    /// (<see cref="Problem"/>): a <see cref="DataFileException"/> naming the pack and entry or the loose file when one isn't
    /// a readable preset or breaks a rule.
    /// </summary>
    public static IReadOnlyDictionary<string, SpringPreset> LoadAll(VirtualFileSystem files)
    {
        const string folder = "data/springs";
        var presets = new SortedDictionary<string, SpringPreset>(StringComparer.Ordinal);
        foreach (var path in files.List(folder))
        {
            var preset = files.Load<SpringPreset>(path);
            if (preset.Problem() is { } problem)
                throw files.Problem(path, $"not a valid spring preset: {problem}");
            presets[path[(folder.Length + 1)..]] = preset;
        }
        return presets;
    }
}
