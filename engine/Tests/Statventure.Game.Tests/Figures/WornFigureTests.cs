using System.Numerics;
using Statventure.Game.Data.Forge;
using Statventure.Game.Figures;
using Statventure.Graphics;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Render3D;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// A forged armour's, clothing's and shield's figures (GM3 step 18, batches 2a to 2c; <see cref="ItemFigures.Armour"/>,
/// <see cref="ItemFigures.Shield"/>, <see cref="ItemPalettes.Worn"/>): an armour is its type's garment by its main maker at
/// its rarity's step on the fit body, every piece in the palette of its parts, each part's slots
/// <c>&lt;part&gt;/&lt;role&gt;</c> by its own material and maker, a magic thread unlit (the user's Q192), the makers' design
/// colours by their codes, a piece whose model another garment wore first in the slots its garment names for it (the
/// user's Q276); the light armour's own slots; clothing's garment by its trim's kind and its hood, its plain iron and its
/// makers' colours; a shield its type's model by its maker with its face's kind; what the families haven't named. The game's data finds the garments by their records.
/// </summary>
public class WornFigureTests
{
    static ForgeTables Tables => PartFamilyTests.Game;

    static ForgeRules Rules => new(Tables);

    /// <summary>A Dwarven full plate of blacksteel with a Roundtable magithread lining and Church of Talos iron fittings.</summary>
    static ForgeSpec Plate => new()
    {
        Type = "full-plate", Level = 30,
        Parts = [new ForgePart("plates", "dwarven", "blacksteel"), new ForgePart("lining", "roundtable", "magithread"), new ForgePart("fittings", "church-of-talos", "iron")],
    };

    /// <summary>A Roundtable kite shield of the given face, with an iron rim and a boiled leather grip.</summary>
    static ForgeSpec Kite(string face) => new()
    {
        Type = "kite-shield", Level = 30,
        Parts = [new ForgePart("face", "roundtable", face), new ForgePart("rim", "roundtable", "iron"), new ForgePart("grip", "roundtable", "boiled-leather")],
    };

    /// <summary>A Vampiric brigandine with an Outlaw lining and fittings of the given materials.</summary>
    static ForgeSpec Brigandine(string shell, string lining, string fittings) => new()
    {
        Type = "brigandine", Level = 30,
        Parts = [new ForgePart("shell", "vampiric", shell), new ForgePart("lining", "outlaw", lining), new ForgePart("fittings", "outlaw", fittings)],
    };

    /// <summary>A stand-in table: two pieces for every garment, each part's model at <c>models/test/&lt;its name&gt;</c>.</summary>
    static readonly ItemModels Table = new(name => $"models/test/{name}", _ => null,
        name => new ForgeGarment { Pieces = [Piece($"models/test/{name}/a"), Piece($"models/test/{name}/b")] });

    static ForgeGarmentPiece Piece(string model, params (string Slot, string Colour)[] slots) =>
        new() { Model = model, Slots = slots.Length == 0 ? null : slots.ToDictionary(s => s.Slot, s => s.Colour, StringComparer.Ordinal) };

    static ForgeArmorItem Item(ForgeSpec spec) => Assert.IsType<ForgeArmorItem>(Rules.BuildArmorItem(spec));

    static IEnumerable<KeyValuePair<string, PaletteTone>> Prefixed(Palette palette, string part) =>
        palette.Slots.Select(s => KeyValuePair.Create($"{part}/{s.Key}", s.Value));

