using System.Numerics;
using Statventure.Game.Data.Forge;
using Statventure.Graphics;
using Statventure.Render3D;

namespace Statventure.Game.Figures;

/// <summary>
/// The palettes of forged parts (GM3 step 11; GM3-P11, GM3-P68, O3; Docs/Game/Arms.md, "How it works", step 11): each part
/// of an item, and each piece of armour, draws in a new-style palette of its own (Docs/Renderer-3D.md, "New-style models"),
/// made of its own material's tones and its maker's (the records' optional tones, GM3-P68) by the rule step 9's parts were
/// drawn with (the manager's <c>forge.py</c>, <c>Part.m</c>): the part models' materials are role slots (<see cref="Roles"/>),
/// the body, edge and dark channels from the material, the trim, stones, wraps and marks from the maker; a stone's glow by
/// the item's rarity; a thread's body its glow when its material has one (the user's Q148, GM3 step 18). A slot whose tones the records don't give is left out: the model's material keeps its own colours
/// (step 18 gives the game's tones). A rune's glyph glows in its rune's colour at <see cref="GlyphGlow"/> (Q84). A staff's
/// or wand's parts (GM3 step 18; the manager's ruling of 2026-12-13) by the rule step 9's casters were drawn with (the
/// manager's <c>cs.py</c>): the setting a part of iron by its maker, the stone in its own colours glowing by its tier, the
/// handle its material's and maker's, the script its ink's glow in the handle's material cut darker
/// (<see cref="CasterSlots"/>).
/// </summary>
public static class ItemPalettes
{
    /// <summary>
    /// The part models' role slots (step 9's): <c>body</c> (the material; <c>body.plain</c> the same without a highlight,
    /// a blade's flats), <c>edge</c> (a metal's ground edge, a wood's lighter edge), <c>deep</c> (dark channels, or a glowing
    /// material's light), <c>inlay</c> (a glowing material's light, else the maker's trim), <c>trim</c>, <c>gem</c>,
    /// <c>wrap</c>, <c>steel</c> and <c>steel.edge</c> (plain iron fittings), <c>metal</c> and <c>metal.edge</c> (the
    /// material if a metal, else iron), <c>hold</c> (a grip: the material if a wood, else the wrap), <c>rune</c> (marks that
    /// are their own light), <c>accent</c>, <c>bloom</c>, <c>dark</c>, and Outlaw's <c>bone</c>, <c>feather</c>, <c>silk</c>
    /// and <c>finery</c>.
    /// </summary>
    public static readonly IReadOnlyList<string> Roles =
    [
        "body", "body.plain", "edge", "deep", "inlay", "trim", "gem", "wrap", "steel", "steel.edge", "metal", "metal.edge", "hold", "rune",
        "accent", "bloom", "dark", "bone", "feather", "silk", "finery",
    ];

    /// <summary>
    /// The caster parts' own slots (step 9's <c>cs.py</c>): a stone's tones <c>stone.table</c> (its table's light),
    /// <c>stone.a</c>, <c>stone.b</c> and <c>stone.c</c> (its facets in three tones, as a gem is painted) and
    /// <c>stone.dome</c> (a cabochon's), the lapis's pyrite flecks <c>stone.fleck</c>; the script's <c>ink</c> and the cut
    /// it lies in, <c>groove</c>; a maker's marks glowing faintly, <c>rune.faint</c>; the Vampiric rose's glow,
    /// <c>rose.glow</c>; the Elven setting's pale living wood, <c>living-wood</c>.
    /// </summary>
    public static readonly IReadOnlyList<string> CasterSlots =
    [
        "stone.table", "stone.a", "stone.b", "stone.c", "stone.dome", "stone.fleck", "ink", "groove", "rune.faint", "rose.glow", "living-wood",
    ];

    /// <summary>A jewel's or gem's band edge (step 9's 0.24).</summary>
    public const float StoneBand = 0.24f;

