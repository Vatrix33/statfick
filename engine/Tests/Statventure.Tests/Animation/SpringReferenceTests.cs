using System.Security.Cryptography;
using System.Text.Json;
using Statventure.Animation;
using Statventure.Tests.Infrastructure;
using Xunit.Abstractions;

namespace Statventure.Tests.Animation;

/// <summary>
/// The springs held to three-vrm (GM3-P2, GM3-P39; Docs/Animation.md, "Spring bones", "The reference"): the test scenes
/// (<see cref="SpringScenes"/>) as the tests make them are the ones three-vrm ran (Reference/spring-scenes.json), the
/// engine's tails after every step are three-vrm's (Reference/spring-reference.json, made by
/// Tools/Scripts/make-spring-references.sh) within <see cref="Tolerance"/>, and the engine's own trajectories are the
/// recorded bytes on every machine (GM3-P3).
/// </summary>
public class SpringReferenceTests(ITestOutputHelper output)
{
    /// <summary>How far an engine tail may be from three-vrm's (metres): both in double precision, the engine's operations in three's order.</summary>
    public const double Tolerance = 1e-9;

    /// <summary>
    /// The SHA-256 of every scene's engine tails (each step's, as little-endian doubles, the scenes in order), without the
    /// last pass (three-vrm's step) and with it (GM3-P48): the same bytes on the GPU's machine, on lavapipe and on Windows
    /// (only +, −, ×, ÷ and √ in the step, GM3-P3).
    /// </summary>
    const string RecordedTrajectories = "328979BE70986E86CFB58DA2DD160B80AF48EEE2004971D79F6C5CF4AA7A1E39";
    const string RecordedWithThePass = "C0D96C7F1FCFF45A0D762743AA696FFA621B3510B83E6E073D5A76074A458266";

    static string ReferenceDirectory => Path.Combine(Path.GetDirectoryName(Golden.GoldenPath("x"))!, "..", "Reference");

    /// <summary>
    /// The scene file three-vrm ran is the one the tests make now: a change to the scenes, the test models or the presets
    /// fails here until the file and the reference are made again (make-spring-references.sh, which writes the file with
    /// STATVENTURE_SPRING_SCENES=write).
    /// </summary>
    [Fact]
    public void TheScenesAreWhatTheTestsMake()
    {
        var path = Path.Combine(ReferenceDirectory, "spring-scenes.json");
        var text = SpringScenes.SceneFile();
        if (Environment.GetEnvironmentVariable("STATVENTURE_SPRING_SCENES") == "write")
            File.WriteAllText(path, text);
        Assert.True(File.Exists(path) && File.ReadAllText(path) == text,
            "Reference/spring-scenes.json isn't what the tests make: run Tools/Scripts/make-spring-references.sh");
    }

    static readonly Lazy<JsonElement> Reference = new(() =>
        JsonDocument.Parse(File.ReadAllText(Path.Combine(ReferenceDirectory, "spring-reference.json"))).RootElement);

    public static TheoryData<string> SceneNames => new(SpringScenes.All.Select(s => s.Name));

    /// <summary>Every joint's tail after every step is three-vrm's, within <see cref="Tolerance"/>.</summary>
    [Theory]
    [MemberData(nameof(SceneNames))]
    public void TheEngineFollowsThreeVrm(string name)
    {
        var scene = SpringScenes.Named(name);
        var engine = scene.Run();
        var reference = Reference.Value.GetProperty("scenes").GetProperty(name);
        Assert.Equal(engine.Count, reference.GetArrayLength());
        var (worst, at) = (0.0, "");
        for (var s = 0; s < engine.Count; s++)
        {
            var step = reference[s];
            Assert.Equal(engine[s].Length, step.GetArrayLength());
            for (var j = 0; j < engine[s].Length; j++)
            {
                var three = new DVector3(step[j][0].GetDouble(), step[j][1].GetDouble(), step[j][2].GetDouble());
                var gap = (engine[s][j] - three).Length;
                if (gap > worst)
                    (worst, at) = (gap, $"step {s + 1}, joint {j}");
            }
        }
        output.WriteLine($"{name}: {scene.Joints} joints, {engine.Count} steps, the largest gap {worst:E2} m ({at})");
        Assert.True(worst <= Tolerance, $"{name}: an engine tail is {worst:E3} m from three-vrm's at {at} (at most {Tolerance:E0})");
        // The scene moves: its tails aren't still (a reference of a chain at rest would hold nothing); and each kind of
        // collider and of limit it has pushes or holds a tail (without them the tails go elsewhere), so the reference holds
        // the shapes and the limits too.
        Assert.True(engine.Zip(engine.Skip(1)).Any(p => p.First.Zip(p.Second).Any(q => (q.First - q.Second).Length > 1e-3)), $"{name}'s chains don't move");
        foreach (var shape in scene.Colliders.Select(c => c.Shape).Distinct())
        {
            var without = scene with { Chains = [.. scene.Chains.Select(c => c.Select(j => j with { Colliders = [.. j.Colliders.Where(k => scene.Colliders[k].Shape != shape)] }).ToArray())] };
            var apart = engine.Zip(without.Run()).Max(p => p.First.Zip(p.Second).Max(q => (q.First - q.Second).Length));
            output.WriteLine($"  without its {shape} colliders the tails go up to {apart:F4} m elsewhere");
            Assert.True(apart > 1e-3, $"{name}'s {shape} colliders touch no tail");
        }
        foreach (var shape in scene.Chains.SelectMany(c => c).Select(j => j.Limit?.Shape).OfType<SpringLimitShape>().Distinct())
        {
            var without = scene with { Chains = [.. scene.Chains.Select(c => c.Select(j => j.Limit?.Shape == shape ? j with { Limit = null } : j).ToArray())] };
            var apart = engine.Zip(without.Run()).Max(p => p.First.Zip(p.Second).Max(q => (q.First - q.Second).Length));
            output.WriteLine($"  without its {shape} limits the tails go up to {apart:F4} m elsewhere");
            Assert.True(apart > 1e-3, $"{name}'s {shape} limits hold no tail");
        }
    }

    /// <summary>The engine's trajectories in every scene, without the last pass and with it, are the recorded bytes (GM3-P3: the same on every machine).</summary>
    [Theory]
    [InlineData(false, RecordedTrajectories)]
    [InlineData(true, RecordedWithThePass)]
    public void TheEnginesTrajectoriesAreTheRecordedBytes(bool lastPass, string recorded)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> bytes = stackalloc byte[8];
        foreach (var scene in SpringScenes.All)
            foreach (var step in scene.Run(lastPass))
                foreach (var tail in step)
                    foreach (var value in new[] { tail.X, tail.Y, tail.Z })
                    {
                        BitConverter.TryWriteBytes(bytes, BitConverter.DoubleToInt64Bits(value));
                        if (!BitConverter.IsLittleEndian)
                            bytes.Reverse();
                        hash.AppendData(bytes);
                    }
        var now = Convert.ToHexString(hash.GetHashAndReset());
        Assert.True(now == recorded, $"the engine's spring trajectories {(lastPass ? "with" : "without")} the last pass are {now}, not the recorded {recorded}");
    }
}
