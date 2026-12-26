using System.Numerics;
using Statventure.Render3D;

namespace Statventure.Game.Figures;

/// <summary>
/// The colour of what is in the cauldron (GM6-86): water at first, tinted by each ingredient with its own colour (<see
/// cref="Data.Things.ThingLook.Brew"/>); three that the hero knows the recipe of have the colour of what they make, and three others stay
/// the murk they mix to, so that the colour gives no unknown recipe away.
/// </summary>
static class BrewColours
{
    public const string Water = "#7db9c4";

    /// <summary>How far one, two and three ingredients take the water to their own colour.</summary>
    static readonly float[] Shares = [0, 0.62f, 0.80f, 0.95f];

    /// <param name="tints">The colours of what is in it; null: one that leaves the water as it is.</param>
    /// <param name="known">The colour of what it is known to make; null: nothing known, or it has none.</param>
    public static string Of(IReadOnlyList<string?> tints, string? known)
    {
        if (known is not null)
            return known;
        var sum = tints.Aggregate(Vector3.Zero, (sum, tint) => sum + Lab(tint ?? Water));
        return tints.Count == 0 ? Water : Hex(Vector3.Lerp(Lab(Water), sum / tints.Count, Shares[Math.Min(tints.Count, Shares.Length - 1)]));
    }

    /// <summary>The colours of the brew, its bubbles, rings and steam (the slots of the cauldron's own models) in <paramref name="colour"/>, <paramref name="glow"/> of it as light.</summary>
    public static Palette PaletteOf(string colour, float glow)
    {
        PaletteTone Tone(string lit, string shadow, float light) => new(Colors.LinearFromHex(lit), Colors.LinearFromHex(shadow))
        {
            Band = 0.3f,
            Glow = light > 0 && Colors.LinearFromHex(colour) * light is var c ? new Vector3(c.X, c.Y, c.Z) : null,
        };
        const string dark = "#2a1c4a", pale = "#fffbe6", white = "#ffffff";
        var (light, deep, steam) = (Toward(colour, pale, 0.50f), Toward(colour, dark, 0.24f), Toward(colour, white, 0.80f));
        return new Palette { NewStyle = true }.Set("brew", Tone(colour, Toward(colour, dark, 0.42f), glow)).Set("brew.light", Tone(light, light, glow)).Set("brew.deep", Tone(deep, deep, glow / 2))
            .Set("steam", Tone(steam, steam, 0) with { CastsNoShadow = true }).Set("glint", Tone(white, white, 0));
    }

    static string Toward(string from, string to, float share) => Hex(Vector3.Lerp(Lab(from), Lab(to), share));

    // Colours are mixed in OKLab, where halfway between two looks halfway.
    static Vector3 Lab(string hex)
    {
        var c = Colors.LinearFromHex(hex);
        float l = MathF.Cbrt(0.4122214708f * c.X + 0.5363325363f * c.Y + 0.0514459929f * c.Z), m = MathF.Cbrt(0.2119034982f * c.X + 0.6806995451f * c.Y + 0.1073969566f * c.Z),
            s = MathF.Cbrt(0.0883024619f * c.X + 0.2817188376f * c.Y + 0.6299787005f * c.Z);
        return new(0.2104542553f * l + 0.7936177850f * m - 0.0040720468f * s, 1.9779984951f * l - 2.4285922050f * m + 0.4505937099f * s, 0.0259040371f * l + 0.7827717662f * m - 0.8086757660f * s);
    }

    static string Hex(Vector3 lab)
    {
        float l = lab.X + 0.3963377774f * lab.Y + 0.2158037573f * lab.Z, m = lab.X - 0.1055613458f * lab.Y - 0.0638541728f * lab.Z, s = lab.X - 0.0894841775f * lab.Y - 1.2914855480f * lab.Z;
        (l, m, s) = (l * l * l, m * m * m, s * s * s);
        static int Byte(float v) => (int)MathF.Round(255 * Math.Clamp(Colors.ToSrgb(v), 0, 1));
        return $"#{Byte(4.0767416621f * l - 3.3077115913f * m + 0.2309699292f * s):x2}{Byte(-1.2684380046f * l + 2.6097574011f * m - 0.3413193965f * s):x2}{Byte(-0.0041960863f * l - 0.7034186147f * m + 1.7076147010f * s):x2}";
    }
}