    /// <summary>How strongly a stone glows at each tier, Lesser, Regular, Greater (step 9's <c>STONE_GLOW</c>), times its own share (<see cref="ForgeStoneTones.Colour"/>'s strength).</summary>
    public static readonly IReadOnlyList<float> StoneGlow = [0.24f, 0.36f, 0.50f];

    /// <summary>How strongly the script's ink glows at each rarity step (step 9's): common 0.85 … legendary 1.25.</summary>
    public static readonly IReadOnlyList<float> InkGlow = [0.85f, 0.90f, 0.95f, 1.05f, 1.25f];

    /// <summary>The faint glow of a setting's marks (the Church's lightning core, step 9's 0.45).</summary>
    public const float SettingFaint = 0.45f;

    /// <summary>The faint glow of a handle's marks (the Church's zigzag at epic, step 9's 0.40).</summary>
    public const float HandleFaint = 0.40f;

    /// <summary>The Vampiric legendary roses' glow (step 9's 0.9 of <see cref="RoseGlowColour"/>).</summary>
    public const float RoseGlow = 0.9f;

    /// <summary>The colour the Vampiric legendary roses glow in (step 9's).</summary>
    public const string RoseGlowColour = "#ff2a3a";

    /// <summary>The Elven setting's living wood, lit and in shadow (step 9's, the maker's own: no material's).</summary>
    public static readonly (string Lit, string Shadow) LivingWood = ("#ece4cf", "#b3a68a");

    /// <summary>The lapis's pyrite flecks, lit and in shadow (step 9's).</summary>
    public static readonly (string Lit, string Shadow) Pyrite = ("#f2cf73", "#b38a3a");

    /// <summary>
    /// The worn pieces' own roles beside <see cref="Roles"/> (GM3 step 18, batch 2b; step 13's light armour): <c>strap</c>, a
    /// belt, a baldric or straps (the part's material, or plain brown leather, <see cref="Strap"/>, where it is a metal), and
    /// <c>keel</c>, the shaded half of Abyss's keeled scales (a metal's body toward its shadow; another material's dark
    /// channels, <c>deep</c>).
    /// </summary>
    public static readonly IReadOnlyList<string> WornRoles = ["strap", "keel"];

    /// <summary>The straps' plain brown leather on fittings of metal, lit and in shadow (step 13's <c>lt.strap</c>).</summary>
    public static readonly (string Lit, string Shadow) Strap = ("#6a442c", "#3a2418");

    /// <summary>
    /// The worn pieces' own colours, no part's and no maker's, lit and in shadow by slot (GM3 step 18; step 13's
    /// <c>light13.py</c> and <c>cloth13.py</c>): the light armours' and the clothing's boots' leather, the stitching, the
    /// clothing's straps (<see cref="Strap"/>: it has no fittings) and its soft shoes (Q205).
    /// </summary>
    public static readonly IReadOnlyDictionary<string, (string Lit, string Shadow)> WornFrame = new Dictionary<string, (string, string)>(StringComparer.Ordinal)
    {
        ["lt.boot"] = ("#6e4a33", "#3b2519"), ["lt.stitch"] = ("#eadfc4", "#b4a688"), ["lt.strap"] = Strap, ["cl.shoe"] = ("#5b4637", "#30241b"),
    };

    /// <summary>The band edge of every slot but the stones' (step 9's 0.30).</summary>
    public const float Band = 0.30f;

    /// <summary>A stone's band edge (step 9's 0.22).</summary>
    public const float GemBand = 0.22f;

    /// <summary>The glow strength of a rune's glyph on its slot (the user's Q84, 2026-12-12, "Softer"): 0.6 of step 9's runes' (1), so a glyph never outshines a legendary part's own glow.</summary>
    public const float GlyphGlow = 0.6f;

    /// <summary>The material whose tones a part's plain iron fittings take (<c>steel</c>, and <c>metal</c> on a part that isn't a metal).</summary>
    public const string Iron = "iron";

    /// <summary>How strongly a maker's stones glow at each rarity step (step 9's <c>GEM_GLOW</c>): common and uncommon none … legendary 1.</summary>
    public static readonly IReadOnlyList<float> GemGlow = [0, 0, 0, 0.7f, 1];