    [Fact]
    public void AnArmourIsItsGarmentOnTheBodyInItsPartsPalettes()
    {
        var item = Item(Plate);
        Assert.Equal("rare", item.Rarity);
        var pieces = ItemFigures.Armour(Tables, item, "human-female-strong", Table);
        Assert.Equal(["models/test/garments/dwarven/human-female-strong/full-plate/rare/a", "models/test/garments/dwarven/human-female-strong/full-plate/rare/b"],
            pieces.Select(p => p.Model));
        var palette = pieces[0].Palette;
        Assert.Same(palette, pieces[1].Palette);
        Assert.True(palette.NewStyle);
        var t = Tables;
        var iron = t.Materials[ItemPalettes.Iron];
        // Each part's slots by its own material and maker; the lining's magic thread unlit (Q192).
        var expected = Prefixed(ItemPalettes.Part(t.Materials["blacksteel"], t.Makers["dwarven"], iron, "rare"), "plates")
            .Concat(Prefixed(ItemPalettes.Part(t.Materials["magithread"], t.Makers["roundtable"], iron, "rare", threadGlows: false), "lining"))
            .Concat(Prefixed(ItemPalettes.Part(iron, t.Makers["church-of-talos"], iron, "rare"), "fittings"))
            .ToDictionary(s => s.Key, s => s.Value);
        Assert.All(expected, s => Assert.Equal(s.Value, palette.Slots[s.Key]));
        Assert.Null(palette.Slots["lining/body"].Glow);
        Assert.NotNull(ItemPalettes.Part(t.Materials["magithread"], t.Makers["roundtable"], iron, "rare").Slots["body"].Glow);
        Assert.Equal(Colors.LinearFromHex("#8ec4ff"), palette.Slots["lining/body"].Lit);
        // Every maker's design colours, by its code; the Dwarven gold with its highlight.
        var design = palette.Slots.Keys.Where(k => !k.Contains('/') && !ItemPalettes.WornFrame.ContainsKey(k)).Order(StringComparer.Ordinal).ToList();
        Assert.Equal(t.Makers.Values.SelectMany(m => (m.Tones ?? new Dictionary<string, ForgeTone>()).Keys.Where(k => ForgeToneRoles.Design.Contains(k)).Select(k => $"{m.Code}.{k}"))
            .Order(StringComparer.Ordinal), design);
        Assert.Equal(21 + 33 + 33 + 9 + 21 + 14, design.Count);      // (+ the armour remakes' 14, Q322–Q338)
        Assert.Equal(new PaletteTone(Colors.LinearFromHex("#f0c860"), Colors.LinearFromHex("#a8782c"))
        {
            Band = 0.30f, Shine = new Shine(Colors.LinearFromHex("#fff2c0"), 0.40f, 0.40f),
        }, palette.Slots["dw.gold"]);
        Assert.Equal(new PaletteTone(Colors.LinearFromHex("#3f60b4"), Colors.LinearFromHex("#283f80")) { Band = 0.30f }, palette.Slots["rt.tabard"]);
        // Each part's straps and keels, and the worn pieces' own four, on every armour (no heavy piece has them).
        Assert.Equal(expected.Count + 3 * ItemPalettes.WornRoles.Count + design.Count + ItemPalettes.WornFrame.Count, palette.Slots.Count);
        // A design colour that glows (none of step 13's does) glows at its strength.
        var lit = t.Makers["hearthforge"] with
        {
            Tones = new Dictionary<string, ForgeTone>(t.Makers["hearthforge"].Tones!) { ["core"] = new() { Lit = "#ffe2a4", Shadow = "#e9b266", Glow = "#ff8040", Strength = 0.5 } },
        };
        Assert.Equal(new Vector3(Colors.LinearFromHex("#ff8040").X, Colors.LinearFromHex("#ff8040").Y, Colors.LinearFromHex("#ff8040").Z) * 0.5f, ItemPalettes.Worn([], [lit], iron, "rare").Slots["hf.core"].Glow);
        Assert.Null(palette.Slots["hf.core"].Glow);
        // An exotic masterwork's is the legendary step's.
        Assert.Equal("garments/abyss/human-male-slender/chainmail/legendary", PartModelPaths.Garment("chainmail", "abyss", "exotic", "human-male-slender"));
    }

