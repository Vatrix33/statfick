using Statventure.Records;

namespace Statventure.Game.Data.Forge;

/// <summary>
/// A stone a staff's jewel or a wand's gem is cut from (record <c>forge.stone</c>, the kind at <c>data/forge/stones</c>; FE's
/// <c>STONE_ROWS</c>, 140–154). Its tiers' values are code (Q9). Version 2 (GM3 step 18, GM3-P68's pattern) adds its cut and
/// tones (the manager's ruling of 2026-12-13).
/// </summary>
[Kind("Forge stone", ForgeNames.StonesFolder)]
[Help("A stone a staff's jewel or a wand's gem is cut from: its code in the forged ids, its element, the makers who cut it and how it looks.")]
[Record("forge.stone", 2)]
public sealed record ForgeStone
{
    [Field(1)] [Help("code: the stone's three letters in the forged ids (each stone's its own).")] public string Code { get; init; } = "";
    [Field(2)] [Help("name: the stone's name.")] public string Name { get; init; } = "";
    [Field(3)] [Help("element: the element of the spells it strengthens.")]
    [Choices("basic", "fire", "water", "earth", "wind", "lightning", "ice", "holy", "dark", "nature", "death", "blood")]
    public string Element { get; init; } = "basic";
    [Field(4)] [Help("makers: the makers who cut it, in this order.")] [References(typeof(ForgeMaker))]
    public IReadOnlyList<string> Makers { get; init; } = [];
    [Field(5)] [Help("Where the stone comes in the stones' list (STONE_ROWS' order): lower first, the same number by id. The forge reads them in this order when it picks one.")]
    public int Order { get; init; }

    /// <summary>Its cut and colours (GM3 step 18), or none: a jewel's or gem's figure needs them.</summary>
    [Field(6)] [Help("How a jewel or gem of it looks: its cut and its colours (not set: no figure shows it).")]
    public ForgeStoneTones? Tones { get; init; }

    /// <summary>Version 1 (GM3 step 3): no tones.</summary>
    [Record("forge.stone", 1)]
    public sealed record V1
    {
        [Field(1)] public string Code { get; init; } = "";
        [Field(2)] public string Name { get; init; } = "";
        [Field(3)] public string Element { get; init; } = "basic";
        [Field(4)] public IReadOnlyList<string> Makers { get; init; } = [];
        [Field(5)] public int Order { get; init; }

        /// <summary>Every field kept; no tones.</summary>
        public ForgeStone Upgrade() => new() { Code = Code, Name = Name, Element = Element, Makers = Makers, Order = Order };
    }

    /// <summary>Q10: the code three small letters, no two stones' the same (a staff's or wand's id names its stone by it).</summary>
    [Check]
    static void CodeIsItsOwn(ForgeStone stone, CheckContext check) =>
        ForgeNames.CheckCode(stone.Code, 3, "stone", check.Data is { } data ? ForgeTables.Read(data).Stones.Select(e => (e.Key, e.Value.Code)) : null, check);
}

/// <summary>
/// An ink a staff's or wand's inscription is written in (record <c>forge.ink</c>, the kind at <c>data/forge/inks</c>; FE's
/// <c>INK_ROWS</c>, 159–164): any inscription maker uses any ink (the old table names no makers). Version 2 (GM3 step 18,
/// GM3-P68's pattern) adds the colour its script glows in (the manager's ruling of 2026-12-13).
/// </summary>
[Kind("Forge ink", ForgeNames.InksFolder)]
[Help("An ink a staff's or wand's inscription is written in: its code in the forged ids, its element, its spell effects and the colour it glows in. Any inscription maker uses any ink.")]
[Record("forge.ink", 2)]
public sealed record ForgeInk
{
    [Field(1)] [Help("code: the ink's three letters in the forged ids (each ink's its own).")] public string Code { get; init; } = "";
    [Field(2)] [Help("name: the ink's name.")] public string Name { get; init; } = "";
    [Field(3)] [Help("element: the ink's element.")]
    [Choices("basic", "fire", "water", "earth", "wind", "lightning", "ice", "holy", "dark", "nature", "death", "blood")]
    public string Element { get; init; } = "basic";
    [Field(4)] [Help("effects: the inscription's spell effects.")] public IReadOnlyList<ForgeCasterEffect> Effects { get; init; } = [];
    [Field(5)] [Help("Where the ink comes in the inks' list (INK_ROWS' order): lower first, the same number by id. The forge reads them in this order when it picks one.")]
    public int Order { get; init; }