    /// <summary>A rarity's step on the ladder (O3): common 0, uncommon 1, rare 2, epic 3, legendary and above 4.</summary>
    public static int RarityStep(string rarity) => rarity switch
    {
        "common" => 0, "uncommon" => 1, "rare" => 2, "epic" => 3, "legendary" or "masterwork" or "exotic" => 4,
        _ => throw new ArgumentException($"\"{rarity}\" isn't a rarity ({string.Join(", ", ForgeNames.Rarities)})", nameof(rarity)),
    };

    /// <summary>
    /// The palette of a part made of <paramref name="material"/> by <paramref name="maker"/> on an item of
    /// <paramref name="rarity"/> (O3: the part's colours its own material's, whatever the item's main material),
    /// <paramref name="iron"/> the tables' iron (its fittings). Null tones (none given yet, or a staff's stone or ink, which
    /// aren't materials) leave their slots out. A thread's glow lights its body only where <paramref name="threadGlows"/>
    /// (a weapon's string, Q148; never a worn cloth's or leather's, the user's Q192 of 2026-12-14: a magic thread lining an
    /// armour is unlit).
    /// </summary>
    public static Palette Part(ForgeMaterial? material, ForgeMaker? maker, ForgeMaterial? iron, string rarity, bool threadGlows = true)
    {
        var palette = new Palette { NewStyle = true };
        var step = RarityStep(rarity);
        var own = material?.Tones;
        var style = maker?.Tones ?? new Dictionary<string, ForgeTone>();
        style.TryGetValue("trim", out var trim);
        PaletteTone? Trim() => trim is null ? null : Tone(trim.Lit, trim.Shadow, Band, trim.Shine is { } s ? new(s, 0.40f, 0.40f) : null);
        // The material's own slots.
        PaletteTone? body = null, edge = null;
        if (own is not null)
        {
            var b = own.Body;
            if (own.Kind == "metal")
            {
                var shine = b.Shine is { } s ? new ShineTone(s, 0.30f, 0.9f) : (ShineTone?)null;
                body = Tone(b.Lit, b.Shadow, Band, shine);
                palette.Set("body.plain", Tone(b.Lit, b.Shadow, Band, null));
                edge = own.Edge is { } e ? Tone(e.Lit, e.Shadow, Band, shine) : Tone(Toward(b.Lit, "#ffffff", 0.22), Toward(b.Shadow, b.Lit, 0.35), Band, shine);
                palette.Set("deep", own.Glow is { } g ? Glowing(g, Band) : Tone(Scaled(b.Shadow, 0.86), Scaled(b.Shadow, 0.70), Band, null));
                palette.Set("metal", body.Value);
                palette.Set("metal.edge", edge.Value);
            }
            else
            {
                body = Tone(b.Lit, b.Shadow, Band, null);
                // A thread's body glows when its material has a glow (the user's Q148 of 2026-12-13, "They glow": the six
                // magic strings in their old glow colour, at the glow's strength).
                if (threadGlows && own is { Kind: "thread", Glow: { } thread } && thread.Glow is { } colour)
                    body = body.Value with { Glow = Linear(colour) * (float)thread.Strength };
                palette.Set("body.plain", body.Value);
                edge = Tone(Toward(b.Lit, "#ffffff", 0.22), Toward(b.Shadow, b.Lit, 0.35), Band, null);
                palette.Set("deep", Tone(Scaled(b.Shadow, 0.92), Scaled(b.Shadow, 0.72), Band, null));
            }
            palette.Set("body", body.Value);
            palette.Set("edge", edge.Value);
            if (own.Kind == "wood")
                palette.Set("hold", body.Value);
        }
        // A glowing material lights its inlays; any other's are the maker's trim.
        if (own is { Kind: "metal", Glow: { } light })
            palette.Set("inlay", Glowing(light, Band));
        else if (Trim() is { } inlay)
            palette.Set("inlay", inlay);
        if (Trim() is { } t)
            palette.Set("trim", t);
        // Plain iron fittings, and the metal of a part that isn't one.
        if (iron?.Tones is { } i)
        {
            var shine = i.Body.Shine is { } s ? new ShineTone(s, 0.30f, 0.9f) : (ShineTone?)null;
            var steel = Tone(i.Body.Lit, i.Body.Shadow, Band, shine);
            var steelEdge = i.Edge is { } e ? Tone(e.Lit, e.Shadow, Band, shine) : Tone(Toward(i.Body.Lit, "#ffffff", 0.22), Toward(i.Body.Shadow, i.Body.Lit, 0.35), Band, shine);
            palette.Set("steel", steel);
            palette.Set("steel.edge", steelEdge);
            if (own is not { Kind: "metal" })
            {
                palette.Set("metal", steel);
                palette.Set("metal.edge", steelEdge);
            }
        }
        // The maker's.
        if (style.TryGetValue("gem", out var gem))
        {
            var tone = Tone(gem.Lit, gem.Shadow, GemBand, gem.Shine is { } s ? new(s, 0.30f, 0.55f) : null);
            var strength = GemGlow[step] * (float)gem.Strength;
            palette.Set("gem", gem.Glow is { } g && strength > 0 ? tone with { Glow = Linear(g) * strength } : tone);
        }
        if (style.TryGetValue("wrap", out var wrap))
        {
            palette.Set("wrap", Tone(wrap.Lit, wrap.Shadow, Band, null));
            if (own is not { Kind: "wood" })
                palette.Set("hold", Tone(wrap.Lit, wrap.Shadow, Band, null));
        }
        if (style.TryGetValue("rune", out var rune))
            palette.Set("rune", rune.Glow is { } g ? Tone(rune.Lit, rune.Shadow, Band, null) with { Glow = Linear(g) * (float)rune.Strength } : Tone(rune.Lit, rune.Shadow, Band, null));
        else if (gem is { Glow: { } gemGlow })
            palette.Set("rune", Tone(gem.Shine ?? gem.Lit, gem.Shine ?? gem.Lit, Band, null) with { Glow = Linear(gemGlow) });
        // The maker's second colour (its trim's when it has none), petals and the dark ground under its marks (step 9's
        // white and dark brown for a maker with tones but none of these).
        if (style.TryGetValue("accent", out var accent))
            palette.Set("accent", Tone(accent.Lit, accent.Shadow, Band, null));
        else if (trim is not null)
            palette.Set("accent", Tone(trim.Lit, trim.Shadow, Band, null));
        if (style.Count > 0)
        {
            palette.Set("bloom", style.TryGetValue("bloom", out var bloom) ? Tone(bloom.Lit, bloom.Shadow, Band, null) : Tone("#ffffff", "#d8d8d8", Band, null));
            palette.Set("dark", style.TryGetValue("dark", out var dark) ? Tone(dark.Lit, dark.Shadow, Band, null) : Tone("#3d302c", "#261c1a", Band, null));
        }
        foreach (var role in new[] { "bone", "feather", "silk", "finery" })
            if (style.TryGetValue(role, out var c))
                palette.Set(role, Tone(c.Lit, c.Shadow, Band, c.Shine is { } s ? new(s, 0.40f, 0.40f) : null));
        return palette;
    }

