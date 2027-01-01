using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Statventure.Animation;
using Statventure.Core;
using Statventure.Game.Data.Forge;
using Statventure.Game.Figures;
using Statventure.Graphics;
using Statventure.Imaging;
using Statventure.Packs;
using Statventure.Render3D;
using Statventure.Tests.Infrastructure;
using Statventure.Tests.Render3D;

namespace Statventure.Game.Tests;

/// <summary>
/// The families' parts alone against Blender's renders (GM3 step 18, batch 1; Docs/Game/Arms.md, "How it works", step 18):
/// every model of the two family packs drawn by the engine on a sheet as the game assembles its items
/// (<see cref="ItemFigures"/>, <see cref="ItemAssembly"/>) in the game's palettes (<see cref="ItemPalettes"/>, the records'
/// tones) and style, held to Blender's render of the same scene. A sheet per design: each weapon type by each of its makers
/// at the five rarity steps (a part its maker doesn't make by the first maker who does; the club's body by both kinds; the
/// crossbow's plain bolt), the six arrows; a staff's and a wand's settings with their stones by each maker at each grade
/// (a row per cut), their stones alone, each hand's script on both surfaces (framed on the script, its handle cut), the
/// handles whole by each maker. The scenes are written as
/// Blender's harness reads them (<c>Reference/part-scenes.json</c>, git-ignored, ten megabytes of tones: only its hash is
/// committed, <c>Reference/part-scenes.sha256</c>; <c>STATVENTURE_PART_SCENES=write</c> writes both); the models are the
/// families' builds (make-blender-references.sh builds them with <c>make-parts.sh glb</c> into scratch: only the packs are
/// committed, the user's Q139) and its renders <c>Golden/r3d-part-*.png</c> and <c>-ink.png</c>.
/// </summary>
[Collection("GPU")]
public class PartReferenceTests(GpuFixture gpu)
{
    /// <summary>Set to <c>write</c>: the scene file and its hash are written.</summary>
    public const string WriteVariable = "STATVENTURE_PART_SCENES";

    static string Reference => Path.Combine(RaceOracle.Engine, "Tests", "Statventure.Tests", "Reference");
    internal static string ScenesPath => Path.Combine(Reference, "part-scenes.json");
    internal static string HashPath => Path.Combine(Reference, "part-scenes.sha256");

    /// <summary>The sheets' ground (the sheet's portrait panel's, as the assembled looks').</summary>
    internal const string Background = "#2a1f1a";

    /// <summary>A sheet's longer side in pixels (its shorter at least <see cref="ShortSide"/>).</summary>
    internal const int LongSide = 640, ShortSide = 200;

    /// <summary>
    /// Every item leans this far in the view (3°), so no long straight edge lies along the pixels' rows or columns (where
    /// the two renderers' coverage of an edge on a pixel's border differs along all of it).
    /// </summary>
    static readonly Matrix4x4 Lean = Matrix4x4.CreateRotationZ(3 * MathF.PI / 180);

    /// <summary>How an item lies on a sheet: its tip (glTF −Z) up, its face (+X) turned 20° from the view (+Z), leaning.</summary>
    static readonly Matrix4x4 Lying = Matrix4x4.CreateRotationX(MathF.PI / 2) * Matrix4x4.CreateRotationY(-70 * MathF.PI / 180) * Lean;

    /// <summary>A crossbow from above and behind: its top (glTF −Z, where the bolt lies) toward the view, its front up, tilted 35°, leaning.</summary>
    static readonly Matrix4x4 FromAbove = Matrix4x4.CreateRotationY(MathF.PI) * Matrix4x4.CreateRotationX(-35 * MathF.PI / 180) * Lean;

    /// <summary>A staff's or wand's handle as its script is seen: its tip up, its other side (−X, where the script lies) turned 20° from the view, leaning.</summary>
    static readonly Matrix4x4 ScriptSide = Matrix4x4.CreateRotationX(MathF.PI / 2) * Matrix4x4.CreateRotationY(70 * MathF.PI / 180) * Lean;

