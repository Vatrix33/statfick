using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using Statventure.Animation;
using Statventure.Game.Data.Forge;
using Statventure.Game.Figures;
using Statventure.Graphics;
using Statventure.Packs;
using Statventure.Render3D;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The forged items' part families in the game's packs (GM3 step 18, batch 1; Docs/Game/Arms.md, "How it works", step 18):
/// the weapon parts and the casters' parts the manager's approved step 9 builders make (Tools/Models/weapon-parts,
/// caster-parts), a pack per family (the user's Q138: <c>models-weapons.pak</c>, <c>models-casters.pak</c>), only the packs
/// committed (Q139: <c>Tools/Scripts/make-parts.sh check</c> proves them the scripts' bytes, on the PC). Every part the
/// forge can make has its model under its name (<see cref="PartModelPaths"/>) and the packs hold nothing else; each model's
/// materials are the palettes' slots, double-sided and unhatched; each main part has its other parts' points, a bow's grip
/// its rest, a bow's string its three bones, the flail's head its chain by a preset of the game's, a setting its stone's,
/// handle's and inscription's points; the game's records give every material, maker, stone and ink the families draw
/// with its tones.
/// </summary>
public class PartFamilyTests
{
    static string WeaponsPack => Path.Combine(TestPaths.Packs, "models-weapons.pak");
    static string CastersPack => Path.Combine(TestPaths.Packs, "models-casters.pak");