    /// <summary>
    /// The palette of a worn model (GM3 step 18, batch 2: a piece of armour, a shield; the user's Q190): each of the item's
    /// <paramref name="parts"/> (its part's name, <c>plates</c>, <c>shell</c>, <c>lining</c>, <c>face</c> …, its material and
    /// its maker) gives its slots as <see cref="Part"/> does, each named <c>&lt;part&gt;/&lt;role&gt;</c>, its threads unlit
    /// (Q192), and the worn pieces' own roles (<see cref="WornRoles"/>); every one of <paramref name="makers"/> gives its
    /// design colours (<see cref="ForgeToneRoles.Design"/>), each <c>&lt;code&gt;.&lt;name&gt;</c> (<c>rt.tabard</c>,
    /// <c>dw.gold</c>), with a metal's highlight (<see cref="ForgeToneRoles.DesignMetals"/>, <see cref="DesignMetalShine"/>),
    /// a glossed one's (<see cref="ForgeToneRoles.DesignGloss"/>, <see cref="DesignGlossShine"/>) or a trim's
    /// (<see cref="DesignShine"/>) where it has one; the worn pieces' own colours (<see cref="WornFrame"/>).
    /// A part or maker without tones leaves its slots to the model.
    /// </summary>
    public static Palette Worn(IEnumerable<(string Part, ForgeMaterial? Material, ForgeMaker? Maker)> parts, IEnumerable<ForgeMaker> makers, ForgeMaterial? iron, string rarity)
    {
        var palette = new Palette { NewStyle = true };
        foreach (var (part, material, maker) in parts)
        {
            var own = Part(material, maker, iron, rarity, threadGlows: false);
            foreach (var (slot, tone) in own.Slots)
                palette.Set($"{part}/{slot}", tone);
            if (material?.Tones is not { } tones)
                continue;
            var metal = tones.Kind == "metal";
            palette.Set($"{part}/strap", metal ? Tone(Strap.Lit, Strap.Shadow, Band, null) : own.Slots["body"]);
            palette.Set($"{part}/keel", metal ? Tone(Toward(tones.Body.Lit, tones.Body.Shadow, 0.55), Scaled(tones.Body.Shadow, 0.84), Band, null) : own.Slots["deep"]);
        }
        foreach (var maker in makers)
            foreach (var (name, tone) in maker.Tones ?? new Dictionary<string, ForgeTone>())
                if (ForgeToneRoles.Design.Contains(name, StringComparer.Ordinal))
                {
                    var slot = DesignSlot(maker.Code, name);
                    var (roughness, threshold) = ForgeToneRoles.DesignGloss.Contains(name, StringComparer.Ordinal) ? DesignGlossShine
                        : ForgeToneRoles.DesignMetals.Any(metal => metal == name || metal == slot) ? DesignMetalShine : DesignShine;
                    palette.Set(slot, Tone(tone.Lit, tone.Shadow, Band, tone.Shine is { } s ? new(s, roughness, threshold) : null) with
                    {
                        Glow = tone.Glow is { } g ? Linear(g) * (float)tone.Strength : null,
                    });
                }
        foreach (var (slot, (lit, shadow)) in WornFrame)
            palette.Set(slot, Tone(lit, shadow, Band, null));
        return palette;
    }

