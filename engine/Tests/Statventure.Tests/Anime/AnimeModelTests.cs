using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Statventure.Render3D;
using Statventure.Tests.Humanoid;
using Xunit.Abstractions;

namespace Statventure.Tests.Anime;

/// <summary>
/// The anime family's committed models (GM3 step 2; Docs/Game/Arms.md, "The fit bodies in the repo" and "How it works",
/// step 2): engine/Assets/Models/anime, made in Blender by Tools/Models/anime (make-anime.sh build) from the manager's
/// approved builders, not packed until the first armour batch (Arms.md, step 18).
/// </summary>
static class AnimeFiles
{
    static string ProjectDirectory([CallerFilePath] string path = "") => Path.GetDirectoryName(Path.GetDirectoryName(path)!)!;

    public static string Engine => Path.GetFullPath(Path.Combine(ProjectDirectory(), "..", ".."));
    public static string Family => Path.Combine(Engine, "Assets", "Models", "anime");
    public static string Scripts => Path.Combine(Engine, "Tools", "Models", "anime");

    /// <summary>The manifest's models in its order: name, builder, args, level, out (relative to engine/).</summary>
    public static IReadOnlyList<(string Name, string Builder, string[] Args, string Level, string Out)> Manifest()
    {
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(Scripts, "manifest.json")));
        return manifest.RootElement.GetProperty("models").EnumerateArray()
            .Select(m => (m.GetProperty("name").GetString()!, m.GetProperty("builder").GetString()!,
                m.GetProperty("args").EnumerateArray().Select(a => a.GetString()!).ToArray(), m.GetProperty("level").GetString()!,
                m.GetProperty("out").GetString()!))
            .ToList();
    }

    public static string Glb(string name) => Path.GetFullPath(Path.Combine(Engine, Manifest().Single(m => m.Name == name).Out));

    /// <summary>The family's tones by slot (tones.json): the lit tone each slot's material carries, and the study's shadow tone.</summary>
    public static IReadOnlyDictionary<string, (string Lit, string Shadow)> Tones()
    {
        using var tones = JsonDocument.Parse(File.ReadAllText(Path.Combine(Scripts, "tones.json")));
        return tones.RootElement.GetProperty("tones").EnumerateObject()
            .ToDictionary(t => t.Name, t => (t.Value.GetProperty("lit").GetString()!, t.Value.GetProperty("shadow").GetString()!));
    }

    static readonly Dictionary<string, ModelData> Loaded = [];

    public static ModelData Load(string name)
    {
        lock (Loaded)
            return Loaded.TryGetValue(name, out var model) ? model : Loaded[name] = ModelData.Load(Glb(name));
    }
}

/// <summary>
/// The structure of the anime family's models (GM3 step 2): the six fit bodies as mannequins (Q8: one neutral tone through
/// one palette slot, no face, no hair; GM3-P46's warm light grey) on the game's skeleton, the women with their bust's
/// bones (GM3-P8); the fit woman's long hair as a part of its own with its chains (GM3-P22), on her skeleton.
/// </summary>
public class AnimeModelTests(ITestOutputHelper output)
{
    static readonly string[] Bodies =
        [.. from sex in new[] { "female", "male" } from build in new[] { "slender", "average", "strong" } select $"human-{sex}-{build}"];

    const string Hair = "parts/hair/long/human-female-average";

    public static TheoryData<string> Mannequins() => new(Bodies.Select(b => $"mannequins/{b}"));

    public static TheoryData<string> Models() => new([.. Bodies.Select(b => $"mannequins/{b}"), Hair]);

    /// <summary>The long hair's chains (Tools/Models/anime/skeleton.py, hair_chains): five down the back of four links, one at each side of the face of three.</summary>
    static readonly (string Name, int Links)[] Chains =
        [("hair.back1", 4), ("hair.back2", 4), ("hair.back3", 4), ("hair.back4", 4), ("hair.back5", 4), ("hair.front.L", 3), ("hair.front.R", 3)];

