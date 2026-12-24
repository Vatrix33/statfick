using System.Collections.Concurrent;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Statventure.Animation;
using Statventure.Game.Data.Forge;
using Statventure.Game.Figures;
using Statventure.Packs;
using Statventure.Render3D;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The armour's and shields' families in the game's packs (GM3 step 18, batches 2a to 2c; Docs/Game/Arms.md, "How it
/// works", step 18): step 13's heavy armour, the whole outfit with its helmet (Q65, Q66), its light armour, the head bare
/// (Q164), and its clothing, with the hood down and up (Q201) and a trim of fabric or of metal, which has its braid (Q208), on
/// each of the six fit bodies (the anime family's mannequins, packed beside them in
/// <c>models-mannequins.pak</c>), each armour a list of its pieces' models (the user's Q190), each shape on a body stored
/// once whoever wears it, the garment's record naming its own slots for a model another garment wore first (the user's
/// Q276); the heavy armour a pack per maker and sex (<c>models-garments-&lt;maker&gt;-&lt;sex&gt;.pak</c>), the light armour and
/// the clothing a pack per maker and body (<c>models-garments-light-&lt;maker&gt;-&lt;body&gt;.pak</c>, the user's Q339;
/// <c>models-garments-clothing-…</c>, Q321), each with the shapes its garments wear first; step 13's shields alone (<c>models-shields.pak</c>), each by the kind of its face. Every armour, clothing and
/// shield the forge makes has its models (Hellmade's and the Vampiric's clothing are later art) and the packs hold nothing
/// else; each piece is skinned to its
/// body's skeleton at its rest, with no chains of its own (the manager's choice of 2026-12-14: the cloth follows the
/// approved weight rules until armour is worn on a moving figure); every model's materials are the worn palettes' slots,
/// double-sided and unhatched, and a garment's palette fills every slot it names; every design colour a garment has is its
/// maker's tone; and no new pack file is past 50 MB.
/// </summary>
public class GarmentFamilyTests
{
    static ForgeTables Tables => PartFamilyTests.Game;

    /// <summary>The six fit bodies (the anime family's mannequins, GM3 step 2).</summary>
    internal static readonly string[] Bodies =
        [.. from sex in new[] { "female", "male" } from build in new[] { "average", "slender", "strong" } select $"human-{sex}-{build}"];

    /// <summary>The fit bodies' folder in the game's data.</summary>
    internal const string Mannequins = "models/anime/mannequins/";

    /// <summary>The armours' categories the family makes, in its order, each with its pieces' folder under a maker's body (Tools/Models/garments/outfits.py).</summary>
    internal static readonly (string Category, string Pieces)[] Categories = [("heavy", "pieces"), ("light", "pieces-light"), ("clothing", "pieces-clothing")];

    /// <summary>A category's variants of one garment, in the family's order (outfits.py's <c>VARIANTS</c>): the clothing's by its trim's kind and its hood, down or up; armour's one.</summary>
    internal static IReadOnlyList<(string? Trim, bool HoodUp)> VariantsOf(string category) =>
        category == "clothing" ? [("fabric", false), ("metal", false), ("fabric", true), ("metal", true)] : [(null, false)];

    /// <summary>The parts of a shield (its record's <c>parts</c>).</summary>
    static readonly string[] ShieldParts = ["face", "rim", "grip"];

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

    /// <summary>
    /// Every garment the family makes, in its order, by which a shape's first use is named: each armour type of a category by
    /// each of its makers at each rarity step, in each of the category's variants, on each fit body.
    /// </summary>
    internal static IReadOnlyList<(string Name, string Type, string Maker, string Rarity, string Body)> Garments(ForgeTables t) =>
    [
        .. from category in Categories from maker in MakersOf(t, category.Category) from type in TypesOf(t, category.Category)
           from rarity in PartModelPaths.Rarities from variant in VariantsOf(category.Category) from body in Bodies
           select (PartModelPaths.Garment(type, maker, rarity, body, variant.Trim, variant.HoodUp), type, maker, rarity, body),
    ];

