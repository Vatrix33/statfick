using System.Collections.Concurrent;
using System.Numerics;
using System.Text.RegularExpressions;
using Statventure.Animation;
using Statventure.Game.Data.Forge;
using Statventure.Game.Figures;
using Statventure.Packs;
using Statventure.Render3D;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The armour's and shields' families in the game's packs (GM3 step 18, batch 2a; Docs/Game/Arms.md, "How it works", step
/// 18): step 13's heavy armour, the whole outfit with its helmet (Q65, Q66), on each of the six fit bodies (the anime
/// family's mannequins, packed beside them in <c>models-mannequins.pak</c>), each armour a list of its pieces' models with
/// each piece stored once per maker and body (the user's Q190), a pack per maker and sex
/// (<c>models-garments-&lt;maker&gt;-&lt;sex&gt;.pak</c>); step 13's shields alone (<c>models-shields.pak</c>), each by the kind
/// of its face. Every armour and shield the forge makes has its models (Outlaw's shields and the light armour and
/// clothing are later art) and the packs hold nothing else; each piece is skinned to its body's skeleton at its rest, with
/// no chains of its own (the manager's choice of 2026-12-14: the cloth follows the approved weight rules until armour is
/// worn on a moving figure); every model's materials are the worn palettes' slots, double-sided and unhatched; every design
/// colour a model has is its maker's tone; and no new pack file is past 50 MB.
/// </summary>
public class GarmentFamilyTests
{
    static ForgeTables Tables => PartFamilyTests.Game;

    /// <summary>The six fit bodies (the anime family's mannequins, GM3 step 2).</summary>
    internal static readonly string[] Bodies =
        [.. from sex in new[] { "female", "male" } from build in new[] { "average", "slender", "strong" } select $"human-{sex}-{build}"];

    /// <summary>The fit bodies' folder in the game's data.</summary>
    internal const string Mannequins = "models/anime/mannequins/";

    /// <summary>The shield makers whose shields are later art (step 13 made none of Outlaw's).</summary>
    internal static readonly string[] LaterShields = ["outlaw"];

    /// <summary>The parts of a heavy armour and of a shield (their records' <c>parts</c>).</summary>
    static readonly string[] ArmourParts = ["plates", "lining", "fittings"], ShieldParts = ["face", "rim", "grip"];

    /// <summary>The largest a new pack file may be (the manager's rule of 2026-12-14: GitHub's recommended largest file).</summary>
    internal const long LargestPack = 50_000_000;

    internal static IReadOnlyList<string> GarmentPacks =>
        [.. TestPaths.FamilyPackNames.Where(n => n.StartsWith("models-garments-", StringComparison.Ordinal)).Select(n => Path.Combine(TestPaths.Packs, n))];

    internal static string ShieldsPack => Path.Combine(TestPaths.Packs, "models-shields.pak");
    internal static string MannequinsPack => Path.Combine(TestPaths.Packs, "models-mannequins.pak");

    /// <summary>The makers of a category of armour (their armour's categories), in the makers' order.</summary>
    static IEnumerable<string> MakersOf(ForgeTables t, string category) =>
        t.Makers.Where(m => m.Value.Armor?.Categories.Contains(category) == true).OrderBy(m => m.Value.Order).Select(m => m.Key);

    /// <summary>The armour types of a category, in the types' order.</summary>
    static IEnumerable<string> TypesOf(ForgeTables t, string category) => t.Armors.Where(a => a.Value.Category == category).OrderBy(a => a.Value.Order).Select(a => a.Key);

    /// <summary>Every garment the family makes: each heavy armour type by each of its makers at each rarity step on each fit body.</summary>
    internal static IReadOnlyList<(string Name, string Type, string Maker, string Rarity, string Body)> Garments(ForgeTables t) =>
    [
        .. from type in TypesOf(t, "heavy") from maker in MakersOf(t, "heavy") from rarity in PartModelPaths.Rarities from body in Bodies
           select (PartModelPaths.Garment(type, maker, rarity, body), type, maker, rarity, body),
    ];