    /// <summary>
    /// <paramref name="palette"/> for a piece whose model another garment wore first (a garment's record's <c>slots</c>, the
    /// user's Q276): each of the model's <paramref name="slots"/> takes the tone of the slot it stands for in this garment (none
    /// where the palette hasn't that one: the model keeps its own colour), every other its own name's. The palette itself
    /// where there are none.
    /// </summary>
    public static Palette Renamed(Palette palette, IReadOnlyDictionary<string, string>? slots)
    {
        if (slots is null || slots.Count == 0)
            return palette;
        var renamed = new Palette { NewStyle = palette.NewStyle };
        foreach (var (slot, tone) in palette.Slots)
            if (!slots.ContainsKey(slot))
                renamed.Set(slot, tone);
        foreach (var (slot, colour) in slots)
            if (palette.Slots.TryGetValue(colour, out var tone))
                renamed.Set(slot, tone);
        return renamed;
    }

    /// <summary>A design colour's slot: the maker's code, a dot, the colour's name (<c>dw.gold</c>).</summary>
    public static string DesignSlot(string code, string name) => code + "." + name;

    /// <summary>A design colour's hard highlight's roughness and threshold (step 13's Dwarven gold, as step 9's trim: 0.40 and 0.40).</summary>
    public static readonly (float Roughness, float Threshold) DesignShine = (0.40f, 0.40f);

    /// <summary>The highlight's roughness and threshold of a design colour that is a metal (<see cref="ForgeToneRoles.DesignMetals"/>): a metal's, as step 9's (0.30 and 0.9).</summary>
    public static readonly (float Roughness, float Threshold) DesignMetalShine = (0.30f, 0.9f);

