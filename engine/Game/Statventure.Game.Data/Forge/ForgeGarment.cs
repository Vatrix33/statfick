using Statventure.Records;
using Statventure.Render3D;

namespace Statventure.Game.Data.Forge;

// The forged armour's garments (GM3 step 18, batch 2; the user's Q190 of 2026-12-14; Docs/Game/Arms.md, "How it works",
// step 18): step 13's outfits as models made on each of the six fit bodies, each armour on a body a list of piece models
// stored once where they repeat (a cuirass is the same at several rarities, the lining under every armour of a maker). The
// garments family's build (Tools/Models/garments/build.py) writes them, the records beside the pieces in the family's
// packs: models/garments/<maker>/<body>/<type>/<rarity>, its pieces at models/garments/<maker>/<body>/pieces/<piece>/<first
// use> (Game/Statventure.Game/Figures/PartModelPaths.cs, ItemFigures.Armour).

/// <summary>
/// An armour type by a maker at a rarity step on one fit body (record <c>forge.garment</c>): the models of its pieces, each
/// made on the body and skinned to its skeleton, drawn in the armour's parts' palettes (<c>ItemPalettes.Worn</c>).
/// </summary>
[Record("forge.garment", 1)]
[Help("An armour on one body: the models of its pieces, each fitted to the body and coloured by the armour's parts.")]
public sealed record ForgeGarment
{
    [Field(1)] [Help("Its pieces' models (models/garments/…), each made on the body, in the order they are built.")]
    [References(typeof(ModelData), Folder = "models", Rule = typeof(PathNames))]
    public IReadOnlyList<string> Pieces { get; init; } = [];

    /// <summary>A garment has a piece at least, and each once.</summary>
    [Check]
    static void PiecesAreGiven(ForgeGarment garment, CheckContext check)
    {
        if (garment.Pieces.Count == 0)
            check.Report(RecordPath.Root.Field(nameof(Pieces)), "a garment has a piece at least");
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < garment.Pieces.Count; i++)
            if (!seen.Add(garment.Pieces[i]))
                check.Report(RecordPath.Root.Field(nameof(Pieces)).Index(i), $"\"{garment.Pieces[i]}\" is listed twice");
    }
}
