using Statventure.Records;
using Statventure.Render3D;

namespace Statventure.Game.Data.Forge;

// The forged armour's garments (GM3 step 18, batch 2; the user's Q190 of 2026-12-14 and Q276 of 2026-12-16;
// Docs/Game/Arms.md, "How it works", step 18): step 13's outfits as models made on each of the six fit bodies, each armour
// on a body a list of piece models, each shape stored once per body whoever wears it (a cuirass is the same at several
// rarities, the lining's and the limbs' under many makers' armours): a piece whose shape another garment wore first names
// that model, and which of the garment's own slots the model's stand for. The garments family's build
// (Tools/Models/garments/build.py, share.py) writes them, the records beside the pieces in the family's packs:
// models/garments/<maker>/<body>/<type>/<rarity> (clothing's by its trim's kind and its hood after the rarity,
// -fabric, -metal, -fabric-hood-up, -metal-hood-up: batch 2c), a piece at models/garments/<maker>/<body>/pieces/<piece>/
// <first use> (a light armour's in pieces-light/, clothing's in pieces-clothing/), the maker and the garment the first that
// wears it
// (Game/Statventure.Game/Figures/PartModelPaths.cs, ItemFigures.Armour).

/// <summary>
/// An armour type by a maker at a rarity step on one fit body (record <c>forge.garment</c>): its pieces, each a model made on
/// the body and skinned to its skeleton, drawn in the armour's parts' palettes (<c>ItemPalettes.Worn</c>). Version 2 (batch
/// 2b, the user's Q276) gives each piece the garment's own slots for a model it shares with another; version 3 (batch 2c,
/// the manager's answer) the body's pieces the garment takes the place of, which the figure leaves out while it is worn
/// (an open neckline's top, a coat's shorts: the body models keep them as nodes of their own).
/// </summary>
[Record("forge.garment", 3)]
[Help("An armour on one body: its pieces, each a model fitted to the body and coloured by the armour's parts.")]
public sealed record ForgeGarment
{
    [Field(1)] [Help("Its pieces, each made on the body, in the order they are built.")]
    public IReadOnlyList<ForgeGarmentPiece> Pieces { get; init; } = [];

    [Field(2)] [Help("The body's pieces the armour takes the place of, left out while it is worn (\"top\", \"shorts\"; none: the whole body under it).")]
    public IReadOnlyList<string> Hides { get; init; } = [];

    /// <summary>Version 2 (batch 2b, the user's Q276): the pieces with their slots, the whole body under them.</summary>
    [Record("forge.garment", 2)]
    public sealed record V2
    {
        [Field(1)] public IReadOnlyList<ForgeGarmentPiece> Pieces { get; init; } = [];

        /// <summary>Its pieces, no piece of the body hidden.</summary>
        public ForgeGarment Upgrade() => new() { Pieces = Pieces };
    }

    /// <summary>Version 1 (batch 2a, the user's Q190): the pieces' models alone, each in its own slots.</summary>
    [Record("forge.garment", 1)]
    public sealed record V1
    {
        [Field(1)] public IReadOnlyList<string> Pieces { get; init; } = [];

        /// <summary>Every piece kept, its slots its model's.</summary>
        public V2 Upgrade() => new() { Pieces = [.. Pieces.Select(model => new ForgeGarmentPiece { Model = model })] };
    }

    /// <summary>A garment has a piece at least, each model once, and each piece of the body it hides named, once.</summary>
    [Check]
    static void PiecesAreGiven(ForgeGarment garment, CheckContext check)
    {
        if (garment.Pieces.Count == 0)
            check.Report(RecordPath.Root.Field(nameof(Pieces)), "a garment has a piece at least");
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < garment.Pieces.Count; i++)
            if (!seen.Add(garment.Pieces[i].Model))
                check.Report(RecordPath.Root.Field(nameof(Pieces)).Index(i).Field(nameof(ForgeGarmentPiece.Model)), $"\"{garment.Pieces[i].Model}\" is listed twice");
        var hidden = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < garment.Hides.Count; i++)
            if (garment.Hides[i].Length == 0)
                check.Report(RecordPath.Root.Field(nameof(Hides)).Index(i), "a hidden piece of the body is named");
            else if (!hidden.Add(garment.Hides[i]))
                check.Report(RecordPath.Root.Field(nameof(Hides)).Index(i), $"\"{garment.Hides[i]}\" is hidden twice");
    }
}

/// <summary>
/// A garment's piece (record <c>forge.garment.piece</c>; the user's Q276): its model, and the slots of the model that stand
/// for others of the garment's: a shape made first for another armour keeps that one's slot names, and each garment colours
/// it as its own parts (the same limbs' cover is one armour's lining and another's plates).
/// </summary>
[Record("forge.garment.piece", 1)]
[Help("A piece of an armour: its model, and which of the armour's colours the model's slots take where they aren't its own.")]
public sealed record ForgeGarmentPiece
{
    [Field(1)] [Help("The piece's model (models/garments/…), made on the body.")]
    [References(typeof(ModelData), Folder = "models", Rule = typeof(PathNames))]
    public string Model { get; init; } = "";

    [Field(2)] [Help("The model's slots that take another of the armour's colours, each with that colour's slot (\"lining/body\": \"plates/body\"; not set: each slot takes its own name's).")]
    public IReadOnlyDictionary<string, string>? Slots { get; init; }

    /// <summary>Each slot named, and the slot whose colour it takes.</summary>
    [Check]
    static void SlotsAreNamed(ForgeGarmentPiece piece, CheckContext check)
    {
        foreach (var (slot, colour) in piece.Slots ?? new Dictionary<string, string>())
            if (slot.Length == 0 || colour.Length == 0)
                check.Report(RecordPath.Root.Field(nameof(Slots)).Key(slot), "a slot and the slot whose colour it takes are both named");
    }
}