    /// <summary>
    /// The manifest makes exactly the six mannequins and the long hair, each at the full level into Assets/Models/anime at
    /// its name (a pack's entry would be models/anime/&lt;name&gt;), and every file in Assets/Models/anime is one of them.
    /// </summary>
    [Fact]
    public void TheManifestMakesTheMannequinsAndTheHairAndNothingElse()
    {
        var manifest = AnimeFiles.Manifest();
        Assert.Equal([.. Bodies.Select(b => $"mannequins/{b}"), Hair], manifest.Select(m => m.Name));
        foreach (var (name, builder, args, level, @out) in manifest)
        {
            Assert.Equal($"Assets/Models/anime/{name}.glb", @out);
            Assert.Equal("full", level);
            if (name == Hair)
                Assert.Equal("figure:hair_model long,human-female-average", $"{builder} {string.Join(",", args)}");
            else
                Assert.Equal($"figure:mannequin_model {name["mannequins/".Length..]}", $"{builder} {string.Join(",", args)}");
        }
        var committed = Directory.GetFiles(AnimeFiles.Family, "*", SearchOption.AllDirectories)
            .Select(f => "Assets/Models/anime/" + Path.GetRelativePath(AnimeFiles.Family, f).Replace('\\', '/')).Order(StringComparer.Ordinal);
        Assert.Equal(manifest.Select(m => m.Out).Order(StringComparer.Ordinal), committed);
    }

