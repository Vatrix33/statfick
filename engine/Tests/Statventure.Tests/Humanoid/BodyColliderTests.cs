using System.Numerics;
using Statventure.Animation;
using Statventure.Packs;
using Statventure.Render3D;
using Statventure.Tests.Anime;
using Xunit.Abstractions;

namespace Statventure.Tests.Humanoid;

/// <summary>
/// The bodies' colliders at rest (GM3 step 5: written by Tools/Models/humanoid/springs.py, the one writer; the trunk's and
/// the thighs' bands by GM3-P62's cover rule, Docs/Game/Arms.md): the six fit bodies' (the anime family's mannequins) and
/// the twelve tailed races' bodies'. Each covers its body (its trunk's and its thighs' skin lies close outside the bands:
/// a chain swinging into it stops at its skin, not inside it), and the chains worn on it hang clear of the colliders their
/// chains meet at rest (nothing pushes a chain that hangs as it was made).
/// </summary>
public class BodyColliderTests(ITestOutputHelper output)
{
    /// <summary>A collider at rest in its model's space: its bone, group, the ends of its axis (a sphere's the same) and radius.</summary>
    sealed record Placed(string Bone, string Group, Vector3 A, Vector3 B, float Radius)
    {
        /// <summary>How far <paramref name="point"/> is outside it (below 0: inside).</summary>
        public float Outside(Vector3 point)
        {
            var axis = B - A;
            var length = axis.LengthSquared();
            var s = length < 1e-12f ? 0 : Math.Clamp(Vector3.Dot(point - A, axis) / length, 0, 1);
            return Vector3.Distance(point, A + s * axis) - Radius;
        }
    }

    static List<Placed> Colliders(ModelData model)
    {
        var rest = model.WorldMatrices();
        var placed = new List<Placed>();
        for (var i = 0; i < model.Nodes.Count; i++)
            foreach (var c in model.Nodes[i].Colliders)
                placed.Add(new(model.Nodes[i].Name, c.Group, Vector3.Transform(c.Offset, rest[i]),
                    Vector3.Transform(c.Shape == ColliderShape.Capsule ? c.Tail : c.Offset, rest[i]), c.Radius));
        return placed;
    }

    /// <summary>The fit bodies (the anime family's mannequins) and the tailed races' bodies.</summary>
    static readonly string[] FitBodies =
        [.. from sex in new[] { "female", "male" } from build in new[] { "slender", "average", "strong" } select $"mannequins/human-{sex}-{build}"];

    static readonly string[] TailedBodies =
        [.. from race in new[] { "lizardman", "half-beast" } from sex in new[] { "female", "male" } from build in new[] { "slender", "average", "strong" } select $"bodies/{race}-{sex}-{build}"];

    public static TheoryData<string> Bodies() => new([.. FitBodies, .. TailedBodies]);

    static ModelData Body(string name) => name.StartsWith("mannequins/", StringComparison.Ordinal) ? AnimeFiles.Load(name) : HumanoidFiles.Load(name);

    /// <summary>
    /// The skin the bands cover, by the bone each vertex follows most (a vertex following a chain's joint at all left out:
    /// it swings): the trunk's (chest and spine), the hips' and the thighs'.
    /// </summary>
    static readonly string[][] Parts = [["chest", "spine"], ["hips"], ["thigh.L", "thigh.R"]];