    /// <summary>The highlight's roughness and threshold of a glossed design colour (<see cref="ForgeToneRoles.DesignGloss"/>: the armour remakes' glass vials, lacing cord and heels, step 13's 0.25 and 0.9).</summary>
    public static readonly (float Roughness, float Threshold) DesignGlossShine = (0.25f, 0.9f);

    /// <summary>
    /// The palette of a staff's jewel's or a wand's gem's setting by <paramref name="maker"/> on an item of
    /// <paramref name="rarity"/> (step 9's: a part of iron by its maker, <see cref="Part"/>), with its maker's marks glowing
    /// faintly (<see cref="SettingFaint"/>), the Vampiric roses' glow from its accent (<see cref="RoseGlow"/>) and the Elven
    /// living wood.
    /// </summary>
    public static Palette Setting(ForgeMaker? maker, ForgeMaterial? iron, string rarity)
    {
        var palette = Part(iron, maker, iron, rarity);
        Faint(palette, maker, SettingFaint);
        if (maker?.Tones is { } style && style.TryGetValue("accent", out var accent))
            palette.Set("rose.glow", Tone(Toward(accent.Lit, "#ff8090", 0.35), accent.Lit, Band, null) with { Glow = Linear(RoseGlowColour) * RoseGlow });
        palette.Set("living-wood", Tone(LivingWood.Lit, LivingWood.Shadow, Band, null));
        return palette;
    }

    /// <summary>The palette of a staff's or wand's handle of <paramref name="material"/> by <paramref name="maker"/> (<see cref="Part"/>), its marks glowing faintly (<see cref="HandleFaint"/>).</summary>
    public static Palette Handle(ForgeMaterial? material, ForgeMaker? maker, ForgeMaterial? iron, string rarity)
    {
        var palette = Part(material, maker, iron, rarity);
        Faint(palette, maker, HandleFaint);
        return palette;
    }

    /// <summary>
    /// The palette of a jewel or gem of <paramref name="stone"/> at <paramref name="tier"/> (1 Lesser … 3 Greater; step 9's
    /// <c>stone_material</c>): its table its base toward its light (0.55) over its base, its facets its base over its dark,
    /// its base toward its dark (0.38) over its dark and its base toward its light (0.25) over its base toward its dark (0.5),
    /// a cabochon's dome its base over its dark; the table, the third facets and the dome with its light's highlight; every
    /// tone glowing in its glow at <see cref="StoneGlow"/> by the tier times the stone's share; the pyrite flecks. A stone
    /// without tones leaves its model's colours.
    /// </summary>
    public static Palette Stone(ForgeStone? stone, int tier)
    {
        var palette = new Palette { NewStyle = true };
        if (stone?.Tones?.Colour is not { } c)
            return palette;
        var (stoneBase, dark, light) = (c.Lit, c.Shadow, c.Shine ?? c.Lit);
        var glow = c.Glow is { } g ? Linear(g) * StoneGlow[Math.Clamp(tier, 1, 3) - 1] * (float)c.Strength : (Vector3?)null;
        var shine = new ShineTone(light, 0.25f, 0.50f);
        PaletteTone Facet(string lit, string shadow, bool shines) => Tone(lit, shadow, StoneBand, shines ? shine : null) with { Glow = glow };
        palette.Set("stone.table", Facet(Toward(stoneBase, light, 0.55), stoneBase, true));
        palette.Set("stone.a", Facet(stoneBase, dark, false));
        palette.Set("stone.b", Facet(Toward(stoneBase, dark, 0.38), dark, false));
        palette.Set("stone.c", Facet(Toward(stoneBase, light, 0.25), Toward(stoneBase, dark, 0.5), true));
        palette.Set("stone.dome", Facet(stoneBase, dark, true));
        palette.Set("stone.fleck", Tone(Pyrite.Lit, Pyrite.Shadow, Band, null));
        return palette;
    }

