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
/// A forged armour's and shield's figures (GM3 step 18, batch 2a; <see cref="ItemFigures.Armour"/>,
/// <see cref="ItemFigures.Shield"/>, <see cref="ItemPalettes.Worn"/>): an armour is its type's garment by its main maker at
/// its rarity's step on the fit body, every piece in one palette of its parts, each part's slots <c>&lt;part&gt;/&lt;role&gt;</c>
/// by its own material and maker, a magic thread unlit (the user's Q192), the makers' design colours by their codes; a
/// shield its type's model by its maker with its face's kind; what the families haven't named. The game's data finds the
/// garments by their records.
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

    /// <summary>A stand-in table: two pieces for every garment, each part's model at <c>models/test/&lt;its name&gt;</c>.</summary>
    static readonly ItemModels Table = new(name => $"models/test/{name}", _ => null, name => [$"models/test/{name}/a", $"models/test/{name}/b"]);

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
        var design = palette.Slots.Keys.Where(k => !k.Contains('/')).Order(StringComparer.Ordinal).ToList();
        Assert.Equal(t.Makers.Values.SelectMany(m => (m.Tones ?? new Dictionary<string, ForgeTone>()).Keys.Where(k => ForgeToneRoles.Design.Contains(k)).Select(k => $"{m.Code}.{k}"))
            .Order(StringComparer.Ordinal), design);
        Assert.Equal(21, design.Count);
        Assert.Equal(new PaletteTone(Colors.LinearFromHex("#f0c860"), Colors.LinearFromHex("#a8782c"))
        {
            Band = 0.30f, Shine = new Shine(Colors.LinearFromHex("#fff2c0"), 0.40f, 0.40f),
        }, palette.Slots["dw.gold"]);
        Assert.Equal(new PaletteTone(Colors.LinearFromHex("#3f60b4"), Colors.LinearFromHex("#283f80")) { Band = 0.30f }, palette.Slots["rt.tabard"]);
        Assert.Equal(expected.Count + design.Count, palette.Slots.Count);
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
        // A light armour's garments are later art.
        var leather = Item(new ForgeSpec
        {
            Type = "leather-armor", Level = 10,
            Parts = [new ForgePart("shell", "roundtable", "boiled-leather"), new ForgePart("lining", "roundtable", "wool"), new ForgePart("fittings", "roundtable", "iron")],
        });
        using var data = GarmentFamilyTests.Data();
        var game = ItemModels.Of(data);
        Assert.Contains("no garment of the leather-armor by roundtable at common on human-male-average",
            Assert.Throws<ArgumentException>(() => ItemFigures.Armour(Tables, leather, "human-male-average", game)).Message);
        // An Outlaw shield is later art.
        var outlaw = Item(Kite("oakwood") with { Parts = [new ForgePart("face", "outlaw", "oakwood"), new ForgePart("rim", "outlaw", "iron"), new ForgePart("grip", "outlaw", "rawhide")] });
        Assert.Contains("no model of the kite-shield by outlaw at common", Assert.Throws<ArgumentException>(() => ItemFigures.Shield(Tables, outlaw, "socket.shield.L", game)).Message);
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
        Assert.Equal(data.Load<ForgeGarment>("models/garments/dwarven/human-female-strong/full-plate/rare").Pieces, pieces.Select(p => p.Model));
        Assert.All(pieces, p => Assert.StartsWith("models/garments/dwarven/human-female-strong/pieces/", p.Model));
        Assert.Equal("models/shields/kite-shield/roundtable/common-wood", ItemFigures.Shield(Tables, Item(Kite("oakwood")), "socket.shield.L", game).Model);
        Assert.Null(game.Garment!("garments/dwarven/human-female-strong/full-plate/mythic"));
        Assert.Null(game.Parts("shields/kite-shield/outlaw/common-wood"));
    }

    /// <summary>A garment's record lists a piece at least and each once (its check); with the game's data, each piece it
    /// lists is a model there (its references), and a packed garment checks clean.</summary>
    [Fact]
    public void AGarmentListsEachOfItsPiecesOnce()
    {
        Assert.Equal(["a garment has a piece at least (at $.pieces)"], RecordChecks.Check(new ForgeGarment()).Select(p => p.ToString()));
        Assert.Equal(["\"models/a\" is listed twice (at $.pieces[2])"],
            RecordChecks.Check(new ForgeGarment { Pieces = ["models/a", "models/b", "models/a"] }).Select(p => p.ToString()));
        using var data = GarmentFamilyTests.Data();
        var packed = data.Load<ForgeGarment>("models/garments/hellmade/human-male-slender/chainmail/legendary");
        // (The references looked up as the mod check looks them up: each piece the data holds, a model.)
        Assert.All(packed.Pieces, piece => Assert.True(data.IsRecord(piece), piece));
        var lookup = new ModCheck.KindLookup(packed.Pieces.ToDictionary(piece => piece, _ => "model", StringComparer.Ordinal));
        Assert.Empty(RecordChecks.Check(packed, data, lookup));
        const string nothing = "models/garments/hellmade/human-male-slender/pieces/nothing/here";
        Assert.Contains(nothing, Assert.Single(RecordChecks.Check(packed with { Pieces = [.. packed.Pieces, nothing] }, data, lookup)).Message);
    }
}