    /// <summary>A handle lying across the sheet: its tip to the right, its script's side turned 20° toward the view, leaning.</summary>
    static readonly Matrix4x4 Across = ScriptSide * Matrix4x4.CreateRotationZ(-MathF.PI / 2);

    /// <summary>The shape a single row of items is folded into: the rows and columns whose sheet is nearest this (4:3).</summary>
    const float Aspect = 4f / 3;

    /// <summary>
    /// A model drawn on a sheet: its name in its family (<see cref="PartModelPaths"/>), its place, its palette, the item it is
    /// part of; a body's pieces its garments hide, left out (their nodes' names, <see cref="ItemPictures.Hidden"/>).
    /// </summary>
    internal sealed record Placed(string Name, Matrix4x4 Matrix, Palette Palette, int Item, IReadOnlyList<string>? Hides = null);

    /// <summary>A sheet: its scene's name, its size, its orthographic camera (from +Z), its models.</summary>
    internal sealed record Sheet(string Name, int Width, int Height, Vector3 Target, float OrthographicHeight, IReadOnlyList<Placed> Models)
    {
        /// <summary>The colour behind the items, in both renders.</summary>
        public string Ground { get; init; } = Background;

        public Camera Camera => new()
        {
            Projection = Projection.Orthographic, Position = Target + new Vector3(0, 0, 10), Target = Target, Up = Vector3.UnitY,
            OrthographicHeight = OrthographicHeight, Near = 0.1f, Far = 100,
        };
    }

    /// <summary>
    /// An item on a sheet, by its models (each its transform in the item's space and its palette), at a cell of the grid;
    /// the sheet framed on <paramref name="Framed"/>'s models of it when given (a script's, its handle cut by the frame); the
    /// pieces of its first model (a fit body) that <paramref name="Hides"/> names not drawn (a garment's record's
    /// <c>hides</c>, GM3 step 18, batch 2c; the frame counts them: they lie within the body's bounds on every sheet).
    /// </summary>
    internal sealed record Laid(int Row, int Column, IReadOnlyList<(string Name, Matrix4x4 Transform, Palette Palette)> Models, Func<int, bool>? Framed = null,
        IReadOnlyList<string>? Hides = null)
    {
        /// <summary>The pieces of its <paramref name="model"/>-th model left out (none but the first's).</summary>
        public IReadOnlyList<string>? HidesOf(int model) => model == 0 && Hides is { Count: > 0 } ? Hides : null;
    }

    /// <summary>The game's packs (the families', data.pak's records and style).</summary>
    internal static VirtualFileSystem Data() => new(
    [
        Mount.Pack(Path.Combine(TestPaths.Packs, "models-weapons.pak")), Mount.Pack(Path.Combine(TestPaths.Packs, "models-casters.pak")),
        Mount.Pack(Path.Combine(TestPaths.Packs, "data.pak")),
    ]);

    static ForgeTables Tables => PartFamilyTests.Game;

    /// <summary>The sheets' names, in order (from the tables alone).</summary>
    internal static IReadOnlyList<string> Names => LazyNames.Value;

    static readonly Lazy<IReadOnlyList<string>> LazyNames = new(() => [.. Designs(Tables).Select(d => d.Name)]);

    public static TheoryData<string> SheetNames => new(Names);

    static readonly Lazy<IReadOnlyList<Sheet>> LazySheets = new(() =>
    {
        using var data = Data();
        var models = new Dictionary<string, ModelData>(StringComparer.Ordinal);
        ModelData Load(string name) => models.TryGetValue(name, out var m) ? m : models[name] = ModelData.Load(data, PartModelPaths.Folder + name);
        return [.. Designs(Tables).Select(d => Lay(d.Name, d.Items(Load), Load))];
    });

    /// <summary>Every sheet, laid out (its models' bounds read from the packs).</summary>
    internal static IReadOnlyList<Sheet> Sheets => LazySheets.Value;

    /// <summary>A sheet's design: its name and its items, made from the models (to assemble them).</summary>
    sealed record Design(string Name, Func<Func<string, ModelData>, IReadOnlyList<Laid>> Items);

