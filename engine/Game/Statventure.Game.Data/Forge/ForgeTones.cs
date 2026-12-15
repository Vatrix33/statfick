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
    /// inside, and field.
    /// </summary>
    public static readonly IReadOnlyList<string> Design =
    [
        "tabard", "belt", "field", "table", "gold", "horn", "hex", "mountain", "anvil", "cape", "thread", "navy-cloth", "surcoat", "core", "skirt",
        "skirt-fold", "cape-in", "cape-black", "cape-black-in",
    ];

    /// <summary>Whether <paramref name="name"/> is a maker's tone: one of its parts' roles (<see cref="Maker"/>) or a design colour (<see cref="Design"/>).</summary>
    public static bool IsMakers(string name) => Maker.Contains(name, StringComparer.Ordinal) || Design.Contains(name, StringComparer.Ordinal);
}
