using System.Numerics;
using Statventure.Animation;
using Statventure.Core;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Looks;
using Statventure.Game.Figures;
using Statventure.Graphics;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Render3D;
using Statventure.Scene;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// A forged part's palette (GM3 step 11; GM3-P11, GM3-P68, O3; <see cref="ItemPalettes"/>): step 9's rule over the stand-in
/// tones (<see cref="StandInTones"/>, step 9's own values): a metal's body with its highlight, its ground edge and its dark
/// channels, a wood's and a thread's derived edge and channels, a glowing metal's light, the maker's trim, stones (glowing
/// by the item's rarity), wrap, marks and dark ground, plain iron fittings; what the records don't tone left to the model; a
/// rune's glyph in its rune's colour at 0.6 of a rune's glow (Q84).
/// </summary>
public class ItemPaletteTests
{
    static ForgeTables Tables => StandInTones.Tables;

    static Vector3 Linear(string hex) => Colors.LinearFromHex(hex) is var c ? new(c.X, c.Y, c.Z) : default;

    static PaletteTone Tone(string lit, string shadow, float band = 0.30f, (string Colour, float Roughness, float Threshold)? shine = null, Vector3? glow = null) =>
        new(Colors.LinearFromHex(lit), Colors.LinearFromHex(shadow))
        {
            Band = band, Shine = shine is { } s ? new Shine(Colors.LinearFromHex(s.Colour), s.Roughness, s.Threshold) : null, Glow = glow,
        };

    static Palette Part(string material, string maker, string rarity) =>
        ItemPalettes.Part(Tables.Materials[material], Tables.Makers[maker], Tables.Materials[ItemPalettes.Iron], rarity);

    [Fact]
    public void AMetalPartIsItsMaterialsBodyEdgeAndChannelsWithItsMakersTrimStoneAndWrap()
    {
        // An iron guard by the Dwarven on a rare item (step 9's iron and Dwarven tones).
        var palette = Part("iron", "dwarven", "rare");
        Assert.True(palette.NewStyle);
        var body = Tone("#c3cad3", "#8690a6", shine: ("#eef3f8", 0.30f, 0.9f));
        var edge = Tone("#d9dfe6", "#9ea8bb", shine: ("#eef3f8", 0.30f, 0.9f));
        var trim = Tone("#dc9a52", "#96602e", shine: ("#ffe4b4", 0.40f, 0.40f));
        var wrap = Tone("#6e4c36", "#402b1f");
        var expected = new Dictionary<string, PaletteTone>
        {
            ["body"] = body, ["body.plain"] = Tone("#c3cad3", "#8690a6"), ["edge"] = edge,
            // Its channels its shadow darkened (step 9's 0.86 and 0.70).
            ["deep"] = Tone("#737c8f", "#5e6574"),
            ["metal"] = body, ["metal.edge"] = edge, ["steel"] = body, ["steel.edge"] = edge,
            ["inlay"] = trim, ["trim"] = trim, ["accent"] = Tone("#dc9a52", "#96602e"),
            // A rare item's stone doesn't glow (step 9's GEM_GLOW: epic 0.7, legendary 1).
            ["gem"] = Tone("#ea563c", "#98281c", 0.22f, ("#ffe9e2", 0.30f, 0.55f)),
            ["wrap"] = wrap, ["hold"] = wrap,
            ["rune"] = Tone("#ffc08c", "#ffc08c", glow: Linear("#ff6a3a")),
            ["dark"] = Tone("#3a2e2e", "#231a1c"), ["bloom"] = Tone("#ffffff", "#d8d8d8"),
        };
        Assert.Equal(expected.OrderBy(e => e.Key, StringComparer.Ordinal), palette.Slots.OrderBy(e => e.Key, StringComparer.Ordinal));
        Assert.All(palette.Slots.Keys, k => Assert.Contains(k, ItemPalettes.Roles));
        // The stone glows by the item's rarity, whatever the part's material's.
        Assert.Equal(Linear("#ff6a48") * 0.7f, Part("iron", "dwarven", "epic").Slots["gem"].Glow);
        Assert.Equal(Linear("#ff6a48"), Part("iron", "dwarven", "legendary").Slots["gem"].Glow);
        Assert.Null(Part("iron", "dwarven", "uncommon").Slots["gem"].Glow);
        Assert.Equal((0, 1, 2, 3, 4, 4, 4), (ItemPalettes.RarityStep("common"), ItemPalettes.RarityStep("uncommon"), ItemPalettes.RarityStep("rare"),
            ItemPalettes.RarityStep("epic"), ItemPalettes.RarityStep("legendary"), ItemPalettes.RarityStep("masterwork"), ItemPalettes.RarityStep("exotic")));
        Assert.Throws<ArgumentException>(() => ItemPalettes.RarityStep("mythic"));
    }