    /// <summary>
    /// The light armour's slots (batch 2b): a strap the fittings' material, or plain brown leather where they are metal; a keel
    /// the shell's body toward its shadow, or its dark channels where it isn't a metal; the boots' leather and the stitching
    /// whatever the armour is made of; a design colour that is a metal with a metal's small hard highlight, another's that
    /// shines a trim's, a glossed one's a smaller highlight still. The colours are step 13's (<c>light13.py</c>,
    /// <c>ablt13.py</c>, the makers' modules and their remakes).
    /// </summary>
    [Fact]
    public void ALightArmourHasItsStrapsKeelsAndItsMakersMetals()
    {
        static PaletteTone Plain(string lit, string shadow) => new(Colors.LinearFromHex(lit), Colors.LinearFromHex(shadow)) { Band = 0.30f };
        static PaletteTone Shining(string lit, string shadow, string shine, float roughness, float threshold) =>
            Plain(lit, shadow) with { Shine = new Shine(Colors.LinearFromHex(shine), roughness, threshold) };
        Palette Of(ForgeSpec spec) => ItemFigures.Armour(Tables, Item(spec), "human-male-average", Table)[0].Palette;
        var metal = Of(Brigandine("iron", "wool", "iron"));
        Assert.Equal(Plain("#6a442c", "#3a2418"), metal.Slots["fittings/strap"]);
        // (Iron 0.55 of the way to its shadow; its shadow at 0.84: step 13's keel.)
        var iron = Tables.Materials["iron"].Tones!.Body;
        Assert.Equal(Plain(ItemPalettes.Toward(iron.Lit, iron.Shadow, 0.55), ItemPalettes.Scaled(iron.Shadow, 0.84)), metal.Slots["shell/keel"]);
        Assert.Null(metal.Slots["shell/keel"].Shine);
        Assert.NotNull(metal.Slots["shell/body"].Shine);
        var leather = Of(Brigandine("iron", "magithread", "boiled-leather") with
        {
            Type = "leather-armor", Parts = [new ForgePart("shell", "vampiric", "drakehide"), new ForgePart("lining", "outlaw", "magithread"), new ForgePart("fittings", "outlaw", "boiled-leather")],
        });
        Assert.Equal(Plain("#82563a", "#4f3020"), leather.Slots["fittings/strap"]);
        Assert.Equal(leather.Slots["fittings/body"], leather.Slots["fittings/strap"]);
        Assert.Equal(leather.Slots["shell/deep"], leather.Slots["shell/keel"]);
        Assert.NotEqual(leather.Slots["shell/body"], leather.Slots["shell/keel"]);
        Assert.Null(leather.Slots["lining/strap"].Glow);
        // A leather shell's metal fittings are plain iron (the palette's `metal`).
        Assert.Equal(metal.Slots["shell/body"], leather.Slots["shell/metal"]);
        foreach (var palette in new[] { metal, leather })
        {
            Assert.Equal(Plain("#6e4a33", "#3b2519"), palette.Slots["lt.boot"]);
            Assert.Equal(Plain("#eadfc4", "#b4a688"), palette.Slots["lt.stitch"]);
            Assert.Equal(Shining("#4b454d", "#221e24", "#88828e", 0.30f, 0.9f), palette.Slots["vp.iron"]);
            Assert.Equal(Shining("#625b66", "#2b262e", "#bdb6c2", 0.30f, 0.9f), palette.Slots["vp.vine"]);
            Assert.Equal(Shining("#e3303f", "#8e1424", "#ffd6dc", 0.30f, 0.9f), palette.Slots["vp.rose-glass"]);
            Assert.Equal(Shining("#6b646d", "#39343b", "#c2bcc6", 0.30f, 0.9f), palette.Slots["vp.iron-edge"]);
            Assert.Equal(Shining("#c3c7cc", "#7e848d", "#f2f4f6", 0.30f, 0.9f), palette.Slots["ol.scrap-a"]);
            Assert.Equal(Shining("#8f969f", "#585e67", "#d8dde2", 0.30f, 0.9f), palette.Slots["ol.scrap-c"]);
            Assert.Equal(Shining("#eef1f5", "#9ba4b1", "#ffffff", 0.40f, 0.40f), palette.Slots["el.silver"]);
            Assert.Equal(Plain("#4f1f2a", "#260b12"), palette.Slots["vp.leather"]);
            Assert.Equal(Plain("#c2ccb9", "#8a9784"), palette.Slots["el.cover"]);
            Assert.Equal(Plain("#e3e5e7", "#9ba2ab"), palette.Slots["bb.fur"]);
        }
        // The makers' design colours that shine are the metals and the three trims (the Institute's silver is a metal, Elven's
        // not; Hellmade's gold buttons a trim's, its rubies a metal's).
        Assert.Equal(Shining("#f0c860", "#a8782c", "#fff2c0", 0.40f, 0.40f), ItemFigures.Armour(Tables, Item(Brigandine("iron", "wool", "iron")), "human-male-average", Table)[0].Palette.Slots["hm.button"]);
        Assert.Equal(Shining("#d81e3c", "#7a0c1e", "#ffd6dc", 0.30f, 0.9f), ItemFigures.Armour(Tables, Item(Brigandine("iron", "wool", "iron")), "human-male-average", Table)[0].Palette.Slots["hm.ruby"]);
        // The armour remakes' (Q322–Q338): Outlaw's glass vials, the Vampiric corset's cord and its heels glossed (step 13's
        // 0.25, smaller than a metal's), Outlaw's bronze lame a metal's; Hearthforge's work clothes, Outlaw's corks and leg
        // wraps and the corset's busk plain.
        var remade = ItemFigures.Armour(Tables, Item(Brigandine("iron", "wool", "iron")), "human-male-average", Table)[0].Palette;
        Assert.Equal(Shining("#7fae8a", "#4a6f55", "#e6f3ea", 0.25f, 0.9f), remade.Slots["ol.vial-green"]);
        Assert.Equal(Shining("#c99a52", "#87622d", "#f6e6c6", 0.25f, 0.9f), remade.Slots["ol.vial-amber"]);
        Assert.Equal(Shining("#b3243d", "#5e0b1c", "#ff9aa9", 0.25f, 0.9f), remade.Slots["vp.lacing-cord"]);
        Assert.Equal(Shining("#8f1a30", "#520c19", "#e0707f", 0.25f, 0.9f), remade.Slots["vp.heel-shine"]);
        Assert.Equal(Shining("#b48d58", "#77592f", "#f1dcb4", 0.30f, 0.9f), remade.Slots["ol.bronze"]);
        Assert.Equal(Plain("#a9875f", "#6e5538"), remade.Slots["ol.cork"]);
        Assert.Equal(Plain("#a39780", "#6b6150"), remade.Slots["ol.leg-wrap"]);
        Assert.Equal(Plain("#2a1015", "#120508"), remade.Slots["vp.busk"]);
        Assert.Equal(Plain("#5e5a57", "#2f2c2b"), remade.Slots["hf.shirt"]);
        Assert.Equal(Plain("#45413f", "#211f1e"), remade.Slots["hf.shirt-seam"]);
        Assert.Equal(Plain("#3f3631", "#1d1815"), remade.Slots["hf.trousers"]);
        Assert.Equal(Plain("#7a4e31", "#40281a"), remade.Slots["hf.leather"]);
        Assert.Equal(Plain("#583720", "#2b1a0f"), remade.Slots["hf.leather-dark"]);
        Assert.Equal(Plain("#2e2119", "#140e0a"), remade.Slots["hf.lace"]);
        Assert.Equal(ForgeToneRoles.DesignMetals.Where(name => name != "im.silver").Concat(ForgeToneRoles.DesignGloss).Concat(["gold", "silver", "button"]).Order(StringComparer.Ordinal),
            Tables.Makers.Values.SelectMany(m => (m.Tones ?? new Dictionary<string, ForgeTone>()).Where(tone => ForgeToneRoles.Design.Contains(tone.Key) && tone.Value.Shine is not null)
                .Select(tone => tone.Key)).Distinct().Order(StringComparer.Ordinal));
    }