    /// <summary>
    /// The script's colour (GM3 step 18), or none: lit and in shadow its lighter core, glowing in the ink's colour at a
    /// strength the item's rarity scales (<c>ItemPalettes.InkGlow</c>).
    /// </summary>
    [Field(6)] [Help("The script's colour: its lighter core (lit and shadow) and the ink's glowing colour (not set: no figure shows it).")]
    public ForgeTone? Tones { get; init; }

    /// <summary>Version 1 (GM3 step 3): no tones.</summary>
    [Record("forge.ink", 1)]
    public sealed record V1
    {
        [Field(1)] public string Code { get; init; } = "";
        [Field(2)] public string Name { get; init; } = "";
        [Field(3)] public string Element { get; init; } = "basic";
        [Field(4)] public IReadOnlyList<ForgeCasterEffect> Effects { get; init; } = [];
        [Field(5)] public int Order { get; init; }

        /// <summary>Every field kept; no tones.</summary>
        public ForgeInk Upgrade() => new() { Code = Code, Name = Name, Element = Element, Effects = Effects, Order = Order };
    }

    /// <summary>Q10: the code three small letters, no two inks' the same (a staff's or wand's id names its ink by it).</summary>
    [Check]
    static void CodeIsItsOwn(ForgeInk ink, CheckContext check) =>
        ForgeNames.CheckCode(ink.Code, 3, "ink", check.Data is { } data ? ForgeTables.Read(data).Inks.Select(e => (e.Key, e.Value.Code)) : null, check);
}

/// <summary>
/// A rune (record <c>forge.rune</c>, the kind at <c>data/forge/runes</c>; FE's <c>RUNES</c>, 228–253, with its armour bonus
/// from <c>ARMOR_RUNE_EFFECTS</c>, 897). On a weapon its effect adds to the totals, a scaling rune's sets the secondary
/// scaling and an element rune's deals half the damage as its element; on armour a scaling rune sets the armour's scaling,
/// an element rune adds 25 % resistance to its element (<c>ARMOR_RUNE_RESIST</c>, a constant, Q9) and any other adds its
/// armour bonus. One rune of a group to an item, but for the element runes. Version 2 (GM3-P68, GM3 step 11) adds the colour
/// its glyph glows in on an item (not set: the old game's <c>runeColor</c>, forge-art.js 807–813).
/// </summary>
[Kind("Forge rune", ForgeNames.RunesFolder)]
[Help("A rune slotted into a forged weapon or piece of armour: its code in the forged ids, rarity, group and what it does on a weapon and on armour.")]
[Record("forge.rune", 2)]
public sealed record ForgeRune
{
    [Field(1)] [Help("code: the rune's three letters in the forged ids (each rune's its own).")] public string Code { get; init; } = "";
    [Field(2)] [Help("name: the rune's name.")] public string Name { get; init; } = "";
    [Field(3)] [Help("rarity: the rune's rarity (its price).")] [Choices("common", "uncommon", "rare", "epic", "legendary", "masterwork", "exotic")]
    public string Rarity { get; init; } = "rare";
    [Field(4)] [Help("group: an item holds one rune of a group, but any number of the element group's; the scaling and element groups act by their stat and element.")]
    public string Group { get; init; } = "";
    [Field(5)] [Help("effect: what it does on a weapon (its secondaryStat and element act on armour too).")] public ForgeBonus Effect { get; init; } = new();
    [Field(6)] [Help("ARMOR_RUNE_EFFECTS: what it adds to armour besides (not set: nothing).")] public ForgeBonus? ArmorEffect { get; init; }
    [Field(7)] [Help("Where the rune comes in the runes' list (RUNES' order): lower first, the same number by id. A forged id lists its runes in this order.")]
    public int Order { get; init; }

