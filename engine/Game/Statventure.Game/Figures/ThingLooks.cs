using System.Numerics;
using Statventure.Core;
using Statventure.Game.Data.Things;
using Statventure.Packs;
using Statventure.Render3D;

namespace Statventure.Game.Figures;

/// <summary>
/// The things a town sells and works with, as the game's data has them (GM6 steps C3 to C6; Docs/Game/Towns.md, "How it works"): each
/// one's look at <c>models/things/&lt;name&gt;/look</c> (<see cref="ThingLook"/>; an item's name is its id) and the model it names,
/// both in <c>models-things.pak</c>, made by the things family's build (<c>Tools/Models/things/</c>, <c>Tools/Scripts/make-parts.sh</c>).
/// A mod shows its own item by a look of its own at that path, and changes one of the game's by the model or the look at its path.
/// </summary>
public static class ThingLooks
{
    /// <summary>The things' folder in the game's data.</summary>
    public const string Folder = "models/things/";

    /// <summary>What is no item, by name: the carriage; the cauldron and what moves in it; the anvil, its hammer, what armour stands on beside it, and the Tailor's table; a spark.</summary>
    public const string Carriage = "horse-carriage", Cauldron = "cauldron", Brew = "cauldron-brew", Ladle = "cauldron-ladle", Fire = "cauldron-fire", Bubble = "cauldron-bubble",
        Ripple = "cauldron-ripple", Steam = "cauldron-steam", Spark = "spark", Anvil = "anvil", Hammer = "anvil-hammer", Stand = "armour-stand", Table = "tailor-table";

    public static string PathOf(string name) => $"{Folder}{name}/look";

    /// <summary>The look of <paramref name="name"/> in <paramref name="data"/>; null when there is none, or it can't be read (logged).</summary>
    public static ThingLook? Of(VirtualFileSystem data, string name)
    {
        var path = PathOf(name);
        if (!data.Exists(path))
            return null;
        try
        {
            return data.Load<ThingLook>(path);
        }
        catch (DataFileException problem)
        {
            Log.Warning("Items", $"{path} can't be read ({problem.Message}): its box stays empty");
            return null;
        }
    }

    /// <summary>The look's colours as its model takes them.</summary>
    public static Palette PaletteOf(ThingLook look)
    {
        var palette = new Palette { NewStyle = true };
        foreach (var (slot, tone) in look.Tones)
            palette.Set(slot, new PaletteTone(Colors.LinearFromHex(tone.Lit), Colors.LinearFromHex(tone.Shadow))
            {
                Band = (float)tone.Band,
                Shine = tone.Shine is { } shine ? new Shine(Colors.LinearFromHex(shine), (float)tone.ShineRoughness, (float)tone.ShineThreshold) : null,
                Glow = tone.Glow is { } glow ? Colors.LinearFromHex(glow).AsVector3() * (float)tone.GlowStrength : null,
                CastsNoShadow = tone.CastsNoShadow,
            });
        return palette;
    }

    /// <summary>Its picture for a row, a slot or the details: as it stands by its look, seen from a little above.</summary>
    public static ItemPicture PictureOf(ThingLook look) => new(ItemPictureKind.Thing)
    {
        Item = new FigureItem(look.Model, "") { Palette = PaletteOf(look) },
        Frame = Matrix4x4.CreateRotationY((float)look.Turn * MathF.PI / 180),
        FromAbove = (float)look.FromAbove,
    };
}