    static readonly Lazy<ForgeTables> LazyGame = new(() =>
    {
        using var data = new VirtualFileSystem([Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data"))]);
        var tables = ForgeTables.Load(data);
        // Read now, while the data is mounted.
        _ = (tables.Makers, tables.Materials, tables.Shapes, tables.ArmorParts, tables.Weapons, tables.Armors, tables.Stones, tables.Inks, tables.Runes,
            tables.Masterworks, tables.NaturalWeapons);
        return tables;
    });

    /// <summary>The game's forge tables (Assets/Data), with the step's tones.</summary>
    internal static ForgeTables Game => LazyGame.Value;

    /// <summary>A part model the families make: its name and what it is (a weapon part: its type, index and shape; else null).</summary>
    internal sealed record PartName(string Name, string? Type = null, int Index = -1, string? Shape = null, string? Maker = null);

    /// <summary>A shape's roles: its own and its second (a staff shaft's handle).</summary>
    static IReadOnlyList<string> RolesOf(ForgeShape shape) => shape.AlsoRole is { } also ? [shape.Role, also] : [shape.Role];

    /// <summary>
    /// The weapon parts' family's models (its table, weapon-parts/table.py): for each weapon type but a staff and a wand, each
    /// of its shapes, each maker who works a material of the shape's roles and makes one of them (the type's only maker
    /// alone), at each rarity step, the club's body by both kinds; each crossbow's bolt; each arrow maker's arrow.
    /// </summary>
    internal static IReadOnlyList<PartName> WeaponParts(ForgeTables t)
    {
        var parts = new List<PartName>();
        foreach (var (type, weapon) in t.Weapons)
        {
            if (weapon.Caster is not null)
                continue;
            for (var index = 0; index < weapon.Shapes.Count; index++)
            {
                if (weapon.Shapes[index] is not { } shapeId)
                    continue;
                var roles = RolesOf(t.Shapes[shapeId]);
                var makers = t.Materials.Values.Where(m => m.Weapon is { } w && w.Roles.Intersect(roles).Any()).SelectMany(m => m.Weapon!.Makers)
                    .Where(m => t.Makers[m].Roles.Intersect(roles).Any() && (weapon.OnlyMaker is null || m == weapon.OnlyMaker)).Distinct().Order(StringComparer.Ordinal);
                foreach (var maker in makers)
                    foreach (var rarity in PartModelPaths.Rarities)
                        foreach (var kind in index == 0 && PartModelPaths.ByKind.Contains(type) ? new string?[] { "metal", "wood" } : [null])
                            parts.Add(new(PartModelPaths.Part(type, shapeId, maker, rarity, kind), type, index, shapeId, maker));
            }
            if (PartModelPaths.Crossbows.Contains(type))
                parts.Add(new(PartModelPaths.Bolt(type)));
        }
        parts.AddRange(PartModelPaths.ArrowWood.Keys.Select(m => new PartName(PartModelPaths.Arrow(m))));
        return parts;
    }

    /// <summary>
    /// The casters' parts' family's models (caster-parts/build.py): for the staff and the wand, each setting maker's setting
    /// for each cut of the stones it cuts at each grade and rarity step; each stone at each grade; each handle maker's
    /// handle and each inscription maker's script on both surfaces, at each rarity step.
    /// </summary>
    internal static IReadOnlyList<PartName> CasterParts(ForgeTables t)
    {
        var rules = new ForgeRules(t);
        var parts = new List<PartName>();
        foreach (var (type, weapon) in t.Weapons)
        {
            if (weapon.Caster is not { } role)
                continue;
            foreach (var maker in rules.CasterMakers(role))
                foreach (var cut in t.Stones.Values.Where(s => s.Makers.Contains(maker)).Select(s => s.Tones!.Cut).Distinct())
                    foreach (var tier in new[] { 1, 2, 3 })
                        foreach (var rarity in PartModelPaths.Rarities)
                            parts.Add(new(PartModelPaths.Setting(type, maker, cut, tier, rarity), type, 0, role, maker));
            foreach (var stone in t.Stones.Keys)
                foreach (var tier in new[] { 1, 2, 3 })
                    parts.Add(new(PartModelPaths.Stone(type, stone, tier)));
            foreach (var maker in rules.CasterMakers("handle"))
                foreach (var rarity in PartModelPaths.Rarities)
                    parts.Add(new(PartModelPaths.Handle(type, maker, rarity)));
            foreach (var maker in rules.CasterMakers("inscription"))
                foreach (var handleMaker in new[] { "dwarven", "plain" })
                    foreach (var rarity in PartModelPaths.Rarities)
                        parts.Add(new(PartModelPaths.Inscription(type, maker, handleMaker, rarity)));
        }
        return parts;
    }

    /// <summary>A family pack's entries, by their names in the family (without <c>models/</c>).</summary>
    static IReadOnlyList<string> Entries(string pack)
    {
        using var file = PackFile.Open(pack);
        Assert.Empty(file.Verify());
        Assert.All(file.Entries, e => Assert.True(e.IsRecord && e.Path.StartsWith(PartModelPaths.Folder, StringComparison.Ordinal), e.Path));
        return [.. file.Entries.Select(e => e.Path[PartModelPaths.Folder.Length..]).Order(StringComparer.Ordinal)];
    }

    /// <summary>
    /// Every part the forge can make has its model in its family's pack, and the packs hold only the families' tables: each
    /// weapon part option (FE's <c>partOptions</c>, every rarity) by its type, shape, maker and every rarity step (a club's
    /// body by its material's kind); each staff's and wand's jewel or gem, handle and inscription as the forge picks them
    /// (<c>generateCaster</c>: a maker's own stones, the handle makers of the handle materials, the inscription makers).
    /// </summary>
    [Fact]
    public void EveryPartTheForgeMakesHasItsModelAndNothingElseIsPacked()
    {
        var t = Game;
        var weapons = WeaponParts(t).Select(p => p.Name).ToList();
        var casters = CasterParts(t).Select(p => p.Name).ToList();
        Assert.Equal(weapons.Order(StringComparer.Ordinal), Entries(WeaponsPack));
        Assert.Equal(casters.Order(StringComparer.Ordinal), Entries(CastersPack));
        var have = weapons.Concat(casters).ToHashSet(StringComparer.Ordinal);
        var rules = new ForgeRules(t);
        var missing = new List<string>();
        void Need(string name)
        {
            if (!have.Contains(name))
                missing.Add(name);
        }
        foreach (var (type, weapon) in t.Weapons)
        {
            if (weapon.Caster is { } role)
            {
                foreach (var maker in rules.CasterMakers(role))
                    foreach (var stone in t.Stones.Where(s => s.Value.Makers.Contains(maker)))
                        foreach (var tier in new[] { 1, 2, 3 })
                        {
                            Need(PartModelPaths.Stone(type, stone.Key, tier));
                            foreach (var rarity in PartModelPaths.Rarities)
                                Need(PartModelPaths.Setting(type, maker, stone.Value.Tones!.Cut, tier, rarity));
                        }
                var handleMakers = t.Materials.Values.Where(m => m.Handle is not null).SelectMany(m => m.Handle!.Makers).Distinct()
                    .Where(m => t.Makers[m].Caster?.Parts.Contains("handle") == true).ToList();
                foreach (var rarity in PartModelPaths.Rarities)
                {
                    foreach (var handleMaker in handleMakers)
                    {
                        Need(PartModelPaths.Handle(type, handleMaker, rarity));
                        foreach (var hand in rules.CasterMakers("inscription"))
                            Need(PartModelPaths.Inscription(type, hand, handleMaker, rarity));
                    }
                }
                continue;
            }
            for (var index = 0; index < weapon.Shapes.Count; index++)
            {
                if (weapon.Shapes[index] is not { } shape)
                    continue;
                for (var r = 0; r < 5; r++)
                    foreach (var option in rules.PartOptions(shape, r, allowLootOnly: true, weapon.OnlyMaker))
                        foreach (var rarity in PartModelPaths.Rarities)
                        {
                            var kind = index == 0 && PartModelPaths.ByKind.Contains(type) ? t.Materials[option.Material].Tones!.Kind : null;
                            Need(PartModelPaths.Part(type, shape, option.Maker, rarity, kind));
                        }
            }
            if (weapon.Ranged && !PartModelPaths.Crossbows.Contains(type))
                for (var r = 0; r < 5; r++)
                    foreach (var option in rules.PartOptions(weapon.Shapes[0]!, r))
                        Need(PartModelPaths.Arrow(option.Maker));
        }
        Assert.Empty(missing);
        // The club's body's kinds are its materials': both a metal and a wood among them.
        var clubKinds = Enumerable.Range(0, 5).SelectMany(r => rules.PartOptions(t.Weapons["club"].Shapes[0]!, r, true, "outlaw"))
            .Select(o => t.Materials[o.Material].Tones!.Kind).Distinct().Order(StringComparer.Ordinal);
        Assert.Equal(["metal", "wood"], clubKinds);
    }

    /// <summary>
    /// The game's tables of the families' rules are the families' own: the arrows' makers and woods (arrows.py's
    /// <c>WOOD</c>) and the crossbows (specs.py's <c>CROSSBOWS</c>), read from the scripts.
    /// </summary>
    [Fact]
    public void TheGamesTablesAreTheFamiliesOwn()
    {
        var family = Path.Combine(RaceOracle.Engine, "Tools", "Models", "weapon-parts");
        var arrows = File.ReadAllText(Path.Combine(family, "arrows.py"));
        var wood = Regex.Match(arrows, @"^WOOD = \{(?<body>[^}]*)\}", RegexOptions.Multiline).Groups["body"].Value;
        var pairs = Regex.Matches(wood, "\"(?<maker>[a-z-]+)\": \"(?<wood>[a-z-]+)\"").ToDictionary(m => m.Groups["maker"].Value, m => m.Groups["wood"].Value);
        Assert.Equal(pairs.OrderBy(p => p.Key, StringComparer.Ordinal), PartModelPaths.ArrowWood.OrderBy(p => p.Key, StringComparer.Ordinal));
        var specs = File.ReadAllText(Path.Combine(family, "specs.py"));
        var crossbows = Regex.Match(specs, @"^CROSSBOWS = \{\n(?<body>(?:    .*\n)*)\}", RegexOptions.Multiline).Groups["body"].Value;
        Assert.Equal(Regex.Matches(crossbows, "^    \"(?<type>[a-z-]+)\":", RegexOptions.Multiline).Select(m => m.Groups["type"].Value).Order(StringComparer.Ordinal),
            PartModelPaths.Crossbows.Order(StringComparer.Ordinal));
        Assert.Equal("roundtable", PartModelPaths.ArrowMaker("dwarven"));
        Assert.Equal("elven", PartModelPaths.ArrowMaker("elven"));
        Assert.Equal("weapon-parts/club/staff-shaft/outlaw/legendary-metal", PartModelPaths.Part("club", "staff-shaft", "outlaw", "exotic", "metal"));
        Assert.Equal("weapon-parts/club/staff-shaft/outlaw/common-wood", PartModelPaths.Part("club", "staff-shaft", "outlaw", "common", "thread"));
        Assert.Equal("caster-parts/wand/inscription/elven/round/rare", PartModelPaths.Inscription("wand", "elven", "hellmade", "rare"));
        Assert.Throws<ArgumentOutOfRangeException>(() => PartModelPaths.Stone("staff", "ruby", 4));
    }

    /// <summary>
    /// Each family model is made as the palettes draw it and the figures join it: its materials the palettes' slots (the
    /// role slots and the casters' own), double-sided and unhatched; a weapon's main part the points its other parts join
    /// at (a crossbow's heft its bolt's too), a bow's grip the rest its arrow is aimed at, a bow's string skinned to its
    /// bottom, nock and top, the flail's head its chain hung by its maker's preset (one the game's data has); a setting its
    /// stone's, handle's and inscription's points.
    /// </summary>
    [Fact]
    public void EachModelIsSlottedJoinedAndRiggedAsTheFiguresTakeIt()
    {
        var t = Game;
        using var data = new VirtualFileSystem([Mount.Pack(WeaponsPack), Mount.Pack(CastersPack), Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data"))]);
        var presets = SpringPreset.LoadAll(data);
        var slots = ItemPalettes.Roles.Concat(ItemPalettes.CasterSlots).ToHashSet(StringComparer.Ordinal);
        var problems = new System.Collections.Concurrent.ConcurrentBag<string>();
        var parts = WeaponParts(t).Concat(CasterParts(t)).ToList();
        Parallel.ForEach(parts, part =>
        {
            var model = ModelData.Load(data, PartModelPaths.Folder + part.Name);
            var nodes = model.Nodes.Select(n => n.Name).ToHashSet(StringComparer.Ordinal);
            void Need(bool ok, string what)
            {
                if (!ok)
                    problems.Add($"{part.Name}: {what}");
            }
            Need(model.Materials.Count > 0, "no materials");
            foreach (var material in model.Materials)
            {
                Need(slots.Contains(material.Slot), $"the material {material.Name} isn't a slot of the palettes");
                Need(material.DoubleSided && !material.Hatch, $"the material {material.Name} isn't double-sided and unhatched");
            }
            if (part.Type is { } type && part.Shape is { } shape && t.Weapons[type] is { } weapon)
            {
                if (weapon.Caster is not null)
                {
                    foreach (var join in new[] { ItemFigures.StoneJoin, ItemFigures.JoinOf("caster-handle"), ItemFigures.JoinOf("inscription") })
                        Need(nodes.Contains(join), $"no {join}");
                    return;
                }
                if (part.Index == 0)
                {
                    for (var j = 1; j < weapon.Shapes.Count; j++)
                        if (weapon.Shapes[j] is { } other)
                            Need(nodes.Contains(ItemFigures.JoinOf(t.Shapes[other].Role)), $"no {ItemFigures.JoinOf(t.Shapes[other].Role)}");
                    if (PartModelPaths.Crossbows.Contains(type))
                        Need(nodes.Contains(ItemFigures.BoltJoin), $"no {ItemFigures.BoltJoin}");
                }
                var bow = weapon.Ranged && !PartModelPaths.Crossbows.Contains(type);
                if (bow && t.Shapes[shape].Role == "guard")
                    Need(nodes.Contains(ItemFigures.Rest), "no rest");
                if (bow && t.Shapes[shape].Role == "string")
                    Need(model.Skins.Count == 1 && model.Skins[0].Joints.Select(j => model.Nodes[j].Name).Order(StringComparer.Ordinal)
                        .SequenceEqual(["nock", "string.bottom", "string.top"]), "its string isn't skinned to string.bottom, nock and string.top");
                var springs = model.Nodes.Where(n => n.Spring is not null).ToList();
                if (type == "flail" && part.Index == 0)
                    Need(springs.Count == 1 && springs[0].Spring!.Preset == "flail-chain-" + part.Maker && presets.ContainsKey(springs[0].Spring!.Preset),
                        $"its chain isn't hung by flail-chain-{part.Maker} of the game's presets");
                else
                    Need(springs.Count == 0, "a spring chain");
            }
        });
        Assert.Empty(problems.Order(StringComparer.Ordinal));
        // Every flail maker's preset, swinging as the test flail's (stiffness, gravity, drag) with its ball's radius
        // (flail.py's BALL: each maker's radius and drop).
        var balls = Regex.Matches(Regex.Match(File.ReadAllText(Path.Combine(RaceOracle.Engine, "Tools", "Models", "weapon-parts", "flail.py")),
                @"^BALL = \{(?<body>[^}]*)\}", RegexOptions.Multiline).Groups["body"].Value,
            @"""(?<maker>[a-z-]+)"": \((?<radius>[0-9.]+), [0-9.]+\)").ToDictionary(m => m.Groups["maker"].Value, m => double.Parse(m.Groups["radius"].Value, CultureInfo.InvariantCulture));
        Assert.Equal(["abyss", "dwarven", "elven", "hearthforge", "hellmade", "outlaw", "roundtable"], balls.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(balls.Keys.Order(StringComparer.Ordinal),
            presets.Keys.Where(k => k.StartsWith("flail-chain-", StringComparison.Ordinal)).Select(k => k["flail-chain-".Length..]).Order(StringComparer.Ordinal));
        foreach (var (maker, radius) in balls)
            Assert.Equal(new SpringPreset { Stiffness = 0.1, GravityPower = 1, GravityDirection = new(0, -1, 0), Drag = 0.2, HitRadius = radius }, presets["flail-chain-" + maker]);
    }

    /// <summary>
    /// The game's records give the families' palettes their tones (the manager's art: step 9's tables, and his proposals for
    /// the fifteen materials step 9 hadn't): every weapon and handle material its kind and body, every maker who makes a
    /// weapon part or a caster part its tones, every stone its cut and colours, every ink its colour.
    /// </summary>
    [Fact]
    public void EveryMaterialMakerStoneAndInkTheFamiliesDrawHasItsTones()
    {
        var t = Game;
        Assert.All(t.Materials.Where(m => m.Value.Weapon is not null || m.Value.Handle is not null),
            m => Assert.True(m.Value.Tones is { Kind: "metal" or "wood" or "thread" }, m.Key));
        var makers = t.Materials.Values.SelectMany(m => (m.Weapon?.Makers ?? []).Concat(m.Handle?.Makers ?? [])).Concat(t.CasterMakers).Distinct();
        Assert.All(makers, m => Assert.True(t.Makers[m].Tones is { Count: > 0 }, m));
        Assert.All(t.Stones, s => Assert.True(s.Value.Tones is { } tones && ForgeStoneTones.Cuts.Contains(tones.Cut) && tones.Colour.Glow is not null, s.Key));
        Assert.All(t.Inks, i => Assert.True(i.Value.Tones is { Glow: not null }, i.Key));
        Assert.Equal(12, t.Stones.Count);
        Assert.Equal(12, t.Inks.Count);
    }
}

/// <summary>
/// A staff's or wand's parts' palettes (GM3 step 18; <see cref="ItemPalettes"/>), by step 9's <c>cs.py</c> over the game's
/// tones: a stone's five tones from its base, dark and light, glowing by its tier times its share, the pyrite flecks; the
/// script's core glowing in its ink by the item's rarity and its cut the handle's material's shadow darkened; a setting
/// of iron by its maker with its marks glowing faintly, the Vampiric roses' glow and the Elven living wood; a handle's
/// marks fainter still.
/// </summary>
public class CasterPaletteTests
{
    static ForgeTables Tables => PartFamilyTests.Game;

    static Vector3 Linear(string hex) => Colors.LinearFromHex(hex) is var c ? new(c.X, c.Y, c.Z) : default;

    static PaletteTone Tone(string lit, string shadow, float band = 0.30f, (string Colour, float Roughness, float Threshold)? shine = null, Vector3? glow = null) =>
        new(Colors.LinearFromHex(lit), Colors.LinearFromHex(shadow))
        {
            Band = band, Shine = shine is { } s ? new Shine(Colors.LinearFromHex(s.Colour), s.Roughness, s.Threshold) : null, Glow = glow,
        };

    [Fact]
    public void AStonesFacetsAreItsBaseDarkAndLightGlowingByItsTier()
    {
        // A regular ruby (base #d42c40, dark #7a1020, light #ff8a96, glowing #ff5a6a at 0.36, a full share).
        var ruby = ItemPalettes.Stone(Tables.Stones["ruby"], 2);
        Assert.True(ruby.NewStyle);
        var glow = Linear("#ff5a6a") * 0.36f;
        var shine = ("#ff8a96", 0.25f, 0.50f);
        var expected = new Dictionary<string, PaletteTone>
        {
            ["stone.table"] = Tone("#ec606f", "#d42c40", 0.24f, shine, glow),
            ["stone.a"] = Tone("#d42c40", "#7a1020", 0.24f, glow: glow),
            ["stone.b"] = Tone("#b22134", "#7a1020", 0.24f, glow: glow),
            ["stone.c"] = Tone("#df4456", "#a71e30", 0.24f, shine, glow),
            ["stone.dome"] = Tone("#d42c40", "#7a1020", 0.24f, shine, glow),
            ["stone.fleck"] = Tone("#f2cf73", "#b38a3a"),
        };
        Assert.Equal(expected.OrderBy(e => e.Key, StringComparer.Ordinal), ruby.Slots.OrderBy(e => e.Key, StringComparer.Ordinal));
        Assert.All(ruby.Slots.Keys, k => Assert.Contains(k, ItemPalettes.CasterSlots));
        // A lesser and a greater: 0.24 and 0.50; the lapis's dome at its share, 0.55.
        Assert.Equal(Linear("#ff5a6a") * 0.24f, ItemPalettes.Stone(Tables.Stones["ruby"], 1).Slots["stone.a"].Glow);
        Assert.Equal(Linear("#ff5a6a") * 0.50f, ItemPalettes.Stone(Tables.Stones["ruby"], 3).Slots["stone.a"].Glow);
        Assert.Equal(Tone("#2f40a4", "#151d54", 0.24f, ("#7484dc", 0.25f, 0.50f), Linear("#9aaaff") * 0.50f * 0.55f), ItemPalettes.Stone(Tables.Stones["lapis-lazuli"], 3).Slots["stone.dome"]);
        // A stone without tones is left to its model.
        Assert.Empty(ItemPalettes.Stone(Tables.Stones["ruby"] with { Tones = null }, 2).Slots);
        Assert.Empty(ItemPalettes.Stone(null, 2).Slots);
    }

    [Fact]
    public void TheScriptGlowsInItsInkByTheRarityCutIntoTheHandlesMaterial()
    {
        // Red ink on a Dwarven-steel handle: its core #ffbab0 glowing in #ff5a42, 0.85 at common … 1.25 at legendary; its
        // cut the steel's shadow #8f8775 times 0.62 and 0.46.
        var common = ItemPalettes.Inscription(Tables.Inks["red-ink"], Tables.Materials["dwarven-steel"], "common");
        Assert.Equal(Tone("#ffbab0", "#ffbab0", glow: Linear("#ff5a42") * 0.85f), common.Slots["ink"]);
        Assert.Equal(Tone("#595449", "#423e36"), common.Slots["groove"]);
        Assert.Equal(["groove", "ink"], common.Slots.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(Linear("#ff5a42") * 1.25f, ItemPalettes.Inscription(Tables.Inks["red-ink"], Tables.Materials["dwarven-steel"], "exotic").Slots["ink"].Glow);
        Assert.Equal(Linear("#ff5a42") * 1.05f, ItemPalettes.Inscription(Tables.Inks["red-ink"], Tables.Materials["dwarven-steel"], "epic").Slots["ink"].Glow);
        Assert.Equal(Tone("#757066", "#57534b"), ItemPalettes.Inscription(Tables.Inks["golden-ink"], Tables.Materials["elven-birch"], "rare").Slots["groove"]);
        Assert.Equal(["ink"], ItemPalettes.Inscription(Tables.Inks["red-ink"], null, "rare").Slots.Keys);
        // An ink's strength its share of the rarity's glow (every ink's is 1 today).
        var faint = Tables.Inks["red-ink"] with { Tones = Tables.Inks["red-ink"].Tones! with { Strength = 0.5 } };
        Assert.Equal(Linear("#ff5a42") * 0.85f * 0.5f, ItemPalettes.Inscription(faint, null, "common").Slots["ink"].Glow);
    }

    [Fact]
    public void ASettingIsIronByItsMakerItsMarksGlowingFaintly()
    {
        var iron = Tables.Materials[ItemPalettes.Iron];
        // The Church's: its part of iron, its lightning core its rune tone glowing at 0.45, the living wood (every setting's
        // slot, the Elven's alone use it); no accent, so no rose glow.
        var church = ItemPalettes.Setting(Tables.Makers["church-of-talos"], iron, "epic");
        var part = ItemPalettes.Part(iron, Tables.Makers["church-of-talos"], iron, "epic");
        Assert.All(part.Slots, s => Assert.Equal(s.Value, church.Slots[s.Key]));
        Assert.Equal(Tone("#c4dcff", "#c4dcff", glow: Linear("#6aa6ff") * 0.45f), church.Slots["rune.faint"]);
        Assert.Equal(Tone("#ece4cf", "#b3a68a"), church.Slots["living-wood"]);
        Assert.DoesNotContain("rose.glow", church.Slots.Keys);
        Assert.Equal(part.Slots.Count + 2, church.Slots.Count);
        // Vampiric's roses: its accent toward pink (0.35) over its accent, glowing #ff2a3a at 0.9.
        Assert.Equal(Tone("#db4c5b", "#c8303f", glow: Linear("#ff2a3a") * 0.9f), ItemPalettes.Setting(Tables.Makers["vampiric"], iron, "legendary").Slots["rose.glow"]);
        // A handle's marks at 0.40, over its material's and maker's palette; a maker without a rune tone's white.
        var handle = ItemPalettes.Handle(Tables.Materials["lifetree-branch"], Tables.Makers["church-of-talos"], iron, "epic");
        Assert.Equal(Tone("#c4dcff", "#c4dcff", glow: Linear("#6aa6ff") * 0.40f), handle.Slots["rune.faint"]);
        Assert.Equal(ItemPalettes.Part(Tables.Materials["lifetree-branch"], Tables.Makers["church-of-talos"], iron, "epic").Slots["hold"], handle.Slots["hold"]);
        var plain = Tables.Makers["church-of-talos"] with { Tones = new Dictionary<string, ForgeTone> { ["trim"] = Tables.Makers["church-of-talos"].Tones!["trim"] } };
        Assert.Equal(Tone("#ffffff", "#ffffff", glow: Linear("#ffffff") * 0.40f), ItemPalettes.Handle(null, plain, null, "rare").Slots["rune.faint"]);
        Assert.DoesNotContain("rune.faint", ItemPalettes.Handle(null, null, null, "rare").Slots.Keys);
    }
}

/// <summary>
/// The figures of the families' items (GM3 step 18; <see cref="ItemFigures"/>, the names <see cref="PartModelPaths"/>'s): a
/// staff's setting with its stone, handle and inscription; a crossbow's plain bolt; the club's body by its material's kind.
/// </summary>
public class FamilyFigureTests
{
    static ForgeTables Tables => PartFamilyTests.Game;

    static ForgeWeaponItem Item(ForgeSpec spec) => Assert.IsType<ForgeWeaponItem>(new ForgeRules(Tables).BuildItem(spec));

    static IEnumerable<KeyValuePair<string, PaletteTone>> Slots(Palette? p) => p!.Slots.OrderBy(s => s.Key, StringComparer.Ordinal);

    [Fact]
    public void AStaffIsItsSettingWithItsStoneHandleAndInscription()
    {
        // A Church jewel of a regular ruby, a Dwarven handle of Dwarven steel, the Elven script in red ink.
        var item = Item(new ForgeSpec
        {
            Type = "staff", Level = 30,
            Parts = [new ForgePart("jewel", "church-of-talos", "ruby", 2), new ForgePart("staff-handle", "dwarven", "dwarven-steel"), new ForgePart("inscription", "elven", "red-ink")],
        });
        var rarity = PartModelPaths.Rarity(item.Rarity);
        var figure = ItemFigures.Weapon(Tables, item, "socket.hand.R", ItemFigureTests.Table);
        Assert.Equal(($"models/test/caster-parts/staff/setting/church-of-talos/oval/regular/{rarity}", "socket.hand.R"), (figure.Model, figure.Socket));
        Assert.Equal(
        [
            ("models/test/caster-parts/staff/stone/ruby/regular", "join.stone", 0),
            ($"models/test/caster-parts/staff/handle/dwarven/{rarity}", "join.caster-handle", 0),
            ($"models/test/caster-parts/staff/inscription/elven/dwarven/{rarity}", "join.inscription", 0),
        ], figure.Parts.Select(p => (p.Model, p.Join, p.On)));
        var iron = Tables.Materials["iron"];
        Assert.Equal(Slots(ItemPalettes.Setting(Tables.Makers["church-of-talos"], iron, item.Rarity)), Slots(figure.Palette));
        Assert.Equal(Slots(ItemPalettes.Stone(Tables.Stones["ruby"], 2)), Slots(figure.Parts[0].Palette));
        Assert.Equal(Slots(ItemPalettes.Handle(Tables.Materials["dwarven-steel"], Tables.Makers["dwarven"], iron, item.Rarity)), Slots(figure.Parts[1].Palette));
        Assert.Equal(Slots(ItemPalettes.Inscription(Tables.Inks["red-ink"], Tables.Materials["dwarven-steel"], item.Rarity)), Slots(figure.Parts[2].Palette));
        Assert.Empty(figure.Follows);
        // A wand on an Elven handle: the script on a round handle.
        var wand = Item(new ForgeSpec
        {
            Type = "wand", Level = 30,
            Parts = [new ForgePart("gem", "institute-of-magic", "diamond", 1), new ForgePart("wand-handle", "elven", "elven-birch"), new ForgePart("inscription", "hellmade", "golden-ink")],
        });
        var w = ItemFigures.Weapon(Tables, wand, "socket.hand.R", ItemFigureTests.Table);
        Assert.Equal($"models/test/caster-parts/wand/setting/institute-of-magic/brilliant/lesser/{PartModelPaths.Rarity(wand.Rarity)}", w.Model);
        Assert.Equal($"models/test/caster-parts/wand/inscription/hellmade/round/{PartModelPaths.Rarity(wand.Rarity)}", w.Parts[2].Model);
        // What the table hasn't is named.
        var refused = Assert.Throws<ArgumentException>(() => ItemFigures.Weapon(Tables, item, "socket.hand.R",
            ItemFigureTests.Table with { Parts = name => name.Contains("/stone/", StringComparison.Ordinal) ? null : ItemFigureTests.Table.Parts(name) }));
        Assert.Contains("no model of the stone ruby (caster-parts/staff/stone/ruby/regular)", refused.Message);
        // A legendary staff's setting and handle are a legendary's, not a common's.
        Assert.NotEqual("legendary", item.Rarity);
        var grand = ItemFigures.Weapon(Tables, new ForgeWeaponItem { Id = "grand-staff", Rarity = "legendary", Forged = item.Forged }, "socket.hand.R", ItemFigureTests.Table);
        Assert.Equal(Slots(ItemPalettes.Setting(Tables.Makers["church-of-talos"], iron, "legendary")), Slots(grand.Palette));
        Assert.NotEqual(Slots(ItemPalettes.Setting(Tables.Makers["church-of-talos"], iron, item.Rarity)), Slots(grand.Palette));
        Assert.Equal(Slots(ItemPalettes.Handle(Tables.Materials["dwarven-steel"], Tables.Makers["dwarven"], iron, "legendary")), Slots(grand.Parts[1].Palette));
        Assert.NotEqual(Slots(ItemPalettes.Handle(Tables.Materials["dwarven-steel"], Tables.Makers["dwarven"], iron, item.Rarity)), Slots(grand.Parts[1].Palette));
        // Every model of the game's table in its family's pack.
        using var data = new VirtualFileSystem([Mount.Pack(Path.Combine(TestPaths.Packs, "models-casters.pak"))]);
        var game = ItemFigures.Weapon(Tables, item, "socket.hand.R", ItemModels.Game);
        Assert.All(game.Parts.Select(p => p.Model).Prepend(game.Model), m => Assert.True(data.Exists(m), m));
    }

    /// <summary>
    /// A bow draws its limbs' maker's arrow (Q59) in that maker's shaft wood, by that maker, at common: every maker who
    /// makes a bow's limbs has an arrow of its own (the families' table).
    /// </summary>
    [Fact]
    public void ABowDrawsItsLimbsMakersArrowInItsWood()
    {
        var t = Tables;
        var iron = t.Materials["iron"];
        var limbs = PartFamilyTests.WeaponParts(t).Where(p => p.Type == "longbow" && p.Shape == "long-limb").Select(p => p.Maker!).Distinct().Order(StringComparer.Ordinal);
        Assert.Equal(PartModelPaths.ArrowWood.Keys.Order(StringComparer.Ordinal), limbs);
        foreach (var (maker, wood) in PartModelPaths.ArrowWood)
        {
            var spec = new ForgeSpec
            {
                Type = "longbow",
                Parts = [new ForgePart("long-limb", maker, wood), new ForgePart("reinforcement", "dwarven", "iron"), new ForgePart("light-string", "elven", "wool")],
            };
            var bow = new ForgeWeaponItem { Id = "bow-" + maker, Rarity = "rare", IsBow = true, Forged = new ForgeWeaponForged(spec, "Longbow", maker, null, null, null, null, null) };
            var arrow = ItemFigures.Weapon(t, bow, "socket.hand.L", ItemFigureTests.Table).Parts[^1];
            Assert.Equal(("models/test/weapon-parts/arrow/" + maker, true), (arrow.Model, arrow.WhileFollowed));
            Assert.Equal(Slots(ItemPalettes.Part(t.Materials[wood], t.Makers[maker], iron, "common")), Slots(arrow.Palette));
        }
        Assert.NotEqual(PartModelPaths.ArrowWood["roundtable"], PartModelPaths.ArrowWood["elven"]);
    }

    [Fact]
    public void ACrossbowHoldsItsPlainBoltAndDrawsNoString()
    {
        var item = Item(new ForgeSpec
        {
            Type = "crossbow", Level = 20,
            Parts = [new ForgePart("heft", "boreal-bolt", "boreal-pine"), new ForgePart("mechanism", "dwarven", "iron"), new ForgePart("strong-string", "elven", "linen")],
        });
        Assert.True(item.IsBow);
        var rarity = PartModelPaths.Rarity(item.Rarity);
        var figure = ItemFigures.Weapon(Tables, item, "socket.hand.R", ItemFigureTests.Table);
        Assert.Equal($"models/test/weapon-parts/crossbow/heft/boreal-bolt/{rarity}", figure.Model);
        Assert.Equal(
        [
            ($"models/test/weapon-parts/crossbow/mechanism/dwarven/{rarity}", "join.guard"), ($"models/test/weapon-parts/crossbow/strong-string/elven/{rarity}", "join.string"),
            ("models/test/weapon-parts/crossbow/bolt", "join.bolt"),
        ], figure.Parts.Select(p => (p.Model, p.Join)));
        Assert.Empty(figure.Follows);
        Assert.Equal(Slots(ItemPalettes.Part(Tables.Materials["oakwood"], Tables.Makers["roundtable"], Tables.Materials["iron"], "common")), Slots(figure.Parts[2].Palette));
        Assert.Contains("no model of the bolt (weapon-parts/crossbow/bolt)", Assert.Throws<ArgumentException>(() => ItemFigures.Weapon(Tables, item, "socket.hand.R",
            ItemFigureTests.Table with { Parts = name => name.EndsWith("/bolt", StringComparison.Ordinal) ? null : ItemFigureTests.Table.Parts(name) })).Message);
    }

    [Fact]
    public void TheClubsBodyIsItsMaterialsKind()
    {
        ForgeSpec Club(string material) => new()
        {
            Type = "club", Level = 10,
            Parts = [new ForgePart("staff-shaft", "outlaw", material), new ForgePart("pommel", "outlaw", "iron"), new ForgePart("short-handle", "outlaw", "oakwood")],
        };
        var wooden = Item(Club("driftwood"));
        var iron = Item(Club("scrap-metal"));
        Assert.EndsWith("-wood", ItemFigures.Weapon(Tables, wooden, "socket.hand.R", ItemFigureTests.Table).Model);
        Assert.EndsWith("-metal", ItemFigures.Weapon(Tables, iron, "socket.hand.R", ItemFigureTests.Table).Model);
        // Only the club's body: its pommel and handle by their shapes alone.
        Assert.All(ItemFigures.Weapon(Tables, iron, "socket.hand.R", ItemFigureTests.Table).Parts, p => Assert.Matches("/(common|uncommon|rare|epic|legendary)$", p.Model));
    }
}