    /// <summary>A Boreal Bolt coat of wool with an Outlaw lining and a Church of Talos trim of the given material.</summary>
    static ForgeSpec Coat(string trim) => new()
    {
        Type = "coat", Level = 30,
        Parts = [new ForgePart("weave", "boreal-bolt", "wool"), new ForgePart("lining", "outlaw", "linen"), new ForgePart("trim", "church-of-talos", trim)],
    };

    /// <summary>
    /// Clothing (batch 2c) is the garment of its type by its main maker at its rarity's step on the body by its trim's kind (a
    /// metal trim has its braid, the user's Q208) and its hood, down (the item's own pictures, Q203) or up (Q201); armour, which
    /// has neither, is the same garment whatever the hood. Its buckle is plain iron and its strap plain brown leather, as no part
    /// of it is (step 13's <c>cloth13.py</c>), the soft shoes the clothing's own (Q205); the new design colours are step 13's,
    /// the Institute's silver with a metal's highlight where Elven's has a trim's.
    /// </summary>
    [Fact]
    public void ClothingIsItsGarmentByItsTrimsKindAndItsHood()
    {
        string Name(ForgeArmorItem item, bool up) => ItemFigures.Armour(Tables, item, "human-female-average", Table, up)[0].Model;
        var (fabric, metal) = (Item(Coat("golden-thread")) with { Rarity = "rare" }, Item(Coat("damascus-steel")) with { Rarity = "uncommon" });
        Assert.Equal("models/test/garments/boreal-bolt/human-female-average/coat/rare-fabric/a", Name(fabric, false));
        Assert.Equal("models/test/garments/boreal-bolt/human-female-average/coat/rare-fabric-hood-up/a", Name(fabric, true));
        Assert.Equal("models/test/garments/boreal-bolt/human-female-average/coat/uncommon-metal/a", Name(metal, false));
        Assert.Equal("models/test/garments/boreal-bolt/human-female-average/coat/uncommon-metal-hood-up/a", Name(metal, true));
        Assert.Equal(Name(fabric, false), ItemFigures.Armour(Tables, fabric, "human-female-average", Table)[0].Model);
        Assert.Equal("models/test/garments/dwarven/human-female-average/full-plate/rare/a", Name(Item(Plate), true));
        var palette = ItemFigures.Armour(Tables, metal, "human-female-average", Table)[0].Palette;
        static PaletteTone Plain(string lit, string shadow) => new(Colors.LinearFromHex(lit), Colors.LinearFromHex(shadow)) { Band = 0.30f };
        var iron = Tables.Materials["iron"].Tones!.Body;
        Assert.Equal(Plain(iron.Lit, iron.Shadow) with { Shine = new Shine(Colors.LinearFromHex(iron.Shine!), 0.30f, 0.9f) }, palette.Slots["weave/metal"]);
        Assert.Equal(ItemPalettes.Part(Tables.Materials["damascus-steel"], Tables.Makers["church-of-talos"], Tables.Materials["iron"], "uncommon").Slots["deep"], palette.Slots["trim/deep"]);
        Assert.Equal(Plain("#6a442c", "#3a2418"), palette.Slots["lt.strap"]);
        Assert.Equal(Plain("#5b4637", "#30241b"), palette.Slots["cl.shoe"]);
        Assert.Equal(Plain("#8d6543", "#593d27"), palette.Slots["bb.parka"]);
        Assert.Equal(Plain("#9a2428", "#5e1016"), palette.Slots["ct.mantle"]);
        Assert.Equal(Plain("#c3c8c9", "#9ba2a6"), palette.Slots["el.silk-fold"]);
        Assert.Equal(Plain("#b5301f", "#741a12"), palette.Slots["ol.paint"]);
        Assert.Equal(Plain("#e2e8f1", "#9ba7bb") with { Shine = new Shine(Colors.LinearFromHex("#ffffff"), 0.30f, 0.9f) }, palette.Slots["im.silver"]);
        Assert.Equal(Plain("#5f7fd0", "#33488c") with { Shine = new Shine(Colors.LinearFromHex("#dbe6ff"), 0.30f, 0.9f) }, palette.Slots["ol.glass"]);
        Assert.Equal(0.40f, palette.Slots["el.silver"].Shine!.Value.Roughness);
        // The body's pieces a garment hides are its record's (batch 2c): here the hood down's alone.
        var hiding = Table with
        {
            Garment = name => new ForgeGarment { Pieces = [Piece($"models/test/{name}/a")], Hides = name.EndsWith("-hood-up", StringComparison.Ordinal) ? [] : ["top", "shorts"] },
        };
        Assert.Equal(["top", "shorts"], ItemFigures.Worn(Tables, fabric, "human-female-average", hiding).Hides);
        Assert.Empty(ItemFigures.Worn(Tables, fabric, "human-female-average", hiding, hoodUp: true).Hides);
        Assert.Equal(ItemFigures.Armour(Tables, fabric, "human-female-average", hiding).Select(p => p.Model),
            ItemFigures.Worn(Tables, fabric, "human-female-average", hiding).Pieces.Select(p => p.Model));
    }