    /// <summary>Every shield the family makes: each shield type by each of its makers at each rarity step, for each kind of face.</summary>
    internal static IReadOnlyList<(string Name, string Type, string Maker, string Rarity, string Kind)> ShieldModels(ForgeTables t) =>
    [
        .. from type in TypesOf(t, "shield") from maker in MakersOf(t, "shield") from rarity in PartModelPaths.Rarities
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
    internal static VirtualFileSystem Data() => Data(GarmentPacks, MannequinsPack);

    /// <summary>The garments' packs given, with the shields, the mannequins' pack and the game's data.</summary>
    internal static VirtualFileSystem Data(IReadOnlyList<string> garments, string mannequins) => new(
    [
        .. garments.Select(Mount.Pack), Mount.Pack(ShieldsPack), Mount.Pack(mannequins),
        Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data")),
    ]);

    /// <summary>
    /// Every armour, clothing and shield the forge can make of step 13's has its models, and the packs hold nothing else: each garment
    /// a <c>forge.garment</c> record listing its pieces, every piece listed by a garment of its body; each shape on a body
    /// stored once, in the pack and under the name of the garment that wears it first; the heavy armour's a pack per maker
    /// and sex, the light armour's and the clothing's per maker and body (the user's Q339, Q321);
    /// each shield by its type, maker, rarity and face's kind; the six fit bodies; the forge's every heavy and light maker and
    /// type and its clothing's (batch 2c: Hellmade's and the Vampiric's with the other five, the user's Q281, Q303, Q304–Q319).
    /// </summary>
    [Fact]
    public void EveryArmourClothingAndShieldHasItsModelsAndNothingElseIsPacked()
    {
        var t = Tables;
        var garments = Garments(t);
        Assert.Equal((6 + 7) * 3 * 5 * 6 + 7 * 3 * 5 * 4 * 6, garments.Count);
        Assert.Equal(["roundtable", "dwarven", "abyss", "hellmade", "hearthforge", "church-of-talos"], MakersOf(t, "heavy"));
        Assert.Equal(["elven", "boreal-bolt", "abyss", "hellmade", "hearthforge", "outlaw", "vampiric"], MakersOf(t, "light"));
        Assert.Equal(["elven", "boreal-bolt", "hellmade", "outlaw", "institute-of-magic", "church-of-talos", "vampiric"], MakersOf(t, "clothing"));
        var packs = GarmentPacks;
        Assert.Equal(Categories.SelectMany(c => MakersOf(t, c.Category).SelectMany(m => Bodies.Select(b => PackOf(c.Category, m, b)))).Distinct().Order(StringComparer.Ordinal),
            packs.Select(Path.GetFileName).Order(StringComparer.Ordinal));
        using var data = Data();
        Assert.Empty(PackProblems(t, packs, garments, data));
        // The shields, each by its face's kind; the mannequins.
        Assert.Equal(ShieldModels(t).Select(s => (PartModelPaths.Folder + s.Name, true)).OrderBy(e => e.Item1, StringComparer.Ordinal), EntriesOf(ShieldsPack).OrderBy(e => e.Path, StringComparer.Ordinal));
        Assert.Equal(Bodies.Select(b => (Mannequins + b, true)).OrderBy(e => e.Item1, StringComparer.Ordinal), EntriesOf(MannequinsPack).OrderBy(e => e.Path, StringComparer.Ordinal));
        Assert.Equal(3 * 6 * 5 * 2, ShieldModels(t).Count);
    }

    /// <summary>
    /// The pack of a category's garments by a maker on <paramref name="body"/> (make-parts.sh's name): the heavy armour's a pack
    /// for a sex's three bodies, the light armour's and the clothing's a pack a body (the user's Q339, Q321).
    /// </summary>
    internal static string PackOf(string category, string maker, string body) => category == "heavy"
        ? $"models-garments-{maker}-{body.Split('-')[1]}.pak"
        : $"models-garments-{category}-{maker}-{body}.pak";

    /// <summary>
    /// What is wrong with the garments' packs <paramref name="packs"/>, mounted in <paramref name="data"/>, for
    /// <paramref name="garments"/> (in the family's order): a garment missing or too many, an entry in another's pack, a piece
    /// missing, of another body or listed by no garment, a shape not under the name of the garment that wears it first, a
    /// shape stored twice on a body.
    /// </summary>
    internal static IReadOnlyList<string> PackProblems(ForgeTables t, IReadOnlyList<string> packs,
        IReadOnlyList<(string Name, string Type, string Maker, string Rarity, string Body)> garments, VirtualFileSystem data)
    {
        var problems = new List<string>();
        var records = new HashSet<string>(StringComparer.Ordinal);
        var pieces = new HashSet<string>(StringComparer.Ordinal);
        foreach (var pack in packs)
            foreach (var (path, isRecord) in EntriesOf(pack))
            {
                var match = Regex.Match(path, @"^models/garments/(?<maker>[a-z-]+)/(?<body>human-(female|male)-[a-z]+)/(?<folder>[a-z-]+)/(?<rest>.+)$");
                var folder = match.Groups["folder"].Value;
                var isPiece = Categories.Any(c => c.Pieces == folder);
                var category = isPiece ? Categories.Single(c => c.Pieces == folder).Category : t.Armors.TryGetValue(folder, out var type) ? type.Category : "";
                if (!isRecord || !match.Success || PackOf(category, match.Groups["maker"].Value, match.Groups["body"].Value) != Path.GetFileName(pack))
                    problems.Add($"{Path.GetFileName(pack)}: {path} isn't one of its category's, maker's and sex's or body's");
                else
                    (isPiece ? pieces : records).Add(path);
            }
        var expected = garments.Select(g => PartModelPaths.Folder + g.Name).ToHashSet(StringComparer.Ordinal);
        problems.AddRange(expected.Where(g => !records.Contains(g)).Select(g => $"no garment {g}"));
        problems.AddRange(records.Where(r => !expected.Contains(r)).Select(r => $"a garment too many: {r}"));
        if (problems.Count > 0)
            return problems;
        var worn = new HashSet<string>(StringComparer.Ordinal);
        // The pieces of each body a garment may hide (batch 2c: the mannequin's nodes of their own, its top and shorts).
        var hideable = Bodies.ToDictionary(b => b, b => data.Exists(Mannequins + b)
            ? ModelData.Load(data, Mannequins + b).Nodes.Where(n => n.Mesh >= 0 && n.Name != b).Select(n => n.Name).ToHashSet(StringComparer.Ordinal)
            : [], StringComparer.Ordinal);
        foreach (var garment in garments)
        {
            var path = PartModelPaths.Folder + garment.Name;
            var category = t.Armors[garment.Type].Category;
            var folder = Categories.Single(c => c.Category == category).Pieces;
            var first = $"models/garments/{garment.Maker}/{garment.Body}/{folder}/";
            var record = data.Load<ForgeGarment>(path);
            if (record.Pieces.Count == 0)
                problems.Add($"{path}: no pieces");
            if (category != "clothing" && !record.Hides.Order(StringComparer.Ordinal).SequenceEqual(category == "light" && garment.Maker == LightThatHides ? HearthforgeLightHides : []))
                problems.Add($"{path}: armour that hides {(record.Hides.Count == 0 ? "nothing" : string.Join(", ", record.Hides))}");
            foreach (var hidden in record.Hides.Where(h => !hideable[garment.Body].Contains(h)))
                problems.Add($"{path} hides {hidden}, which {garment.Body} hasn't as a piece of its own");
            foreach (var piece in record.Pieces)
            {
                if (!pieces.Contains(piece.Model))
                    problems.Add($"{path}: no piece {piece.Model}");
                else if (piece.Model.Split('/')[3] != garment.Body)
                    problems.Add($"{path}: its piece {piece.Model} is another body's");
                else if (worn.Add(piece.Model) && !Regex.IsMatch(piece.Model, $"^{Regex.Escape(first)}[^/]+/{garment.Type}-{garment.Name[(garment.Name.LastIndexOf('/') + 1)..]}(-[0-9]+)?$"))
                    problems.Add($"{path} wears {piece.Model} first, under another garment's name");
            }
        }
        problems.AddRange(pieces.Where(p => !worn.Contains(p)).Select(p => $"{p}: no garment wears it"));
        // Each shape stored once on a body (the user's Q276): no two models there with the same points, faces and weights.
        var shapes = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);
        var twice = new ConcurrentBag<string>();
        Parallel.ForEach(pieces, piece =>
        {
            var key = piece.Split('/')[3] + " " + ShapeOf(ModelData.Load(data, piece));
            if (!shapes.TryAdd(key, piece))
                twice.Add($"one shape stored as {string.Join(" and ", new[] { piece, shapes[key] }.Order(StringComparer.Ordinal))}");
        });
        problems.AddRange(twice.Order(StringComparer.Ordinal));
        return problems;
    }