    /// <summary>The mannequin's tone is GM3-P46's warm light grey (2026-12-04), the hair's the approved sheets' blonde.</summary>
    [Fact]
    public void TheTonesAreTheDecidedOnes()
    {
        var tones = AnimeFiles.Tones();
        Assert.Equal(["hair", "mannequin"], tones.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(("#e7e0d4", "#b5abae"), tones["mannequin"]);
        Assert.Equal(("#f7e6b1", "#e0b582"), tones["hair"]);
    }

    /// <summary>
    /// A model is one skinned surface in one material, its slot's (the mannequins' <c>mannequin</c>, the hair's
    /// <c>hair</c>), carrying the slot's lit tone as its own colour (what the engine shows where a look has no such slot),
    /// lit, unhatched (GM3-P16) and double-sided (GM3-P49: as the approved renders drew them, back faces shown, so a lock
    /// or a hem swung by its chain shows its inside; unlike make_models.material's one-sided convention, on purpose), with
    /// no texture coordinates (no picture on any surface: GM3-P21).
    /// </summary>
    [Theory]
    [MemberData(nameof(Models))]
    public void AModelIsOneSurfaceInItsSlotsTone(string name)
    {
        var model = AnimeFiles.Load(name);
        var slot = name == Hair ? "hair" : "mannequin";
        var material = Assert.Single(model.Materials);
        Assert.Equal(slot, material.Name);
        Assert.Equal(slot, material.Slot);
        var lit = Colors.LinearFromHex(AnimeFiles.Tones()[slot].Lit);
        Assert.True(Vector4.Distance(lit, material.BaseColor) < 1e-5f, $"{name}: its colour {material.BaseColor} isn't the {slot} tone's {lit}");
        Assert.False(material.Unlit, $"{name} is unlit");
        Assert.False(material.Hatch, $"{name} is hatched");
        Assert.True(material.DoubleSided, $"{name} is one-sided");
        Assert.Equal(Vector3.Zero, material.Emission);
        var node = Assert.Single(model.Nodes, n => n.Mesh >= 0);
        Assert.Equal(0, node.Skin);
        var primitive = Assert.Single(Assert.Single(model.Meshes).Primitives);
        Assert.Equal(0, primitive.Material);
        Assert.Null(primitive.TexCoords);
    }

    /// <summary>The game's skeleton (the human body of the same sex in the humanoid family: its 23 bones and 7 sockets) with each joint's parent.</summary>
    static Dictionary<string, string?> Parents(ModelData model)
    {
        var skin = Assert.Single(model.Skins);
        return skin.Joints.ToDictionary(j => model.Nodes[j].Name,
            j => model.Nodes[j].Parent >= 0 && skin.Joints.Contains(model.Nodes[j].Parent) ? model.Nodes[model.Nodes[j].Parent].Name : null);
    }

    /// <summary>
    /// A mannequin carries the game's skeleton (every bone and socket of the game's human body of its sex, each on the
    /// same parent), so the game's clips, grips and gear fit it; the women also the bust's two bones on the chest (GM3-P8),
    /// the men none.
    /// </summary>
    [Theory]
    [MemberData(nameof(Mannequins))]
    public void AMannequinCarriesTheGamesSkeleton(string name)
    {
        var female = name.Contains("-female-", StringComparison.Ordinal);
        var game = Parents(HumanoidFiles.Load($"bodies/human-{(female ? "female" : "male")}-average"));
        Assert.Equal(30, game.Count);
        if (female)
        {
            game["bust.L"] = "chest";
            game["bust.R"] = "chest";
        }
        var parents = Parents(AnimeFiles.Load(name));
        Assert.Equal(game.Keys.Order(StringComparer.Ordinal), parents.Keys.Order(StringComparer.Ordinal));
        foreach (var (joint, parent) in game)
            Assert.True(parents[joint] == parent, $"{name}: {joint}'s parent is {parents[joint] ?? "none"}, not {parent ?? "none"}");
    }

    /// <summary>
    /// The long hair is made on the average fit woman: her skeleton (every joint resting where hers does, so the part binds
    /// to her by bone names) and its 26 chain joints (GM3-P22), each chain hanging from the head link by link.
    /// </summary>
    [Fact]
    public void TheHairIsMadeOnTheWomanWithItsChains()
    {
        var hair = AnimeFiles.Load(Hair);
        var woman = AnimeFiles.Load("mannequins/human-female-average");
        var expected = Parents(woman);
        foreach (var (chain, links) in Chains)
            for (var link = 1; link <= links; link++)
                expected[$"{chain}.{link}"] = link == 1 ? "head" : $"{chain}.{link - 1}";
        Assert.Equal(58, expected.Count);
        var parents = Parents(hair);
        Assert.Equal(expected.Keys.Order(StringComparer.Ordinal), parents.Keys.Order(StringComparer.Ordinal));
        foreach (var (joint, parent) in expected)
            Assert.True(parents[joint] == parent, $"the hair's {joint} hangs from {parents[joint] ?? "nothing"}, not {parent ?? "nothing"}");
        var (hairRest, womanRest) = (hair.WorldMatrices(), woman.WorldMatrices());
        foreach (var joint in woman.Skins[0].Joints)
        {
            var at = hair.Skins[0].Joints.Single(j => hair.Nodes[j].Name == woman.Nodes[joint].Name);
            for (var r = 0; r < 4; r++)
                for (var c = 0; c < 4; c++)
                    Assert.True(Math.Abs(hairRest[at][r, c] - womanRest[joint][r, c]) <= 1e-6f, $"the hair's {woman.Nodes[joint].Name} rests elsewhere than the woman's");
        }
    }

    /// <summary>
    /// Every vertex follows at most four bones with non-negative weights summing to one, never a socket; a mannequin's
    /// never a chain (it has none), the hair's only the head and its chains (the cap the head alone).
    /// </summary>
    [Theory]
    [MemberData(nameof(Models))]
    public void EveryVertexFollowsItsBonesWithWeightsSummingToOne(string name)
    {
        var model = AnimeFiles.Load(name);
        var joints = model.Skins[0].Joints.Select(j => model.Nodes[j].Name).ToList();
        var (vertices, chained) = (0, 0);
        foreach (var primitive in model.Meshes.SelectMany(m => m.Primitives))
        {
            Assert.NotNull(primitive.Joints);
            Assert.NotNull(primitive.Weights);
            for (var v = 0; v < primitive.Positions.Length; v++)
            {
                var (j, w) = (primitive.Joints![v], primitive.Weights![v]);
                var influences = new[] { (j.J0, w.X), (j.J1, w.Y), (j.J2, w.Z), (j.J3, w.W) };
                Assert.All(influences, i => Assert.True(i.Item2 >= 0, $"{name}: vertex {v} has a negative weight"));
                Assert.True(Math.Abs(w.X + w.Y + w.Z + w.W - 1) <= 1e-5, $"{name}: vertex {v}'s weights sum to {w.X + w.Y + w.Z + w.W}");
                foreach (var bone in influences.Where(i => i.Item2 > 0).Select(i => joints[i.Item1]))
                {
                    Assert.False(bone.StartsWith("socket.", StringComparison.Ordinal), $"{name}: vertex {v} follows the socket {bone}");
                    if (name == Hair)
                        Assert.True(bone == "head" || bone.StartsWith("hair.", StringComparison.Ordinal), $"the hair's vertex {v} follows {bone}");
                    chained += bone.StartsWith("hair.", StringComparison.Ordinal) ? 1 : 0;
                }
                vertices++;
            }
        }
        Assert.True(vertices > 0, $"{name} has no vertices");
        Assert.True(name == Hair ? chained > 0 : chained == 0, $"{name}: {chained} influences of chains");
    }

    /// <summary>
    /// A mannequin stands on the origin's plane: its lowest point at rest (the engine's ground for it,
    /// <see cref="Statventure.Scene.Actor.GroundOf"/>) is a shoe's sole within 2 mm of it.
    /// </summary>
    [Theory]
    [MemberData(nameof(Mannequins))]
    public void AMannequinStandsOnTheOriginsPlane(string name)
    {
        var model = AnimeFiles.Load(name);
        var ground = Statventure.Scene.Actor.GroundOf(model, []);
        output.WriteLine($"{name}: the soles at rest {ground * 1000:F2} mm");
        Assert.True(Math.Abs(ground) <= 0.002f, $"{name}: its soles rest at {ground * 1000:F2} mm");
        var joints = model.Skins[0].Joints.Select(j => model.Nodes[j].Name).ToList();
        var primitive = model.Meshes[0].Primitives[0];
        var lowest = Enumerable.Range(0, primitive.Positions.Length).MinBy(v => primitive.Positions[v].Y);
        var (jl, wl) = (primitive.Joints![lowest], primitive.Weights![lowest]);
        var most = new[] { (jl.J0, wl.X), (jl.J1, wl.Y), (jl.J2, wl.Z), (jl.J3, wl.W) }.MaxBy(i => i.Item2).Item1;
        Assert.True(Math.Abs(primitive.Positions[lowest].Y - ground) <= 1e-6f, $"{name}: the ground isn't its lowest point at rest");
        Assert.True(joints[most] is "foot.L" or "foot.R", $"{name}: its lowest point at rest follows {joints[most]}, not a foot");
    }

    /// <summary>
    /// The three builds of a sex are made at one detail (detail.py's table: the same rings and points, so the same
    /// triangles and vertices) and differ in shape; the women's count and the men's are what the step reported.
    /// </summary>
    [Fact]
    public void TheBuildsOfASexShareTheirDetailAndDifferInShape()
    {
        foreach (var (sex, triangles, vertices) in new[] { ("female", 102_768, 51_759), ("male", 103_568, 52_159) })
        {
            var builds = new[] { "slender", "average", "strong" }.Select(b => AnimeFiles.Load($"mannequins/human-{sex}-{b}").Meshes[0].Primitives[0]).ToList();
            Assert.All(builds, p => Assert.Equal((triangles, vertices), (p.Indices.Length / 3, p.Positions.Length)));
            Assert.False(builds[0].Positions.AsSpan().SequenceEqual(builds[1].Positions), $"the slender and average {sex} mannequins are one shape");
            Assert.False(builds[2].Positions.AsSpan().SequenceEqual(builds[1].Positions), $"the strong and average {sex} mannequins are one shape");
        }
        var hair = AnimeFiles.Load(Hair).Meshes[0].Primitives[0];
        Assert.Equal((45_368, 22_821), (hair.Indices.Length / 3, hair.Positions.Length));
    }
}