    /// <summary>
    /// The palette of an inscription in <paramref name="ink"/> on a handle of <paramref name="handle"/> on an item of
    /// <paramref name="rarity"/> (step 9's <c>ink_material</c> and <c>groove_material</c>): the script its ink's core, glowing
    /// in the ink's colour at <see cref="InkGlow"/> by the rarity; the cut it lies in the handle's material's shadow
    /// darkened (0.62 lit, 0.46 in shadow). What the records don't tone is left to the model.
    /// </summary>
    public static Palette Inscription(ForgeInk? ink, ForgeMaterial? handle, string rarity)
    {
        var palette = new Palette { NewStyle = true };
        if (ink?.Tones is { } t)
            palette.Set("ink", Tone(t.Lit, t.Shadow, Band, null) with
            {
                Glow = t.Glow is { } g ? Linear(g) * InkGlow[RarityStep(rarity)] * (float)t.Strength : null,
            });
        if (handle?.Tones is { } h)
            palette.Set("groove", Tone(Scaled(h.Body.Shadow, 0.62), Scaled(h.Body.Shadow, 0.46), Band, null));
        return palette;
    }

    /// <summary>A maker's marks glowing faintly (step 9's <c>_faint</c>): lit and in shadow its rune tone's colour, glowing in its glow at <paramref name="strength"/>; white for a maker without one.</summary>
    static void Faint(Palette palette, ForgeMaker? maker, float strength)
    {
        if (maker?.Tones is not { } style)
            return;
        var (lit, glow) = style.TryGetValue("rune", out var rune) ? (rune.Lit, rune.Glow ?? rune.Lit) : ("#ffffff", "#ffffff");
        palette.Set("rune.faint", Tone(lit, lit, Band, null) with { Glow = Linear(glow) * strength });
    }

    /// <summary>
    /// The palette of a rune's glyph (Q4, Q84): its <c>rune</c> slot lit and in shadow in the rune's colour
    /// (<see cref="ForgeRune.GlyphColour"/>), glowing in it at <see cref="GlyphGlow"/>.
    /// </summary>
    public static Palette Glyph(ForgeRune rune)
    {
        var palette = new Palette { NewStyle = true };
        var colour = rune.GlyphColour;
        palette.Set("rune", Tone(colour, colour, Band, null) with { Glow = Linear(colour) * GlyphGlow });
        return palette;
    }

    readonly record struct ShineTone(string Colour, float Roughness, float Threshold);

    static PaletteTone Tone(string lit, string shadow, float band, ShineTone? shine) =>
        new(Colors.LinearFromHex(lit), Colors.LinearFromHex(shadow))
        {
            Band = band,
            Shine = shine is { } s ? new Shine(Colors.LinearFromHex(s.Colour), s.Roughness, s.Threshold) : null,
        };

    /// <summary>A glowing material's channels: lit and in shadow its colour, glowing in the glow's colour at its strength.</summary>
    static PaletteTone Glowing(ForgeTone light, float band) =>
        Tone(light.Lit, light.Lit, band, null) with { Glow = light.Glow is { } g ? Linear(g) * (float)light.Strength : null };

    static Vector3 Linear(string hex) => Colors.LinearFromHex(hex) is var c ? new(c.X, c.Y, c.Z) : default;

    /// <summary>step 9's <c>_scaled</c>: each channel times <paramref name="by"/>, rounded, at most 255.</summary>
    internal static string Scaled(string colour, double by) =>
        "#" + string.Concat(Enumerable.Range(0, 3).Select(i => Math.Min(255, (int)Math.Round(Channel(colour, i) * by, MidpointRounding.ToEven)).ToString("x2")));

    /// <summary>step 9's <c>_toward</c>: each channel <paramref name="share"/> of the way to <paramref name="other"/>'s, rounded.</summary>
    internal static string Toward(string colour, string other, double share) =>
        "#" + string.Concat(Enumerable.Range(0, 3).Select(i => ((int)Math.Round(Channel(colour, i) * (1 - share) + Channel(other, i) * share, MidpointRounding.ToEven)).ToString("x2")));

    static int Channel(string colour, int i) => Convert.ToInt32(colour.Substring(1 + 2 * i, 2), 16);
}
