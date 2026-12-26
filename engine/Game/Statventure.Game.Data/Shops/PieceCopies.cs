using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Data.Shops;

/// <summary>
/// The copies of forged pieces somebody has, as whoever works on one names it (the anvil since GM6 step A5, the rune circle since GM7
/// step A18): every worn copy by its slot, the spare ones of a piece together (GM6-10, GM6-19). And the change of exactly one of them.
/// </summary>
static class PieceCopies
{
    // Only these three slots hold forged pieces.
    static readonly EquipmentSlot[] Slots = [EquipmentSlot.PrimaryHand, EquipmentSlot.OffHand, EquipmentSlot.Armor];

    /// <summary>The pieces that are worn, by their slots; a two-handed weapon in the primary hand's alone.</summary>
    public static IEnumerable<(EquipmentSlot Slot, string Id)> Worn(ItemRules items, ActorEquipment equipment) =>
        from slot in Slots
        where !string.IsNullOrEmpty(equipment[slot]) && !(slot == EquipmentSlot.OffHand && items.IsTwoHandedEquipped(equipment))
        select (slot, equipment[slot]!);

    /// <summary>The pack's pieces that <paramref name="takes"/> wants, in its order: each worn copy by itself, then the spare ones as one entry with their number and no slot.</summary>
    public static IEnumerable<(string Id, EquipmentSlot? Slot, int Count)> InPack(ItemRules items, ActorGear gear, Func<string, bool> takes)
    {
        foreach (var id in gear.Items.Distinct(StringComparer.Ordinal).Where(takes))
        {
            var worn = 0;
            foreach (var one in Worn(items, gear.Equipment).Where(one => one.Id == id))
            {
                worn++;
                yield return (id, one.Slot, 1);
            }
            if (gear.Count(id) - worn is > 0 and var spare)
                yield return (id, null, spare);
        }
    }

    /// <summary>
    /// The gear with one copy of <paramref name="old"/> become the piece <paramref name="id"/>: the one worn in the slot (both hands' for a
    /// two-handed weapon), or a spare one. Copies are alike, so the first in the pack makes room, the new one in its place. A
    /// favourite's mark goes over to the new piece, and leaves the old when no copy is left (T 12).
    /// </summary>
    public static ActorGear Replaced(ItemRules items, ActorGear gear, string old, EquipmentSlot? slot, string id)
    {
        var pack = gear.Items.ToList();
        // A companion may wear what their pack doesn't list.
        if (pack.IndexOf(old) is >= 0 and var at)
            pack[at] = id;
        var equipment = gear.Equipment;
        if (slot is { } worn)
        {
            if (worn == EquipmentSlot.PrimaryHand && items.IsTwoHandedEquipped(equipment))
                equipment = equipment.With(EquipmentSlot.OffHand, id);
            equipment = equipment.With(worn, id);
        }
        var favourites = gear.Favourites;
        if (favourites.Contains(old))
            favourites = [.. favourites.Where(one => one != old || pack.Contains(old)).Append(id).Distinct(StringComparer.Ordinal)];
        return gear with { Items = pack, Equipment = equipment, Favourites = favourites };
    }
}