    /// <summary>Every shield the family makes: each shield type by each of its makers (but the later art's) at each rarity step, for each kind of face.</summary>
    internal static IReadOnlyList<(string Name, string Type, string Maker, string Rarity, string Kind)> ShieldModels(ForgeTables t) =>
    [
        .. from type in TypesOf(t, "shield") from maker in MakersOf(t, "shield").Except(LaterShields) from rarity in PartModelPaths.Rarities
           from kind in new[] { "wood", "metal" }
           select (PartModelPaths.Shield(type, maker, rarity, kind), type, maker, rarity, kind),
    ];

    static List<(string Path, bool IsRecord)> EntriesOf(string pack)
    {
        using var file = PackFile.Open(pack);
        Assert.Empty(file.Verify());
        return [.. file.Entries.Select(e => (e.Path, e.IsRecord))];
    }

    /// <summary>The garments' packs mounted with the game's data (its records' types) and the mannequins.</summary>
    internal static VirtualFileSystem Data() => new(
    [
        .. GarmentPacks.Select(Mount.Pack), Mount.Pack(ShieldsPack), Mount.Pack(MannequinsPack),
        Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data")),
    ]);

    /// <summary>
    /// Every armour and shield the forge can make of step 13's has its models, and the packs hold nothing else: each garment
    /// a <c>forge.garment</c> record listing its pieces, every piece listed by a garment of its maker and body and in the same
    /// pack, a pack per maker and sex holding that maker's three bodies of that sex; each shield by its type, maker, rarity
    /// and face's kind; the six fit bodies; the forge's every heavy maker and type (no other heavy armour waits).
    /// </summary>
    [Fact]
    public void EveryHeavyArmourAndShieldHasItsModelsAndNothingElseIsPacked()
    {
        var t = Tables;
        var garments = Garments(t);
        Assert.Equal(6 * 3 * 5 * 6, garments.Count);
        Assert.Equal(["roundtable", "dwarven", "abyss", "hellmade", "hearthforge", "church-of-talos"], MakersOf(t, "heavy"));
        var packs = GarmentPacks;
        Assert.Equal(MakersOf(t, "heavy").SelectMany(m => new[] { $"models-garments-{m}-female.pak", $"models-garments-{m}-male.pak" }).Order(StringComparer.Ordinal),
            packs.Select(Path.GetFileName).Order(StringComparer.Ordinal));
        using var data = Data();
        var listed = new Dictionary<string, string>(StringComparer.Ordinal);
        var problems = new List<string>();
        var records = new HashSet<string>(StringComparer.Ordinal);
        var pieces = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var pack in packs)
        {
            var name = Path.GetFileNameWithoutExtension(pack)["models-garments-".Length..];
            foreach (var (path, isRecord) in EntriesOf(pack))
            {
                var match = Regex.Match(path, @"^models/garments/(?<maker>[a-z-]+)/(?<body>human-(?<sex>female|male)-[a-z]+)/(?<rest>.+)$");
                if (!isRecord || !match.Success || $"{match.Groups["maker"].Value}-{match.Groups["sex"].Value}" != name)
                {
                    problems.Add($"{Path.GetFileName(pack)}: {path} isn't one of its maker's and sex's");
                    continue;
                }
                if (match.Groups["rest"].Value.StartsWith("pieces/", StringComparison.Ordinal))
                    pieces[path] = pack;
                else
                    records.Add(path);
            }
        }
        Assert.Empty(problems);
        Assert.Equal(garments.Select(g => PartModelPaths.Folder + g.Name).Order(StringComparer.Ordinal), records.Order(StringComparer.Ordinal));
        foreach (var garment in garments)
        {
            var path = PartModelPaths.Folder + garment.Name;
            var record = data.Load<ForgeGarment>(path);
            Assert.NotEmpty(record.Pieces);
            foreach (var piece in record.Pieces)
            {
                if (!piece.StartsWith($"models/garments/{garment.Maker}/{garment.Body}/pieces/", StringComparison.Ordinal))
                    problems.Add($"{path}: its piece {piece} isn't its maker's on its body");
                else if (!pieces.TryGetValue(piece, out var pack))
                    problems.Add($"{path}: no piece {piece}");
                else if (data.Origin(path) != pack)
                    problems.Add($"{path}: its piece {piece} is in another pack");
                listed[piece] = path;
            }
        }
        Assert.Empty(problems);
        Assert.Empty(pieces.Keys.Where(p => !listed.ContainsKey(p)));
        // Each piece stored once per maker and body (the user's Q190): no two of a maker's pieces on a body the same content.
        foreach (var pack in packs)
        {
            using var file = PackFile.Open(pack);
            problems.AddRange(file.Entries.Where(e => e.Path.Contains("/pieces/", StringComparison.Ordinal))
                .GroupBy(e => (Body: e.Path[..e.Path.IndexOf("/pieces/", StringComparison.Ordinal)], e.HashHex))
                .Where(g => g.Count() > 1).Select(g => $"{Path.GetFileName(pack)}: one piece stored as {string.Join(", ", g.Select(e => e.Path))}"));
        }
        Assert.Empty(problems);
        // The shields, each by its face's kind; the mannequins.
        Assert.Equal(ShieldModels(t).Select(s => (PartModelPaths.Folder + s.Name, true)).OrderBy(e => e.Item1, StringComparer.Ordinal), EntriesOf(ShieldsPack).OrderBy(e => e.Path, StringComparer.Ordinal));
        Assert.Equal(Bodies.Select(b => (Mannequins + b, true)).OrderBy(e => e.Item1, StringComparer.Ordinal), EntriesOf(MannequinsPack).OrderBy(e => e.Path, StringComparer.Ordinal));
        Assert.Equal(3 * 5 * 5 * 2, ShieldModels(t).Count);
    }

    /// <summary>
    /// Each piece of armour is made as the figures wear it: one skin, its joints the fit body's bones by name at the body's
    /// rest (a piece fitted to another body would stand elsewhere), every one bound when worn; no spring chains or colliders
    /// of its own; each material a worn palette's slot (<c>&lt;part&gt;/&lt;role&gt;</c> of its armour's parts, or a maker's design
    /// colour <c>&lt;code&gt;.&lt;name&gt;</c>), double-sided and unhatched. Each shield is one unskinned model whose materials
    /// are its parts' slots and the design colours, a metal face in the face's. Every design colour a model has is its
    /// maker's tone, and every maker's design colour is on a model but the two no piece draws.
    /// </summary>
    [Fact]
    public void EachModelIsSkinnedToItsBodyAndSlottedAsTheWornPalettesColourIt()
    {
        var t = Tables;
        using var data = Data();
        var roles = ItemPalettes.Roles.ToHashSet(StringComparer.Ordinal);
        var design = t.Makers.Values.SelectMany(m => (m.Tones ?? new Dictionary<string, ForgeTone>()).Keys.Where(k => ForgeToneRoles.Design.Contains(k)).Select(k => ItemPalettes.DesignSlot(m.Code, k)))
            .ToHashSet(StringComparer.Ordinal);
        var used = new ConcurrentDictionary<string, byte>(StringComparer.Ordinal);
        var problems = new ConcurrentBag<string>();
        void Slots(string name, ModelData model, string[] parts)
        {
            if (model.Materials.Count == 0)
                problems.Add($"{name}: no materials");
            foreach (var material in model.Materials)
            {
                var slot = material.Slot;
                var split = slot.Split('/');
                if (split.Length == 2 ? !parts.Contains(split[0]) || !roles.Contains(split[1]) : !design.Contains(slot))
                    problems.Add($"{name}: the material {material.Name} isn't a slot of its palette");
                else if (split.Length == 1)
                    used[slot] = 0;
                if (!material.DoubleSided || material.Hatch)
                    problems.Add($"{name}: the material {material.Name} isn't double-sided and unhatched");
            }
        }
        var bodies = Bodies.ToDictionary(b => b, b => ModelData.Load(data, Mannequins + b));
        var skeletons = bodies.ToDictionary(b => b.Key, b => new Skeleton(b.Value));
        var rests = bodies.ToDictionary(b => b.Key, b => b.Value.WorldMatrices());
        var pieces = Garments(t).SelectMany(g => data.Load<ForgeGarment>(PartModelPaths.Folder + g.Name).Pieces.Select(p => (Piece: p, g.Body))).Distinct().ToList();
        Parallel.ForEach(pieces, entry =>
        {
            var (piece, body) = entry;
            var model = ModelData.Load(data, piece);
            Slots(piece, model, ArmourParts);
            if (model.Skins.Count != 1)
            {
                problems.Add($"{piece}: {model.Skins.Count} skins");
                return;
            }
            if (model.Nodes.Any(n => n.Spring is not null || n.Colliders.Count > 0))
                problems.Add($"{piece}: a spring chain or a collider of its own");
            var garment = new Garment(model, skeletons[body]);
            var rest = model.WorldMatrices();
            var bodyNodes = bodies[body].Nodes;
            foreach (var joint in model.Skins[0].Joints)
            {
                var wearer = garment.WearerNodeOf(joint);
                if (wearer < 0)
                    problems.Add($"{piece}: its joint {model.Nodes[joint].Name} isn't a bone of {body}");
                else if (!Near(rest[joint], rests[body][Array.FindIndex([.. bodyNodes], n => n.Name == model.Nodes[joint].Name)]))
                    problems.Add($"{piece}: its joint {model.Nodes[joint].Name} isn't at {body}'s rest");
            }
        });
        Parallel.ForEach(ShieldModels(t), shield =>
        {
            var model = ModelData.Load(data, PartModelPaths.Folder + shield.Name);
            Slots(shield.Name, model, ShieldParts);
            if (model.Skins.Count != 0 || model.Nodes.Any(n => n.Spring is not null))
                problems.Add($"{shield.Name}: skinned or with a chain");
            // A metal face is drawn in the face's slots, so it takes the face's material (a wooden face's metal plates take
            // the rim's); Hellmade's face is its field, a design colour.
            if (shield.Kind == "metal" && shield.Maker != "hellmade" && !model.Materials.Any(m => m.Slot == "face/body"))
                problems.Add($"{shield.Name}: its metal face isn't in the face's slots");
        });
        Assert.Empty(problems.Order(StringComparer.Ordinal));
        Assert.Superset(UnusedDesign.ToHashSet(StringComparer.Ordinal), design);
        Assert.Equal(design.Except(UnusedDesign).Order(StringComparer.Ordinal), used.Keys.Order(StringComparer.Ordinal));
    }

    /// <summary>
    /// The design colours no piece draws: step 13's Hellmade royal cape defines an inside colour for each of its capes
    /// (<c>hmroyal13.py</c>, copied unchanged) and draws both sides of the cloth in the outside's; kept as its source has them.
    /// </summary>
    static readonly string[] UnusedDesign = ["hm.cape-black-in", "hm.cape-in"];

    static bool Near(Matrix4x4 a, Matrix4x4 b)
    {
        for (var r = 0; r < 4; r++)
            for (var c = 0; c < 4; c++)
                if (MathF.Abs(a[r, c] - b[r, c]) > 1e-5f)
                    return false;
        return true;
    }

    /// <summary>
    /// No new pack file is past 50 MB (the manager's rule of 2026-12-14: GitHub's recommended largest file; each rebuilt pack
    /// stays in the public repo's history): the shields', each garments pack and the mannequins'. (models-weapons.pak,
    /// batch 1's, came before the rule.)
    /// </summary>
    [Fact]
    public void NoNewPackIsPastFiftyMegabytes()
    {
        var packs = GarmentPacks.Append(ShieldsPack).Append(MannequinsPack).ToList();
        Assert.Equal(14, packs.Count);
        Assert.All(packs, pack => Assert.True(new FileInfo(pack).Length <= LargestPack, $"{Path.GetFileName(pack)}: {new FileInfo(pack).Length} bytes"));
    }
}