    /// <summary>
    /// A piece whose model another garment wore first takes its own garment's colours (the user's Q276): each slot the record
    /// names takes the tone of the slot it stands for, a swap both ways, any other its own name's; a slot standing for one the
    /// palette hasn't keeps the model's own colour; a piece with none has the armour's palette itself.
    /// </summary>
    [Fact]
    public void APieceOfAnothersModelTakesItsOwnGarmentsColours()
    {
        var models = Table with
        {
            Garment = name => new ForgeGarment
            {
                Pieces = [Piece("models/test/own"), Piece("models/test/lent", ("plates/edge", "plates/trim"), ("plates/trim", "plates/edge"), ("rt.tabard", "nobody's")),
                    Piece("models/test/lining", ("el.cover", "lining/body"))],
            },
        };
        var pieces = ItemFigures.Armour(Tables, Item(Plate), "human-female-strong", models);
        Assert.Equal(["models/test/own", "models/test/lent", "models/test/lining"], pieces.Select(p => p.Model));
        Assert.Empty(ItemFigures.Worn(Tables, Item(Plate), "human-female-strong", models).Hides);
        var palette = pieces[0].Palette;
        Assert.NotEqual(palette.Slots["plates/edge"], palette.Slots["plates/trim"]);
        var lent = pieces[1].Palette;
        Assert.True(lent.NewStyle);
        Assert.Equal(palette.Slots["plates/trim"], lent.Slots["plates/edge"]);
        Assert.Equal(palette.Slots["plates/edge"], lent.Slots["plates/trim"]);
        Assert.True(palette.Slots.ContainsKey("rt.tabard"));
        Assert.False(lent.Slots.ContainsKey("rt.tabard"));
        Assert.Equal(palette.Slots.Where(s => s.Key is not ("plates/edge" or "plates/trim" or "rt.tabard")).OrderBy(s => s.Key, StringComparer.Ordinal),
            lent.Slots.Where(s => s.Key is not ("plates/edge" or "plates/trim")).OrderBy(s => s.Key, StringComparer.Ordinal));
        Assert.Equal(palette.Slots["lining/body"], pieces[2].Palette.Slots["el.cover"]);
        Assert.Equal(palette.Slots["lining/body"], pieces[2].Palette.Slots["lining/body"]);
        Assert.Same(palette, ItemPalettes.Renamed(palette, null));
        Assert.Same(palette, ItemPalettes.Renamed(palette, new Dictionary<string, string>()));
        Assert.False(ItemPalettes.Renamed(new Palette(), new Dictionary<string, string> { ["a"] = "b" }).NewStyle);
    }