    [Fact]
    public void AWoodenPartsGripIsItsWoodAThreadsTheMakersWrap()
    {
        // An oak handle by Roundtable: its body, an edge toward white (0.22) and its shadow toward its lit (0.35), its
        // channels darker (0.92, 0.72); its grip its own wood; its metal plain iron.
        var oak = Part("oakwood", "roundtable", "common");
        var body = Tone("#a8774a", "#6e4a30");
        Assert.Equal(body, oak.Slots["body"]);
        Assert.Equal(body, oak.Slots["body.plain"]);
        Assert.Equal(Tone("#bb9572", "#825a39"), oak.Slots["edge"]);
        Assert.Equal(Tone("#65442c", "#4f3523"), oak.Slots["deep"]);
        Assert.Equal(body, oak.Slots["hold"]);
        Assert.Equal(Tone("#c3cad3", "#8690a6", shine: ("#eef3f8", 0.30f, 0.9f)), oak.Slots["metal"]);
        Assert.Equal(oak.Slots["steel.edge"], oak.Slots["metal.edge"]);
        Assert.Equal(Tone("#7d5338", "#4f3226"), oak.Slots["wrap"]);
        // Roundtable's marks are its stone's light (it has no rune tone): the stone's highlight glowing in its glow.
        Assert.Equal(Tone("#eaf3ff", "#eaf3ff", glow: Linear("#7fb0ff")), oak.Slots["rune"]);
        // A wool string by the Elven: gripped by the Elven wrap; its accent and petals the Elven's own.
        var wool = Part("wool", "elven", "common");
        Assert.Equal(Tone("#e6dcc0", "#b0a488"), wool.Slots["body"]);
        Assert.Equal(Tone("#ece4ce", "#c3b89c"), wool.Slots["edge"]);
        Assert.Equal(Tone("#7a8c48", "#4c5a2c"), wool.Slots["hold"]);
        Assert.Equal(Tone("#93d46c", "#4d8a42"), wool.Slots["accent"]);
        Assert.Equal(Tone("#fdfff2", "#cfe3b4"), wool.Slots["bloom"]);
        Assert.Equal(Tone("#e4ff9c", "#e4ff9c", glow: Linear("#74ff52")), wool.Slots["rune"]);
    }

    [Fact]
    public void AGlowingMetalLightsItsChannelsAndInlays()
    {
        var vulcan = Part("vulcan-alloy", "roundtable", "legendary");
        var light = Tone("#ffe08a", "#ffe08a", glow: Linear("#ff8a3d"));
        Assert.Equal(light, vulcan.Slots["deep"]);
        Assert.Equal(light, vulcan.Slots["inlay"]);
        Assert.Equal(Tone("#e9824c", "#a8462c", shine: ("#ffe0b4", 0.30f, 0.9f)), vulcan.Slots["body"]);
        // The trim stays the maker's.
        Assert.Equal(Tone("#f0cb68", "#b8843a", shine: ("#fff4c6", 0.40f, 0.40f)), vulcan.Slots["trim"]);
    }

