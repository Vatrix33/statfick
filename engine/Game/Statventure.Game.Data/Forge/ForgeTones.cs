using Statventure.Records;

namespace Statventure.Game.Data.Forge;

// The forged parts' tones (GM3-P68, the manager, 2026-12-12; Docs/Game/Arms.md, "How it works", steps 11 and 18): what a
// part's model is coloured with, kept on the forge's records as optional fields (forge.material 2, forge.maker 2, forge.rune
// 2, and since step 18 forge.stone 2 and forge.ink 2) and kept by the forge's converter from the committed files (the old
// tables have none: GM2-P7's pattern). Step 18 gives the game's values (step 9's tables, the manager's art); a record
// without them leaves a part its model's own colours. A part's palette is made of its own material's tones and its maker's
// (Game/Statventure.Game/Figures/ItemPalettes.cs: step 9's role slots and rule), a caster's stone's and ink's of theirs.

/// <summary>
/// A tone of a forged part's look (record <c>forge.tone</c>; GM3-P68): its colour lit and in shadow, a hard highlight's
/// colour, and the colour and strength it glows with.
/// </summary>
[Record("forge.tone", 1)]
[Help("A colour of a forged part's look: lit, in shadow, its hard highlight and its glow.")]
public sealed record ForgeTone
{
    [Field(1)] [Help("The colour where the light falls (#rrggbb).")] [Colour] public string Lit { get; init; } = "#808080";
    [Field(2)] [Help("The colour in shadow (#rrggbb).")] [Colour] public string Shadow { get; init; } = "#404040";
    [Field(3)] [Help("The hard highlight's colour (#rrggbb; not set: no highlight).")] [Colour] public string? Shine { get; init; }
    [Field(4)] [Help("The colour it glows in (#rrggbb; not set: it doesn't glow).")] [Colour] public string? Glow { get; init; }
    [Field(5)] [Help("How strongly it glows (with a glow colour): 1 a rune's full glow.")] [Limits(0, 10)] public double Strength { get; init; } = 1;

    /// <summary>Each colour "#rrggbb".</summary>
    [Check]
    static void Colours(ForgeTone tone, CheckContext check)
    {
        foreach (var (name, colour) in new[] { (nameof(Lit), tone.Lit), (nameof(Shadow), tone.Shadow), (nameof(Shine), tone.Shine), (nameof(Glow), tone.Glow) })
            if (colour is not null && !Races.Race.IsColour(colour))
                check.Report(RecordPath.Root.Field(name), $"\"{colour}\" isn't a colour (#rrggbb)");
    }
}

/// <summary>
/// A material's tones (record <c>forge.material.tones</c>; GM3-P68): its kind, which picks step 9's rule for its part's
/// slots (a metal's highlight, ground edge and dark channels; a wood's grip), its body's tone, a metal's ground edge and a
/// glowing material's light (a metal's channels and inlays; a thread's body, the user's Q148 of 2026-12-13).
/// </summary>
[Record("forge.material.tones", 1)]
[Help("How a part of this material is coloured: its kind, its body's tone, a metal's ground edge and a glowing material's channels.")]
public sealed record ForgeMaterialTones
{
    [Field(1)] [Help("metal (a highlight, a ground edge, dark channels), wood (a grip of its own wood) or thread (strings, cloth: gripped by the maker's wrap).")]
    [Choices("metal", "wood", "thread")]
    public string Kind { get; init; } = "metal";
    [Field(2)] [Help("The part's body: lit, in shadow and (a metal's) its highlight.")] public ForgeTone Body { get; init; } = new();
    [Field(3)] [Help("A metal's ground edge, lit and in shadow (not set: the body's lit toward white).")] public ForgeTone? Edge { get; init; }
    [Field(4)] [Help("A glowing metal's channels and inlays: their colour (lit) and the glow's colour and strength; a glowing thread's body: the glow's colour and strength (not set: it doesn't glow).")]
    public ForgeTone? Glow { get; init; }
}

