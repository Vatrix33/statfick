using Statventure.Game.Data.Items;

namespace Statventure.Game.Data.Shops;

/// <summary>
/// The three boxes before the Apothecary's cauldron and the ingredient in each (GM6 step A6; the old <c>slots</c>). The open
/// window holds it from <see cref="Empty"/> on and through all its menus; closing it empties the boxes, so they are in no save.
/// What lies in a box stays in the pack until it is brewed, but counts as used: it can't be laid in a second box nor sold
/// (fault A 17). Filled and emptied by <see cref="AlchemyRules"/>.
/// </summary>
public sealed record Cauldron
{
    public static Cauldron Empty { get; } = new();

    /// <summary>Always <see cref="AlchemyRecipe.Boxes"/> of them, each an ingredient's id or none.</summary>
    public IReadOnlyList<string?> Boxes { get; private init; } = new string?[AlchemyRecipe.Boxes];

    /// <summary>What lies in the boxes, in their order.</summary>
    public IReadOnlyList<string> Filled => [.. Boxes.OfType<string>()];

    /// <summary>How many boxes hold this ingredient.</summary>
    public int Count(string id) => Boxes.Count(box => box == id);

    internal static Cauldron Of(IEnumerable<string> ingredients) => new() { Boxes = [.. ingredients] };

    internal Cauldron With(int box, string? id) => new() { Boxes = [.. Boxes.Select((old, at) => at == box ? id : old)] };

    public bool Equals(Cauldron? other) => other is not null && Boxes.SequenceEqual(other.Boxes);

    public override int GetHashCode() => HashCode.Combine(Boxes[0], Boxes[1], Boxes[2]);
}