    /// <summary>
    /// A magic string glows (the user's Q148 of 2026-12-13, "They glow"): a thread's body, when its material has a glow, in
    /// the glow's colour at its strength (the game's six magic strings: their old glow colour at 0.8); its edge and
    /// channels don't; a plain string has no glow. The thread's own tones are step 13's cloths' (the user's Q191 of
    /// 2026-12-14). Only a string glows (Q192): the same thread worn, an armour's lining, is unlit.
    /// </summary>
    [Fact]
    public void AMagicStringsBodyGlows()
    {
        var game = PartFamilyTests.Game;
        var magithread = ItemPalettes.Part(game.Materials["magithread"], game.Makers["elven"], game.Materials[ItemPalettes.Iron], "rare");
        var body = Tone("#8ec4ff", "#3f78c0", glow: Linear("#8fd0ff") * 0.8f);
        Assert.Equal(body with { Glow = null }, ItemPalettes.Part(game.Materials["magithread"], game.Makers["elven"], game.Materials[ItemPalettes.Iron], "rare", threadGlows: false).Slots["body"]);
        Assert.Equal(body, magithread.Slots["body"]);
        Assert.Equal(body, magithread.Slots["body.plain"]);
        Assert.Null(magithread.Slots["edge"].Glow);
        Assert.Null(magithread.Slots["deep"].Glow);
        Assert.Null(ItemPalettes.Part(game.Materials["linen"], game.Makers["elven"], null, "rare").Slots["body"].Glow);
        // A metal's glow stays its channels' and inlays'.
        Assert.Null(ItemPalettes.Part(game.Materials["exium"], game.Makers["elven"], null, "rare").Slots["body"].Glow);
        // The game's strings that glow, and how.
        var glowing = game.Materials.Where(m => m.Value.Tones is { Kind: "thread", Glow: not null }).ToDictionary(m => m.Key, m => (m.Value.Tones!.Glow!.Glow, m.Value.Tones.Glow.Strength));
        Assert.Equal(new Dictionary<string, (string?, double)>
        {
            ["dragonvein"] = ("#ff6a4a", 0.8), ["gold-vulcan-thread"] = ("#ffb050", 0.8), ["magithread"] = ("#8fd0ff", 0.8),
            ["voidthread"] = ("#a07aff", 0.8), ["woven-mana"] = ("#7fc0ff", 0.8), ["woven-starlight"] = ("#fff4c8", 0.8),
        }.OrderBy(g => g.Key, StringComparer.Ordinal), glowing.OrderBy(g => g.Key, StringComparer.Ordinal));
        // A glow without a colour lights nothing.
        var colourless = game.Materials["magithread"] with { Tones = game.Materials["magithread"].Tones! with { Glow = new ForgeTone { Lit = "#8fd0ff", Shadow = "#8fd0ff" } } };
        Assert.Null(ItemPalettes.Part(colourless, null, null, "rare").Slots["body"].Glow);
    }