    /// <summary>
    /// The trunk's, the hips' and the thighs' skin of each body lies close outside its colliders (GM3-P62's measure, per
    /// body and part): of the vertices following those bones most, the share farther than 10 mm from every collider and the
    /// farthest, at the worst measured plus about a tenth. The fit bodies at most 0.12 % and 14 mm (measured: 0.10 % and
    /// 12.6 mm, the strong man's chest; every other part under 0.1 % and 10 mm); the tailed races' at most 6.2 % and 57 mm
    /// (measured: 5.65 % and 52.0 mm, the Half-Beasts' outfit's flaps and the neck's base; the lizardmen's hips and thighs
    /// none over 10 mm).
    /// </summary>
    [Theory]
    [MemberData(nameof(Bodies))]
    public void ABodysSkinLiesCloseOutsideItsColliders(string name)
    {
        var model = Body(name);
        var colliders = Colliders(model);
        Assert.NotEmpty(colliders);
        var fit = FitBodies.Contains(name);
        var parts = Parts;
        var moved = model.SpringMoved();
        var tally = parts.Select(_ => (Count: 0, Far: 0, Worst: float.NegativeInfinity)).ToArray();
        var rest = model.WorldMatrices();
        for (var n = 0; n < model.Nodes.Count; n++)
        {
            var node = model.Nodes[n];
            if (node.Mesh < 0 || node.Skin < 0)
                continue;
            var skin = model.Skins[node.Skin];
            foreach (var primitive in model.Meshes[node.Mesh].Primitives)
                for (var v = 0; v < primitive.Positions.Length; v++)
                {
                    var (j, w) = (primitive.Joints![v], primitive.Weights![v]);
                    var influences = new[] { (j.J0, w.X), (j.J1, w.Y), (j.J2, w.Z), (j.J3, w.W) }.Where(i => i.Item2 != 0).ToArray();
                    if (influences.Any(i => moved[skin.Joints[i.Item1]]))
                        continue;
                    var top = influences.MaxBy(i => i.Item2).Item1;
                    var part = Array.FindIndex(parts, p => p.Contains(model.Nodes[skin.Joints[top]].Name));
                    if (part < 0)
                        continue;
                    var point = Vector3.Zero;
                    foreach (var (joint, weight) in influences)
                        point += weight * Vector3.Transform(primitive.Positions[v], skin.InverseBindMatrices[joint] * rest[skin.Joints[joint]]);
                    var outside = colliders.Min(c => c.Outside(point));
                    var t = tally[part];
                    tally[part] = (t.Count + 1, t.Far + (outside > 0.010f ? 1 : 0), Math.Max(t.Worst, outside));
                }
        }
        var (share, farthest) = fit ? (0.0012, 0.014f) : (0.062, 0.057f);
        for (var p = 0; p < parts.Length; p++)
        {
            var (count, far, worst) = tally[p];
            output.WriteLine($"{name} {string.Join("+", parts[p])}: {count} vertices, {100.0 * far / count:F2} % over 10 mm, the farthest {worst * 1000:F1} mm");
            Assert.True(count > 0, $"{name}: no vertex follows {string.Join(" or ", parts[p])}");
            Assert.True((double)far / count <= share && worst <= farthest,
                $"{name}: {100.0 * far / count:F2} % of {string.Join("+", parts[p])}'s skin over 10 mm outside every collider, the farthest {worst * 1000:F1} mm");
        }
    }

    /// <summary>The game's tail presets (Assets/Data's data/springs): their hit radii.</summary>
    static readonly Lazy<IReadOnlyDictionary<string, SpringPreset>> GamePresets = new(() =>
    {
        using var data = new VirtualFileSystem([Mount.Folder(Path.Combine(HumanoidFiles.Engine, "Assets", "Data"))]);
        return SpringPreset.LoadAll(data);
    });

    /// <summary>
    /// The joints a chain's root carries down to its leaf (each a tail the springs move), in the model's space at rest,
    /// with the groups its spring meets and its preset.
    /// </summary>
    static IEnumerable<(string Joint, Vector3 At, IReadOnlyList<string> Groups, string Preset)> ChainTails(ModelData model)
    {
        var rest = model.WorldMatrices();
        for (var root = 0; root < model.Nodes.Count; root++)
        {
            if (model.Nodes[root].Spring is not { } spring)
                continue;
            for (var node = root; model.Nodes[node].Children is [var child];)
            {
                node = child;
                yield return (model.Nodes[node].Name, rest[node].Translation, spring.Colliders, spring.Preset);
            }
        }
    }

    /// <summary>The tailed races' tails worn on each of their bodies.</summary>
    public static TheoryData<string> Tails() => new(HumanoidFiles.Figures().Where(n => n.StartsWith("parts/tail/", StringComparison.Ordinal)));