    static string Short(string model) => model[PartModelPaths.Folder.Length..];

    /// <summary>A forged weapon as the forge would leave it for the figures: its type, parts and rarity (nothing else is read).</summary>
    static ForgeWeaponItem Item(string type, IReadOnlyList<ForgePart?> parts, string rarity) => new()
    {
        Id = $"{type}-sheet", Rarity = rarity,
        Forged = new ForgeWeaponForged(new ForgeSpec { Type = type, Parts = parts }, type, parts[0]!.Maker, null, null, null, null, null),
    };

    /// <summary>
    /// A figure's models placed as the game assembles them at rest (<see cref="ItemAssembly"/>, nothing followed: a bow's
    /// arrow, drawn only while followed, left out), each with its palette; only the parts <paramref name="drawn"/> picks.
    /// </summary>
    static IReadOnlyList<(string, Matrix4x4, Palette)> Assembled(FigureItem figure, Func<string, ModelData> load, Matrix4x4 lying, Func<int, bool>? drawn = null)
    {
        var parts = figure.Parts.Where(p => !p.WhileFollowed).ToList();
        Assert.True(parts.Count == figure.Parts.Count || figure.Parts[^1].WhileFollowed, "only the last part is drawn while followed");
        var assembly = new ItemAssembly(load(Short(figure.Model)), [.. parts.Select(p => new ItemJoin(load(Short(p.Model)), p.Join, p.On) { Aim = p.Aim })]);
        var placed = assembly.Place(lying, null, [], Matrix4x4.Identity);
        var models = new List<(string, Matrix4x4, Palette)>();
        for (var k = 0; k < assembly.Count; k++)
            if (drawn?.Invoke(k) ?? true)
                models.Add((Short(k == 0 ? figure.Model : parts[k - 1].Model), placed.Transforms[k], (k == 0 ? figure.Palette : parts[k - 1].Palette)!));
        return models;
    }

    /// <summary>
    /// The material a sheet gives a part of <paramref name="shape"/> by <paramref name="maker"/> in the column of rarity
    /// step <paramref name="step"/>: the first the forge offers that maker at that step (FE's <c>partOptions</c>, the
    /// natural materials), else at the nearest step below, then above; else the first material of the shape's roles the
    /// maker works.
    /// </summary>
    static string MaterialOf(ForgeRules rules, ForgeTables t, string shape, string maker, int step, string? onlyMaker)
    {
        foreach (var r in Enumerable.Range(0, step + 1).Reverse().Concat(Enumerable.Range(step + 1, 4 - step)))
            if (rules.PartOptions(shape, r, allowLootOnly: true, onlyMaker).Where(o => o.Maker == maker).Select(o => o.Material).FirstOrDefault() is { } material)
                return material;
        var roles = t.Shapes[shape].AlsoRole is { } also ? new[] { t.Shapes[shape].Role, also } : [t.Shapes[shape].Role];
        return t.Materials.Where(m => m.Value.Weapon is { } w && w.Makers.Contains(maker) && w.Roles.Intersect(roles).Any()).Select(m => m.Key).Order(StringComparer.Ordinal).First();
    }