    /// <summary>The colour its glyph glows in on an item (GM3-P68; Q4), or null: <see cref="GlyphColour"/>'s rule.</summary>
    [Field(8)] [Help("The colour its glyph glows in on an item's rune slot (#rrggbb; not set: an element rune's element's colour, a scaling rune's pale blue, any other's pale gold, as the old game drew them).")]
    [Colour]
    public string? Glow { get; init; }

    /// <summary>The element runes' glyphs' colours by element (the old game's <c>ELEMENT_GLOW</c>, forge-art.js 807).</summary>
    public static readonly IReadOnlyDictionary<string, string> ElementGlow = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["basic"] = "#ecebf6", ["fire"] = "#ff8a4a", ["water"] = "#5ab4ff", ["earth"] = "#d8a860", ["wind"] = "#9ae8c8", ["lightning"] = "#ffe45a",
        ["ice"] = "#b4ecff", ["holy"] = "#fff0a8", ["dark"] = "#bc98ff", ["nature"] = "#8ae06a", ["death"] = "#d4dcbc", ["blood"] = "#ff4a52",
    };

    /// <summary>A scaling rune's glyph's colour, and an element rune's of an element <see cref="ElementGlow"/> hasn't (and an unknown rune's).</summary>
    public const string ScalingGlow = "#9fd8ff";

    /// <summary>Any other rune's glyph's colour.</summary>
    public const string OtherGlow = "#ffd47a";

    /// <summary>
    /// The colour the rune's glyph glows in (Q4): its own <see cref="Glow"/>, else the old game's <c>runeColor</c>
    /// (forge-art.js 808–813): an element rune's element's (<see cref="ElementGlow"/>), a scaling rune's
    /// <see cref="ScalingGlow"/>, any other's <see cref="OtherGlow"/>.
    /// </summary>
    public string GlyphColour => Glow ?? (Group == "element" ? (Effect.Element is { } element && ElementGlow.TryGetValue(element, out var colour) ? colour : ScalingGlow)
        : Group == "scaling" ? ScalingGlow : OtherGlow);

    /// <summary>Version 1 (GM3 step 3): no glyph's colour.</summary>
    [Record("forge.rune", 1)]
    public sealed record V1
    {
        [Field(1)] public string Code { get; init; } = "";
        [Field(2)] public string Name { get; init; } = "";
        [Field(3)] public string Rarity { get; init; } = "rare";
        [Field(4)] public string Group { get; init; } = "";
        [Field(5)] public ForgeBonus Effect { get; init; } = new();
        [Field(6)] public ForgeBonus? ArmorEffect { get; init; }
        [Field(7)] public int Order { get; init; }

        /// <summary>Every field kept; the glyph's colour the old rule's.</summary>
        public ForgeRune Upgrade() => new() { Code = Code, Name = Name, Rarity = Rarity, Group = Group, Effect = Effect, ArmorEffect = ArmorEffect, Order = Order };
    }

    /// <summary>The glyph's colour "#rrggbb".</summary>
    [Check]
    static void GlowIsAColour(ForgeRune rune, CheckContext check)
    {
        if (rune.Glow is { } glow && !Races.Race.IsColour(glow))
            check.Report(RecordPath.Root.Field(nameof(Glow)), $"\"{glow}\" isn't a colour (#rrggbb)");
    }

    /// <summary>Q10: the code three small letters, no two runes' the same (a forged id names its runes by them).</summary>
    [Check]
    static void CodeIsItsOwn(ForgeRune rune, CheckContext check) =>
        ForgeNames.CheckCode(rune.Code, 3, "rune", check.Data is { } data ? ForgeTables.Read(data).Runes.Select(e => (e.Key, e.Value.Code)) : null, check);
}