    [Fact]
    public void AShieldIsItsTypeByItsMakerWithItsFacesKind()
    {
        var wooden = Item(Kite("oakwood"));
        var figure = ItemFigures.Shield(Tables, wooden, "socket.shield.L", Table);
        Assert.Equal(("models/test/shields/kite-shield/roundtable/common-wood", "socket.shield.L"), (figure.Model, figure.Socket));
        Assert.Empty(figure.Parts);
        var t = Tables;
        var iron = t.Materials[ItemPalettes.Iron];
        Assert.Equal(ItemPalettes.Part(t.Materials["oakwood"], t.Makers["roundtable"], iron, "common").Slots["body"], figure.Palette!.Slots["face/body"]);
        Assert.Equal(ItemPalettes.Part(t.Materials["boiled-leather"], t.Makers["roundtable"], iron, "common", threadGlows: false).Slots["body"], figure.Palette.Slots["grip/body"]);
        Assert.Equal(Colors.LinearFromHex("#82563a"), figure.Palette.Slots["grip/body"].Lit);
        var metal = ItemFigures.Shield(Tables, Item(Kite("star-metal")), "socket.shield.L", Table);
        Assert.Equal("models/test/shields/kite-shield/roundtable/legendary-metal", metal.Model);
    }

    [Fact]
    public void WhatTheFamiliesHaventIsNamed()
    {
        // A maker's armour of a category it doesn't make has no garment.
        var leather = Item(new ForgeSpec
        {
            Type = "leather-armor", Level = 10,
            Parts = [new ForgePart("shell", "roundtable", "boiled-leather"), new ForgePart("lining", "roundtable", "wool"), new ForgePart("fittings", "roundtable", "iron")],
        });
        using var data = GarmentFamilyTests.Data();
        var game = ItemModels.Of(data);
        Assert.Contains("no garment of the leather-armor by roundtable at common on human-male-average",
            Assert.Throws<ArgumentException>(() => ItemFigures.Armour(Tables, leather, "human-male-average", game)).Message);
        // Dwarven makes no clothing, Elven no shields.
        var robe = Item(new ForgeSpec
        {
            Type = "robe", Level = 10,
            Parts = [new ForgePart("weave", "dwarven", "wool"), new ForgePart("lining", "dwarven", "linen"), new ForgePart("trim", "dwarven", "iron")],
        });
        Assert.Contains("no garment of the robe by dwarven at common on human-male-average (garments/dwarven/human-male-average/robe/common-metal)",
            Assert.Throws<ArgumentException>(() => ItemFigures.Armour(Tables, robe, "human-male-average", game)).Message);
        var elven = Item(Kite("oakwood") with { Parts = [new ForgePart("face", "elven", "oakwood"), new ForgePart("rim", "elven", "iron"), new ForgePart("grip", "elven", "rawhide")] });
        Assert.Contains("no model of the kite-shield by elven at common", Assert.Throws<ArgumentException>(() => ItemFigures.Shield(Tables, elven, "socket.shield.L", game)).Message);
        // A template has no parts; a body the family hasn't, no garments; a table without garments, none.
        Assert.Throws<ArgumentException>(() => ItemFigures.Armour(Tables, Item(Plate) with { Forged = null }, "human-female-strong", Table));
        Assert.Throws<ArgumentException>(() => ItemFigures.Shield(Tables, Item(Kite("iron")) with { Forged = null }, "socket.shield.L", Table));
        Assert.Throws<ArgumentException>(() => ItemFigures.Armour(Tables, Item(Plate), "elf-female-strong", game));
        Assert.Throws<ArgumentException>(() => ItemFigures.Armour(Tables, Item(Plate), "human-female-strong", ItemModels.Game));
        // A part the tables haven't.
        var odd = Item(Plate);
        odd = odd with { Forged = odd.Forged! with { Spec = odd.Forged.Spec with { Parts = [.. odd.Forged.Spec.Parts.Take(2), new ForgePart("nowhere", "nobody", "nothing")] } } };
        var message = Assert.Throws<ArgumentException>(() => ItemFigures.Armour(Tables, odd, "human-female-strong", Table)).Message;
        Assert.Contains("no armour part \"nowhere\"", message);
        Assert.Contains("no material \"nothing\"", message);
        Assert.Contains("no maker \"nobody\"", message);
    }