    /// <summary>The sheets: the weapon designs, the arrows, then each staff's and wand's settings, stones and scripts.</summary>
    static IEnumerable<Design> Designs(ForgeTables t)
    {
        var rules = new ForgeRules(t);
        var rarities = PartModelPaths.Rarities;
        foreach (var (type, weapon) in t.Weapons.OrderBy(w => w.Key, StringComparer.Ordinal))
        {
            if (weapon.Caster is not null)
                continue;
            var shapes = weapon.Shapes.Select(s => s is null ? null : (string?)s).ToList();
            var makersOf = shapes.Select(s => s is null ? [] : PartFamilyTests.WeaponParts(t).Where(p => p.Type == type && p.Shape == s).Select(p => p.Maker!).Distinct().ToList()).ToList();
            var kinds = PartModelPaths.ByKind.Contains(type) ? new[] { "metal", "wood" } : new string?[] { null };
            var lying = PartModelPaths.Crossbows.Contains(type) ? FromAbove : Lying;
            foreach (var maker in makersOf.SelectMany(m => m).Distinct().Order(StringComparer.Ordinal))
                foreach (var kind in kinds)
                    yield return new Design($"part-{type}-{maker}{(kind is null ? "" : "-" + kind)}", load => [.. rarities.Select((rarity, column) =>
                    {
                        var parts = shapes.Select((shape, index) =>
                        {
                            if (shape is null)
                                return null;
                            var by = makersOf[index].Contains(maker) ? maker : makersOf[index].Order(StringComparer.Ordinal).First();
                            var material = MaterialOf(rules, t, shape, by, column, weapon.OnlyMaker);
                            // The club's body of its kind: the maker's first material of that kind.
                            if (index == 0 && kind is not null)
                                material = Enumerable.Range(0, 5).SelectMany(r => rules.PartOptions(shape, r, true, weapon.OnlyMaker)).Where(o => o.Maker == by)
                                    .Select(o => o.Material).First(m => t.Materials[m].Tones!.Kind == kind);
                            return (ForgePart?)new ForgePart(shape, by, material);
                        }).ToList();
                        var figure = ItemFigures.Weapon(t, Item(type, parts, rarity), "socket.hand.R", ItemModels.Game);
                        return new Laid(0, column, Assembled(figure, load, lying));
                    })]);
        }
        // The arrows, each in its limbs' maker's palette (ItemFigures' rule).
        yield return new Design("part-arrows", _ => [.. PartModelPaths.ArrowWood.OrderBy(a => a.Key, StringComparer.Ordinal).Select((a, column) => new Laid(0, column,
            [(PartModelPaths.Arrow(a.Key), Lying, ItemPalettes.Part(t.Materials[a.Value], t.Makers[a.Key], t.Materials[ItemPalettes.Iron], "common"))]))]);
        foreach (var (type, weapon) in t.Weapons.Where(w => w.Value.Caster is not null).OrderBy(w => w.Key, StringComparer.Ordinal))
        {
            var role = weapon.Caster!;
            var handleShape = t.Shapes.Single(s => s.Value.Role == "caster-handle" && s.Key.StartsWith(type, StringComparison.Ordinal)).Key;
            var handleMakers = rules.CasterMakers("handle").Order(StringComparer.Ordinal).ToList();
            var hands = rules.CasterMakers("inscription").Order(StringComparer.Ordinal).ToList();
            string HandleMaterial(string maker) => t.Materials.Where(m => m.Value.Handle?.Makers.Contains(maker) == true).Select(m => m.Key).Order(StringComparer.Ordinal).First();
            ForgeWeaponItem Caster(string maker, string stone, int tier, string handleMaker, string hand, string ink, string rarity) => Item(type,
                [new ForgePart(role, maker, stone, tier), new ForgePart(handleShape, handleMaker, HandleMaterial(handleMaker)), new ForgePart("inscription", hand, ink)], rarity);
            var inks = t.Inks.Keys.Order(StringComparer.Ordinal).ToList();
            // Each maker's settings at a grade: a row per cut (the maker's first stone of it), a column per rarity step.
            foreach (var maker in rules.CasterMakers(role).Order(StringComparer.Ordinal))
            {
                var cuts = t.Stones.Where(s => s.Value.Makers.Contains(maker)).OrderBy(s => s.Key, StringComparer.Ordinal)
                    .GroupBy(s => s.Value.Tones!.Cut).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => g.First().Key).ToList();
                foreach (var tier in new[] { 1, 2, 3 })
                    yield return new Design($"part-{type}-setting-{maker}-{PartModelPaths.Grade(tier)}", load => [.. cuts.SelectMany((stone, row) => rarities.Select((rarity, column) =>
                        new Laid(row, column, Assembled(ItemFigures.Weapon(t, Caster(maker, stone, tier, handleMakers[0], hands[0], inks[0], rarity), "socket.hand.R", ItemModels.Game),
                            load, Lying, k => k <= 1))))]);
            }
            // The stones alone: each stone's three grades side by side, four stones down, three across.
            yield return new Design($"part-{type}-stones", _ => [.. t.Stones.Keys.Order(StringComparer.Ordinal).SelectMany((stone, s) => new[] { 1, 2, 3 }.Select((tier, grade) =>
                new Laid(s % 4, s / 4 * 4 + grade, [(PartModelPaths.Stone(type, stone, tier), Lying, ItemPalettes.Stone(t.Stones[stone], tier))])))]);
            // Each hand's script on a Dwarven handle and on a round one (the round handles' makers in turn), with its handle.
            var round = handleMakers.Where(m => PartModelPaths.Surface(m) == "round").ToList();
            var settingMaker = rules.CasterMakers(role).Order(StringComparer.Ordinal).First();
            var settingStone = t.Stones.Keys.Order(StringComparer.Ordinal).First(s => t.Stones[s].Makers.Contains(settingMaker));
            foreach (var (hand, h) in hands.Select((hand, h) => (hand, h)))
                foreach (var surface in new[] { "dwarven", "round" })
                {
                    var handleMaker = surface == "dwarven" ? "dwarven" : round[h % round.Count];
                    yield return new Design($"part-{type}-script-{hand}-{surface}", load => [.. rarities.Select((rarity, column) =>
                        new Laid(0, column, Assembled(ItemFigures.Weapon(t, Caster(settingMaker, settingStone, 2, handleMaker, hand, inks[(h + column) % inks.Count], rarity),
                            "socket.hand.R", ItemModels.Game), load, ScriptSide, k => k >= 2), Framed: m => m == 1))]);
                }
            // The handles whole and alone, lying across: a sheet per maker, a row per rarity step.
            foreach (var handleMaker in handleMakers)
                yield return new Design($"part-{type}-handles-{handleMaker}", load => [.. rarities.Select((rarity, row) =>
                    new Laid(row, 0, Assembled(ItemFigures.Weapon(t, Caster(settingMaker, settingStone, 2, handleMaker, hands.Contains(handleMaker) ? handleMaker : hands[0], inks[row], rarity),
                        "socket.hand.R", ItemModels.Game), load, Across, k => k == 2)))]);
        }
    }

    /// <summary>
    /// A sheet laid out: its items in a grid (each centred in its cell, the cells the largest item's size apart, with a
    /// gap), framed by an orthographic camera from +Z with a margin, its longer side <paramref name="longSide"/> pixels
    /// (<see cref="LongSide"/> by default).
    /// </summary>
    internal static Sheet Lay(string name, IReadOnlyList<Laid> items, Func<string, ModelData> load, int longSide = LongSide)
    {
        (Vector3 Min, Vector3 Max) Bounds(IEnumerable<Vector3> points) =>
            points.Aggregate((Min: new Vector3(float.MaxValue), Max: new Vector3(float.MinValue)), (b, p) => (Vector3.Min(b.Min, p), Vector3.Max(b.Max, p)));
        var bounds = items.Select(i => Bounds(i.Models.SelectMany(m => load(m.Name).RestPoints(m.Transform)))).ToList();
        var width = bounds.Max(b => b.Max.X - b.Min.X);
        var height = bounds.Max(b => b.Max.Y - b.Min.Y);
        var (gapX, gapY) = (0.3f * width + 0.02f, 0.15f * height + 0.02f);
        // A single row folded into the rows nearest the sheets' shape.
        if (items.All(i => i.Row == 0))
        {
            var columns = Enumerable.Range(1, items.Count).Select(rows => (items.Count + rows - 1) / rows).Distinct()
                .MinBy(c => MathF.Abs(MathF.Log(c * (width + gapX) / ((items.Count + c - 1) / c * (height + gapY)) / Aspect)));
            items = [.. items.Select(i => i with { Row = i.Column / columns, Column = i.Column % columns })];
        }
        var models = new List<Placed>();
        var points = new List<Vector3>();
        for (var i = 0; i < items.Count; i++)
        {
            var centre = (bounds[i].Min + bounds[i].Max) / 2;
            var move = Matrix4x4.CreateTranslation(items[i].Column * (width + gapX) - centre.X, -items[i].Row * (height + gapY) - centre.Y, -centre.Z);
            for (var m = 0; m < items[i].Models.Count; m++)
            {
                var (model, transform, palette) = items[i].Models[m];
                models.Add(new Placed(model, transform * move, palette, i, items[i].HidesOf(m)));
                if (items[i].Framed?.Invoke(m) ?? true)
                    points.AddRange(load(model).RestPoints(transform * move));
            }
        }
        var (min, max) = Bounds(points);
        const float margin = 0.06f;
        var (w, h) = ((max.X - min.X) * (1 + 2 * margin), (max.Y - min.Y) * (1 + 2 * margin));
        var (pw, ph) = w >= h ? (longSide, Math.Max(ShortSide, 2 * (int)MathF.Round(longSide * h / w / 2))) : (Math.Max(ShortSide, 2 * (int)MathF.Round(longSide * w / h / 2)), longSide);
        var tall = MathF.Max(h, w * ph / pw);
        return new Sheet(name, pw, ph, new Vector3((min.X + max.X) / 2, (min.Y + max.Y) / 2, 0), tall, models);
    }

    static string Hex(Vector4 linear)
    {
        var c = Colors.ToSrgb(linear);
        return $"#{(int)MathF.Round(c.X * 255):x2}{(int)MathF.Round(c.Y * 255):x2}{(int)MathF.Round(c.Z * 255):x2}";
    }

    /// <summary>A palette's tones as the harness reads a new-style model's (lit, shadow, band, shine, glow).</summary>
    static SortedDictionary<string, object> Tones(Palette palette)
    {
        var tones = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (slot, tone) in palette.Slots)
        {
            var json = new Dictionary<string, object> { ["lit"] = Hex(tone.Lit), ["shadow"] = Hex(tone.Shadow ?? tone.Lit) };
            if (tone.Band is { } band)
                json["band"] = band;
            if (tone.Shine is { } shine)
                json["shine"] = new Dictionary<string, object> { ["colour"] = Hex(shine.Color), ["roughness"] = shine.Roughness, ["threshold"] = shine.Threshold };
            if (tone.Glow is { } glow)
                json["glow"] = new[] { glow.X, glow.Y, glow.Z };
            tones[slot] = json;
        }
        return tones;
    }

    static float[][] Columns(Matrix4x4 m) => [[m.M11, m.M12, m.M13, m.M14], [m.M21, m.M22, m.M23, m.M24], [m.M31, m.M32, m.M33, m.M34], [m.M41, m.M42, m.M43, m.M44]];

    /// <summary>The scenes as Blender's harness reads them (render_scenes.py's format), the models by their files in the families' build (<c>modelFolder</c>, set by make-blender-references.sh).</summary>
    internal static string SceneFile()
    {
        using var data = Data();
        return SceneFile(Sheets, data);
    }

    /// <summary>Sheets' scenes as Blender's harness reads them, in the style of <paramref name="data"/>.</summary>
    internal static string SceneFile(IReadOnlyList<Sheet> sheets, VirtualFileSystem data)
    {
        var style = GameStyle.Load(data);
        static float[] V(Vector3 v) => [v.X, v.Y, v.Z];
        var scenes = new List<object>();
        foreach (var sheet in sheets)
        {
            var camera = sheet.Camera;
            var anchors = sheet.Models.GroupBy(m => m.Item).ToDictionary(g => g.Key, g => g.First().Matrix.Translation);
            scenes.Add(new
            {
                name = sheet.Name,
                width = sheet.Width,
                height = sheet.Height,
                background = sheet.Ground,
                camera = new
                {
                    projection = "orthographic", position = V(camera.Position), target = V(camera.Target), up = V(camera.Up), fieldOfViewDegrees = camera.VerticalFieldOfView * 180 / MathF.PI,
                    orthographicHeight = camera.OrthographicHeight, near = camera.Near, far = camera.Far,
                },
                objects = Array.Empty<object>(),
                // (a body's pieces left out by name, only where there are any: render_scenes.py's "hide")
                models = sheet.Models.Select(m => m.Hides is { Count: > 0 } hides
                    ? (object)new
                    {
                        file = m.Name + ".glb", matrix = Columns(m.Matrix), scenery = false, pose = new Dictionary<string, float[]>(), group = $"item-{m.Item}",
                        anchor = V(anchors[m.Item]), objects = (bool?)null, clipTime = (double?)null, palette = (Dictionary<string, string>?)null, tones = Tones(m.Palette),
                        hide = hides,
                    }
                    : new
                    {
                        file = m.Name + ".glb", matrix = Columns(m.Matrix), scenery = false, pose = new Dictionary<string, float[]>(), group = $"item-{m.Item}",
                        anchor = V(anchors[m.Item]), objects = (bool?)null, clipTime = (double?)null, palette = (Dictionary<string, string>?)null, tones = Tones(m.Palette),
                    }),
                palette = new Dictionary<string, string>(),
                shadows = new Dictionary<string, string>(),
                sun = new { direction = V(style.Sun.Direction), strength = style.Sun.Strength, angle = style.Sun.Angle },
                style = new
                {
                    ink = style.Ink, shadowMix = style.ShadowMix, bandEdge = style.BandEdge, outlineWidth = style.OutlineWidth, innerWidth = style.InnerWidth,
                    creaseAngle = style.CreaseAngle, hatchSpacing = style.HatchSpacing, hatchWidth = style.HatchWidth, hatchAngle = style.HatchAngle,
                    hatchInk = style.HatchInk, glowWide = style.GlowWide, glowCore = style.GlowCore, glowBoost = style.GlowBoost, newStyleGlow = style.NewStyleGlow,
                },
                scale = 1f,
                terrain = (object?)null,
                time = 0,
                particles = Array.Empty<object>(),
            });
        }
        return JsonSerializer.Serialize(new { modelFolder = "parts", terrainFolder = ".", shapes = new Dictionary<string, object>(), scenes }) + "\n";
    }

    internal static string HashOf(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    /// <summary>
    /// The scenes Blender's references were rendered from are what the game's data and the packs make now (the parts'
    /// models, the figures' assembly, the palettes, the style, the layout): their hash is the committed one; a change fails
    /// here until they are written again (<c>STATVENTURE_PART_SCENES=write</c>) and rendered again
    /// (make-blender-references.sh with the part scenes' names). Every model of the packs is on a sheet.
    /// </summary>
    [Fact]
    public void TheSceneFileIsUpToDateAndHoldsEveryModel()
    {
        var text = SceneFile();
        var hash = HashOf(text);
        if (Environment.GetEnvironmentVariable(WriteVariable) == "write")
        {
            File.WriteAllText(ScenesPath, text);
            File.WriteAllText(HashPath, hash + "\n");
        }
        Assert.True(File.Exists(HashPath) && File.ReadAllText(HashPath).Trim() == hash,
            $"Reference/part-scenes.sha256 isn't the hash of what the families make: run the game's tests with {WriteVariable}=write (PartReferenceTests), then make-blender-references.sh with the part scenes' names");
        var drawn = Sheets.SelectMany(s => s.Models.Select(m => m.Name)).ToHashSet(StringComparer.Ordinal);
        var all = PartFamilyTests.WeaponParts(Tables).Concat(PartFamilyTests.CasterParts(Tables)).Select(p => p.Name).ToList();
        Assert.Empty(all.Where(n => !drawn.Contains(n)));
        Assert.Empty(drawn.Where(n => !all.Contains(n)));
        Assert.Equal(Names, Sheets.Select(s => s.Name));
        Assert.Equal(Names.Count, Names.Distinct().Count());
    }

    /// <summary>A sheet as the engine draws it: each model in its palette, each item one model for the lines, in the game's style; the shading with the lines off or the lines alone.</summary>
    internal static RgbaImage Render(GpuDevice device, VirtualFileSystem data, Sheet sheet, bool inkOnly)
    {
        var style = GameStyle.Load(data);
        var cel = inkOnly ? style.Cel : style.Cel with { OutlineWidth = 0, InnerWidth = 0 };
        var loaded = new Dictionary<string, Model>(StringComparer.Ordinal);
        try
        {
            var items = new List<DrawItem>();
            var owners = sheet.Models.Select(m => m.Item).Distinct().ToDictionary(i => i, _ => new object());
            var anchors = sheet.Models.GroupBy(m => m.Item).ToDictionary(g => g.Key, g => g.First().Matrix.Translation);
            foreach (var placed in sheet.Models)
            {
                if (!loaded.TryGetValue(placed.Name, out var model))
                    loaded[placed.Name] = model = Model.Load(device, data, PartModelPaths.Folder + placed.Name);
                var own = new List<DrawItem>();
                model.Draw(own, placed.Matrix, placed.Palette, cel, owner: owners[placed.Item], anchor: anchors[placed.Item]);
                ItemPictures.LeaveOut(own, ItemPictures.Hidden(model.Data, placed.Hides ?? [], placed.Name));
                items.AddRange(own);
            }
            using var target = new RenderTarget3D(device, sheet.Width, sheet.Height);
            using var renderer = new Renderer3D(device) { InkCoverageOnly = inkOnly };
            var frame = device.BeginFrame();
            renderer.Render(frame, target, sheet.Camera, items, Colors.LinearFromHex(sheet.Ground), style.SunLight, cel, 1, 0, null);
            device.EndFrame(frame);
            device.WaitIdle();
            return new RgbaImage(sheet.Width, sheet.Height, target.Resolved.ReadPixels());
        }
        finally
        {
            foreach (var model in loaded.Values)
                model.Dispose();
        }
    }

    /// <summary>The limits the parts are held to: the parts' own set (the user's Q157), M6's widened where the sheets
    /// measured past it.</summary>
    internal static ReferenceLimits Limits => ReferenceLimits.Part;

    [Theory]
    [MemberData(nameof(SheetNames))]
    public void TheEngineShadesThePartsAsBlenderDid(string name)
    {
        var sheet = Sheets.Single(s => s.Name == name);
        var reference = Golden.GoldenPath("r3d-" + name);
        Assert.True(File.Exists(reference), $"no Blender reference for {name}: run the tests, then Tools/Scripts/make-blender-references.sh {name}");
        using var data = Data();
        var actual = Render(gpu.Device, data, sheet, inkOnly: false);
        // The plain comparison, not the shadowed one: parts lying on a sheet cast almost no shadow on themselves (4 pixels
        // of the longsword's sheet change with shadows), and CompareShadowed's left-over share then divides by almost nothing.
        var problems = Render3DReferenceTests.Compare(ImageFile.Load(reference), actual, Limits);
        var actualPath = Golden.ActualPath("r3d-" + name);
        if (problems.Length > 0 || Environment.GetEnvironmentVariable("STATVENTURE_KEEP_RENDERS") == "1")
            ImageFile.SavePng(actualPath, actual);
        Assert.True(problems.Length == 0, $"{name}: {problems}; render in {actualPath}");
    }

    [Theory]
    [MemberData(nameof(SheetNames))]
    public void TheEngineInksThePartsAsFreestyleDid(string name)
    {
        var sheet = Sheets.Single(s => s.Name == name);
        var reference = Golden.GoldenPath("r3d-" + name + "-ink");
        Assert.True(File.Exists(reference), $"no Freestyle reference for {name}: run the tests, then Tools/Scripts/make-blender-references.sh {name}");
        using var data = Data();
        var actual = Render(gpu.Device, data, sheet, inkOnly: true);
        var problems = Render3DReferenceTests.CompareInk(Render3DReferenceTests.InkCoverage(ImageFile.Load(reference), alpha: true),
            Render3DReferenceTests.InkCoverage(actual, alpha: false), actual.Width, Limits);
        var actualPath = Golden.ActualPath("r3d-" + name + "-ink");
        if (problems.Length > 0 || Environment.GetEnvironmentVariable("STATVENTURE_KEEP_RENDERS") == "1")
            ImageFile.SavePng(actualPath, actual);
        Assert.True(problems.Length == 0, $"{name}: {problems}; lines in {actualPath}");
    }
}