/// <summary>
/// A stone's look (record <c>forge.stone.tones</c>; GM3 step 18): its cut (the user's Q52: a cut per stone; a setting holds
/// its cut's girdle) and its colours (the old game's <c>STONE_PALETTES</c> as step 9's <c>cs.py</c> took them): lit its
/// base, shadow its dark, the highlight its light, glowing in its glow's colour, the strength its share of a grade's glow
/// (a dark or pale stone glows less, so its own colour still reads).
/// </summary>
[Record("forge.stone.tones", 1)]
[Help("How a jewel or gem of the stone looks: its cut and its colours.")]
public sealed record ForgeStoneTones
{
    /// <summary>The cuts (step 9's <c>CUT_BOX</c>, Q52).</summary>
    public static readonly IReadOnlyList<string> Cuts = ["brilliant", "oval", "cushion", "step", "pear", "crystal", "cabochon", "cabochon-oval"];

    [Field(1)] [Help("The stone's cut (Q52): its facets' or dome's shape and its girdle's, which its setting holds.")]
    [Choices("brilliant", "oval", "cushion", "step", "pear", "crystal", "cabochon", "cabochon-oval")]
    public string Cut { get; init; } = "brilliant";

    [Field(2)] [Help("Its colours: lit its base colour, shadow its dark one, the highlight its light one; the glow's colour, the strength its share of the grade's glow (1 a full share).")]
    public ForgeTone Colour { get; init; } = new();
}

/// <summary>The names of a maker's tones (<see cref="ForgeMaker.Tones"/>; step 9's roles that are the maker's, not the material's).</summary>
public static class ForgeToneRoles
{
    /// <summary>
    /// The maker's trim, its stones (their glow's colour: they glow by the item's rarity), the wrap of its grips, its
    /// second colour, petals, the dark ground under its marks, its runes' marks, and Outlaw's trophies and finery.
    /// </summary>
    public static readonly IReadOnlyList<string> Maker = ["trim", "gem", "wrap", "accent", "bloom", "dark", "rune", "bone", "feather", "silk", "finery"];