    /// <summary>The game's data gives a garment's pieces by its record (the pieces in its packs), the shields' and the weapons' models by their paths, and nothing for what isn't there.</summary>
    [Fact]
    public void TheGamesDataFindsEachGarmentsPieces()
    {
        using var data = GarmentFamilyTests.Data();
        var game = ItemModels.Of(data);
        var pieces = ItemFigures.Armour(Tables, Item(Plate), "human-female-strong", game);
        var record = data.Load<ForgeGarment>("models/garments/dwarven/human-female-strong/full-plate/rare");
        Assert.Equal(record.Pieces.Select(p => p.Model), pieces.Select(p => p.Model));
        Assert.All(pieces, p => Assert.Matches("^models/garments/[a-z-]+/human-female-strong/pieces/", p.Model));
        var palette = pieces.First(p => ReferenceEquals(p.Palette, pieces[0].Palette)).Palette;
        Assert.All(record.Pieces.Zip(pieces), p => Assert.Equal(ItemPalettes.Renamed(palette, p.First.Slots).Slots.OrderBy(s => s.Key, StringComparer.Ordinal),
            p.Second.Palette.Slots.OrderBy(s => s.Key, StringComparer.Ordinal)));
        Assert.Equal("models/shields/kite-shield/roundtable/common-wood", ItemFigures.Shield(Tables, Item(Kite("oakwood")), "socket.shield.L", game).Model);
        Assert.Null(game.Garment!("garments/dwarven/human-female-strong/full-plate/mythic"));
        Assert.Null(game.Parts("shields/kite-shield/elven/common-wood"));
    }

