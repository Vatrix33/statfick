using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Statventure.Animation;
using Statventure.Packs;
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

    /// <summary>The springs' test garments on the fit woman (GM3 step 5, Tools/Models/anime/garments.py).</summary>
    static readonly string[] Garments = ["parts/skirt/test/human-female-average", "parts/cape/test/human-female-average"];

    /// <summary>The test skirt's chains across the front, 67.5° each way from the middle, on their own preset (the user's Q40, 2026-12-11).</summary>
    static readonly HashSet<string> SkirtFront = [.. Enumerable.Range(27, 6).Concat(Enumerable.Range(1, 7)).Select(c => $"skirt.{c}.0")];

    public static TheoryData<string> Mannequins() => new(Bodies.Select(b => $"mannequins/{b}"));

    public static TheoryData<string> Models() => new([.. Bodies.Select(b => $"mannequins/{b}"), Hair]);

    /// <summary>The long hair's chains (Tools/Models/anime/skeleton.py, hair_chains): five down the back of four links, one at each side of the face of three.</summary>
    static readonly (string Name, int Links)[] Chains =
        [("hair.back1", 4), ("hair.back2", 4), ("hair.back3", 4), ("hair.back4", 4), ("hair.back5", 4), ("hair.front.L", 3), ("hair.front.R", 3)];

    /// <summary>
    /// The manifest makes exactly the six mannequins, the long hair and the springs' test skirt and cape (GM3 step 5),
    /// each at the full level into Assets/Models/anime at its name (a pack's entry would be models/anime/&lt;name&gt;),
    /// and every file in Assets/Models/anime is one of them.
    /// </summary>
    [Fact]
    public void TheManifestMakesTheMannequinsTheHairAndTheTestGarmentsAndNothingElse()
    {
        var manifest = AnimeFiles.Manifest();
        Assert.Equal([.. Bodies.Select(b => $"mannequins/{b}"), Hair, .. Garments], manifest.Select(m => m.Name));
        foreach (var (name, builder, args, level, @out) in manifest)
        {
            Assert.Equal($"Assets/Models/anime/{name}.glb", @out);
            Assert.Equal("full", level);
            if (name == Hair)
                Assert.Equal("figure:hair_model long,human-female-average", $"{builder} {string.Join(",", args)}");
            else if (Garments.Contains(name))
                Assert.Equal($"figure:garment_model {name.Split('/')[1]},test,human-female-average", $"{builder} {string.Join(",", args)}");
            else
                Assert.Equal($"figure:mannequin_model {name["mannequins/".Length..]}", $"{builder} {string.Join(",", args)}");
        }
        var committed = Directory.GetFiles(AnimeFiles.Family, "*", SearchOption.AllDirectories)
            .Select(f => "Assets/Models/anime/" + Path.GetRelativePath(AnimeFiles.Family, f).Replace('\\', '/')).Order(StringComparer.Ordinal);
        Assert.Equal(manifest.Select(m => m.Out).Order(StringComparer.Ordinal), committed);
    }

    /// <summary>
    /// The mannequin's tone is GM3-P46's warm light grey (2026-12-04), the hair's the approved sheets' blonde, the test
    /// garments' cloth and hem the look study's elf's green and gold (Tools/Models/anime-study/elf.py).
    /// </summary>
    [Fact]
    public void TheTonesAreTheDecidedOnes()
    {
        var tones = AnimeFiles.Tones();
        Assert.Equal(["cloth", "cloth.trim", "hair", "mannequin"], tones.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(("#e7e0d4", "#b5abae"), tones["mannequin"]);
        Assert.Equal(("#f7e6b1", "#e0b582"), tones["hair"]);
        Assert.Equal(("#2f7d57", "#1c5149"), tones["cloth"]);
        Assert.Equal(("#f0c75e", "#b98237"), tones["cloth.trim"]);
    }

    /// <summary>
    /// A model is one skinned surface in one material, its slot's (the mannequins' <c>mannequin</c>, the hair's
    /// <c>hair</c>), carrying the slot's lit tone as its own colour (what the engine shows where a look has no such slot),
    /// lit, unhatched (GM3-P16) and double-sided (GM3-P49: as the approved renders drew them, back faces shown, so a lock
    /// or a hem swung by its chain shows its inside; unlike make_models.material's one-sided convention, on purpose), with
    /// no texture coordinates (no picture on any surface: GM3-P21). A mannequin's top and shorts are surfaces of their own
    /// in the same material, nodes named <c>top</c> and <c>shorts</c> (GM3 step 18, batch 2c: clothing worn in their place
    /// hides them, forge.garment's <c>hides</c>), the rest of the body the surface named after the body.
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
        var surfaces = model.Nodes.Where(n => n.Mesh >= 0).ToList();
        Assert.Equal(name == Hair ? ["human-female-average-long"] : [name["mannequins/".Length..], "shorts", "top"], surfaces.Select(n => n.Name).Order(StringComparer.Ordinal));
        Assert.Equal(surfaces.Count, model.Meshes.Count);
        Assert.Equal(surfaces.Count, surfaces.Select(n => n.Mesh).Distinct().Count());
        foreach (var node in surfaces)
        {
            Assert.Equal(0, node.Skin);
            var primitive = Assert.Single(model.Meshes[node.Mesh].Primitives);
            Assert.Equal(0, primitive.Material);
            Assert.Null(primitive.TexCoords);
        }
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
    /// each a chain of one with its leaf (GM3 step 5: `bust.L.end`, deforming nothing), the men none.
    /// </summary>
    [Theory]
    [MemberData(nameof(Mannequins))]
    public void AMannequinCarriesTheGamesSkeleton(string name)
    {
        var female = name.Contains("-female-", StringComparison.Ordinal);
        var game = Parents(HumanoidFiles.Load($"bodies/human-{(female ? "female" : "male")}-average"));
        Assert.Equal(30, game.Count);
        if (female)
            foreach (var side in new[] { "L", "R" })
            {
                game[$"bust.{side}"] = "chest";
                game[$"bust.{side}.end"] = $"bust.{side}";
            }
        var parents = Parents(AnimeFiles.Load(name));
        Assert.Equal(game.Keys.Order(StringComparer.Ordinal), parents.Keys.Order(StringComparer.Ordinal));
        foreach (var (joint, parent) in game)
            Assert.True(parents[joint] == parent, $"{name}: {joint}'s parent is {parents[joint] ?? "none"}, not {parent ?? "none"}");
    }

    /// <summary>
    /// The long hair is made on the average fit woman: her skeleton (every joint resting where hers does, so the part binds
    /// to her by bone names) and its 26 chain joints (GM3-P22), each chain hanging from the head link by link to its leaf
    /// (GM3 step 5: `hair.back1.end`, deforming nothing).
    /// </summary>
    [Fact]
    public void TheHairIsMadeOnTheWomanWithItsChains()
    {
        var expected = Parents(AnimeFiles.Load("mannequins/human-female-average"));
        foreach (var (chain, links) in Chains)
        {
            for (var link = 1; link <= links; link++)
                expected[$"{chain}.{link}"] = link == 1 ? "head" : $"{chain}.{link - 1}";
            expected[$"{chain}.end"] = $"{chain}.{links}";
        }
        Assert.Equal(67, expected.Count);
        IsMadeOnTheWoman(Hair, expected);
    }

    /// <summary>
    /// A garment's hinges swing its chains out from the body and back (the user's Q31; Tools/Models/anime/figure.py lays
    /// each joint's X along the garment's edge and its Z out, in the chain's own upright plane): at rest each hinged
    /// joint's axis (its X) lies level and across the way its chain hangs out (the root to the leaf, seen from above), so
    /// the chain swings in the upright plane it hangs in. Measured: the skirt's axes 0.0° from level and 0.0° from across,
    /// the cape's 4.5° (the shoulders' slope) and 0.4°; held at 10° each.
    /// </summary>
    [Theory]
    [InlineData("parts/skirt/test/human-female-average")]
    [InlineData("parts/cape/test/human-female-average")]
    public void AGarmentsHingesSwingItOutFromTheBody(string name)
    {
        var model = AnimeFiles.Load(name);
        var rest = model.WorldMatrices();
        var (level, across) = (0.0, 0.0);
        foreach (var (root, joints, tail) in model.SpringChains())
        {
            var hang = rest[tail].Translation - rest[root].Translation;
            var outward = Vector3.Normalize(hang with { Y = 0 });
            foreach (var joint in joints)
            {
                var axis = Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitX, rest[joint]));
                level = Math.Max(level, Math.Asin(Math.Min(1, Math.Abs(axis.Y))) * 180 / Math.PI);
                across = Math.Max(across, Math.Asin(Math.Min(1, Math.Abs(Vector3.Dot(axis, outward)))) * 180 / Math.PI);
            }
        }
        output.WriteLine($"{name}: the hinges' axes at most {level:F1}° from level, {across:F1}° from across the way out");
        Assert.True(level <= 10 && across <= 10, $"{name}: a hinge's axis {level:F1}° from level, {across:F1}° from across the way its chain hangs out");
    }

    /// <summary>
    /// The springs' test garments (GM3 step 5, garments.py) are made on the average fit woman as the hair is: her skeleton,
    /// resting where hers does, and their chains, each from its root to its leaf: the skirt's 32 of four links round the
    /// waist, every one on the hips, the cape's 9 of seven across the back, on the chest.
    /// </summary>
    [Theory]
    [InlineData("parts/skirt/test/human-female-average", "skirt", 32, 4, "hips")]
    [InlineData("parts/cape/test/human-female-average", "cape", 9, 7, "chest")]
    public void TheTestGarmentsAreMadeOnTheWomanWithTheirChains(string name, string kind, int chains, int links, string root)
    {
        var expected = Parents(AnimeFiles.Load("mannequins/human-female-average"));
        for (var chain = 1; chain <= chains; chain++)
        {
            for (var link = 0; link < links; link++)
                expected[$"{kind}.{chain}.{link}"] = link == 0 ? root : $"{kind}.{chain}.{link - 1}";
            expected[$"{kind}.{chain}.end"] = $"{kind}.{chain}.{links - 1}";
        }
        IsMadeOnTheWoman(name, expected);
    }

    /// <summary>The part `name` has exactly the joints of `expected`, each on its parent there, and the woman's rest where hers do.</summary>
    static void IsMadeOnTheWoman(string name, Dictionary<string, string?> expected)
    {
        var part = AnimeFiles.Load(name);
        var woman = AnimeFiles.Load("mannequins/human-female-average");
        var parents = Parents(part);
        Assert.Equal(expected.Keys.Order(StringComparer.Ordinal), parents.Keys.Order(StringComparer.Ordinal));
        foreach (var (joint, parent) in expected)
            Assert.True(parents[joint] == parent, $"{name}: {joint} hangs from {parents[joint] ?? "nothing"}, not {parent ?? "nothing"}");
        var (partRest, womanRest) = (part.WorldMatrices(), woman.WorldMatrices());
        foreach (var joint in woman.Skins[0].Joints)
        {
            var at = part.Skins[0].Joints.Single(j => part.Nodes[j].Name == woman.Nodes[joint].Name);
            for (var r = 0; r < 4; r++)
                for (var c = 0; c < 4; c++)
                    Assert.True(Math.Abs(partRest[at][r, c] - womanRest[joint][r, c]) <= 1e-6f, $"{name}: its {woman.Nodes[joint].Name} rests elsewhere than the woman's");
        }
    }

    /// <summary>
    /// A test garment is one skinned surface in two materials, the cloth's and its hem's (the slots <c>cloth</c> and
    /// <c>cloth.trim</c>), each carrying its slot's lit tone, lit, unhatched, double-sided as the hair, untextured.
    /// </summary>
    [Theory]
    [MemberData(nameof(GarmentNames))]
    public void ATestGarmentIsOneSurfaceInTheClothAndItsHem(string name)
    {
        var model = AnimeFiles.Load(name);
        Assert.Equal(["cloth", "cloth.trim"], model.Materials.Select(m => m.Name));
        foreach (var material in model.Materials)
        {
            Assert.Equal(material.Name, material.Slot);
            var lit = Colors.LinearFromHex(AnimeFiles.Tones()[material.Slot!].Lit);
            Assert.True(Vector4.Distance(lit, material.BaseColor) < 1e-5f, $"{name}: {material.Name}'s colour {material.BaseColor} isn't its tone's {lit}");
            Assert.False(material.Unlit, $"{name}: {material.Name} is unlit");
            Assert.False(material.Hatch, $"{name}: {material.Name} is hatched");
            Assert.True(material.DoubleSided, $"{name}: {material.Name} is one-sided");
        }
        var node = Assert.Single(model.Nodes, n => n.Mesh >= 0);
        Assert.Equal(0, node.Skin);
        var primitives = Assert.Single(model.Meshes).Primitives;
        Assert.Equal([0, 1], primitives.Select(p => p.Material).Order());
        Assert.All(primitives, p => Assert.Null(p.TexCoords));
    }

    public static TheoryData<string> GarmentNames() => new(Garments);

    public static TheoryData<string> Everything() => new([.. Bodies.Select(b => $"mannequins/{b}"), Hair, .. Garments]);

    /// <summary>
    /// The family's spring extras (GM3 step 5, Tools/Models/humanoid/springs.py, the one writer): the chains' roots name
    /// their presets and the body's groups they meet (Tools/Models/anime/figure.py): a woman's bust each a chain of its own
    /// on a cone, meeting nothing; the hair's seven `hair-long`, unlimited; the garments' (`skirt-pleated`, `cape`; the 13
    /// skirt chains across the front, `skirt.27` to `skirt.32` and `skirt.1` to `skirt.7`, on `skirt-front`, the user's Q40) with
    /// every joint on a hinge (the user's Q31: a chain swings out from the body and back, never round it; its plane
    /// <see cref="AGarmentsHingesSwingItOutFromTheBody"/>), each tied to its neighbour (GM3-P66, the user's Q44,
    /// garments.TIES): the skirt's round the waist, `skirt.k` to `skirt.k+1` and `skirt.32` to `skirt.1`, the cape's across,
    /// `cape.k` to `cape.k+1`; no other chain tied. The mannequins carry the colliders, every body bone of springs.BODY_COLLIDERS one or more in its group (the trunk
    /// and the thighs a band's several), the parts none; no chain's bone carries any.
    /// </summary>
    [Theory]
    [MemberData(nameof(Everything))]
    public void TheSpringExtrasAreTheFamilysOwn(string name)
    {
        var model = AnimeFiles.Load(name);
        string[] hairGroups = ["head", "neck", "shoulders", "chest", "waist", "hips", "upper-arms", "forearms", "thighs", "ground"];
        var (roots, preset, groups) = name switch
        {
            Hair => (Chains.Select(c => $"{c.Name}.1").ToArray(), "hair-long", hairGroups),
            "parts/skirt/test/human-female-average" => (Enumerable.Range(1, 32).Select(c => $"skirt.{c}.0").ToArray(), "skirt-pleated", ["hips", "thighs", "shins", "ground"]),
            "parts/cape/test/human-female-average" => (Enumerable.Range(1, 9).Select(c => $"cape.{c}.0").ToArray(), "cape",
                ["chest", "waist", "hips", "upper-arms", "forearms", "thighs", "shins", "ground"]),
            _ when name.Contains("-female-", StringComparison.Ordinal) => (["bust.L", "bust.R"], "bust", Array.Empty<string>()),
            _ => (Array.Empty<string>(), "", Array.Empty<string>()),
        };
        var springs = model.Nodes.Where(n => n.Spring is not null).ToList();
        Assert.Equal(roots.Order(StringComparer.Ordinal), springs.Select(n => n.Name).Order(StringComparer.Ordinal));
        foreach (var node in springs)
        {
            Assert.Equal(SkirtFront.Contains(node.Name) && name.Contains("/skirt/", StringComparison.Ordinal) ? "skirt-front" : preset, node.Spring!.Preset);
            Assert.Equal(groups, node.Spring.Colliders);
            // The ties: each garment chain to the next (the skirt's last to its first), none else.
            var k = Garments.Contains(name) ? int.Parse(node.Name.Split('.')[1]) : 0;
            string[] ties = preset switch
            {
                "skirt-pleated" => [$"skirt.{k % 32 + 1}.0"],
                "cape" when k < 9 => [$"cape.{k + 1}.0"],
                _ => [],
            };
            Assert.Equal(ties, node.Spring.Ties);
        }
        var limited = model.Nodes.Where(n => n.Limit is not null).ToList();
        if (preset == "bust")
        {
            Assert.Equal(["bust.L", "bust.R"], limited.Select(n => n.Name).Order(StringComparer.Ordinal));
            Assert.All(limited, n => Assert.Equal(new ModelLimit { Shape = LimitShape.Cone }, n.Limit));
        }
        else if (Garments.Contains(name))
        {
            var joints = model.SpringChains().SelectMany(c => c.Joints).Select(j => model.Nodes[j].Name);
            Assert.Equal(joints.Order(StringComparer.Ordinal), limited.Select(n => n.Name).Order(StringComparer.Ordinal));
            Assert.All(limited, n => Assert.Equal(new ModelLimit { Shape = LimitShape.Hinge }, n.Limit));
        }
        else
            Assert.Empty(limited);
        var bodyColliders = new Dictionary<string, string>
        {
            ["head"] = "head", ["neck"] = "neck", ["chest"] = "chest", ["spine"] = "waist", ["hips"] = "hips",
            ["shoulder.L"] = "shoulders", ["shoulder.R"] = "shoulders", ["upper_arm.L"] = "upper-arms", ["upper_arm.R"] = "upper-arms",
            ["forearm.L"] = "forearms", ["forearm.R"] = "forearms", ["hand.L"] = "hands", ["hand.R"] = "hands",
            ["thigh.L"] = "thighs", ["thigh.R"] = "thighs", ["shin.L"] = "shins", ["shin.R"] = "shins",
        };
        var carrying = model.Nodes.Where(n => n.Colliders.Count > 0).ToList();
        if (!name.StartsWith("mannequins/", StringComparison.Ordinal))
        {
            Assert.Empty(carrying);
            return;
        }
        Assert.Equal(bodyColliders.Keys.Order(StringComparer.Ordinal), carrying.Select(n => n.Name).Order(StringComparer.Ordinal));
        foreach (var node in carrying)
        {
            Assert.All(node.Colliders, c => Assert.Equal(bodyColliders[node.Name], c.Group));
            Assert.All(node.Colliders, c => Assert.True(c.Radius > 0 && float.IsFinite(c.Radius), $"{name}: a collider of {node.Name} has the radius {c.Radius}"));
            var banded = node.Name is "chest" or "spine" or "hips" or "thigh.L" or "thigh.R";
            Assert.True(banded ? node.Colliders.Count > 1 : node.Colliders.Count == 1, $"{name}: {node.Name} carries {node.Colliders.Count} colliders");
        }
        output.WriteLine($"{name}: {carrying.Sum(n => n.Colliders.Count)} colliders");
    }

    /// <summary>
    /// The mannequins, packed since GM3 step 18's batch 2a (<c>models-mannequins.pak</c>), swing their chains by the game's
    /// own presets (Assets/Data's <c>data/springs</c>): the women's <c>bust</c> there at step 5's variant B (the user's Q193,
    /// 2026-12-14: stiffness 3.0, gravity 0.1, drag 0.2, no hit radius, a 7° cone), as the tails' are, until the user picks
    /// a variant per kind; the hair's and the test garments' presets stay scratch, nothing in the game wearing them.
    /// </summary>
    [Fact]
    public void TheMannequinsChainsSwingByTheGamesPresets()
    {
        using var data = new VirtualFileSystem([Mount.Folder(Path.Combine(AnimeFiles.Engine, "Assets", "Data"))]);
        var presets = SpringPreset.LoadAll(data);
        foreach (var name in Bodies.Select(b => $"mannequins/{b}"))
            Assert.All(AnimeFiles.Load(name).Nodes.Where(n => n.Spring is not null),
                n => Assert.True(presets.ContainsKey(n.Spring!.Preset), $"{name}: {n.Name}'s preset \"{n.Spring.Preset}\" isn't in the game's data"));
        Assert.Equal(new SpringPreset { Stiffness = 3.0, GravityPower = 0.1, Drag = 0.2, HitRadius = 0, LimitAngle = 7 }, presets["bust"]);
        Assert.DoesNotContain(presets.Keys, k => k is "hair-long" or "skirt-pleated" or "skirt-front" or "cape");
    }

    /// <summary>
    /// Every vertex follows at most four bones with non-negative weights summing to one, never a socket and never a chain's
    /// leaf (`.end`, which deforms nothing: GM3 step 5). The chains' bones (a spring root's and those below it) are
    /// followed where the model has chains: the hair's only with the head (the cap the head alone), a test garment's with
    /// the body's bones its top lies on, all of them (the skirt's yoke the hips', the spine's and the thighs' as the skin
    /// under it, GM3-P63; the cape the chest's and the shoulders'), a woman's bust with her body; a man has none.
    /// </summary>
    [Theory]
    [MemberData(nameof(Everything))]
    public void EveryVertexFollowsItsBonesWithWeightsSummingToOne(string name)
    {
        var model = AnimeFiles.Load(name);
        var joints = model.Skins[0].Joints.Select(j => model.Nodes[j].Name).ToList();
        var chain = model.Skins[0].Joints.Select(j => InAChain(model, j)).ToList();
        var (vertices, chained) = (0, 0);
        var others = new SortedSet<string>(StringComparer.Ordinal);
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
                foreach (var (joint, _) in influences.Where(i => i.Item2 > 0))
                {
                    var bone = joints[joint];
                    Assert.False(bone.StartsWith("socket.", StringComparison.Ordinal), $"{name}: vertex {v} follows the socket {bone}");
                    Assert.False(bone.EndsWith(".end", StringComparison.Ordinal), $"{name}: vertex {v} follows the chain's leaf {bone}");
                    if (chain[joint])
                        chained++;
                    else
                        others.Add(bone);
                }
                vertices++;
            }
        }
        Assert.True(vertices > 0, $"{name} has no vertices");
        output.WriteLine($"{name}: {chained} influences of chains; other bones followed: {string.Join(", ", others)}");
        Assert.True(name.Contains("-male-", StringComparison.Ordinal) ? chained == 0 : chained > 0, $"{name}: {chained} influences of chains");
        if (name == Hair)
            Assert.Equal(["head"], others);
        else if (Garments.Contains(name))
            Assert.Equal(new SortedSet<string>(name.Contains("/skirt/", StringComparison.Ordinal) ? ["hips", "spine", "thigh.L", "thigh.R"] : ["chest", "shoulder.L", "shoulder.R"],
                StringComparer.Ordinal), others);
    }

    /// <summary>Whether the node `index` is a spring chain's: a root (it has a spring) or below one.</summary>
    static bool InAChain(ModelData model, int index)
    {
        for (var node = index; node >= 0; node = model.Nodes[node].Parent)
            if (model.Nodes[node].Spring is not null)
                return true;
        return false;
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
    /// The women's bust stands at the height the user chose of four (GM3 Q275, 2026-12-16: 4 cm above the fit builders'
    /// 1.2354 m), the same on every build: its two bones, level, and the chest's form they carry, whose furthest point is
    /// nearer them than the old height.
    /// </summary>
    [Theory]
    [InlineData("slender")]
    [InlineData("average")]
    [InlineData("strong")]
    public void AWomansBustIsAtTheUsersHeight(string build)
    {
        const float height = 1.1976f * 1.065f, before = 1.160f * 1.065f;     // body.py's BUST over its STRETCH
        var model = AnimeFiles.Load($"mannequins/human-female-{build}");
        var rest = model.WorldMatrices();
        foreach (var bone in new[] { "bust.L", "bust.L.end", "bust.R", "bust.R.end" })
            Assert.InRange(rest[model.Nodes.ToList().FindIndex(n => n.Name == bone)].M42, height - 0.0005f, height + 0.0005f);
        var chest = model.Meshes.SelectMany(m => m.Primitives).SelectMany(p => p.Positions).Where(p => MathF.Abs(p.X) < 0.12f && p.Y is > 1.1f and < 1.45f).MaxBy(p => p.Z);
        output.WriteLine($"{build}: the chest's furthest point at {chest.Y:F4} m");
        Assert.True(MathF.Abs(chest.Y - height) < MathF.Abs(chest.Y - before), $"the chest's furthest point is at {chest.Y:F4} m");
    }

    /// <summary>
    /// The three builds of a sex are made at one detail (detail.py's table: the same rings and points, so the same
    /// triangles and vertices) and differ in shape; the women's count and the men's are what the step reported (the body's
    /// surfaces together: since batch 2c of step 18 its top and shorts are surfaces of their own).
    /// </summary>
    [Fact]
    public void TheBuildsOfASexShareTheirDetailAndDifferInShape()
    {
        foreach (var (sex, triangles, vertices) in new[] { ("female", 102_768, 51_759), ("male", 103_568, 52_159) })
        {
            var builds = new[] { "slender", "average", "strong" }.Select(b => AnimeFiles.Load($"mannequins/human-{sex}-{b}").Meshes.SelectMany(m => m.Primitives).ToList()).ToList();
            Assert.All(builds, p => Assert.Equal((triangles, vertices), (p.Sum(q => q.Indices.Length) / 3, p.Sum(q => q.Positions.Length))));
            Vector3[] Points(List<ModelPrimitive> build) => [.. build.SelectMany(q => q.Positions)];
            Assert.False(Points(builds[0]).AsSpan().SequenceEqual(Points(builds[1])), $"the slender and average {sex} mannequins are one shape");
            Assert.False(Points(builds[2]).AsSpan().SequenceEqual(Points(builds[1])), $"the strong and average {sex} mannequins are one shape");
        }
        var hair = AnimeFiles.Load(Hair).Meshes[0].Primitives[0];
        Assert.Equal((45_368, 22_821), (hair.Indices.Length / 3, hair.Positions.Length));
    }
}
