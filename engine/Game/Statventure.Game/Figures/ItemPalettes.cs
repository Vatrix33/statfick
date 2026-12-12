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
/// the item's rarity. A slot whose tones the records don't give is left out: the model's material keeps its own colours
/// (until step 18 gives the game's tones). A rune's glyph glows in its rune's colour at <see cref="GlyphGlow"/> (Q84).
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
    /// aren't materials) leave their slots out.
    /// </summary>
    public static Palette Part(ForgeMaterial? material, ForgeMaker? maker, ForgeMaterial? iron, string rarity)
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
