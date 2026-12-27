using System.Numerics;
using Statventure.Game.Data.World;
using Statventure.Graphics;
using Statventure.Render3D;

namespace Statventure.Game.Figures;

/// <summary>
/// The palettes of the map's models (GM4 step C7; Docs/Game/World.md, "How it works", C7): what the records say the slots
/// look like in a region and a season (<see cref="WorldLooks.In"/>), as the renderer takes it. The models are new-style
/// (Docs/Renderer-3D.md, "New-style models"): two tones, inked where two of their materials meet. A slot no look names
/// keeps its model's own colour, its shadow the view's.
/// </summary>
public static class MapPalettes
{
    /// <summary>Where light turns to shadow on every slot (the approved pictures' 0.30: step 9's kit's).</summary>
    public const float Band = ItemPalettes.Band;

    /// <summary>The palette of a region's and season's tones (<see cref="WorldColours.Tones"/>, or <see cref="WorldSomeColours.Tones"/> for a placement that has those).</summary>
    public static Palette Of(IReadOnlyDictionary<string, WorldLookTone> tones)
    {
        var palette = new Palette { NewStyle = true };
        foreach (var (slot, tone) in tones)
            palette.Set(slot, new PaletteTone(Colors.LinearFromHex(tone.Lit), tone.Shadow is { } shadow ? Colors.LinearFromHex(shadow) : null)
            {
                Band = Band,
                Glow = tone.Glow is { } glow ? Linear(glow) * (float)tone.Strength : null,
            });
        return palette;
    }

    static Vector3 Linear(string hex)
    {
        var c = Colors.LinearFromHex(hex);
        return new(c.X, c.Y, c.Z);
    }
}