    /// <summary>
    /// What the records don't tone (a mod's material or maker without tones) keeps its model's colours: a material and a
    /// maker with no tones give no slots, but the iron fittings' when iron has tones; nothing at all with none. The game's
    /// own records tone them since step 18 (step 9's values: the stand-ins' own).
    /// </summary>
    [Fact]
    public void WhatTheRecordsDontToneIsLeftToTheModel()
    {
        var untoned = ItemPalettes.Part(Tables.Materials["mythilium"] with { Tones = null }, Tables.Makers["hellmade"] with { Tones = null }, Tables.Materials[ItemPalettes.Iron], "masterwork");
        Assert.Equal(["metal", "metal.edge", "steel", "steel.edge"], untoned.Slots.Keys.Order(StringComparer.Ordinal));
        Assert.Empty(ItemPalettes.Part(Tables.Materials["mythilium"] with { Tones = null }, Tables.Makers["hellmade"] with { Tones = null }, null, "rare").Slots);
        Assert.Empty(ItemPalettes.Part(null, null, null, "rare").Slots);
        using var data = new VirtualFileSystem([Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data"))]);
        var game = ForgeTables.Load(data);
        Assert.Equal(ItemPalettes.Part(Tables.Materials["steel"], Tables.Makers["roundtable"], Tables.Materials[ItemPalettes.Iron], "legendary").Slots.OrderBy(s => s.Key, StringComparer.Ordinal),
            ItemPalettes.Part(game.Materials["steel"], game.Makers["roundtable"], game.Materials[ItemPalettes.Iron], "legendary").Slots.OrderBy(s => s.Key, StringComparer.Ordinal));
        // A maker's tones without a material's: its own slots only.
        var maker = ItemPalettes.Part(null, Tables.Makers["elven"], null, "rare");
        Assert.DoesNotContain("body", maker.Slots.Keys);
        Assert.Contains("trim", maker.Slots.Keys);
    }

    [Fact]
    public void AGlyphGlowsInItsRunesColourAtSixTenthsOfARunesGlow()
    {
        Assert.Equal(0.6f, ItemPalettes.GlyphGlow);
        foreach (var (id, colour) in new[] { ("cinder", "#ff8a4a"), ("humidity", "#5ab4ff"), ("accel", "#9fd8ff"), ("empower", "#ffd47a") })
        {
            var palette = ItemPalettes.Glyph(Tables.Runes[id]);
            Assert.True(palette.NewStyle);
            Assert.Equal(["rune"], palette.Slots.Keys);
            Assert.Equal(Tone(colour, colour, glow: Linear(colour) * 0.6f), palette.Slots["rune"]);
        }
        Assert.Equal(Linear("#123456") * 0.6f, ItemPalettes.Glyph(Tables.Runes["cinder"] with { Glow = "#123456" }).Slots["rune"].Glow);
    }
}

/// <summary>
/// A forged weapon's figure (GM3 steps 11 and 18; <see cref="ItemFigures"/>): its main part on the socket, each other part's
/// model the families' for its shape and maker on the weapon type at the item's rarity (O3, <see cref="PartModelPaths"/>),
/// joined at the main part's point of its role, each in its own material's palette; its runes' glyphs on <c>rune.1</c>,
/// <c>rune.2</c>, a rune without a glyph left out; a bow's nock following the other hand in <c>hold-bow</c> and in
/// <c>bow</c> until <c>shoot</c>, its arrow (its limbs' maker's, Q59) on the nock aimed at the grip's rest (Q83); what the
/// table or the data hasn't, named.
/// </summary>
public class ItemFigureTests
{
    internal static ForgeRules Rules => new(StandInTones.Tables);

    /// <summary>A longsword of three parts by three makers: an Elven blade of the gold alloy, a Dwarven iron guard, a Roundtable oak handle; a fire and a scaling rune.</summary>
    internal static ForgeSpec Sword => new()
    {
        Type = "longsword", Level = 20,
        Parts = [new ForgePart("long-blade", "elven", "gold-manyullin-alloy"), new ForgePart("crossguard", "dwarven", "iron"), new ForgePart("short-handle", "roundtable", "oakwood")],
        Slots = 2, Runes = ["accel", "cinder"],
    };

    /// <summary>A longbow: Roundtable oak limbs, a Dwarven iron reinforcement, an Elven wool string.</summary>
    internal static ForgeSpec Bow => new()
    {
        Type = "longbow", Level = 20,
        Parts = [new ForgePart("long-limb", "roundtable", "oakwood"), new ForgePart("reinforcement", "dwarven", "iron"), new ForgePart("light-string", "elven", "wool")],
    };

    /// <summary>The stand-in table: every part's model at <c>models/test/&lt;its name&gt;</c>, each glyph's at <c>models/test/glyph/&lt;rune&gt;</c>.</summary>
    internal static readonly ItemModels Table = new(name => $"models/test/{name}", rune => $"models/test/glyph/{rune}");

    static ForgeWeaponItem Item(ForgeSpec spec) => Assert.IsType<ForgeWeaponItem>(Rules.BuildItem(spec));

    [Fact]
    public void AForgedSwordIsItsPartsByShapeMakerAndRarityEachInItsOwnMaterial()
    {
        var item = Item(Sword);
        Assert.Equal("rare", item.Rarity);
        var figure = ItemFigures.Weapon(StandInTones.Tables, item, "socket.hand.R", Table);
        // The blade on the socket; the guard and the handle at the blade's points of their roles, at the item's rarity (a
        // rare item's common iron guard is the rare guard, in iron: O3).
        Assert.Equal(("models/test/weapon-parts/longsword/long-blade/elven/rare", "socket.hand.R"), (figure.Model, figure.Socket));
        Assert.Equal(
        [
            ("models/test/weapon-parts/longsword/crossguard/dwarven/rare", "join.guard", 0), ("models/test/weapon-parts/longsword/short-handle/roundtable/rare", "join.handle", 0),
            ("models/test/glyph/accel", "rune.1", 0), ("models/test/glyph/cinder", "rune.2", 0),
        ], figure.Parts.Select(p => (p.Model, p.Join, p.On)));
        // Each part in its own material's palette by its own maker.
        static IEnumerable<KeyValuePair<string, PaletteTone>> Slots(Palette? p) => p!.Slots.OrderBy(s => s.Key, StringComparer.Ordinal);
        var tables = StandInTones.Tables;
        var iron = tables.Materials["iron"];
        Assert.Equal(Slots(ItemPalettes.Part(tables.Materials["gold-manyullin-alloy"], tables.Makers["elven"], iron, "rare")), Slots(figure.Palette));
        Assert.Equal(Slots(ItemPalettes.Part(iron, tables.Makers["dwarven"], iron, "rare")), Slots(figure.Parts[0].Palette));
        Assert.Equal(Slots(ItemPalettes.Part(tables.Materials["oakwood"], tables.Makers["roundtable"], iron, "rare")), Slots(figure.Parts[1].Palette));
        Assert.NotEqual(figure.Palette!.Slots["body"], figure.Parts[0].Palette!.Slots["body"]);
        // The glyphs each in their rune's colour.
        Assert.Equal(Slots(ItemPalettes.Glyph(tables.Runes["accel"])), Slots(figure.Parts[2].Palette));
        Assert.Equal(Slots(ItemPalettes.Glyph(tables.Runes["cinder"])), Slots(figure.Parts[3].Palette));
        Assert.Empty(figure.Follows);
        Assert.All(figure.Parts, p => Assert.False(p.WhileFollowed));
    }

    [Fact]
    public void ABowsNockFollowsTheDrawingHandAndItsArrowIsAimedAtTheGrip()
    {
        var item = Item(Bow);
        Assert.True(item.IsBow);
        var figure = ItemFigures.Weapon(StandInTones.Tables, item, "socket.hand.L", Table);
        Assert.Equal("models/test/weapon-parts/longbow/long-limb/roundtable/common", figure.Model);
        Assert.Equal(
        [
            ("models/test/weapon-parts/longbow/reinforcement/dwarven/common", "join.guard", 0), ("models/test/weapon-parts/longbow/light-string/elven/common", "join.string", 0),
            ("models/test/weapon-parts/arrow/roundtable", "nock", 2),
        ], figure.Parts.Select(p => (p.Model, p.Join, p.On)));
        var follow = Assert.Single(figure.Follows);
        Assert.Equal((2, "nock", "socket.hand.R"), (follow.Part, follow.Node, follow.Socket));
        Assert.Equal(new Dictionary<string, string?> { ["hold-bow"] = null, ["bow"] = "shoot" }, follow.Clips);
        var arrow = figure.Parts[2];
        Assert.True(arrow.WhileFollowed);
        Assert.Equal(new ItemAim(1, "rest", ItemAim.Along), arrow.Aim);
        // The arrow in its own colours: its maker's shaft wood (Roundtable's oak, Q59) by its maker, at common.
        var tables = StandInTones.Tables;
        Assert.Equal(ItemPalettes.Part(tables.Materials["oakwood"], tables.Makers["roundtable"], tables.Materials["iron"], "common").Slots.OrderBy(s => s.Key, StringComparer.Ordinal),
            arrow.Palette!.Slots.OrderBy(s => s.Key, StringComparer.Ordinal));
        // In the right hand it draws with the left; without an arrow model, no arrow.
        Assert.Equal("socket.hand.L", ItemFigures.Weapon(StandInTones.Tables, item, "socket.hand.R", Table).Follows.Single().Socket);
        var noArrow = Table with { Parts = name => name.StartsWith("weapon-parts/arrow/", StringComparison.Ordinal) ? null : Table.Parts(name) };
        Assert.Equal(2, ItemFigures.Weapon(StandInTones.Tables, item, "socket.hand.L", noArrow).Parts.Count);
    }

    [Fact]
    public void WhatTheTableOrTheDataHasntIsNamed()
    {
        var item = Item(Sword);
        var noGuard = Table with { Parts = name => name.Contains("/crossguard/", StringComparison.Ordinal) ? null : Table.Parts(name) };
        var refused = Assert.Throws<ArgumentException>(() => ItemFigures.Weapon(StandInTones.Tables, item, "socket.hand.R", noGuard));
        Assert.Contains("no model of the crossguard by dwarven at rare (weapon-parts/longsword/crossguard/dwarven/rare)", refused.Message);
        // A rune without a glyph is left out (the glyphs and their slots are step 19's), its slot's number kept for the next.
        var oneGlyph = ItemFigures.Weapon(StandInTones.Tables, item, "socket.hand.R", Table with { Glyph = r => r == "accel" ? null : $"models/test/glyph/{r}" });
        Assert.Equal([("models/test/glyph/cinder", "rune.2")], oneGlyph.Parts.Where(p => p.Join.StartsWith("rune.", StringComparison.Ordinal)).Select(p => (p.Model, p.Join)));
        Assert.Equal(2, ItemFigures.Weapon(StandInTones.Tables, item, "socket.hand.R", ItemModels.Game).Parts.Count);
        // A rune the tables haven't is named.
        Assert.Contains("no rune \"nothing\"", Assert.Throws<ArgumentException>(() =>
            ItemFigures.Weapon(StandInTones.Tables, item with { Forged = item.Forged! with { Spec = item.Forged.Spec with { Runes = ["nothing"] } } }, "socket.hand.R", Table)).Message);
        // A template has no parts.
        var template = Assert.IsType<ForgeWeaponItem>(Rules.BuildMasterworkTemplate("plasma-blade"));
        Assert.Throws<ArgumentException>(() => ItemFigures.Weapon(StandInTones.Tables, template, "socket.hand.R", Table));
    }
}

/// <summary>
/// Composite items on a hero's figure (GM3 step 11; Q82, GM3-P11, GM3-P13): its items at its race's size in the hand (the
/// hobbit's 0.773, a human's 1), a forged item's parts joined, each in its own palette, a bow's nock following the other
/// hand; a part joined at a point its model hasn't refuses the figure; the portraits frame the items as drawn.
/// </summary>
[Collection("GPU")]
public class CompositeFigureTests(GpuFixture gpu)
{
    static readonly FigureGear SampleGear = new()
    {
        Items = [new FigureItem("models/humanoid/gear/sword", "socket.hand.R"), new FigureItem("models/humanoid/gear/shield", "socket.shield.L")],
    };

    [Fact]
    public void AHerosItemsAreDrawnAtItsRacesSizeInTheHand()
    {
        using var folder = new ScratchFolder();
        using var data = AssemblyTests.Data(folder, gamesOwn: true);
        var looks = LookData.Load(data).Presets;
        foreach (var (preset, size) in new[] { ("human-male-1", 1f), ("hobbit-male-1", 0.773f), ("goliath-female-1", 1.162f), ("elf-female-2", 1.04f) })
        {
            Assert.Equal(size, (float)HeroFigure.Resolve(data, looks[preset].Look, SampleGear).ItemSize);
            using var figure = HeroFigure.Build(gpu.Device, data, looks[preset].Look, SampleGear);
            Assert.All(figure.Actor.Items, i => Assert.Equal(size, i.Scale));
            // The portraits frame the items as drawn: the sword's tip at its size from the grip.
            var points = Portraits.RestPoints(figure.Actor);
            var rest = figure.Actor.Model.Data.WorldMatrices();
            var lift = Matrix4x4.CreateTranslation(0, -figure.Actor.Ground, 0);
            var sword = figure.Actor.Items[0];
            Assert.Superset(sword.Model.Data.RestPoints(sword.Socket.ItemTransform(rest, lift, size)).ToHashSet(), points.ToHashSet());
        }
        // A look of a race the data hasn't, with no colours, builds at a human's size.
        var stranger = looks["human-male-1"].Look with { Race = "stranger", Colours = new Dictionary<string, string>() };
        Assert.Equal(1, HeroFigure.Resolve(data, stranger, SampleGear).ItemSize);
    }

    /// <summary>The engine's stand-in composite models (Tests/Statventure.Tests/Data/Models) written into a development folder at <c>models/test/&lt;name&gt;</c>.</summary>
    static VirtualFileSystem WithStandIns(ScratchFolder folder)
    {
        var models = Path.Combine(RaceOracle.Engine, "Tests", "Statventure.Tests", "Data", "Models");
        Directory.CreateDirectory(folder["dev/models/test"]);
        foreach (var name in new[] { "composite-blade", "composite-guard", "composite-handle", "composite-glyph", "composite-limbs", "composite-grip", "composite-string", "composite-arrow" })
            File.WriteAllText(folder[$"dev/models/test/{name}.json"], RecordSerializer.ToJson(ModelData.Load(Path.Combine(models, name + ".glb"))));
        Directory.CreateDirectory(folder["game/packs"]);
        foreach (var pack in Directory.GetFiles(TestPaths.Packs, "*.pak"))
            File.Copy(pack, Path.Combine(folder["game/packs"], Path.GetFileName(pack)));
        return new VirtualFileSystem(Application.DataMounts(new ApplicationOptions { DevelopmentFolder = folder["dev"] }, folder["game"], _ => null));
    }

    /// <summary>The stand-in table: the sword's and the bow's parts by their roles' stand-ins (a part's name's shape), the arrow's.</summary>
    static readonly ItemModels StandIns = new(name => name.Split('/') switch
    {
        [_, "arrow", _] => "models/test/composite-arrow",
        [_, _, var shape, ..] => shape switch
        {
            "long-blade" => "models/test/composite-blade", "crossguard" => "models/test/composite-guard", "short-handle" => "models/test/composite-handle",
            "long-limb" => "models/test/composite-limbs", "reinforcement" => "models/test/composite-grip", "light-string" => "models/test/composite-string",
            _ => null,
        },
        _ => null,
    }, _ => "models/test/composite-glyph");

    [Fact]
    public void AForgedItemsFigureIsBuiltWithItsPartsPalettesAndFollows()
    {
        using var folder = new ScratchFolder();
        using var data = WithStandIns(folder);
        var look = LookData.Load(data).Presets["human-male-1"].Look;
        var rules = ItemFigureTests.Rules;
        var sword = ItemFigures.Weapon(StandInTones.Tables, Assert.IsType<ForgeWeaponItem>(rules.BuildItem(ItemFigureTests.Sword)), "socket.hand.R", StandIns);
        var bow = ItemFigures.Weapon(StandInTones.Tables, Assert.IsType<ForgeWeaponItem>(rules.BuildItem(ItemFigureTests.Bow)), "socket.hand.L", StandIns);
        var gear = new FigureGear { Items = [sword, bow] };
        using var figure = HeroFigure.Build(gpu.Device, data, look, gear);
        var (blade, limbs) = (figure.Actor.Items[0], figure.Actor.Items[1]);
        Assert.Same(sword.Palette, blade.Palette);
        Assert.Equal(sword.Parts.Select(p => (p.Join, p.On, p.Palette)), blade.Parts.Select(p => (p.Join, p.On, p.Palette)));
        Assert.True(Is(blade.Model, "composite-blade") && Is(blade.Parts[0].Model, "composite-guard") && Is(blade.Parts[1].Model, "composite-handle")
            && Is(blade.Parts[2].Model, "composite-glyph") && Is(blade.Parts[3].Model, "composite-glyph"));
        Assert.True(Is(limbs.Model, "composite-limbs") && Is(limbs.Parts[0].Model, "composite-grip") && Is(limbs.Parts[1].Model, "composite-string")
            && Is(limbs.Parts[2].Model, "composite-arrow"));
        // The figure owns every part's model.
        Assert.All(blade.Parts.Concat(limbs.Parts), p => Assert.Contains(p.Model, figure.Models));
        var follow = Assert.Single(limbs.Follows);
        Assert.Equal((2, "nock", "socket.hand.R"), (follow.Part, follow.Node, figure.Skeleton.Model.Nodes[follow.Target.Node].Name));
        Assert.Equal(ItemFigures.Drawn, follow.Clips);
        Assert.Equal((true, new ItemAim(1, "rest", ItemAim.Along)), (limbs.Parts[2].WhileFollowed, limbs.Parts[2].Aim));
        // Drawn: the guard where the blade's join.guard puts it.
        figure.Actor.Refresh(1 / 60.0);
        var placed = figure.Actor.PlaceItem(0);
        var join = blade.Model.Data.Nodes.Select((n, i) => (n, i)).Single(x => x.n.Name == "join.guard").i;
        Assert.True(Vector3.Distance((blade.Model.Data.WorldMatrices()[join] * placed.Transforms[0]).Translation, placed.Transforms[1].Translation) < 1e-6f);
        // A part joined at a point its model hasn't refuses the figure, and nothing is left made.
        var wrong = sword with { Parts = [sword.Parts[0] with { Join = "join.pommel" }] };
        Assert.Throws<ArgumentException>(() => HeroFigure.Build(gpu.Device, data, look, new FigureGear { Items = [wrong] }));
        // A part whose model the data hasn't: the plan's refusal names it.
        var missing = sword with { Parts = [sword.Parts[0] with { Model = "models/test/nothing" }] };
        var refused = Assert.Throws<LookRefusedException>(() => HeroFigure.Resolve(data, look, new FigureGear { Items = [missing] }));
        Assert.Equal(["a part of the item on socket.hand.R: no model \"models/test/nothing\""], refused.Problems);
    }

    /// <summary>The engine's stand-in model of that name, read from its file.</summary>
    static ModelData StandIn(string name) => ModelData.Load(Path.Combine(RaceOracle.Engine, "Tests", "Statventure.Tests", "Data", "Models", name + ".glb"));

    /// <summary>Whether <paramref name="model"/> is the stand-in <paramref name="name"/> (its nodes', by name).</summary>
    static bool Is(Model model, string name) => model.Data.Nodes.Select(n => n.Name).SequenceEqual(StandIn(name).Nodes.Select(n => n.Name));
}