    /// <summary>
    /// The makers' design colours (GM3 step 18, batch 2: step 13's fixed colours of a maker's armour and shields, the
    /// manager's ruling of 2026-12-14): a worn model's slot <c>&lt;maker's code&gt;.&lt;name&gt;</c> takes the tone of that
    /// name of the maker with that code, whoever made the piece (Dwarven's gold studs on every maker's shields). Roundtable's
    /// tabard, belt, field and table; Dwarven's gold, horn, hex, mountain and anvil; the Church of Talos's cape, thread and
    /// navy cloth; Hearthforge's surcoat and core; Hellmade's skirt and its folds, cape and its inside, black cape and its
    /// inside, and field. The light armour's (batch 2b): a vest's cover (Boreal Bolt's, Elven's, Vampiric's) and its edge
    /// (Hearthforge's); Boreal Bolt's fur and darker fur, pouch and facing; Elven's silver and sash; Outlaw's four kinds of
    /// scrap and their dents, its rope's lines, rags, canvas, green and blue cloths and three hides; the Vampiric's iron and
    /// leather with their edges and dark channels, its vine, rose of glass, cape and the cape's lining. The clothing's and
    /// Outlaw's shields' (batch 2c): the Institute's stole, silver and preaching tabs; the Church's mantle and its lining, its
    /// gold thread and plain gold; Elven's folds of silk, gold, gold thread and silver thread; Boreal Bolt's two patches,
    /// hide, leather, parka, two pelts and horn; Outlaw's canvas inside, boots, belt, pouches, thread and deep red, and on
    /// its stolen shields the red paint and its shade, the old crest's faded blue, brown and gold, the gouges, the raw
    /// metal and the charm's glass. Hellmade's and the Vampiric's clothing (batch 2c, the user's Q281, Q303, Q304–Q319):
    /// Hellmade's court black and its shade, its court crimson and its shade, gold thread, black boots, gold buttons, the
    /// white neckcloth and the rubies; the Vampiric's black and its shade, the gown, the lace, the jabot, the red cord, the
    /// under-layer, the rose's silk and its middle, the thorns, the leaves, gold thread, the men's hose, the women's
    /// stockings, the fur and its darker locks, the plain wool and its shade, the shoes, their red heels and the eyelets.
    /// The armour remakes' (the user's Q322–Q338): Hearthforge's work shirt, its seams, the trousers, the brown leather, its
    /// darker leather and the boot laces; Outlaw's green and amber vials, their corks, the bronze lame and the leg wraps;
    /// the Vampiric's corset: its busk, its lacing cord and the heels' glossed red.
    /// </summary>
    public static readonly IReadOnlyList<string> Design =
    [
        "tabard", "belt", "field", "table", "gold", "horn", "hex", "mountain", "anvil", "cape", "thread", "navy-cloth", "surcoat", "core", "skirt",
        "skirt-fold", "cape-in", "cape-black", "cape-black-in",
        "cover", "cover-edge", "fur", "fur-dark", "pouch", "facing", "silver", "sash", "scrap-a", "scrap-b", "scrap-c", "scrap-d", "dent",
        "rope-line", "rag", "canvas", "cloth-green", "cloth-blue", "hide-a", "hide-b", "hide-c", "iron", "iron-edge", "iron-deep", "leather",
        "leather-edge", "leather-deep", "vine", "rose-glass", "cape-lining",
        "stole", "tab", "mantle", "mantle-lining", "gold-thread", "gold-plain", "silk-fold", "silver-thread", "patch", "patch-dark", "hide", "parka",
        "pelt", "pelt-dark", "canvas-in", "boot", "red-deep", "paint", "paint-deep", "faded-blue", "faded-brown", "old-gold", "gouge", "raw", "glass",
        "court-black", "court-black-deep", "court", "court-deep", "button", "neckcloth", "ruby",
        "black", "black-deep", "gown", "lace", "jabot", "cord", "under", "rose-silk", "rose-mid", "thorn", "leaf", "hose", "stocking", "wool", "wool-dark",
        "shoe", "heel", "eyelet",
        "shirt", "shirt-seam", "trousers", "leather-dark", "vial-green", "vial-amber", "cork", "bronze", "leg-wrap", "busk", "lacing-cord", "heel-shine",
    ];

    /// <summary>
    /// The design colours (<see cref="Design"/>) whose highlight is a metal's, small and hard (GM3 step 18, batch 2b; step
    /// 13's): Outlaw's two scraps of metal and its charm's glass, the Vampiric's iron with its edge, its vine and its rose of
    /// glass, Hellmade's rubies, Outlaw's bronze lame (the armour remake's), and by its slot (a name two makers have) the
    /// Institute's silver; a glossed one's is smaller still (<see cref="DesignGloss"/>); any other's is a trim's (Dwarven's
    /// gold, Elven's silver, Hellmade's gold buttons).
    /// </summary>
    public static readonly IReadOnlyList<string> DesignMetals = ["scrap-a", "scrap-c", "iron", "iron-edge", "vine", "rose-glass", "glass", "ruby", "bronze", "im.silver"];

    /// <summary>
    /// The design colours (<see cref="Design"/>) whose highlight is a glossed one's, smaller than a metal's (the armour
    /// remakes', step 13's): Outlaw's glass vials, the Vampiric corset's lacing cord and its heels.
    /// </summary>
    public static readonly IReadOnlyList<string> DesignGloss = ["vial-green", "vial-amber", "lacing-cord", "heel-shine"];

    /// <summary>Whether <paramref name="name"/> is a maker's tone: one of its parts' roles (<see cref="Maker"/>) or a design colour (<see cref="Design"/>).</summary>
    public static bool IsMakers(string name) => Maker.Contains(name, StringComparer.Ordinal) || Design.Contains(name, StringComparer.Ordinal);
}