    /// <summary>
    /// A tail hangs clear of its body's colliders at rest (springs.py cuts the bands short of each of the race's tails'
    /// joints at rest, TAIL_CLEAR): every joint its chain moves, with its preset's hit radius, outside every collider of the
    /// groups it meets, so nothing pushes it while the figure stands as it was made.
    /// </summary>
    [Theory]
    [MemberData(nameof(Tails))]
    public void ATailHangsClearOfItsBodysCollidersAtRest(string name)
    {
        var tail = HumanoidFiles.Load(name);
        var colliders = Colliders(HumanoidFiles.Load("bodies/" + name.Split('/')[^1]));
        var tails = ChainTails(tail).ToList();
        Assert.NotEmpty(tails);
        foreach (var (joint, at, groups, preset) in tails)
        {
            var hit = GamePresets.Value[preset].HitRadius;
            var met = colliders.Where(c => groups.Contains(c.Group)).ToList();
            Assert.NotEmpty(met);
            var nearest = met.MinBy(c => c.Outside(at))!;
            Assert.True(nearest.Outside(at) > hit, $"{name}: {joint} lies {(hit - nearest.Outside(at)) * 1000:F1} mm into {nearest.Bone}'s collider with its hit radius {hit}");
        }
    }

    /// <summary>
    /// The hit radius of each preset the fit woman's long hair and the test garments hang on, as the approval's variants all
    /// have it (their presets come into the game's data with the parts, Docs/Game/Arms.md, step 18): the hair's 0.02, the
    /// skirt's 0.04 (its front chains' preset too; the user's Q40, 2026-12-11), the cape's 0.03 (Q41). A preset not here
    /// fails the test: its hit radius must be named.
    /// </summary>
    static readonly Dictionary<string, float> AnimeHit = new(StringComparer.Ordinal)
    {
        ["hair-long"] = 0.02f,
        ["skirt-pleated"] = 0.04f,
        ["skirt-front"] = 0.04f,
        ["cape"] = 0.03f,
    };

    /// <summary>
    /// How far a garment's joint may lie inside a collider at rest, its preset's hit radius counted, so how far the springs
    /// push it out as they start (the user's Q41, 2026-12-11: "nothing pushed more than 10 mm at rest"; before it, nothing
    /// at all, with a fixed hit radius of 0.02): the cape's joint over the seat lies 9.5 mm in.
    /// </summary>
    const float GarmentRestPush = 0.010f;

    /// <summary>
    /// The fit woman's worn chains at rest against her colliders, each joint with its preset's hit radius: the test skirt's and
    /// cape's at most <see cref="GarmentRestPush"/> into any collider they meet (Q41); the long hair's clear of the head's,
    /// the neck's and the shoulders' (GM3-P62: hair resting there isn't pushed), its tips reaching the seat only into the
    /// hips' (at most 15 mm, the 14.7 mm measured: pushed out as the springs start).
    /// </summary>
    [Theory]
    [InlineData("parts/hair/long/human-female-average")]
    [InlineData("parts/skirt/test/human-female-average")]
    [InlineData("parts/cape/test/human-female-average")]
    public void TheFitWomansChainsHangAtMostALittleIntoHerCollidersAtRest(string name)
    {
        var colliders = Colliders(AnimeFiles.Load("mannequins/human-female-average"));
        var worst = 0f;
        foreach (var (joint, at, groups, preset) in ChainTails(AnimeFiles.Load(name)))
            foreach (var collider in colliders.Where(c => groups.Contains(c.Group)))
            {
                var depth = AnimeHit[preset] - collider.Outside(at);
                if (depth <= 0)
                    continue;
                Assert.True(name.Contains("/hair/", StringComparison.Ordinal) ? collider.Group == "hips" && depth <= 0.015f : depth <= GarmentRestPush,
                    $"{name}: {joint} lies {depth * 1000:F1} mm into {collider.Bone}'s collider ({collider.Group}) at rest");
                worst = Math.Max(worst, depth);
            }
        output.WriteLine($"{name}: the deepest joint at rest {worst * 1000:F1} mm into a collider");
    }
}