    /// <summary>A garment's record lists a piece at least and each model once, a piece's slots both named, each piece of the body
    /// it hides named once (their checks); with the game's data, each piece it lists is a model there (its references), and a
    /// packed garment checks clean.</summary>
    [Fact]
    public void AGarmentListsEachOfItsPiecesOnce()
    {
        Assert.Equal(["a garment has a piece at least (at $.pieces)"], RecordChecks.Check(new ForgeGarment()).Select(p => p.ToString()));
        Assert.Equal(["\"models/a\" is listed twice (at $.pieces[2].model)"],
            RecordChecks.Check(new ForgeGarment { Pieces = [Piece("models/a"), Piece("models/b"), Piece("models/a", ("plates/edge", "plates/trim"))] }).Select(p => p.ToString()));
        Assert.Equal(["a slot and the slot whose colour it takes are both named (at $.pieces[0].slots[\"\"])",
                "a slot and the slot whose colour it takes are both named (at $.pieces[0].slots[\"plates/edge\"])"],
            RecordChecks.Check(new ForgeGarment { Pieces = [Piece("models/a", ("", "plates/trim"), ("plates/edge", ""), ("plates/trim", "plates/edge"))] }).Select(p => p.ToString()));
        Assert.Equal(["a hidden piece of the body is named (at $.hides[1])", "\"top\" is hidden twice (at $.hides[3])"],
            RecordChecks.Check(new ForgeGarment { Pieces = [Piece("models/a")], Hides = ["top", "", "shorts", "top"] }).Select(p => p.ToString()));
        Assert.Empty(RecordChecks.Check(new ForgeGarment { Pieces = [Piece("models/a")], Hides = ["top", "shorts"] }));
        using var data = GarmentFamilyTests.Data();
        var packed = data.Load<ForgeGarment>("models/garments/hellmade/human-male-slender/chainmail/legendary");
        // (The references looked up as the mod check looks them up: each piece the data holds, a model.)
        Assert.All(packed.Pieces, piece => Assert.True(data.IsRecord(piece.Model), piece.Model));
        var lookup = new ModCheck.KindLookup(packed.Pieces.ToDictionary(piece => piece.Model, _ => "model", StringComparer.Ordinal));
        Assert.Empty(RecordChecks.Check(packed, data, lookup));
        const string nothing = "models/garments/hellmade/human-male-slender/pieces/nothing/here";
        Assert.Contains(nothing, Assert.Single(RecordChecks.Check(packed with { Pieces = [.. packed.Pieces, Piece(nothing)] }, data, lookup)).Message);
    }
}