    /// <summary>
    /// The body's pieces Hearthforge's remade light armour takes the place of, on every body (the user's Q283, Q323: the apron
    /// vest over a work shirt and trousers, copies of the body's top and shorts in their colours; <c>hflt13.py</c>); no other
    /// armour hides any.
    /// </summary>
    static readonly string[] HearthforgeLightHides = ["shorts", "top"];

    /// <summary>The one maker whose light armour hides pieces of its body (the user's Q341).</summary>
    internal const string LightThatHides = "hearthforge";

    /// <summary>A model's shape: a digest of its primitives' points, normals, weights (eight bones a point where it has them) and faces in their order, whatever its materials are named or coloured.</summary>
    static string ShapeOf(ModelData model)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        void Add<T>(T[]? values) where T : unmanaged
        {
            hash.AppendData(BitConverter.GetBytes(values?.Length ?? -1));
            hash.AppendData(MemoryMarshal.AsBytes<T>(values ?? []));
        }
        foreach (var primitive in model.Meshes.SelectMany(m => m.Primitives))
        {
            Add(primitive.Positions);
            Add(primitive.Normals);
            Add(primitive.Joints);
            Add(primitive.Weights);
            Add(primitive.MoreJoints);
            Add(primitive.MoreWeights);
            Add(primitive.Indices);
            hash.AppendData(BitConverter.GetBytes(primitive.Material));
        }
        return Convert.ToHexString(hash.GetHashAndReset());
    }

    /// <summary>
    /// Each piece of armour is made as the figures wear it: one skin, its joints the fit body's bones by name at the body's
    /// rest (a piece fitted to another body would stand elsewhere), every one bound when worn; no spring chains or colliders
    /// of its own; its materials double-sided and unhatched; each slot a garment's piece has there, the model's own or the one
    /// the garment's record names for it, a worn palette's (<c>&lt;part&gt;/&lt;role&gt;</c> of its armour's parts, a maker's
    /// design colour <c>&lt;code&gt;.&lt;name&gt;</c>, or the worn pieces' own). Each shield is one unskinned model whose
    /// materials are its parts' slots and the design colours, a metal face in the face's. Every design colour a garment or a
    /// shield has is its maker's tone, and every maker's design colour is on one but those no piece draws.
    /// </summary>
    [Fact]
    public void EachModelIsSkinnedToItsBodyAndSlottedAsTheWornPalettesColourIt()
    {
        var t = Tables;
        using var data = Data();
        var design = DesignSlots(t);
        var used = new ConcurrentDictionary<string, byte>(StringComparer.Ordinal);
        var problems = new ConcurrentBag<string>(WornProblems(t, Garments(t), data, used));
        Parallel.ForEach(ShieldModels(t), shield =>
        {
            var model = ModelData.Load(data, PartModelPaths.Folder + shield.Name);
            Materials(shield.Name, model, problems);
            foreach (var material in model.Materials)
                Slot(shield.Name, material.Slot, ShieldParts, design, used, problems);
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

    /// <summary>Every design colour's slot the makers have tones for.</summary>
    static HashSet<string> DesignSlots(ForgeTables t) =>
        t.Makers.Values.SelectMany(m => (m.Tones ?? new Dictionary<string, ForgeTone>()).Keys.Where(k => ForgeToneRoles.Design.Contains(k)).Select(k => ItemPalettes.DesignSlot(m.Code, k)))
            .ToHashSet(StringComparer.Ordinal);

    static void Materials(string name, ModelData model, ConcurrentBag<string> problems)
    {
        if (model.Materials.Count == 0)
            problems.Add($"{name}: no materials");
        foreach (var material in model.Materials.Where(m => !m.DoubleSided || m.Hatch))
            problems.Add($"{name}: the material {material.Name} isn't double-sided and unhatched");
    }

    /// <summary>A slot a worn palette fills: a role of one of <paramref name="parts"/>, a design colour (noted in <paramref name="used"/>), or the worn pieces' own.</summary>
    static void Slot(string name, string slot, IReadOnlyList<string> parts, HashSet<string> design, ConcurrentDictionary<string, byte> used, ConcurrentBag<string> problems)
    {
        var split = slot.Split('/');
        if (split.Length == 2 ? !parts.Contains(split[0]) || !ItemPalettes.Roles.Concat(ItemPalettes.WornRoles).Contains(split[1])
            : !design.Contains(slot) && !ItemPalettes.WornFrame.ContainsKey(slot))
            problems.Add($"{name}: {slot} isn't a slot of its palette");
        else if (design.Contains(slot))
            used[slot] = 0;
    }

    /// <summary>
    /// What is wrong with <paramref name="garments"/>' pieces in <paramref name="data"/> (the summary of
    /// <see cref="EachModelIsSkinnedToItsBodyAndSlottedAsTheWornPalettesColourIt"/>); the design colours they have in
    /// <paramref name="used"/>.
    /// </summary>
    internal static IReadOnlyList<string> WornProblems(ForgeTables t, IReadOnlyList<(string Name, string Type, string Maker, string Rarity, string Body)> garments,
        VirtualFileSystem data, ConcurrentDictionary<string, byte> used)
    {
        var design = DesignSlots(t);
        var problems = new ConcurrentBag<string>();
        var bodies = Bodies.ToDictionary(b => b, b => ModelData.Load(data, Mannequins + b));
        var skeletons = bodies.ToDictionary(b => b.Key, b => new Skeleton(b.Value));
        var rests = bodies.ToDictionary(b => b.Key, b => b.Value.WorldMatrices());
        var slots = new ConcurrentDictionary<string, string[]>(StringComparer.Ordinal);
        var worn = garments.Select(g => (Garment: g, data.Load<ForgeGarment>(PartModelPaths.Folder + g.Name).Pieces)).ToList();
        Parallel.ForEach(worn.SelectMany(w => w.Pieces.Select(p => (Piece: p.Model, w.Garment.Body))).Distinct(), entry =>
        {
            var (piece, body) = entry;
            var model = ModelData.Load(data, piece);
            Materials(piece, model, problems);
            slots[piece] = [.. model.Materials.Select(m => m.Slot)];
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
        foreach (var (garment, pieces) in worn)
        {
            // Its palette where the lining and the fittings or the trim are another maker's, of cloth and of metal: every slot
            // filled, so no model shows the colours it was first made in.
            var main = t.Armors[garment.Type].Parts[0];
            var palettes = new[] { "iron", "boiled-leather" }.Select(fittings => ItemPalettes.Worn(t.Armors[garment.Type].Parts.Select(part =>
                (part, (ForgeMaterial?)t.Materials[part is "lining" or "weave" ? "wool" : part == main ? "iron" : fittings], (ForgeMaker?)(part == main ? t.Makers[garment.Maker] : null))),
                t.Makers.Values, t.Materials["iron"], garment.Rarity)).ToList();
            foreach (var piece in pieces)
            {
                var own = slots[piece.Model];
                foreach (var renamed in (piece.Slots ?? new Dictionary<string, string>()).Where(r => !own.Contains(r.Key) || r.Key == r.Value))
                    problems.Add($"{garment.Name}: {piece.Model} has no other slot for {renamed.Key}");
                foreach (var slot in own.Select(s => piece.Slots?.GetValueOrDefault(s) ?? s))
                {
                    Slot($"{garment.Name}: {piece.Model}", slot, t.Armors[garment.Type].Parts, design, used, problems);
                    if (palettes.Any(p => !p.Slots.ContainsKey(slot)))
                        problems.Add($"{garment.Name}: {piece.Model}: no colour for {slot}");
                }
            }
        }
        return [.. problems];
    }

    /// <summary>
    /// The design colours no piece draws, kept as their sources have them: step 13's Hellmade royal cape defines an inside
    /// colour for each of its capes (<c>hmroyal13.py</c>) and draws both sides of the cloth in the outside's; Boreal Bolt's
    /// facing, the Vampiric leather's edge and the edge of Hearthforge's vest's cover (<c>bblt13.py</c>, <c>vlt13.py</c>,
    /// <c>hflt13.py</c>) are on no piece as approved.
    /// </summary>
    static readonly string[] UnusedDesign = ["bb.facing", "hf.cover-edge", "hm.cape-black-in", "hm.cape-in", "vp.leather-edge"];

    static bool Near(Matrix4x4 a, Matrix4x4 b)
    {
        for (var r = 0; r < 4; r++)
            for (var c = 0; c < 4; c++)
                if (MathF.Abs(a[r, c] - b[r, c]) > 1e-5f)
                    return false;
        return true;
    }

    /// <summary>
    /// The back of the Roundtable full plate's tabard covers the fauld behind it on every body, its lames' gold rims with it
    /// (the user's Q277 of 2026-12-16: on the women the lowest rim stood out of the cloth as a gold line): by a millimetre at
    /// least, at rest. The tabard is the remade crusader's long one (the user's Q287, Q325; <c>rtc13.py</c>, its <c>SEAT</c>
    /// keeping it off the fauld's lowest lame), whole above its splits.
    /// </summary>
    [Fact]
    public void TheRoundtableTabardsBackCoversTheFaulds()
    {
        using var data = Data();
        foreach (var body in Bodies)
            foreach (var rarity in PartModelPaths.Rarities.Skip(2))     // the tabard is the finer plates', from rare
            {
                var room = BackRoom(data, body, rarity);
                Assert.True(room >= 0.001f, $"{body}, {rarity}: {room * 1000:0.0} mm between the fauld and the cloth's back");
            }
    }

    /// <summary>The least the tabard's back stands behind the cuirass's fauld (m; less than none: the fauld shows), below the belt and between the tabard's edges.</summary>
    internal static float BackRoom(VirtualFileSystem data, string body, string rarity)
    {
        var pieces = data.Load<ForgeGarment>(PartModelPaths.Folder + PartModelPaths.Garment("full-plate", "roundtable", rarity, body)).Pieces;
        List<(Vector3 A, Vector3 B, Vector3 C)> Triangles(string name) =>
        [
            .. ModelData.Load(data, pieces.Single(p => p.Model.Contains($"/{name}/", StringComparison.Ordinal)).Model).Meshes.SelectMany(m => m.Primitives)
                .SelectMany(p => p.Indices.Chunk(3).Select(i => (p.Positions[i[0]], p.Positions[i[1]], p.Positions[i[2]]))),
        ];
        // The back is toward -z: at each of the fauld's points, the cloth's outermost there.
        var cloth = Triangles("rtc.tabard").Where(t => t.A.Z + t.B.Z + t.C.Z < 0).ToList();
        var fauld = Triangles("rt.cuirass").SelectMany(t => new[] { t.A, t.B, t.C, (t.A + t.B) / 2, (t.B + t.C) / 2, (t.C + t.A) / 2 })
            .Where(p => p.Z < 0 && MathF.Abs(p.X) < 0.09f && p.Y is > 0.84f and < 0.98f).Distinct().ToList();
        Assert.NotEmpty(fauld);
        var room = float.PositiveInfinity;
        foreach (var point in fauld)
        {
            var back = float.PositiveInfinity;
            foreach (var (a, b, c) in cloth)
            {
                var area = (b.X - a.X) * (c.Y - a.Y) - (c.X - a.X) * (b.Y - a.Y);
                if (area == 0)
                    continue;
                var u = ((point.X - a.X) * (c.Y - a.Y) - (c.X - a.X) * (point.Y - a.Y)) / area;
                var v = ((b.X - a.X) * (point.Y - a.Y) - (point.X - a.X) * (b.Y - a.Y)) / area;
                if (u >= 0 && v >= 0 && u + v <= 1)
                    back = MathF.Min(back, a.Z + u * (b.Z - a.Z) + v * (c.Z - a.Z));
            }
            Assert.True(float.IsFinite(back), $"no cloth behind {point}");
            room = MathF.Min(room, point.Z - back);
        }
        return room;
    }

    /// <summary>
    /// The cape of the Vampiric women's light armour keeps its black outside over its red lining round the hips, where the
    /// cloth bends (the user's Q383 of 2026-12-23: the lining showed through there as red specks): by a millimetre and a half
    /// at least, at rest, between 0.85 and 1.00 m, on each woman's body and with each armour type. Above and below, the
    /// approved cape's folds lie nearer to their lining than that (<c>vlt13.py</c>, its <c>apart</c>).
    /// </summary>
    [Fact]
    public void TheVampiricWomensCapeStaysOverItsLiningRoundTheHips()
    {
        using var data = Data();
        foreach (var body in Bodies.Where(b => b.Contains("-female-", StringComparison.Ordinal)))
            foreach (var type in TypesOf(Tables, "light"))
                foreach (var rarity in new[] { "common", "epic" })      // from epic its front edges are gold
                {
                    var room = CapeRoom(data, type, rarity, body, 0.85f, 1.00f);
                    Assert.True(room >= 0.0015f, $"{body}, {type}, {rarity}: {room * 1000:0.00} mm between the cape's outside and its lining");
                }
    }

    /// <summary>The least distance from the outside of the Vampiric light armour's cape to its lining (m), over the outside's corners, edges' middles and faces' middles between two heights.</summary>
    internal static float CapeRoom(VirtualFileSystem data, string type, string rarity, string body, float low, float high)
    {
        var pieces = data.Load<ForgeGarment>(PartModelPaths.Folder + PartModelPaths.Garment(type, "vampiric", rarity, body)).Pieces;
        var model = ModelData.Load(data, pieces.Single(p => p.Model.Contains("/vp.cape/", StringComparison.Ordinal)).Model);
        var faces = model.Meshes.SelectMany(m => m.Primitives).SelectMany(p => p.Indices.Chunk(3)
            .Select(i => (Lining: model.Materials[p.Material].Name.StartsWith("vp.cape-lining", StringComparison.Ordinal), A: p.Positions[i[0]], B: p.Positions[i[1]], C: p.Positions[i[2]]))).ToList();
        static bool Reaches((bool, Vector3 A, Vector3 B, Vector3 C) f, float low, float high) =>
            MathF.Max(f.A.Y, MathF.Max(f.B.Y, f.C.Y)) >= low && MathF.Min(f.A.Y, MathF.Min(f.B.Y, f.C.Y)) <= high;
        var lining = faces.Where(f => f.Lining && Reaches(f, low - 0.01f, high + 0.01f)).ToList();
        // The rims join the two layers, so a face with a corner on the lining isn't the outside's.
        var seams = faces.Where(f => f.Lining).SelectMany(f => new[] { f.A, f.B, f.C }).ToHashSet();
        var outside = faces.Where(f => !f.Lining && !seams.Contains(f.A) && !seams.Contains(f.B) && !seams.Contains(f.C) && Reaches(f, low, high))
            .SelectMany(f => new[] { f.A, f.B, f.C, (f.A + f.B) / 2, (f.B + f.C) / 2, (f.C + f.A) / 2, (f.A + f.B + f.C) / 3 })
            .Where(p => p.Y >= low && p.Y <= high).Distinct().ToList();
        Assert.True(lining.Count > 500 && outside.Count > 1000, $"{body}, {type}, {rarity}: the cape has {lining.Count} faces of lining and {outside.Count} points outside there");
        var room = float.PositiveInfinity;
        foreach (var p in outside)
            foreach (var (_, a, b, c) in lining)
                if (Vector3.DistanceSquared(p, a) < 0.01f)      // no face is 10 cm long
                    room = MathF.Min(room, Vector3.Distance(p, Nearest(p, a, b, c)));
        return room;
    }

    /// <summary>The point of a triangle nearest to a point (Ericson, Real-Time Collision Detection, 5.1.5).</summary>
    static Vector3 Nearest(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 ab = b - a, ac = c - a, ap = p - a, bp = p - b, cp = p - c;
        float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap), d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp), d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp);
        if (d1 <= 0 && d2 <= 0)
            return a;
        if (d3 >= 0 && d4 <= d3)
            return b;
        if (d6 >= 0 && d5 <= d6)
            return c;
        float va = d3 * d6 - d5 * d4, vb = d5 * d2 - d1 * d6, vc = d1 * d4 - d3 * d2;
        if (vc <= 0 && d1 >= 0 && d3 <= 0)
            return a + ab * (d1 / (d1 - d3));
        if (vb <= 0 && d2 >= 0 && d6 <= 0)
            return a + ac * (d2 / (d2 - d6));
        if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0)
            return b + (c - b) * ((d4 - d3) / (d4 - d3 + (d5 - d6)));
        var sum = va + vb + vc;
        return sum == 0 ? a : a + ab * (vb / sum) + ac * (vc / sum);
    }

    /// <summary>
    /// Clothing's garments of one type, maker, rarity and body differ only as they should (the user's Q201, Q203, Q208): with
    /// the hood up the hood's own piece is its raised one, and beside it only the pieces the maker changes with it
    /// (<see cref="WithTheHood"/>) are others; a metal trim's garment is the fabric trim's with the trim's braid in pieces of
    /// their own (<c>…-braid</c>), each after the one it lies on, and nothing else but what lies over the trim. (A model is
    /// named by the garment that wore its shape first, Q276: a braid first worn on another type follows a piece of another
    /// name, so the names are held only where both were first worn together.)
    /// </summary>
    [Fact]
    public void ClothingsHoodAndTrimChangeOnlyWhatIsTheirs()
    {
        var t = Tables;
        using var data = Data();
        Assert.Empty(VariantProblems(t, [.. Garments(t).Where(g => t.Armors[g.Type].Category == "clothing")], data));
    }

    /// <summary>
    /// The pieces of a maker's clothing that change with its hood beside the hood itself, as the user approved them (step 13):
    /// the Institute's collar and stole make room for the cowl, and the Church's and Elven's collars, the Institute's; Elven's
    /// legendary collar of leaves is the hood down's (the hood covers it behind); Boreal Bolt's fur collar is the hood down's,
    /// the fur round the face the hood up's, the pelt's fur is pressed flat where the hood lies on it, and the coat's fur up
    /// the front and the garb's placket and toggles stop lower under the cowl; Outlaw's scarf makes room for it; Hellmade's
    /// collar, front, buttons, ruby, waistcoat, lapels and neckcloth sit lower under the cowl (Q262); the Vampiric's
    /// waistcoat, lacing, collar, jabot and pinned rose move under it (Q303).
    /// </summary>
    static readonly IReadOnlyDictionary<string, string[]> WithTheHood = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        ["institute-of-magic"] = ["im.collar", "im.stole"],
        ["church-of-talos"] = ["im.collar"],
        ["elven"] = ["im.collar", "el.leaf-collar"],
        ["boreal-bolt"] = ["bb.fur-collar", "bb.fur-collar-tufts", "bb.fur-face", "bb.fur-face-tufts", "bb.pelt-tufts", "bb.front-fur-top", "bb.front-fur-top-tufts", "bb.placket", "bb.toggles"],
        ["outlaw"] = ["ol.scarf"],
        ["hellmade"] = ["hm.collar", "hm.front", "hm.buttons", "hm.throat-ruby", "hm.waistcoat", "hm.lapels", "hm.neckcloth-band", "hm.neckcloth"],
        ["vampiric"] = ["vp.waistcoat", "vp.lacing", "vp.collar", "vp.jabot", "vp.pinned-rose"],
    };

    /// <summary>
    /// Beside <see cref="WithTheHood"/>, what a maker's women's clothing changes with the hood: the open neckline of the hood
    /// down (Hellmade's, Q262; the Vampiric's wide low V, Q318) cuts the body's cloth, its lining and what lies at the neck,
    /// and the Vampiric's off the shoulders its sleeves and their lining too; its chest roses follow the neckline.
    /// </summary>
    static readonly IReadOnlyDictionary<string, string[]> WithTheWomensNeckline = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        ["hellmade"] = ["cl.robe-body", "cl.coat-body", "cl.garb-body", "lining-top", "lining-trunk", "lining-end-torso", "hm.neckline", "hm.front-lozenges"],
        ["vampiric"] =
        [
            "cl.robe-body", "cl.coat-body", "cl.garb-body", "cl.robe-sleeve", "cl.coat-sleeve", "cl.garb-sleeve", "lining-top", "lining-trunk", "lining-end-torso",
            "lining-arm.l", "lining-arm.r", "vp.sleeve-lace", "vp.neck-lace", "vp.lace-back", "vp.choker", "vp.choker-rose", "vp.chest-roses",
        ],
    };

    /// <summary>The makers whose women's hood is there only while raised (the Vampiric's, Q314): their hood down has none.</summary>
    static readonly string[] WomensHoodOnlyRaised = ["vampiric"];

    /// <summary>The pieces of a maker's clothing that lie on the trim, so that they rest on a metal trim's braid.</summary>
    static readonly IReadOnlyDictionary<string, string[]> OnTheTrim = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        ["elven"] = ["el.silk", "el.brooch"],
        ["outlaw"] = ["ol.half-cape", "cl.hood-down", "cl.hood-up"],
        ["church-of-talos"] = ["ct.mantle", "ct.clasps", "cl.robe-body", "cl.coat-body", "cl.garb-body", "cl.hood-down", "cl.hood-up"],
    };

    /// <summary>A piece's name: the folder it is in under its category's (<c>cl.hood-up</c>).</summary>
    static string PieceOf(string model) => model.Split('/')[5];

    /// <summary>What <see cref="ClothingsHoodAndTrimChangeOnlyWhatIsTheirs"/> finds wrong with <paramref name="garments"/> in <paramref name="data"/>.</summary>
    internal static IReadOnlyList<string> VariantProblems(ForgeTables t, IReadOnlyList<(string Name, string Type, string Maker, string Rarity, string Body)> garments, VirtualFileSystem data)
    {
        const string braid = "-braid";
        var problems = new List<string>();
        foreach (var (type, maker, rarity, body) in garments.Select(g => (g.Type, g.Maker, g.Rarity, g.Body)).Distinct())
        {
            List<string> Pieces(string trim, bool up) =>
                [.. data.Load<ForgeGarment>(PartModelPaths.Folder + PartModelPaths.Garment(type, maker, rarity, body, trim, up)).Pieces.Select(p => p.Model)];
            var name = $"{maker} {type} {rarity} {body}";
            var woman = body.StartsWith("human-female-", StringComparison.Ordinal);
            foreach (var up in new[] { false, true })
            {
                var (fabric, metal) = (Pieces("fabric", up), Pieces("metal", up));
                var (own, other) = up ? ("cl.hood-up", "cl.hood-down") : ("cl.hood-down", "cl.hood-up");
                var hoods = !up && woman && WomensHoodOnlyRaised.Contains(maker) ? 0 : 1;
                if (fabric.Count(p => PieceOf(p) == own) != hoods || fabric.Concat(metal).Any(p => PieceOf(p).StartsWith(other, StringComparison.Ordinal)))
                    problems.Add($"{name}: the hood {(up ? "up" : "down")} isn't its one {own}");
                // The metal trim's: the same pieces, each braid after the piece it lies on.
                if (fabric.Any(p => PieceOf(p).EndsWith(braid, StringComparison.Ordinal)))
                    problems.Add($"{name}: braid on a fabric trim");
                if (!metal.Any(p => PieceOf(p).EndsWith(braid, StringComparison.Ordinal)))
                    problems.Add($"{name}: no braid on a metal trim");
                // The garment that wore a model first, its maker, type and rarity (its variants' pieces are made together).
                static string FirstUse(string model) => model.Split('/')[2] + " " + Regex.Replace(model[(model.LastIndexOf('/') + 1)..], "-(fabric|metal)(-hood-up)?$", "");
                for (var i = 0; i < metal.Count; i++)
                    if (PieceOf(metal[i]).EndsWith(braid, StringComparison.Ordinal) && (i == 0 || PieceOf(metal[i - 1]).EndsWith(braid, StringComparison.Ordinal)
                        || FirstUse(metal[i]) == FirstUse(metal[i - 1]) && PieceOf(metal[i]) != PieceOf(metal[i - 1]) + braid))
                        problems.Add($"{name}: {metal[i]} isn't after the piece it lies on");
                var plain = metal.Where(p => !PieceOf(p).EndsWith(braid, StringComparison.Ordinal)).ToList();
                if (!plain.Select(PieceOf).SequenceEqual(fabric.Select(PieceOf)))
                    problems.Add($"{name}: a metal trim has other pieces than a fabric one");
                else
                    problems.AddRange(plain.Zip(fabric).Where(p => p.First != p.Second && !(OnTheTrim.GetValueOrDefault(maker) ?? []).Contains(PieceOf(p.First)))
                        .Select(p => $"{name}: a metal trim has another {PieceOf(p.First)}"));
            }
            foreach (var trim in new[] { "fabric", "metal" })
            {
                var (down, up) = (Pieces(trim, false), Pieces(trim, true));
                problems.AddRange(down.Except(up).Concat(up.Except(down)).Select(PieceOf).Distinct()
                    .Where(p => !p.StartsWith("cl.hood-", StringComparison.Ordinal) && !(WithTheHood.GetValueOrDefault(maker) ?? []).Contains(p.Replace(braid, "", StringComparison.Ordinal))
                        && !(woman && (WithTheWomensNeckline.GetValueOrDefault(maker) ?? []).Contains(p.Replace(braid, "", StringComparison.Ordinal))))
                    .Select(p => $"{name}: the hood changes {p}"));
            }
        }
        return problems;
    }

    /// <summary>The bones a model's points follow: each point where it rests, with its bones' shares by name.</summary>
    static IReadOnlyList<(Vector3 Point, IReadOnlyDictionary<string, float> Shares)> Bound(ModelData model)
    {
        var names = model.Skins[0].Joints.Select(j => model.Nodes[j].Name).ToArray();
        return
        [
            .. model.Meshes.SelectMany(m => m.Primitives).SelectMany(p => Enumerable.Range(0, p.Positions.Length).Select(v =>
            {
                var shares = new Dictionary<string, float>(StringComparer.Ordinal);
                foreach (var (joint, weight) in p.InfluencesOf(v))
                    if (weight > 0)
                        shares[names[joint]] = shares.GetValueOrDefault(names[joint]) + weight;
                return (p.Positions[v], (IReadOnlyDictionary<string, float>)shares);
            })),
        ];
    }

    /// <summary>
    /// Clothing's pieces of small rigid things, each riding as one on the cloth at its seat (the makers' modules give them
    /// <c>seats</c>): Elven's leaves and blossoms, Boreal Bolt's clumps of fur on its bands and its pelt, Outlaw's pouch and
    /// trophies on the belt, the Vampiric's fur coat's clumps and its roses. (Boreal Bolt's fur collar and the fur round the
    /// raised hood are rolls whose clumps follow the neck as the roll does: not seated.)
    /// </summary>
    internal static readonly string[] Rigid =
    [
        "el.vine-leaves", "el.vine-petals", "el.vine-hearts", "el.back-vine-leaves", "el.back-vine-petals", "el.back-vine-hearts",
        "el.sleeve-leaves", "el.sleeve-petals", "el.sleeve-hearts", "el.shoulder-leaves",
        "bb.pelt-tufts", "bb.front-fur-top-tufts", "bb.front-fur-tufts", "bb.hem-fur-tufts", "bb.boot-fur-tufts", "bb.cuff-fur-tufts",
        "ol.pouch", "ol.belt-trophies", "vp.fur-coat-tufts", "vp.roses",
    ];

    /// <summary>
    /// The small rigid things on the clothing (<see cref="Rigid"/>) ride on the cloth each as one: every point of one follows
    /// the same bones by the same shares, its seat's (step 13's <c>seats</c>, weights.py's <c>bind</c>), so none bends or
    /// stretches with the cloth; and every such piece is worn somewhere.
    /// </summary>
    [Fact]
    public void TheClothingsSeatedThingsRideAsOne()
    {
        var t = Tables;
        using var data = Data();
        Assert.Empty(RigidProblems([.. Garments(t).Where(g => t.Armors[g.Type].Category == "clothing").Select(g => g.Name)], data, out var checkedPieces));
        Assert.Equal(Rigid.Order(StringComparer.Ordinal), checkedPieces.Select(PieceOf).Distinct().Order(StringComparer.Ordinal));
    }

    /// <summary>What <see cref="TheClothingsSeatedThingsRideAsOne"/> finds wrong with the garments named in <paramref name="data"/>; the pieces it looked at.</summary>
    internal static IReadOnlyList<string> RigidProblems(IReadOnlyList<string> garments, VirtualFileSystem data, out IReadOnlyList<string> checkedPieces)
    {
        var problems = new ConcurrentBag<string>();
        checkedPieces = [.. garments.SelectMany(g => data.Load<ForgeGarment>(PartModelPaths.Folder + g).Pieces.Select(p => p.Model)).Distinct()
            .Where(p => Rigid.Contains(PieceOf(p)))];
        Parallel.ForEach(checkedPieces, piece =>
        {
            var model = ModelData.Load(data, piece);
            var bound = Bound(model);
            // The things of the piece: its points that faces join, points at one place taken as one (a model splits them where
            // the shading or the material changes).
            var places = new Dictionary<Vector3, int>();
            var place = bound.Select(b => places.TryGetValue(b.Point, out var known) ? known : places[b.Point] = places.Count).ToArray();
            var parent = Enumerable.Range(0, places.Count).ToArray();
            int Root(int i)
            {
                while (parent[i] != i)
                    i = parent[i] = parent[parent[i]];
                return i;
            }
            var start = 0;
            foreach (var primitive in model.Meshes.SelectMany(m => m.Primitives))
            {
                foreach (var face in primitive.Indices.Chunk(3))
                    foreach (var corner in face.Skip(1))
                        parent[Root(place[start + corner])] = Root(place[start + face[0]]);
                start += primitive.Positions.Length;
            }
            foreach (var thing in bound.Select((b, v) => (b.Shares, Thing: Root(place[v]))).GroupBy(b => b.Thing))
                if (thing.Any(b => !Same(b.Shares, thing.First().Shares)))
                {
                    problems.Add($"{piece}: a part of it doesn't ride as one");
                    break;
                }
        });
        return [.. problems.Order(StringComparer.Ordinal)];

        static bool Same(IReadOnlyDictionary<string, float> a, IReadOnlyDictionary<string, float> b) =>
            a.Count == b.Count && a.All(x => b.TryGetValue(x.Key, out var other) && MathF.Abs(other - x.Value) < 1e-3f);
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
        Assert.Equal(2 * 6 + 7 * 6 + 7 * 6 + 2, packs.Count);      // (the heavy a sex, the light and the clothing a body: Q339, Q321)
        Assert.All(packs, pack => Assert.True(new FileInfo(pack).Length <= LargestPack, $"{Path.GetFileName(pack)}: {new FileInfo(pack).Length} bytes"));
    }
}
